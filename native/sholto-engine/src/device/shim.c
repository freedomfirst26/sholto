/* The only code that sees miniaudio's structs: Rust holds an opaque pointer and asks for what it needs, so no size or
 * offset of a C struct is assumed on the Rust side.
 *
 * The stream must look to PipeWire as the C# engine's does (SoundFlow 1.4.2, which ships this same miniaudio 0.11.24):
 * routing finds it by process id and port label. So the context gets no config (libpulse then names the application
 * after the program, and reads PULSE_PROP), the stream gets miniaudio's default name and channel map, the device is
 * always opened by id, and only the fields below are set on top of ma_device_config_init. */
#define _GNU_SOURCE

#define MA_NO_DECODING
#define MA_NO_ENCODING
#define MA_NO_GENERATION
#define MA_NO_RESOURCE_MANAGER
#define MA_NO_NODE_GRAPH
#define MA_NO_ENGINE
#define MINIAUDIO_IMPLEMENTATION
#include "miniaudio.h"

#include <errno.h>
#include <stdint.h>
#include <stdlib.h>
#include <sys/syscall.h>
#include <time.h>
#include <unistd.h>

/* The sound thread: fill `frames * channels` floats. */
typedef void (*shd_fill_fn)(void* user, float* output, uint32_t frames, uint32_t channels);
/* The device stopped taking sound. It also comes for a stop that was asked for, on some back ends. */
typedef void (*shd_gone_fn)(void* user);

typedef struct shd {
    ma_context context;
    ma_device device;
    ma_device_info* playback;
    ma_uint32 playback_count;
    shd_fill_fn fill;
    shd_gone_fn gone;
    void* user;
    int has_context;
    int has_device;
} shd;

/* Flush-to-zero and denormals-are-zero, for every thread that plays in real time: the device callback and the test
 * loop. Returns what was set before, to be given back to shd_denormals_restore on the same thread. */
unsigned int shd_denormals_off(void)
{
    return ma_disable_denormals();
}

void shd_denormals_restore(unsigned int previous)
{
    ma_restore_denormals(previous);
}

static void shd_data(ma_device* device, void* output, const void* input, ma_uint32 frames)
{
    shd* s = (shd*)device->pUserData;
    (void)input;
    /* miniaudio has already set flush-to-zero and denormals-are-zero here (ma_device__handle_data_callback, as
     * noDisableDenormals is off). Set again so that the engine does not depend on it; both put back what they found. */
    unsigned int previous = shd_denormals_off();
    s->fill(s->user, (float*)output, frames, device->playback.channels);
    shd_denormals_restore(previous);
}

static void shd_notification(const ma_device_notification* notification)
{
    shd* s = (shd*)notification->pDevice->pUserData;
    /* PulseAudio also says "stopped" when the server merely suspends the stream; its stream state is watched instead. */
    if (notification->type == ma_device_notification_type_stopped && s->context.backend != ma_backend_pulseaudio) {
        s->gone(s->user);
    }
}

/* miniaudio does not watch a PulseAudio stream after connecting it, so an unplugged card or a restarted server would
 * only show as callbacks that stop coming. */
typedef void (*shd_pa_notify)(void* stream, void* user);
typedef void (*shd_pa_set_state_callback)(void* stream, shd_pa_notify callback, void* user);
typedef int (*shd_pa_get_state)(const void* stream);

#define SHD_PA_STREAM_FAILED 3
#define SHD_PA_STREAM_TERMINATED 4

static void shd_stream_state(void* stream, void* user)
{
    shd* s = (shd*)user;
    int state = ((shd_pa_get_state)s->context.pulse.pa_stream_get_state)(stream);
    if (state == SHD_PA_STREAM_FAILED || state == SHD_PA_STREAM_TERMINATED) {
        s->gone(s->user);
    }
}

static void shd_watch_stream(shd* s)
{
    if (s->context.backend != ma_backend_pulseaudio) return;
    shd_pa_set_state_callback set = (shd_pa_set_state_callback)ma_dlsym(
        ma_context_get_log(&s->context), s->context.pulse.pulseSO, "pa_stream_set_state_callback");
    if (set != NULL) set(s->device.pulse.pStreamPlayback, shd_stream_state, s);
}

