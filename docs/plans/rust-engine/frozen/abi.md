# The C ABI, version 1 (frozen)

Source of truth: `native/sholto-engine/src/abi.rs`. Generated C#:
`src/Sholto.App.Audio.Native/NativeMethods.g.cs` (committed; `cargo build` rewrites it, except when `CI` is set, where
the test `abi_generated_file` fails if it is stale). Any change to a struct or signature raises `SH_ABI_VERSION` and
goes through the integrator.

The C# project that compiles the generated file needs `AllowUnsafeBlocks`. The classes are
`Sholto.App.Audio.Native.NativeMethods` and structs named as in C; the library is `sholto_engine`
(`libsholto_engine.so`).

## Rules for every call

- Any thread but the sound thread; calls may overlap. The one exception is `sh_engine_destroy`, which must be the last.
- Returns `SH_OK` (0) or a negative `SH_ERR_*`; `sh_last_error` gives the text. A panic is `SH_ERR_PANIC`
  (pointer and value functions return null or 0).
- No function takes a function pointer. The library never calls the host.
- `out_*` pointers to a single value may be null. On failure nothing is written to them, except that
  `sh_engine_create` sets `*out` to null.

| Error | When |
|---|---|
| `SH_ERR_ARG` -1 | null handle, no such deck, stem or effect, bad buffer, bad config or block size |
| `SH_ERR_STATE` -2 | render while a device runs or another thread renders; start while running; too many buffers out |
| `SH_ERR_QUEUE_FULL` -3 | the order ring (4096) has no room; nothing was queued or lent. An effect parameter, tempo, grid or reset needs 32 free places |
| `SH_ERR_DEVICE` -4 | the sound card |
| `SH_ERR_FAULTED` -5 | the sound path panicked earlier: orders, loads, device start and render are refused; poll, read and destroy work |
| `SH_ERR_VERSION` -6 | `struct_size` too small, or the wrong count to `sh_abi_sizes` |
| `SH_ERR_PANIC` -7 | a panic was caught |

## Functions and ownership

| Function | Ownership |
|---|---|
| `sh_abi_version()` | Returns a number; nothing is owned. |
| `sh_abi_sizes(out_sizes, count)` | Writes into the caller's array of exactly `SH_STRUCT_COUNT` (9). |
| `sh_last_error()` | The library owns the string; it is the calling thread's, valid until that thread's next call. |
| `sh_engine_create(config, out)` | The config is copied; the handle written to `out` is the caller's, to destroy once. |
| `sh_engine_destroy(engine)` | Frees the engine, stops its device, ends every loan without events; the state pointers die. |
| `sh_devices_list(engine, out, capacity, out_count)` | Writes into the caller's array; `out_count` is the total, which may exceed `capacity`. |
| `sh_device_start(engine, config)` | The config is copied; the engine owns the device until stop or destroy. |
| `sh_device_stop(engine)` | The device thread has left the engine when it returns; `SH_OK` if none ran. |
| `sh_render(engine, interleaved, frames, channels)` | Writes the caller's `frames * channels` floats during the call only; `frames` at most `max_block_frames`, `channels` 1 to 32. |
| `sh_deck_load_track(engine, deck, track, out_seq)` | On `SH_OK` the samples are lent until the release event for `track.id`. |
| `sh_deck_switch_to_stems(engine, deck, stems, now, out_seq)` | The 4-struct array is copied; on `SH_OK` all four buffers are lent, each under its own id; on failure none. |
| `sh_deck_unload(engine, deck, out_seq)` | Nothing is lent; the deck's buffers come back as events once the sound thread lets go. |
| `sh_deck_play`, `sh_deck_seek`, `sh_deck_set_speed`, `sh_deck_set_tempo_speed`, `sh_deck_set_key_lock`, `sh_deck_set_loop`, `sh_deck_set_stem_gain`, `sh_deck_set_master_gain`, `sh_deck_set_cue` | Values are copied; nothing is lent. |
| `sh_deck_set_effect_param`, `sh_deck_set_effect_tempo`, `sh_deck_set_grid`, `sh_deck_reset_effect` | Values are copied; nothing is lent. `effect` is the chain position: 0 trim, 1 eq3, 2 echo, 3 roll, 4 crush, 5 trans, 6 reverb, 7 flanger, 8 filtersweep, 9 filter; reset also takes `SH_ALL_EFFECTS`. |
| `sh_bus_set_master_cue`, `sh_bus_set_headphone_mix` | Values are copied. `set` 0 means the MIX knob was never turned. |
| `sh_tap_arm(engine, on, out_seq)` | The engine owns the recording ring; arming empties it and restarts its counts. |
| `sh_effect_params(out, capacity, out_count)` | Writes into the caller's array, chain order; needs no engine; `out_count` is the total. |
| `sh_engine_state_ptr(engine)` | The engine owns the block; read only; valid until destroy. |
| `sh_deck_state_ptr(engine, deck)` | As above; the caller may also exchange `peak_bits` with 0. Null for no such deck. |
| `sh_timing_snapshot(engine, d, d_count, g, g_count, out_max_ms)` | Writes into the caller's arrays: at most `bucket count + 1` entries each, and two doubles (duration, gap). |
| `sh_now_ticks()` | Returns `CLOCK_MONOTONIC` in ns (.NET `Stopwatch` ticks on Linux). |
| `sh_events_poll(engine, out, capacity, out_count)` | Writes into the caller's array; reading a release event ends that loan. `out_count` is the number written. |
| `sh_tap_read(engine, stereo, capacity_frames, out_frames)` | Copies frames into the caller's array and removes them from the ring. |
| `sh_fault_text(engine, out, capacity)` | Copies a nul-terminated string into the caller's array. |

