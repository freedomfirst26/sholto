/* The only code that sees miniaudio's structs: Rust holds an opaque pointer and asks for what it needs, so no
 * size or offset of a C struct is assumed on the Rust side. */
#define _GNU_SOURCE

#define MA_NO_DECODING
#define MA_NO_ENCODING
#define MA_NO_GENERATION
#define MA_NO_RESOURCE_MANAGER
#define MA_NO_NODE_GRAPH
#define MA_NO_ENGINE
#define MINIAUDIO_IMPLEMENTATION
#include "miniaudio.h"

#include <sched.h>
#include <stdint.h>
#include <stdlib.h>
#include <sys/resource.h>
#include <sys/syscall.h>
#include <unistd.h>

typedef void (*probe_fill_fn)(void* user, float* output, uint32_t frames, uint32_t channels);

typedef struct probe {
    ma_context context;
    ma_device device;
    ma_device_info* playback;
    ma_uint32 playback_count;
    probe_fill_fn fill;
    void* user;
    int has_context;
    int has_device;
} probe;

static void probe_data(ma_device* device, void* output, const void* input, ma_uint32 frames)
{
    probe* p = (probe*)device->pUserData;
    (void)input;
    p->fill(p->user, (float*)output, frames, device->playback.channels);
}

probe* probe_new(void)
{
    return (probe*)calloc(1, sizeof(probe));
}

void probe_free(probe* p)
{
    if (p == NULL) return;
    if (p->has_device) ma_device_uninit(&p->device); /* stops the device and joins its thread */
    if (p->has_context) ma_context_uninit(&p->context);
    free(p);
}

const char* probe_error_text(int result)
{
    return ma_result_description((ma_result)result);
}

/* PulseAudio first. The null backend is left out so that "no sound server" fails instead of measuring nothing. */
int probe_context_init(probe* p)
{
    static const ma_backend backends[] = { ma_backend_pulseaudio, ma_backend_alsa, ma_backend_jack };
    ma_context_config config = ma_context_config_init();
    ma_result result;

    config.pulse.pApplicationName = "sholto-rt-probe";
    result = ma_context_init(backends, sizeof(backends) / sizeof(backends[0]), &config, &p->context);
    if (result != MA_SUCCESS) return result;
    p->has_context = 1;
    return ma_context_get_devices(&p->context, &p->playback, &p->playback_count, NULL, NULL);
}

uint32_t probe_playback_count(const probe* p)
{
    return p->playback_count;
}

const char* probe_playback_name(const probe* p, uint32_t index)
{
    return index < p->playback_count ? p->playback[index].name : "";
}

/* index below 0 opens the default device. */
int probe_open(probe* p, int32_t index, uint32_t channels, uint32_t sample_rate, uint32_t period_ms, uint32_t periods,
               probe_fill_fn fill, void* user)
{
    ma_device_config config = ma_device_config_init(ma_device_type_playback);
    ma_device_id id;
    ma_result result;

    if (index >= 0) {
        if ((ma_uint32)index >= p->playback_count) return MA_NO_DEVICE;
        id = p->playback[index].id;
        config.playback.pDeviceID = &id;
    }
    config.playback.format = ma_format_f32;
    config.playback.channels = channels;
    config.sampleRate = sample_rate;
    config.periodSizeInMilliseconds = period_ms;
    config.periods = periods;
    config.dataCallback = probe_data;
    config.pUserData = p;
    p->fill = fill;
    p->user = user;

    result = ma_device_init(&p->context, &config, &p->device);
    if (result == MA_SUCCESS) p->has_device = 1;
    return result;
}

int probe_start(probe* p)
{
    return ma_device_start(&p->device);
}

/* The getters below are valid only after probe_open has succeeded. */
const char* probe_backend_name(const probe* p)
{
    return ma_get_backend_name(p->context.backend);
}

const char* probe_device_name(const probe* p)
{
    return p->device.playback.name;
}

uint32_t probe_internal_rate(const probe* p)
{
    return p->device.playback.internalSampleRate;
}

uint32_t probe_internal_channels(const probe* p)
{
    return p->device.playback.internalChannels;
}

uint32_t probe_internal_period_frames(const probe* p)
{
    return p->device.playback.internalPeriodSizeInFrames;
}

uint32_t probe_internal_periods(const probe* p)
{
    return p->device.playback.internalPeriods;
}

/* Linux thread id of the caller. A system call, so it also works against glibc older than gettid(). */
int32_t probe_thread_id(void)
{
    return (int32_t)syscall(SYS_gettid);
}

/* RealtimeKit refuses a process that has no limit on real-time CPU time. Returns 0 on success. */
int probe_set_rttime_limit(uint64_t microseconds)
{
    struct rlimit limit;
    limit.rlim_cur = (rlim_t)microseconds;
    limit.rlim_max = (rlim_t)microseconds;
    return setrlimit(RLIMIT_RTTIME, &limit);
}

/* What the kernel says the thread has now: policy 0 normal, 1 FIFO, 2 round robin; -1 if it cannot be read. */
int probe_thread_policy(int32_t thread_id, int32_t* priority)
{
    struct sched_param param;
    int policy = sched_getscheduler((pid_t)thread_id);
    if (policy < 0 || sched_getparam((pid_t)thread_id, &param) != 0) return -1;
    *priority = param.sched_priority;
    return policy & ~SCHED_RESET_ON_FORK;
}