shd* shd_new(void)
{
    return (shd*)calloc(1, sizeof(shd));
}

/* Stops the device and joins its thread, so no callback is running when this returns. */
void shd_free(shd* s)
{
    if (s == NULL) return;
    if (s->has_device) {
        ma_device_stop(&s->device);
        ma_device_uninit(&s->device);
    }
    if (s->has_context) ma_context_uninit(&s->context);
    free(s);
}

const char* shd_error_text(int result)
{
    return ma_result_description((ma_result)result);
}

/* The back ends miniaudio tries by default on Linux, in its order, without its last one, the silent null back end:
 * with no sound system a start must fail, not play into nothing. Tests ask for the null back end alone. */
int shd_context_init(shd* s, int null_backend)
{
    static const ma_backend system[] = { ma_backend_pulseaudio, ma_backend_alsa, ma_backend_jack };
    static const ma_backend silent[] = { ma_backend_null };
    ma_result result = null_backend
        ? ma_context_init(silent, 1, NULL, &s->context)
        : ma_context_init(system, sizeof(system) / sizeof(system[0]), NULL, &s->context);
    if (result != MA_SUCCESS) return result;
    s->has_context = 1;
    return ma_context_get_devices(&s->context, &s->playback, &s->playback_count, NULL, NULL);
}

uint32_t shd_count(const shd* s)
{
    return s->playback_count;
}

/* Nul-terminated, at most 256 bytes with the nul. */
const char* shd_name(const shd* s, uint32_t index)
{
    return index < s->playback_count ? s->playback[index].name : "";
}

int shd_is_default(const shd* s, uint32_t index)
{
    return index < s->playback_count && s->playback[index].isDefault;
}

/* The most channels any native format reports, as the C# engine counts them; 0 if none or unknown. */
uint32_t shd_max_channels(shd* s, uint32_t index)
{
    ma_device_info info;
    ma_device_id id;
    ma_uint32 i;
    uint32_t most = 0;
    if (index >= s->playback_count) return 0;
    id = s->playback[index].id;
    if (ma_context_get_device_info(&s->context, ma_device_type_playback, &id, &info) != MA_SUCCESS) return 0;
    for (i = 0; i < info.nativeDataFormatCount; i++) {
        if (info.nativeDataFormats[i].channels > most) most = info.nativeDataFormats[i].channels;
    }
    return most;
}

int shd_open(shd* s, uint32_t index, uint32_t channels, uint32_t sample_rate, uint32_t period_ms, uint32_t periods,
             shd_fill_fn fill, shd_gone_fn gone, void* user)
{
    ma_device_config config = ma_device_config_init(ma_device_type_playback);
    ma_device_id id;
    ma_result result;

    if (index >= s->playback_count) return MA_NO_DEVICE;
    id = s->playback[index].id;
    config.playback.pDeviceID = &id;
    config.playback.format = ma_format_f32;
    config.playback.channels = channels;
    config.playback.shareMode = ma_share_mode_shared;
    config.sampleRate = sample_rate;
    config.periodSizeInMilliseconds = period_ms;
    config.periods = periods;
    config.dataCallback = shd_data;
    config.notificationCallback = shd_notification;
    config.pUserData = s;
    s->fill = fill;
    s->gone = gone;
    s->user = user;

    result = ma_device_init(&s->context, &config, &s->device);
    if (result != MA_SUCCESS) return result;
    s->has_device = 1;
    shd_watch_stream(s);
    return ma_device_start(&s->device);
}

/* Linux thread id of the caller. A system call: no allocation, and it works against glibc older than gettid(). */
uint64_t shd_thread_id(void)
{
    return (uint64_t)syscall(SYS_gettid);
}

/* Sleeps until CLOCK_MONOTONIC (the clock of sh_now_ticks) reaches `nanoseconds`; returns at once if it has. */
void shd_sleep_until(uint64_t nanoseconds)
{
    struct timespec until;
    until.tv_sec = (time_t)(nanoseconds / 1000000000u);
    until.tv_nsec = (long)(nanoseconds % 1000000000u);
    while (clock_nanosleep(CLOCK_MONOTONIC, TIMER_ABSTIME, &until, NULL) == EINTR) {
    }
}