## Structs

Sizes in bytes, in `sh_abi_sizes` order: `sh_options` 200, `sh_engine_config` 240, `sh_device_info` 264,
`sh_device_config` 272, `sh_buffer` 24, `sh_effect_param_info` 40, `sh_deck_state` 56, `sh_engine_state` 96,
`sh_event` 24. The fields are those of `abi.rs`, in its order.

- `sh_engine_config.struct_size` and `sh_device_config.struct_size` are the caller's `sizeof`; new fields go at the
  end.
- Names are UTF-8, nul-terminated, in 256 bytes. An empty name in `sh_device_config` is the default device.
- `sh_effect_param_info.curve` is `EffectParamCurve`: 0 linear, 1 logarithmic, 2 boolean.
- `sh_buffer`: interleaved stereo floats; `sample_count` counts floats and is even; `id` is the caller's, never 0, and
  not reused while that loan is out.

## The loan of a buffer

1. The caller pins the array and calls load or switch. Any result but `SH_OK`: nothing is held, no event will come.
2. On `SH_OK` the array must stay allocated, at the same address and **unwritten**.
3. It may be released when `sh_events_poll` has returned `SH_EV_BUFFER_RELEASED` with `a` equal to its id, or when
   `sh_engine_destroy` has returned. Not before: an applied sequence number is not a release.
4. An order that is queued but never applied (a fault, destroy) keeps its buffers until destroy.
5. At most `SH_MAX_BORROWED_BUFFERS` (256) are out at once, unpolled releases included, so poll every frame. A release
   event is never dropped.

## State: who writes, and how to read

Every field is written by the sound side only, one writer, no locks. The exception is `peak_bits`: the sound side
raises it (compare-and-swap) and the host takes it (`Interlocked.Exchange` with 0); the float is in the low 32 bits.

- **Applied sequence numbers.** Numbers count from 1 across the engine. A deck's `applied_seq` covers that deck's
  orders, `sh_engine_state.applied_seq` covers bus and tap orders. The writer stores the other fields first and
  `applied_seq` last (release); read `applied_seq` first (`Volatile.Read`), then the fields. Once it is at least your
  order's number, the fields include that order. It advances even for an order the engine dropped.
- **The stamp** is a seqlock: read `stamp_sequence`, `stamp_ticks`, the positions you want, then `stamp_sequence`
  again, each with `Volatile.Read`; keep them only if both sequence values are equal and even.
- Nothing is published until a buffer is rendered: with no device and no `sh_render`, orders wait in the queue.

| Block | Fields written each buffer by |
|---|---|
| deck: `applied_seq`, `position_bits`, `playing`, `loaded`, `length_samples`, `stretched`, `peak_bits` | the engine's render |
| engine: `stamp_*`, `callbacks`, `tap_*`, `applied_seq` (after `tap_*`), `faulted` | the guarded render around it |
| engine: `over_deadline`, `late`, `deadline_micros`, `orders_dropped` | the engine's render |
| engine: `audio_thread_id` | the device callback |

## Events

| Kind | `deck` | `a` |
|---|---|---|
| 1 `SH_EV_END_OF_TRACK` | the deck | 0 |
| 2 `SH_EV_BUFFER_RELEASED` | the deck it was lent to | the buffer's id |
| 3 `SH_EV_FAULT` | 0 | 0; the text is from `sh_fault_text` |
| 4 `SH_EV_ORDER_DROPPED` | the deck | the order's number |
| 5 `SH_EV_DEVICE_LOST` | 0 | 0 |

Releases, ends of track and dropped orders arrive in the order the sound thread sent them; fault and device lost are
reported ahead of them.

## Addition, 2026-12-25: the test loop (amendment 54)

Two calls for tests only; the app never calls them. No struct or existing signature changes, so the version stays 1.

| Function | Ownership |
|---|---|
| `sh_test_loop_start(engine, frames, channels)` | The engine owns a thread of normal priority that renders one buffer every `frames / sample_rate` seconds and throws it away, until stop or destroy. |
| `sh_test_loop_stop(engine)` | The thread has left the engine when it returns; `SH_ERR_STATE` if none ran (unlike `sh_device_stop`). |

- One sound thread at a time: while the loop runs, `sh_render`, `sh_device_start` and a second start return
  `SH_ERR_STATE`.
- `SH_ERR_ARG`: `frames` 0 or above `max_block_frames`, `channels` other than 2 or 4. `SH_ERR_FAULTED` on a faulted
  engine.
- `audio_thread_id` is 0 while it runs, and the timing restarts. Denormals are flushed, as on the device thread.
- A loop more than one period late starts counting again from now, without rendering the missed buffers.
