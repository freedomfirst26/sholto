# Test parity: every C# sound test and its Rust twin

Every test in `tests/Sholto.App.Audio.Tests` (131 files with tests) and `tests/Sholto.App.Audio.Golden`. There is no Dsp test project. A theory counts its cases. `dsp/` is `native/sholto-dsp/tests/`, `engine/` is `native/sholto-engine/tests/`. None of the Rust tests here has been run.

## Totals

| status | C# tests | cases |
|---|---:|---:|
| Rust (existing) | 26 | 43 |
| Rust (W4-T) | 180 | 343 |
| stays in C# | 288 | 455 |
| speed pass (W4-V5) | 2 | 6 |
| **all** | **496** | **847** |

## Where a twin differs from its C# test

No tolerance in a W4-T test is looser than the C# one. These are the differences in how a thing is set up or observed.

- **Random signals.** `dsp/parity_support` reimplements .NET's seeded `Random` (the pinned outputs depend on it). The engine tests use their own seeded noise and choices, where only "noise" or "any order" matters.
- **Transparent staging.** C# raises the limiter ceiling to 60 dB; `sh_engine_create` takes at most 24 dB. No signal in these tests reaches 24 dBFS on a channel that is asserted.
- **Allocation.** The Rust harness aborts on the first allocation; C# allows one allocating window of five.
- **Tempo push.** C# watches a spy effect; Rust checks the five settings the control side makes, the flanger's period to 9 places, and that each effect sounds different.
- **Echo repeats.** Measured through the whole deck chain at rest, not the echo alone.
- **Torn loop region.** A loop's ends travel in one order, so the test drives the order ring.
- **Determinism across processes.** C# renders a WAV file through Bench; Rust renders the six golden scenarios in two processes. Decoding a file stays in C#.
- **Bench against live.** Both are `sh_render` in Rust, so two engines are compared.
- **MASTER CUE after the first knob turn.** The engine publishes no flag for it; the test unsets the knob and hears the master come back.
- **Existing key lock test (not W4-T's file).** `dsp/source_key_lock.rs` finds the dominant pitch in half-hertz steps, so its 2 Hz bound is coarser by up to a quarter hertz than the C# meter's.

## The tables

### Sholto.App.Audio.Golden/DeterminismTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `SameProcess_TwoRendersOfSameTimeline_AreByteIdentical` | 6 | Rust (W4-T) | `engine/parity_determinism.rs::two_renders_of_each_scenario_in_one_process_are_byte_identical` |
| `CrossProcess_TwoRendersOfSameTrack_AreByteIdentical` | 1 | Rust (W4-T) | `engine/parity_determinism.rs::two_processes_render_the_same_bytes` |

### Sholto.App.Audio.Golden/GoldenAudioTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `GainAndCrossfade_MatchesReference` | 1 | Rust (existing) | `engine/engine_golden.rs::gain_and_crossfade` |
| `EqBands_MatchReference` | 1 | Rust (existing) | `engine/engine_golden.rs::eq_bands` |
| `FilterSweep_MatchesReference` | 1 | Rust (existing) | `engine/engine_golden.rs::filter_sweep` |
| `EchoOnOff_MatchesReference` | 1 | Rust (existing) | `engine/engine_golden.rs::echo_on_off` |
| `PadFx_MatchReference` | 1 | Rust (existing) | `engine/engine_golden.rs::pad_fx` |
| `Scratch_MatchesReference` | 1 | Rust (existing) | `engine/engine_golden.rs::scratch` |

### Sholto.App.Audio.Tests/BatchAnalysis/BatchAnalysisOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Default_runs_two_tracks_at_once` | 1 | stays in C# | batch analysis runs in the app; the engine analyses nothing |

### Sholto.App.Audio.Tests/BatchAnalysis/BatchAnalyzerTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Never_more_than_max_parallel_tracks_in_flight_and_every_path_finishes` | 1 | stays in C# | batch analysis runs in the app; the engine analyses nothing |
| `A_track_with_beats_and_key_stored_is_skipped_without_decoding` | 1 | stays in C# | batch analysis runs in the app; the engine analyses nothing |
| `A_finished_track_reports_its_bpm_and_key_and_a_skipped_one_reports_neither` | 1 | stays in C# | batch analysis runs in the app; the engine analyses nothing |
| `One_track_throwing_is_reported_failed_with_its_message_and_the_others_finish` | 1 | stays in C# | batch analysis runs in the app; the engine analyses nothing |
| `Cancelling_mid_batch_cancels_the_running_track_and_starts_no_more` | 1 | stays in C# | batch analysis runs in the app; the engine analyses nothing |

### Sholto.App.Audio.Tests/BeatLengthLoopTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_quarter_beat_loop_is_a_quarter_of_a_beat_long_and_starts_on_the_nearest_downbeat` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `A_thirty_two_beat_loop_is_thirty_two_beats_long` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `Every_other_beat_loop_pad_length_loops_that_many_beats` | 6 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `A_second_press_exits_the_loop_whatever_its_length` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `A_length_that_is_neither_whole_bars_nor_a_halving_of_a_bar_is_ignored` | 5 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `A_pad_of_another_length_resizes_the_running_loop_from_the_same_loop_in` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `A_shorter_pad_shrinks_the_running_loop_from_the_same_loop_in` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `The_pad_matching_the_running_loop_exits_it` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `Halving_and_doubling_keep_the_length_in_beats` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `A_loop_halved_to_one_beat_is_exited_by_the_one_beat_pad` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `A_doubling_cut_short_by_the_track_end_leaves_the_length_unknown_and_a_pad_re_engages` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |
| `With_no_loop_running_a_pad_engages_its_loop` | 1 | stays in C# | the app turns beats into loop points (DeckLooping); the engine is given samples |

### Sholto.App.Audio.Tests/BeatRepeatLiveBeatsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Changing_Beats_while_the_roll_is_held_repeats_at_the_new_length` | 1 | Rust (W4-T) | `dsp/parity_beat_synced.rs::changing_beats_while_the_roll_is_held_repeats_at_the_new_length` |

### Sholto.App.Audio.Tests/Characterisation/FusedMultiplyAddTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Reader_MatchesTheUnfusedTwin_AndNotTheFusedOne` | 5 | Rust (W4-T) | `dsp/parity_fused.rs::the_reader_matches_the_unfused_twin_and_not_the_fused_one` |

### Sholto.App.Audio.Tests/Characterisation/LaneOrderTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Vector256Sum_AddsAdjacentPairs` | 1 | stays in C# | pins .NET vector lane behaviour; the sums it protects are pinned by `dsp/parity_fused.rs` and `dsp/resample_vectors.rs` |
| `VectorDot_AddsPairsWithHardwareAndSequentiallyWithout` | 1 | stays in C# | pins .NET vector lane behaviour; the sums it protects are pinned by `dsp/parity_fused.rs` and `dsp/resample_vectors.rs` |

### Sholto.App.Audio.Tests/Characterisation/MathFResultTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `EveryRowOfTheTableStillHolds` | 1 | Rust (W4-T) | `dsp/parity_mathf.rs::every_row_of_the_mathf_table_still_holds` |

### Sholto.App.Audio.Tests/Characterisation/ScriptCorpusTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `EveryRequiredCaseHasAScript_AndNoOtherScriptExists` | 1 | stays in C# | checks the script corpus and its schema, which the C# tool owns |
| `EveryScriptPassesTheSchemaAndTheRules` | 1 | stays in C# | checks the script corpus and its schema, which the C# tool owns |
| `AWrongStepIsRejected` | 4 | stays in C# | checks the script corpus and its schema, which the C# tool owns |

### Sholto.App.Audio.Tests/ColorFilterStacksWithPadFxTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_color_filter_comes_after_every_pad_effect_in_the_deck_chain` | 1 | Rust (W4-T) | `dsp/parity_beat_synced.rs::the_color_filter_comes_after_every_pad_effect_in_the_deck_chain` |
| `A_low_pass_still_cuts_highs_while_crush_is_engaged` | 1 | Rust (W4-T) | `dsp/parity_beat_synced.rs::a_low_pass_still_cuts_highs_while_crush_is_engaged` |

### Sholto.App.Audio.Tests/CueJuggleTempoMatrixTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Cueing_the_idle_deck_never_changes_the_playing_decks_tempo` | 24 | stays in C# | tempo, sync and cue rules of the app |

### Sholto.App.Audio.Tests/Decks/DeckLoopingLogTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Exiting_a_loop_logs_loop_OFF_at_Info_under_the_Deck_tag` | 1 | stays in C# | an app log line |

### Sholto.App.Audio.Tests/Decks/DeckMixerEqTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_knob_sets_its_band_only` | 4 | stays in C# | how the app maps a knob to a band; the sound of each gain is `dsp/fx_eq_vectors.rs` |
| `A_knob_turned_before_the_chain_exists_is_on_it_once_it_does` | 1 | stays in C# | how the app maps a knob to a band; the sound of each gain is `dsp/fx_eq_vectors.rs` |

### Sholto.App.Audio.Tests/Decks/DeckPlaybackSeamTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Loading_takes_the_old_track_off_then_loads_and_sets_speed_and_key_lock` | 1 | stays in C# | which calls the app makes on a playback; the engine is behind that seam |
| `Play_and_pause_go_to_the_playback` | 1 | stays in C# | which calls the app makes on a playback; the engine is behind that seam |
| `Seeks_are_taken_from_the_playheads_position_and_clamped` | 1 | stays in C# | which calls the app makes on a playback; the engine is behind that seam |
| `A_scratch_starts_a_parked_deck_as_vinyl_and_hands_it_back_on_release` | 1 | stays in C# | which calls the app makes on a playback; the engine is behind that seam |
| `Stems_get_gains_speed_and_key_lock_before_they_are_switched_in` | 1 | stays in C# | which calls the app makes on a playback; the engine is behind that seam |
| `A_loop_is_set_and_cleared_on_the_playback` | 1 | stays in C# | which calls the app makes on a playback; the engine is behind that seam |

### Sholto.App.Audio.Tests/Decks/LoopOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_are_beat_snap_and_a_256_frame_fade` | 1 | Rust (W4-T) | `dsp/parity_loop.rs::the_loop_seam_fades_over_256_frames` (the fade; beat snap is app state) |
| `Halving_stops_at_a_thirty_second_of_a_beat_or_ten_milliseconds_without_a_tempo` | 1 | stays in C# | the app halves loops; the engine plays what it is given |

### Sholto.App.Audio.Tests/Decoding/FfmpegDecodeStrategyTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `CanDecode_M4aTrue_Mp3True` | 1 | stays in C# | decoding stays in C# |
| `Decode_SineWaveM4a_ProducesExpectedPcm` | 1 | stays in C# | decoding stays in C# |
| `Decode_UnsupportedExtension_ThrowsNotSupported` | 1 | stays in C# | decoding stays in C# |
| `Decode_NonexistentM4aPath_ThrowsWithFfmpegInMessage` | 1 | stays in C# | decoding stays in C# |

### Sholto.App.Audio.Tests/Dropouts/DropoutOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_are_the_documented_values` | 1 | stays in C# | dropout reporting stays in C# |

### Sholto.App.Audio.Tests/Dropouts/DropoutReporterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_report_publishes_one_dropout_on_the_app_thread_not_the_reporting_thread` | 1 | stays in C# | dropout reporting stays in C# |
| `A_second_source_seeing_the_same_tear_is_folded_into_it_but_still_logged` | 1 | stays in C# | dropout reporting stays in C# |
| `A_report_after_the_merge_window_is_a_new_dropout` | 1 | stays in C# | dropout reporting stays in C# |
| `A_count_of_zero_reports_nothing` | 1 | stays in C# | dropout reporting stays in C# |

### Sholto.App.Audio.Tests/Dropouts/DropoutWatchingTimingReporterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `New_late_callbacks_are_reported_once` | 1 | stays in C# | dropout reporting stays in C#; it reads the late counter the engine publishes |
| `Callbacks_that_were_already_late_when_it_started_are_not_dropouts` | 1 | stays in C# | dropout reporting stays in C#; it reads the late counter the engine publishes |
| `A_counter_that_restarts_from_zero_is_not_a_dropout` | 1 | stays in C# | dropout reporting stays in C#; it reads the late counter the engine publishes |

### Sholto.App.Audio.Tests/Dropouts/OwnStreamFactoryTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Finds_the_playback_stream_of_the_process_and_its_target` | 1 | stays in C# | PipeWire inspection stays in C# |
| `Another_process_or_no_stream_is_null` | 1 | stays in C# | PipeWire inspection stays in C# |
| `Garbage_is_null` | 1 | stays in C# | PipeWire inspection stays in C# |

### Sholto.App.Audio.Tests/Dropouts/PipeWireXrunMonitorTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_first_reading_is_a_baseline_not_a_dropout` | 1 | stays in C# | PipeWire inspection stays in C# |
| `An_increase_on_the_stream_alone_is_logged_not_shown` | 1 | stays in C# | PipeWire inspection stays in C# |
| `An_increase_on_the_stream_alone_is_shown_when_the_option_is_on` | 1 | stays in C# | PipeWire inspection stays in C# |
| `Stream_and_device_increases_in_one_block_are_one_dropout` | 1 | stays in C# | PipeWire inspection stays in C# |
| `An_increase_on_the_driver_or_the_target_device_is_a_sink_xrun` | 1 | stays in C# | PipeWire inspection stays in C# |
| `A_counter_that_goes_back_down_is_a_restart_not_a_dropout` | 1 | stays in C# | PipeWire inspection stays in C# |
| `Nothing_is_watched_until_the_stream_is_found` | 1 | stays in C# | PipeWire inspection stays in C# |

### Sholto.App.Audio.Tests/Dropouts/PwTopRowFactoryTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_follower_with_a_format_reads_id_errors_and_name` | 1 | stays in C# | PipeWire inspection stays in C# |
| `A_driver_has_no_plus` | 1 | stays in C# | PipeWire inspection stays in C# |
| `An_idle_node_with_no_format_still_reads` | 1 | stays in C# | PipeWire inspection stays in C# |
| `The_header_is_a_header_and_not_a_row` | 1 | stays in C# | PipeWire inspection stays in C# |
| `Anything_else_is_not_a_row` | 2 | stays in C# | PipeWire inspection stays in C# |

### Sholto.App.Audio.Tests/DspHygieneTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_float_one_pole_heading_for_unity_sticks_short_of_it_without_the_snap` | 1 | Rust (W4-T) | `dsp/parity_hygiene.rs::a_float_one_pole_heading_for_unity_sticks_short_of_it_without_the_snap` |
| `A_smoother_heading_for_zero_lands_on_zero_not_a_subnormal` | 1 | Rust (W4-T) | `dsp/parity_hygiene.rs::a_smoother_heading_for_zero_lands_on_zero_not_a_subnormal` |
| `Eq_unity_fast_path_is_re_entered_after_half_to_unity` | 1 | Rust (W4-T) | `dsp/parity_hygiene.rs::the_eq_s_unity_fast_path_is_re_entered_after_half_to_unity` |
| `Eq_crossfades_into_the_bypass_without_a_step` | 1 | Rust (W4-T) | `dsp/parity_hygiene.rs::the_eq_crossfades_into_the_bypass_without_a_step` |
| `No_state_stays_subnormal_after_a_minute_of_silence` | 5 | Rust (W4-T) | `dsp/parity_hygiene.rs::no_lent_state_stays_subnormal_after_a_minute_of_silence` |

### Sholto.App.Audio.Tests/EffectMixTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Mix_param_id_sets_only_mix_on_every_effect` | 4 | Rust (W4-T) | `dsp/parity_mix.rs::the_mix_param_id_sets_only_the_mix_on_every_effect` |
| `Mix_one_is_bit_identical_to_an_untouched_twin` | 4 | Rust (W4-T) | `dsp/parity_mix.rs::a_mix_of_one_is_bit_identical_to_an_untouched_twin` |
| `Mix_zero_settled_is_exact_bypass_and_resumes_without_a_jump` | 4 | Rust (W4-T) | `dsp/parity_mix.rs::a_settled_mix_of_zero_is_an_exact_bypass_and_resumes_without_a_jump` |
| `Mix_param_clamps_and_ignores_nan` | 4 | Rust (W4-T) | `dsp/parity_mix.rs::the_mix_param_clamps_and_ignores_not_a_number` |
| `Mix_sweep_has_no_step_beyond_the_derived_bound` | 4 | Rust (W4-T) | `dsp/parity_mix.rs::a_mix_sweep_has_no_step_beyond_the_derived_bound` |
| `Echo_tail_survives_mix_zero_and_back` | 1 | Rust (W4-T) | `dsp/parity_mix.rs::the_echo_tail_survives_a_mix_of_zero_and_back` |

### Sholto.App.Audio.Tests/EffectResetTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Reset_is_deferred_to_process_and_fades_without_a_step` | 1 | Rust (W4-T) | `dsp/parity_reset.rs::a_reset_is_deferred_to_process_and_fades_without_a_step` |
| `Roll_reset_clears_the_captured_slice_and_disengages` | 1 | Rust (W4-T) | `dsp/parity_reset.rs::a_roll_reset_clears_the_captured_slice_and_disengages` |
| `Every_chain_effect_is_silent_after_reset` | 4 | Rust (W4-T) | `dsp/parity_reset.rs::every_chain_effect_is_silent_after_a_reset` |
| `Enable_after_request_survives_the_reset` | 1 | Rust (W4-T) | `dsp/parity_reset.rs::an_enable_after_the_request_survives_the_reset` |
| `Repeated_request_during_fade_out_is_absorbed` | 1 | Rust (W4-T) | `dsp/parity_reset.rs::a_repeated_request_during_the_fade_out_is_absorbed` |
| `Request_during_fade_in_fades_out_without_a_jump` | 1 | Rust (W4-T) | `dsp/parity_reset.rs::a_request_during_the_fade_in_fades_out_without_a_jump` |
| `Request_before_first_process_is_applied` | 1 | Rust (W4-T) | `dsp/parity_reset.rs::a_request_before_the_first_process_is_applied` |
| `Reset_state_cost_is_measured` | 1 | Rust (W4-T) | `dsp/parity_reset.rs::echo_and_roll_are_silent_after_a_hundred_resets` (the silence; the cost it prints is timing) |
| `Mixer_reset_clears_echo_and_roll_through_the_whole_chain` | 1 | Rust (W4-T) | `dsp/parity_reset.rs::a_reset_of_the_whole_chain_clears_echo_and_roll` (the chain; the mixer's echo flag is C#) |

### Sholto.App.Audio.Tests/Effects/BeatSyncedEffectTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Beats_start_at_the_default_and_clamp_to_the_effects_own_row` | 5 | Rust (W4-T) | `dsp/parity_beat_synced.rs::beats_start_at_the_default_and_clamp_to_the_effect_s_own_row` |
| `An_unknown_tempo_plays_as_128` | 5 | Rust (W4-T) | `dsp/parity_beat_synced.rs::an_unknown_tempo_plays_as_128` |
| `A_reset_switches_the_effect_off` | 5 | Rust (W4-T) | `dsp/parity_beat_synced.rs::a_reset_switches_the_effect_off` |

### Sholto.App.Audio.Tests/Effects/CrushEffectTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Disengaged_leaves_the_signal_untouched` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::a_disengaged_crush_leaves_the_signal_untouched` |
| `Engaged_at_full_amount_has_few_levels_and_holds_samples` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::crush_at_full_amount_has_few_levels_and_holds_samples` |
| `Engaged_is_clearly_audible_and_never_louder_than_the_input` | 2 | Rust (W4-T) | `dsp/parity_pad_fx.rs::engaged_crush_is_clearly_audible_and_never_louder_than_the_input` |
| `Engage_and_release_do_not_click` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::crush_engage_and_release_do_not_click` |
| `Process_does_not_allocate` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::crush_processing_does_not_allocate` |

### Sholto.App.Audio.Tests/Effects/DeckEffectCatalogTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_catalog_matches_the_real_chain_and_its_json_copy` | 1 | Rust (existing) | `dsp/fx_eq_vectors.rs::parameters_match_the_catalogue`, `dsp/fx_trim_vectors.rs::parameters_match_the_catalogue`, `dsp/fx_color_filter_vectors.rs::parameters_match_the_catalogue`, `engine/abi_contract.rs::the_effect_table_is_the_chain_in_order` |

### Sholto.App.Audio.Tests/Effects/DeckEffectOutputPinTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Chain_effect_output_through_mix_and_reset_is_pinned` | 4 | Rust (W4-T) | `dsp/parity_pins.rs::chain_effect_output_through_mix_and_reset_is_pinned`, `dsp/parity_pins.rs::the_color_filter_through_mix_and_reset_matches_the_pinned_samples` |

### Sholto.App.Audio.Tests/Effects/DeckMixerTempoEffectTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_tempo_push_reaches_every_tempo_synced_effect` | 1 | Rust (W4-T) | `engine/parity_effects.rs::a_tempo_push_gives_new_settings_to_every_tempo_synced_effect`, `engine/parity_effects.rs::a_tempo_push_is_heard_in_every_tempo_synced_effect` |

### Sholto.App.Audio.Tests/Effects/EchoFollowsDeckTempoTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_first_press_echoes_at_the_tracks_tempo_not_at_the_default` | 1 | Rust (W4-T) | `engine/parity_effects.rs::the_first_press_echoes_at_the_tracks_tempo_not_at_the_default` |
| `A_tempo_change_while_the_pad_is_held_moves_the_repeats_with_it` | 1 | Rust (W4-T) | `engine/parity_effects.rs::a_tempo_change_while_the_pad_is_held_moves_the_repeats_with_it` |
| `A_press_after_a_tempo_change_uses_the_new_tempo_not_the_last_presses` | 1 | Rust (W4-T) | `engine/parity_effects.rs::a_press_after_a_tempo_change_uses_the_new_tempo_not_the_last_presses` |

### Sholto.App.Audio.Tests/Effects/EffectOutputStageTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Settled_mix_one_is_exactly_the_dsp_output` | 1 | Rust (W4-T) | `dsp/parity_stage.rs::a_settled_mix_of_one_is_exactly_the_dsp_output` |
| `Settled_mix_zero_with_skip_bypasses_dsp_and_resets_once` | 1 | Rust (W4-T) | `dsp/parity_stage.rs::a_settled_mix_of_zero_with_skip_bypasses_the_dsp_and_resets_once` |
| `Settled_mix_zero_without_skip_still_runs_dsp` | 1 | Rust (W4-T) | `dsp/parity_stage.rs::a_settled_mix_of_zero_without_skip_still_runs_the_dsp` |
| `Reset_fades_to_zero_runs_reset_once_and_returns` | 1 | Rust (W4-T) | `dsp/parity_stage.rs::a_reset_fades_to_zero_resets_once_and_returns` |
| `Nan_mix_is_ignored_and_mix_clamps` | 3 | Rust (W4-T) | `dsp/parity_stage.rs::a_not_a_number_mix_is_ignored_and_the_mix_clamps` |

### Sholto.App.Audio.Tests/Effects/EffectSwitchOffTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Off_returns_exactly_the_input_after_10_ms` | 2 | Rust (W4-T) | `dsp/parity_stage.rs::a_pad_effect_with_no_tail_returns_exactly_the_input_10_ms_after_off` |

### Sholto.App.Audio.Tests/Effects/FilterSweepEffectTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_5_khz_tone_is_cut_hardest_half_way_through_the_cycle` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::a_5_khz_tone_is_cut_hardest_half_way_through_the_filter_sweep` |

### Sholto.App.Audio.Tests/Effects/FlangerEffectTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_notch_sweep_repeats_every_beats_at_the_tempo` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::the_flanger_notch_sweep_repeats_every_beats_at_the_tempo` |
| `A_read_position_a_hair_below_zero_wraps_to_the_start_of_the_line` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::a_flanger_read_a_hair_below_zero_wraps_to_the_start_of_the_line` |

### Sholto.App.Audio.Tests/Effects/PadEffectOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_are_pinned` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::the_pad_effect_defaults_are_pinned` |

### Sholto.App.Audio.Tests/Effects/ReverbEffectTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `An_impulse_decays_60_db_in_the_beat_synced_rt60` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::a_reverb_impulse_decays_60_db_in_the_beat_synced_rt60` |
| `Off_lets_the_tail_ring_and_new_input_passes_dry` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::reverb_off_lets_the_tail_ring_and_new_input_passes_dry` |
| `Beats_are_clamped_and_the_decay_time_to_the_options` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::reverb_beats_are_clamped_and_the_decay_time_to_the_options` |

### Sholto.App.Audio.Tests/Effects/SwitchedEffectOutputPinTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Output_through_a_press_a_retime_a_release_and_a_reset_is_pinned` | 8 | Rust (W4-T) | `dsp/parity_pins.rs::output_through_a_press_a_retime_a_release_and_a_reset_is_pinned` |

### Sholto.App.Audio.Tests/Effects/TransEffectTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `It_is_in_the_chain_with_the_id_and_params_the_pad_and_arrows_use` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::trans_has_the_id_and_params_the_pad_and_arrows_use` |
| `Off_it_passes_the_signal_through_untouched` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::a_trans_that_is_off_passes_the_signal_through_untouched` |
| `Locked_to_the_grid_it_is_open_for_the_first_half_of_each_cycle_whatever_the_buffer_boundaries` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::a_grid_locked_trans_is_open_for_the_first_half_of_each_cycle_whatever_the_buffers` |
| `Gate_edges_ramp_over_a_few_milliseconds_so_nothing_jumps` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::trans_gate_edges_ramp_so_nothing_jumps_and_it_closes_fully` |
| `Releasing_it_ramps_open_and_settles_to_a_clean_pass_through` | 1 | Rust (W4-T) | `dsp/parity_pad_fx.rs::releasing_the_trans_ramps_open_to_a_clean_pass_through` |

### Sholto.App.Audio.Tests/Effects/TrimEffectTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_deck_chain_starts_with_trim_and_the_plain_chain_is_unchanged` | 1 | Rust (W4-T) | `dsp/parity_trim.rs::the_deck_chain_starts_with_trim_and_then_the_plain_chain` |
| `Centre_is_unity_and_leaves_the_buffer_untouched` | 1 | Rust (W4-T) | `dsp/parity_trim.rs::centre_is_unity_and_leaves_the_buffer_untouched` |
| `Knob_position_maps_to_the_gain` | 4 | Rust (W4-T) | `dsp/parity_trim.rs::knob_position_maps_to_the_gain` |
| `Auto_gain_multiplies_under_the_knob` | 4 | Rust (W4-T) | `dsp/parity_trim.rs::auto_gain_multiplies_under_the_knob` |
| `Auto_gain_is_clamped_to_the_guard` | 1 | Rust (W4-T) | `dsp/parity_trim.rs::auto_gain_is_clamped_to_the_guard` |
| `Options_default_to_twelve_db_of_boost` | 1 | Rust (W4-T) | `dsp/parity_trim.rs::the_default_is_twelve_db_of_boost` |

### Sholto.App.Audio.Tests/GainStaging/EffectDriveReferenceTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_filter_sounds_as_it_did_at_the_old_level` | 1 | Rust (W4-T) | `dsp/parity_drive.rs::the_color_filter_sounds_as_it_did_at_the_old_level` |
| `Crush_sounds_as_it_did_at_the_old_level` | 1 | Rust (W4-T) | `dsp/parity_drive.rs::crush_sounds_as_it_did_at_the_old_level` |

### Sholto.App.Audio.Tests/GainStaging/GainStagingClipTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Two_hot_decks_never_exceed_minus_0_3_dBFS_on_either_bus` | 1 | Rust (W4-T) | `engine/parity_gain.rs::two_hot_decks_never_exceed_minus_0_3_dbfs_on_either_bus` |
| `A_stereo_device_is_limited_too` | 1 | Rust (W4-T) | `engine/parity_gain.rs::a_stereo_device_is_limited_too` |

### Sholto.App.Audio.Tests/GainStaging/GainStagingLevelTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_deck_at_trim_centre_reaches_master_at_its_level_plus_the_headroom` | 3 | Rust (W4-T) | `engine/parity_gain.rs::a_deck_at_trim_centre_reaches_master_at_its_level_plus_the_headroom` |
| `A_cued_deck_reaches_the_phones_at_the_same_level_as_the_master` | 1 | Rust (W4-T) | `engine/parity_gain.rs::a_cued_deck_reaches_the_phones_at_the_same_level_as_the_master` |
| `A_stereo_device_plays_the_same_level` | 1 | Rust (W4-T) | `engine/parity_gain.rs::a_stereo_device_plays_the_same_level` |
| `Bench_renders_the_same_samples_as_the_live_device` | 1 | Rust (W4-T) | `engine/parity_gain.rs::two_engines_render_the_same_samples` |

### Sholto.App.Audio.Tests/GainStaging/GainStagingOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_are_the_designed_staging` | 1 | Rust (W4-T) | `engine/parity_gain.rs::the_default_config_is_the_designed_staging`, `dsp/parity_limiter.rs::the_limiter_defaults_are_the_designed_staging` |
| `The_effect_drive_reference_is_the_old_pan_stage` | 1 | Rust (W4-T) | `dsp/parity_drive.rs::the_effect_drive_reference_is_the_old_pan_stage`, `engine/parity_gain.rs::the_default_config_is_the_designed_staging` |

### Sholto.App.Audio.Tests/GainStaging/PeakLimiterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Under_the_ceiling_the_bus_is_only_delayed_bit_for_bit` | 1 | Rust (W4-T) | `dsp/parity_limiter.rs::under_the_ceiling_the_bus_is_only_delayed_bit_for_bit` |
| `A_sudden_peak_never_crosses_the_ceiling` | 1 | Rust (W4-T) | `dsp/parity_limiter.rs::a_sudden_peak_never_crosses_the_ceiling` |
| `Only_its_own_two_channels_of_a_four_channel_buffer_are_touched` | 1 | Rust (W4-T) | `dsp/parity_limiter.rs::only_its_own_two_channels_of_a_four_channel_buffer_are_touched` |
| `After_the_peak_the_gain_recovers_to_unity` | 1 | Rust (W4-T) | `dsp/parity_limiter.rs::after_the_peak_the_gain_recovers_to_unity` |
| `Processing_allocates_nothing` | 1 | Rust (W4-T) | `dsp/parity_limiter.rs::processing_allocates_nothing` |

### Sholto.App.Audio.Tests/GainStaging/RouterAllocationTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_router_callback_allocates_nothing` | 2 | Rust (W4-T) | `engine/parity_output.rs::rendering_two_cued_decks_on_two_or_four_channels_allocates_nothing` |
| `On_a_stereo_device_the_whole_SoundFlow_pull_allocates_nothing` | 1 | stays in C# | measures SoundFlow's own pull; the engine's whole pull is the row above |
| `On_a_controller_the_whole_device_pull_allocates_only_SoundFlows_two_pan_arrays` | 1 | stays in C# | counts SoundFlow's two pan arrays; the engine has none |

### Sholto.App.Audio.Tests/GainStaging/UnityGainTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Process_passes_the_generated_samples_through_exactly` | 2 | stays in C# | a property of SoundFlow components; the engine has no pan stage to leave in |

### Sholto.App.Audio.Tests/GridAdjustedEventTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `GridAdjusted_RaisedByNudgeWithBeforeAndAfter` | 1 | stays in C# | beat grid editing is app state |
| `GridAdjusted_RaisedByWholeBeatNudgeBpmEditTwoPointAndReset` | 1 | stays in C# | beat grid editing is app state |
| `GridAdjusted_NotRaisedByLoad` | 1 | stays in C# | beat grid editing is app state |
| `GridAdjusted_NotRaisedByANewTrackOrALoadedAdjustment` | 1 | stays in C# | beat grid editing is app state |
| `GridAdjusted_NotRaisedWhenTheGridDidNotChange` | 1 | stays in C# | beat grid editing is app state |
| `GridAdjusted_NotRaisedBeforeDetectionLands` | 1 | stays in C# | beat grid editing is app state |

### Sholto.App.Audio.Tests/GridDuringLoadTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Reset_pressed_while_the_next_track_loads_leaves_the_old_tracks_saved_grid_alone` | 1 | stays in C# | beat grid editing is app state |
| `Reset_on_the_track_that_is_there_still_saves_the_reset` | 1 | stays in C# | beat grid editing is app state |
| `A_correction_read_for_the_old_track_does_not_land_on_the_next_one` | 1 | stays in C# | beat grid editing is app state |

### Sholto.App.Audio.Tests/Headphones/HeadphoneMixTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Fully_CUE_carries_only_the_cued_deck` | 2 | Rust (W4-T) | `dsp/parity_router.rs::fully_cue_carries_only_the_cued_deck` |
| `Fully_MASTER_carries_only_the_master_mix` | 2 | Rust (W4-T) | `dsp/parity_router.rs::fully_master_carries_only_the_master_mix` |
| `The_ends_are_exact_zero_on_the_other_side_sample_for_sample` | 1 | Rust (W4-T) | `dsp/parity_router.rs::the_ends_are_exact_zero_on_the_other_side` |
| `The_middle_blends_both_at_equal_power` | 1 | Rust (W4-T) | `dsp/parity_router.rs::the_middle_blends_both_at_equal_power` |
| `Turning_from_CUE_to_MASTER_moves_the_balance_monotonically` | 1 | Rust (W4-T) | `dsp/parity_router.rs::turning_from_cue_to_master_moves_the_balance_monotonically` |
| `The_master_output_ignores_the_knob` | 1 | Rust (W4-T) | `dsp/parity_router.rs::the_master_output_ignores_the_knob` |
| `The_phones_and_the_speakers_carry_exactly_the_expected_mix` | 4 | Rust (W4-T) | `dsp/parity_router.rs::the_phones_and_the_speakers_carry_exactly_the_expected_mix` |
| `The_first_turn_takes_the_master_off_the_CUE_end_of_a_live_router_with_MASTER_CUE_on` | 1 | Rust (W4-T) | `engine/parity_output.rs::the_first_turn_takes_the_master_off_the_cue_end_with_master_cue_on` |
| `Without_a_knob_position_the_phones_carry_the_cue_side_as_before` | 1 | Rust (W4-T) | `dsp/parity_router.rs::without_a_knob_position_the_phones_carry_the_cue_side` |
| `A_turn_reaches_a_live_router_on_the_next_buffer` | 1 | Rust (W4-T) | `engine/parity_output.rs::a_turn_reaches_the_phones_on_the_next_buffer` |

### Sholto.App.Audio.Tests/ImportedGridTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `ImportedGrid_DownbeatLandsWhereRekordboxPutIt` | 1 | stays in C# | beat grid import is app state |
| `ImportedGrid_IgnoredWhenTheDjAdjustedTheGrid` | 1 | stays in C# | beat grid import is app state |
| `ImportedGrid_NotAppliedWhenTheTrackIsSwappedMidRead` | 1 | stays in C# | beat grid import is app state |
| `ImportedGrid_SameBpmGivesNoOverride` | 1 | stays in C# | beat grid import is app state |

### Sholto.App.Audio.Tests/KeyLockDeckTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Deck_starts_key_locked` | 1 | stays in C# | which calls the app makes; the sound is `dsp/source_key_lock.rs` |
| `Scratch_bypasses_key_lock_and_release_restores_it` | 1 | stays in C# | which calls the app makes; the sound is `dsp/source_key_lock.rs` |
| `Toggling_key_lock_reaches_the_provider` | 1 | stays in C# | which calls the app makes; the sound is `dsp/source_key_lock.rs` |
| `StemSwitch_keeps_key_lock_and_speed` | 1 | stays in C# | which calls the app makes; the sound is `dsp/source_key_lock.rs` |

### Sholto.App.Audio.Tests/KeyLockProviderTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Pitch_stays_put_at_8_percent` | 4 | Rust (existing) | `dsp/source_key_lock.rs::the_pitch_stays_put_with_key_lock_and_moves_without` |
| `Pitch_moves_with_key_lock_off` | 4 | Rust (existing) | `dsp/source_key_lock.rs::the_pitch_stays_put_with_key_lock_and_moves_without` |
| `Ramping_speed_while_stretched_keeps_position_exact` | 2 | Rust (existing) | `dsp/source_key_lock.rs::a_ramping_speed_while_stretched_keeps_the_position_exact` |
| `Unity_with_key_lock_on_is_bit_exact` | 2 | Rust (existing) | `dsp/source_key_lock.rs::unity_with_key_lock_on_is_bit_exact_and_so_is_unity_after_an_excursion` |
| `Scratch_provider_unity_after_an_excursion_is_bit_exact` | 2 | Rust (existing) | `dsp/source_key_lock.rs::unity_with_key_lock_on_is_bit_exact_and_so_is_unity_after_an_excursion` |
| `Toggling_key_lock_does_not_click` | 2 | Rust (existing) | `dsp/source_key_lock.rs::toggling_key_lock_does_not_click` |
| `Outside_the_key_lock_range_plays_vinyl` | 2 | Rust (existing) | `dsp/source_key_lock.rs::outside_the_key_lock_range_plays_as_vinyl` |
| `Seek_while_stretched_plays_from_the_target` | 2 | Rust (existing) | `dsp/source_key_lock.rs::a_seek_while_stretched_plays_from_the_target` |
| `End_of_track_while_stretched_ends_the_stream` | 2 | Rust (W4-T) | `dsp/source_key_lock.rs::the_end_of_the_track_while_stretched_is_a_short_read_then_nothing`, `engine/parity_transport.rs::the_end_of_a_track_while_stretched_is_a_short_block_one_event_and_a_stopped_deck` |
| `Stem_gains_apply_while_stretched` | 1 | Rust (existing) | `dsp/source_key_lock.rs::stem_gains_apply_while_stretched` |
| `Loop_wrap_while_stretched_is_continuous` | 1 | Rust (existing) | `dsp/source_loops.rs::a_wrap_while_stretched_is_continuous` |
| `Key_locked_read_allocates_nothing` | 2 | Rust (existing) | `dsp/source_no_alloc.rs::a_deck_allocates_nothing` |
| `Four_stems_stretched_cost_under_5_percent` | 1 | Rust (W4-V5) | `dsp/time_costs.rs::four_stems_stretched_cost_under_5_percent` (release only) |

### Sholto.App.Audio.Tests/Loading/LoadOverOldTrackTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Play_on_a_stopped_deck_waits_for_the_new_track_and_starts_it_when_it_lands` | 1 | stays in C# | load and play rules of the app |
| `Play_pressed_again_takes_it_back` | 1 | stays in C# | load and play rules of the app |
| `Play_while_the_old_track_still_sounds_stops_it_and_does_not_start_the_new_one` | 1 | stays in C# | load and play rules of the app |
| `Another_load_or_an_empty_deck_forgets_the_play` | 1 | stays in C# | load and play rules of the app |
| `A_new_track_that_lands_while_the_old_one_brakes_stays_still` | 1 | stays in C# | load and play rules of the app |
| `A_new_track_that_lands_under_a_hand_stays_still_until_the_hand_moves` | 1 | stays in C# | load and play rules of the app |
| `A_loop_on_the_old_track_does_not_survive_as_a_ghost_on_the_new_one` | 1 | stays in C# | load and play rules of the app |
| `A_failed_load_gives_the_deck_back_to_the_old_track_in_every_respect` | 1 | stays in C# | load and play rules of the app |
| `After_a_failed_load_the_grid_can_still_be_corrected_and_reset` | 1 | stays in C# | load and play rules of the app |
| `Two_loads_in_a_row_that_both_fail_still_give_back_the_track_that_was_there` | 1 | stays in C# | load and play rules of the app |
| `A_waiting_play_is_forgotten_when_the_load_fails` | 1 | stays in C# | load and play rules of the app |
| `An_old_track_whose_analysis_was_cut_off_is_analysed_again` | 1 | stays in C# | load and play rules of the app |
| `A_failed_load_on_an_empty_deck_leaves_nothing_but_the_title_that_failed` | 1 | stays in C# | load and play rules of the app |
| `An_unloaded_deck_has_no_file_left_for_a_grid_edit_to_be_saved_to` | 1 | stays in C# | load and play rules of the app |

### Sholto.App.Audio.Tests/Loading/PlayUnderTheHandTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Play_with_a_hand_on_a_stopped_record_plays_when_the_hand_lifts` | 1 | stays in C# | jog and play rules of the app |
| `Play_in_the_very_moment_the_hand_lands_counts_too` | 1 | stays in C# | jog and play rules of the app |
| `Play_twice_with_a_hand_on_a_stopped_record_leaves_it_stopped` | 1 | stays in C# | jog and play rules of the app |
| `Without_play_a_stopped_record_stays_stopped_when_the_hand_lifts` | 1 | stays in C# | jog and play rules of the app |
| `Play_with_a_hand_on_a_playing_record_stops_it_when_the_hand_lifts` | 1 | stays in C# | jog and play rules of the app |
| `Play_twice_with_a_hand_on_a_playing_record_plays_on_when_the_hand_lifts` | 1 | stays in C# | jog and play rules of the app |
| `The_brake_still_stops_the_deck_and_a_second_press_still_takes_it_back` | 1 | stays in C# | jog and play rules of the app |
| `A_hot_cue_while_the_deck_brakes_jumps_and_plays_on` | 1 | stays in C# | jog and play rules of the app |
| `A_held_hot_cue_while_the_deck_brakes_plays_until_it_is_let_go` | 1 | stays in C# | jog and play rules of the app |

### Sholto.App.Audio.Tests/Loading/TrackAnalysisRunPrestartTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Begin_load_starts_the_basic_lookup_and_the_stems_before_the_track_is_decoded` | 1 | stays in C# | analysis scheduling stays in C# |
| `On_cpu_begin_load_starts_no_stems_until_basic_completes` | 1 | stays in C# | analysis scheduling stays in C# |
| `Results_of_a_prestart_are_not_applied_before_the_track_is_loaded` | 1 | stays in C# | analysis scheduling stays in C# |
| `A_second_begin_load_cancels_the_first_prestart_and_drops_its_results` | 1 | stays in C# | analysis scheduling stays in C# |
| `A_load_of_another_track_does_not_adopt_the_prestart` | 1 | stays in C# | analysis scheduling stays in C# |

### Sholto.App.Audio.Tests/Loading/TrackAnalysisRunStemSchedulingTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `On_cuda_stems_start_before_basic_analysis_completes` | 1 | stays in C# | analysis scheduling stays in C# |
| `On_cpu_stems_start_only_after_basic_analysis_completes` | 1 | stays in C# | analysis scheduling stays in C# |
| `On_cuda_a_superseded_load_still_drops_the_old_tracks_results_and_cancels_its_stems` | 1 | stays in C# | analysis scheduling stays in C# |
| `The_key_is_applied_as_soon_as_it_is_ready_without_waiting_for_the_beat_grid` | 1 | stays in C# | analysis scheduling stays in C# |
| `Stems_reach_stem_mode_summing_to_the_loaded_track` | 1 | stays in C# | analysis scheduling stays in C# |
| `Without_the_separator_only_a_track_with_stems_on_disk_gets_them` | 2 | stays in C# | analysis scheduling stays in C# |

### Sholto.App.Audio.Tests/Loading/TrackAnalysisRunSupersessionTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Results_of_a_superseded_load_are_not_applied_to_the_new_track` | 1 | stays in C# | analysis scheduling stays in C# |
| `Loading_a_new_track_cancels_the_stem_run_of_the_old_one` | 1 | stays in C# | analysis scheduling stays in C# |
| `Stems_are_applied_on_the_app_thread` | 1 | stays in C# | analysis scheduling stays in C# |
| `A_single_load_still_gets_its_stems_key_and_grid` | 1 | stays in C# | analysis scheduling stays in C# |

### Sholto.App.Audio.Tests/Loading/TrackAnalysisRunVocalEditTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Not_vocals_removes_the_bar_from_the_deck_and_is_saved` | 1 | stays in C# | vocal region edits are app state |
| `A_saved_erase_is_applied_when_the_track_loads_again` | 1 | stays in C# | vocal region edits are app state |
| `Restore_brings_back_the_detected_bars_and_forgets_the_edits` | 1 | stays in C# | vocal region edits are app state |
| `Edits_made_just_before_another_track_loads_are_saved_for_the_track_they_were_made_on` | 1 | stays in C# | vocal region edits are app state |

### Sholto.App.Audio.Tests/LoopHoldsPlayheadMatrixTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Halving_a_loop_three_times_keeps_the_playhead_inside_it` | 4 | Rust (W4-T) | `dsp/parity_loop.rs::halving_a_loop_three_times_keeps_the_playhead_inside_it` |
| `A_four_bar_loop_keeps_the_playhead_inside_it` | 4 | Rust (W4-T) | `dsp/parity_loop.rs::a_four_bar_loop_keeps_the_playhead_inside_it` |
| `Halving_while_still_inside_the_new_length_keeps_the_playhead_inside_it` | 4 | Rust (W4-T) | `dsp/parity_loop.rs::halving_while_still_inside_the_new_length_keeps_the_playhead_inside_it` |
| `A_seek_past_loop_out_is_carried_back_into_the_loop` | 4 | Rust (W4-T) | `dsp/parity_loop.rs::a_seek_past_loop_out_is_carried_back_into_the_loop` |
| `Halving_past_the_new_loop_out_keeps_the_phase_within_the_loop` | 1 | Rust (W4-T) | `dsp/parity_loop.rs::halving_past_the_new_loop_out_keeps_the_phase_within_the_loop` |

### Sholto.App.Audio.Tests/LoopMinimumLengthTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Halving_a_four_beat_loop_twenty_times_never_breaks_out_and_stops_at_a_thirty_second` | 18 | stays in C# | the app chooses the loop region; the engine plays what it is given |
| `Halving_at_the_floor_changes_and_announces_nothing` | 1 | stays in C# | the app chooses the loop region; the engine plays what it is given |
| `Halving_to_the_floor_and_doubling_back_loses_only_the_whole_frames_the_halving_dropped` | 3 | stays in C# | the app chooses the loop region; the engine plays what it is given |
| `A_hand_made_loop_of_unknown_beats_takes_its_floor_from_the_tempo` | 3 | stays in C# | the app chooses the loop region; the engine plays what it is given |
| `With_no_tempo_a_loop_halves_down_to_ten_milliseconds` | 1 | stays in C# | the app chooses the loop region; the engine plays what it is given |
| `A_hand_made_loop_already_under_the_floor_is_left_as_it_is` | 1 | stays in C# | the app chooses the loop region; the engine plays what it is given |
| `A_pad_shorter_than_the_floor_leaves_the_loop_running_at_the_floor` | 1 | stays in C# | the app chooses the loop region; the engine plays what it is given |
| `The_floor_is_the_option` | 1 | stays in C# | the app chooses the loop region; the engine plays what it is given |

### Sholto.App.Audio.Tests/LoopNudgeMatrixTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_jog_gesture_moves_the_deck_and_it_stays_moved` | 48 | stays in C# | jog rules of the app |
| `A_nudge_across_a_loop_edge_folds_into_the_loop` | 4 | stays in C# | jog rules of the app |

### Sholto.App.Audio.Tests/LoopOutPastPlayheadTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_playing_deck_past_the_new_loop_out_carries_on_inside_the_loop_in_phase` | 2 | stays in C# | the app chooses the loop region and where to carry the playhead |

### Sholto.App.Audio.Tests/LoopWrapSuspendTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `While_scratching_the_provider_does_not_wrap_but_the_loop_stays_active` | 1 | stays in C# | the app suspends a loop by sending no loop while scratching |
| `Releasing_inside_the_loop_resumes_the_wrap` | 1 | stays in C# | the app suspends a loop by sending no loop while scratching |
| `Releasing_outside_the_loop_exits_it_instead_of_yanking_playback_back` | 1 | stays in C# | the app suspends a loop by sending no loop while scratching |
| `Changing_the_loop_while_scratching_does_not_switch_the_wrap_back_on_under_the_hand` | 4 | stays in C# | the app suspends a loop by sending no loop while scratching |
| `A_loop_started_while_scratching_wraps_only_once_the_hand_lets_go` | 1 | stays in C# | the app suspends a loop by sending no loop while scratching |
| `A_loop_started_while_scratching_and_still_ahead_is_kept_for_the_playhead_to_run_into` | 1 | stays in C# | the app suspends a loop by sending no loop while scratching |
| `Suspending_with_no_loop_does_nothing` | 1 | stays in C# | the app suspends a loop by sending no loop while scratching |

### Sholto.App.Audio.Tests/MagnalockLoopNudgeTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_nudge_inside_a_loop_sticks_and_becomes_the_held_offset` | 5 | stays in C# | jog rules of the app |

### Sholto.App.Audio.Tests/ManualLoopEngageTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `EngageLoop_WithStems_SetsRegionAndBeats` | 1 | stays in C# | the app chooses the loop region |
| `EngageLoop_WhileLooping_ReplacesNotExits` | 1 | stays in C# | the app chooses the loop region |
| `EngageLoop_WithoutStems_DoesNothing` | 1 | stays in C# | the app chooses the loop region |
| `EngageLoop_BeforeTheTrackOrTooShort_DoesNothing` | 1 | stays in C# | the app chooses the loop region |
| `EngageLoop_PastTheEnd_IsClampedToTheTrack` | 1 | stays in C# | the app chooses the loop region |
| `ResizeLoop_WithoutLoop_DoesNothing` | 1 | stays in C# | the app chooses the loop region |
| `ResizeLoop_MovesBothEdges` | 1 | stays in C# | the app chooses the loop region |
| `ResizeLoop_TooShort_KeepsTheLoop` | 1 | stays in C# | the app chooses the loop region |
| `ResizeLoop_WhileScratching_KeepsTheWrapHeldOff` | 1 | stays in C# | the app chooses the loop region |

### Sholto.App.Audio.Tests/Mp3DecodeSelectionTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Mp3_UsesPreferredWhenItSucceeds` | 1 | stays in C# | decoding stays in C# |
| `Mp3_FallsBackWhenFfmpegFails` | 1 | stays in C# | decoding stays in C# |
| `Mp3_FallsBackWhenFfmpegBinaryMissing` | 1 | stays in C# | decoding stays in C# |
| `RealMp3_FfmpegMatchesNLayer` | 1 | stays in C# | decoding stays in C# |

### Sholto.App.Audio.Tests/Output/AudioBackendLogLineTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `NamesTheBackendTheProbeReports` | 1 | stays in C# | output discovery and logging stay in C# |
| `SaysUnknownWhenTheProbeCannotTell` | 1 | stays in C# | output discovery and logging stay in C# |
| `AsksTheProbeWhenTheLineIsWritten_NotWhenBuilt` | 1 | stays in C# | output discovery and logging stay in C# |

### Sholto.App.Audio.Tests/Output/AudioOutputOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_are_todays_device_buffer` | 1 | stays in C# | the app passes its buffer size to `sh_device_start` |

### Sholto.App.Audio.Tests/Output/ControllerChannelLinksTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Stream_FL_FR_FC_RC_link_to_sink_FL_FR_RL_RR` | 1 | stays in C# | PipeWire routing stays in C# |
| `Master_ports_are_FL_and_FR_so_a_speaker_card_never_gets_cue` | 1 | stays in C# | PipeWire routing stays in C# |
| `Wrong_links_from_the_old_table_are_removed` | 1 | stays in C# | PipeWire routing stays in C# |
| `Miniaudio_port_order_FL_FC_FR_RC_plus_link_table_put_each_buffer_index_on_its_own_sink_channel` | 1 | stays in C# | PipeWire routing stays in C# |

### Sholto.App.Audio.Tests/Output/ControllerSoundCardModelNameTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_controllers_own_card_still_matches` | 3 | stays in C# | sound card matching stays in C# |
| `A_card_that_names_another_controller_is_not_taken_by_the_makers_name` | 1 | stays in C# | sound card matching stays in C# |

### Sholto.App.Audio.Tests/Output/ControllerSoundCardTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_controllers_card_matches_and_ranks_by_its_controller` | 3 | stays in C# | sound card matching stays in C# |
| `Any_other_name_does_not_match` | 3 | stays in C# | sound card matching stays in C# |
| `An_empty_fragment_or_no_controller_matches_nothing` | 1 | stays in C# | sound card matching stays in C# |

### Sholto.App.Audio.Tests/Output/CueOutputRouterBufferLayoutTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Known_levels_land_master_in_0_1_and_cue_in_2_3_with_cue_off_the_master_indices` | 1 | Rust (W4-T) | `dsp/parity_router.rs::known_levels_land_master_in_0_1_and_cue_in_2_3` |
| `Deck_with_fader_at_zero_and_cue_on_contributes_nothing_to_master_indices` | 1 | Rust (W4-T) | `dsp/parity_router.rs::a_cued_deck_with_the_fader_down_adds_nothing_to_the_master` |

### Sholto.App.Audio.Tests/Output/CueOutputRouterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `FourChannel_MasterOnCh12_CueOnCh34` | 1 | Rust (W4-T) | `dsp/parity_router.rs::four_channels_carry_the_master_on_1_2_and_the_cue_on_3_4` |
| `Cue_IsPreFader_FaderDownStillFullOnCue` | 1 | Rust (W4-T) | `dsp/parity_router.rs::the_cue_is_before_the_fader` |
| `TwoChannel_WritesMasterOnly_NoCue` | 1 | Rust (W4-T) | `dsp/parity_router.rs::two_channels_take_the_master_only` |
| `Accumulates_TwoDecks_Sum` | 1 | Rust (W4-T) | `dsp/parity_router.rs::two_decks_sum` |
| `MixDeckInto_matches_the_scalar_loop_bit_for_bit` | 8 | Rust (W4-T) | `dsp/parity_router.rs::the_deck_mix_matches_the_scalar_loop_bit_for_bit` |
| `MixDeckInto_allocates_nothing` | 2 | Rust (W4-T) | `dsp/parity_router.rs::the_deck_mix_allocates_nothing` |

### Sholto.App.Audio.Tests/Output/HerculesNumarkSoundCardTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Each_card_is_its_own_controllers` | 4 | stays in C# | sound card matching stays in C# |
| `An_mk2_and_a_unit_with_no_known_layout_are_ordinary_outputs` | 4 | stays in C# | sound card matching stays in C# |

### Sholto.App.Audio.Tests/Output/MiniAudioBackendProbeTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `NamesNativeBackendValuesAsMiniaudioDoes` | 6 | stays in C# | names the backend of the C# miniaudio binding |
| `UndefinedValueIsUnknown` | 2 | stays in C# | names the backend of the C# miniaudio binding |
| `ActiveBackendIsTheEnginesRawValueNamed` | 1 | stays in C# | names the backend of the C# miniaudio binding |

### Sholto.App.Audio.Tests/PadFxChainTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_pad_effects_are_in_the_deck_chain_with_their_beat_ranges` | 3 | Rust (W4-T) | `dsp/parity_beat_synced.rs::the_pad_effects_are_in_the_deck_chain_with_their_beat_ranges` |
| `The_pad_effects_sit_before_the_color_filter` | 1 | Rust (W4-T) | `dsp/parity_beat_synced.rs::the_color_filter_comes_after_every_pad_effect_in_the_deck_chain` |

### Sholto.App.Audio.Tests/PipeWire/PipeWireOwnPortsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_node_is_found_by_process_id_not_by_name` | 1 | stays in C# | PipeWire routing stays in C# |
| `An_unknown_process_id_has_no_node` | 1 | stays in C# | PipeWire routing stays in C# |
| `Only_the_front_ports_of_the_node_are_returned` | 1 | stays in C# | PipeWire routing stays in C# |
| `A_node_with_no_ports_listed_gives_nulls` | 1 | stays in C# | PipeWire routing stays in C# |

### Sholto.App.Audio.Tests/PipeWire/PipeWireRouterOffLinuxTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `IsAvailable_is_false` | 1 | stays in C# | PipeWire routing stays in C# |
| `EnumerateSpeakerSinks_is_empty_and_never_consults_the_card` | 1 | stays in C# | PipeWire routing stays in C# |
| `FindControllerSink_is_null_and_never_consults_the_card` | 1 | stays in C# | PipeWire routing stays in C# |
| `ApplyMasterRoute_is_false_with_a_reason` | 1 | stays in C# | PipeWire routing stays in C# |
| `ResetMasterRoute_does_nothing_and_does_not_throw` | 1 | stays in C# | PipeWire routing stays in C# |

### Sholto.App.Audio.Tests/PipeWire/PipeWireRouterUnavailableReasonTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_reason_names_what_is_missing` | 2 | stays in C# | PipeWire routing stays in C# |

### Sholto.App.Audio.Tests/Pooling/HandoverFeedTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_stems_take_over_at_the_exact_sample_with_no_gap_or_fade` | 2 | Rust (W4-T) | `dsp/source_playback.rs::the_stems_take_over_at_the_exact_sample_with_no_gap_or_fade`, `engine/parity_transport.rs::the_stems_take_over_a_playing_deck_at_the_exact_sample_with_no_gap_or_fade` |
| `Until_the_audio_thread_reads_the_old_provider_keeps_playing` | 1 | Rust (W4-T) | `engine/parity_transport.rs::until_the_sound_side_takes_the_order_the_track_keeps_playing` |
| `With_key_lock_stretching_the_stems_start_from_the_sample_just_played` | 4 | Rust (existing) | `dsp/source_key_lock.rs::with_key_lock_stretching_the_stems_start_from_the_sample_just_played` |
| `A_stretched_handover_allocates_nothing_on_the_audio_thread` | 1 | Rust (existing) | `dsp/source_no_alloc.rs::a_deck_allocates_nothing` |

### Sholto.App.Audio.Tests/Pooling/PooledAnalysisRunTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_run_holds_the_samples_until_it_ends` | 1 | stays in C# | the C# buffer pool; the engine only borrows |

### Sholto.App.Audio.Tests/Pooling/PooledBalanceTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Balancing_pooled_stems_touches_only_their_length` | 1 | stays in C# | stem balancing on the C# buffer pool |

### Sholto.App.Audio.Tests/Pooling/PooledDeckLoadTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_pooled_track_plays_only_its_own_length` | 1 | Rust (W4-T) | `engine/parity_transport.rs::a_track_cut_from_a_larger_buffer_plays_only_its_own_length` |
| `Unloading_hands_the_track_and_its_stems_back_to_the_pool` | 1 | Rust (W4-T) | `engine/parity_transport.rs::unloading_hands_the_track_and_its_stems_back` |
| `A_paused_deck_switches_to_stems_at_once` | 1 | Rust (W4-T) | `engine/parity_transport.rs::a_paused_deck_switches_to_stems_at_once` |

### Sholto.App.Audio.Tests/Pooling/PooledDecodeTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_pooled_decode_holds_the_same_samples_as_a_plain_one` | 1 | stays in C# | decoding into the C# buffer pool |
| `A_pooled_decode_says_what_it_decoded` | 1 | stays in C# | decoding into the C# buffer pool |
| `Once_the_pool_holds_an_array_a_decode_allocates_no_track_sized_array` | 1 | stays in C# | decoding into the C# buffer pool |

### Sholto.App.Audio.Tests/Pooling/PooledSampleStreamTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Each_read_asks_for_one_block_however_long_the_array_is` | 1 | stays in C# | decoding into the C# buffer pool |
| `Samples_split_across_reads_and_growth_arrive_whole` | 1 | stays in C# | decoding into the C# buffer pool |
| `A_track_that_fits_the_pool_limit_grows_into_an_array_the_pool_keeps` | 1 | stays in C# | decoding into the C# buffer pool |
| `A_track_past_the_pool_limit_still_reads_whole_and_is_not_kept` | 1 | stays in C# | decoding into the C# buffer pool |

### Sholto.App.Audio.Tests/Recording/CueOutputRouterTapTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Router_HandsMixedMasterBufferToTap` | 1 | Rust (W4-T) | `engine/parity_tap.rs::the_tap_is_handed_the_mixed_master` |
| `Router_TapSeesPostFaderMaster_NotCue` | 1 | Rust (W4-T) | `engine/parity_tap.rs::the_tap_hears_the_post_fader_master_not_the_cue` |
| `Factory_NewOverload_PassesTap` | 1 | Rust (W4-T) | `engine/parity_tap.rs::an_armed_tap_takes_every_buffer_with_no_deck_loaded` |
| `The_overloads_without_a_tap_record_nothing_and_still_mix` | 1 | Rust (W4-T) | `engine/parity_tap.rs::a_tap_that_is_not_armed_records_nothing_and_the_mix_is_the_same` |

### Sholto.App.Audio.Tests/Recording/MasterRecordingEndToEndTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_file_is_the_routers_master_ch1_2` | 2 | Rust (W4-T) | `engine/parity_tap.rs::the_recording_is_the_master_on_channels_1_and_2_sample_for_sample` (up to the ring; the WAV writer is C#) |

### Sholto.App.Audio.Tests/Recording/MixRecorderTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `MixRecorder_Disarmed_CapturesNothing` | 1 | Rust (W4-T) | `engine/parity_tap.rs::a_disarmed_tap_captures_nothing` |
| `MixRecorder_Armed_CountsCapturedAndDropped` | 1 | Rust (W4-T) | `engine/parity_tap.rs::an_armed_tap_counts_what_it_captured_and_dropped` |
| `MixRecorder_CountsFramesOfAFourChannelBuffer` | 1 | Rust (W4-T) | `engine/parity_tap.rs::the_frames_of_a_four_channel_buffer_are_counted_once` |
| `MixRecorder_ReArm_StartsCountsAtZero` | 1 | Rust (W4-T) | `engine/parity_tap.rs::arming_again_starts_the_counts_at_zero` |

### Sholto.App.Audio.Tests/Recording/MixRecordingOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults` | 1 | stays in C# | the recording writer stays in C# |

### Sholto.App.Audio.Tests/Recording/MixRecordingPathsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Names_the_file_from_the_local_start_time_in_the_configured_folder` | 1 | stays in C# | the recording writer stays in C# |
| `A_taken_name_gets_a_number_and_nothing_is_overwritten` | 1 | stays in C# | the recording writer stays in C# |
| `The_configured_folder_option_is_the_default_folder` | 1 | stays in C# | the recording writer stays in C# |
| `A_folder_that_cannot_be_made_throws` | 1 | stays in C# | the recording writer stays in C# |
| `A_missing_folder_is_created` | 1 | stays in C# | the recording writer stays in C# |
| `An_empty_folder_option_means_the_OS_Music_folder` | 1 | stays in C# | the recording writer stays in C# |

### Sholto.App.Audio.Tests/Recording/MixRecordingWriterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `DrainsRingIntoSink` | 1 | stays in C# | the recording writer stays in C# |
| `StopAndWait_DrainsRemainderAndDisposesSink` | 1 | stays in C# | the recording writer stays in C# |
| `Flushes_the_header_after_each_flush_interval_of_frames` | 1 | stays in C# | the recording writer stays in C# |
| `SinkThrowsTooLarge_FaultReasonIsWavSizeLimit` | 1 | stays in C# | the recording writer stays in C# |
| `SinkThrowsIo_FaultReasonIsMessage` | 1 | stays in C# | the recording writer stays in C# |
| `A_close_that_fails_on_the_stopping_thread_is_the_fault_reason` | 1 | stays in C# | the recording writer stays in C# |
| `Stopping_a_writer_that_never_started_closes_the_file` | 1 | stays in C# | the recording writer stays in C# |

### Sholto.App.Audio.Tests/Recording/StereoSampleRingTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `StereoSampleRing_TakesChannels1And2OfAFourChannelBuffer` | 1 | Rust (existing) | `engine/abi_queue.rs::the_tap_copies_the_first_two_channels_whole_buffers_only` |
| `StereoSampleRing_TwoChannelBufferPassesThrough` | 1 | Rust (W4-T) | `engine/parity_tap.rs::a_two_channel_buffer_passes_through_the_ring` |
| `StereoSampleRing_FullRing_RejectsWholeBufferAndKeepsOldData` | 1 | Rust (W4-T) | `engine/parity_tap.rs::a_full_ring_refuses_the_whole_buffer_and_keeps_what_it_has` |
| `StereoSampleRing_WrapsAround` | 1 | Rust (W4-T) | `engine/parity_tap.rs::the_ring_wraps_around` |
| `StereoSampleRing_ReadStopsAtTheDestinationsWholeFrames` | 1 | Rust (W4-T) | `engine/parity_tap.rs::a_read_stops_at_whole_frames` |

### Sholto.App.Audio.Tests/Recording/WavSinkTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `WritesReadableFloatWav` | 1 | stays in C# | the recording writer stays in C# |
| `FlushedFileIsReadableBeforeDispose` | 1 | stays in C# | the recording writer stays in C# |
| `A_full_disk_stops_the_writer_and_keeps_what_was_written_playable` | 1 | stays in C# | the recording writer stays in C# |
| `Never_overwrites_a_file_already_there` | 1 | stays in C# | the recording writer stays in C# |

### Sholto.App.Audio.Tests/SavedPositionsFollowGridTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `BpmClicksThenResetPutsCuesAndLoopsBack` | 6 | stays in C# | saved cues and loops are app state |
| `ManyBpmEditsWithNudgesThenResetPutsThemBack` | 3 | stays in C# | saved cues and loops are app state |
| `OneBpmEditKeepsEveryLoopFourBeats` | 3 | stays in C# | saved cues and loops are app state |
| `TwoPointGridKeepsAFarCueOnItsAudioAndResetPutsItBack` | 1 | stays in C# | saved cues and loops are app state |
| `BpmClicksFromAnEarlierSessionAreUndoneToo` | 1 | stays in C# | saved cues and loops are app state |
| `ResetOfAnImportedHalfTempoGridLeavesCuesOnTheirAudio` | 2 | stays in C# | saved cues and loops are app state |

### Sholto.App.Audio.Tests/Scheduling/AudioPriorityOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_are_pinned` | 1 | stays in C# | thread priority stays in C# (AudioThreadPromoter) |

### Sholto.App.Audio.Tests/Scheduling/AudioThreadPromoterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Names_the_thread_and_asks_rtkit_for_realtime_with_the_rt_limit_set` | 1 | stays in C# | thread priority stays in C# (AudioThreadPromoter) |
| `Falls_back_to_nice_when_realtime_is_refused` | 1 | stays in C# | thread priority stays in C# (AudioThreadPromoter) |
| `Says_so_when_neither_is_available` | 1 | stays in C# | thread priority stays in C# (AudioThreadPromoter) |
| `Disabled_does_nothing` | 1 | stays in C# | thread priority stays in C# (AudioThreadPromoter) |

### Sholto.App.Audio.Tests/ScratchSeekTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_seek_issued_while_the_reader_runs_is_never_lost` | 1 | Rust (W4-T) | `engine/parity_threads.rs::a_seek_given_while_a_track_is_rendered_is_never_lost` |

### Sholto.App.Audio.Tests/SincVarispeedQualityTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_pitched_tone_loses_under_half_a_dB_and_keeps_SINAD_above_80_dB` | 18 | Rust (W4-T) | `dsp/parity_sinc.rs::a_pitched_tone_loses_under_half_a_db_and_keeps_sinad_above_80_db` |
| `A_callback_costs_under_5_percent_of_its_budget` | 5 | Rust (W4-V5) | `dsp/time_costs.rs::a_sinc_callback_costs_under_5_percent_of_its_budget` (release only) |
| `The_sinc_read_allocates_nothing` | 3 | Rust (W4-T) | `dsp/parity_sinc.rs::the_sinc_read_allocates_nothing` |

### Sholto.App.Audio.Tests/StemAnalysisStageGateTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Overlap_is_allowed_only_on_cuda` | 2 | stays in C# | stem separation stays in C# |
| `A_second_decks_the_stem_worker_waits_for_the_first_to_finish` | 1 | stays in C# | stem separation stays in C# |
| `A_cancelled_wait_for_the_gate_does_not_start_the_stem_worker` | 1 | stays in C# | stem separation stays in C# |

### Sholto.App.Audio.Tests/StemMixLoopRegionTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_reader_never_sees_a_loop_start_paired_with_another_regions_end` | 1 | Rust (W4-T) | `engine/parity_loops.rs::a_reader_never_sees_a_loop_start_paired_with_another_regions_end` |

### Sholto.App.Audio.Tests/StemMixOutputPinTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Seek_declick_loop_wraps_and_varispeed_produce_the_pinned_output` | 1 | Rust (existing) | `dsp/source_pins.rs::seek_declick_loop_wraps_and_varispeed_produce_the_pinned_output` |
| `A_loop_shorter_than_a_buffer_wraps_many_times_per_read_with_the_pinned_output` | 1 | Rust (existing) | `dsp/source_pins.rs::a_loop_shorter_than_a_buffer_produces_the_pinned_output` |

### Sholto.App.Audio.Tests/StemMixSeekTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_seek_issued_while_the_reader_runs_is_never_lost` | 1 | Rust (W4-T) | `engine/parity_threads.rs::a_seek_given_while_stems_are_rendered_is_never_lost` |

### Sholto.App.Audio.Tests/StemMixSimdTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Unity_gain_sum_matches_the_scalar_sum_bit_for_bit` | 9 | Rust (W4-T) | `dsp/parity_stems.rs::the_unity_gain_sum_matches_the_scalar_sum_bit_for_bit` |
| `Gained_sum_matches_the_scalar_sum_bit_for_bit` | 9 | Rust (W4-T) | `dsp/parity_stems.rs::the_gained_sum_matches_the_scalar_sum_bit_for_bit` |
| `Unity_speed_read_allocates_nothing` | 1 | Rust (existing) | `dsp/source_no_alloc.rs::a_deck_allocates_nothing` |

### Sholto.App.Audio.Tests/StemMixture/AudioDecoderFactoryTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Ffmpeg_decodes_first` | 7 | stays in C# | decoding stays in C# |
| `Flac_falls_back_to_miniaudio_when_ffmpeg_fails` | 1 | stays in C# | decoding stays in C# |
| `Wav_falls_back_to_naudio_when_ffmpeg_is_missing` | 1 | stays in C# | decoding stays in C# |

### Sholto.App.Audio.Tests/StemMixture/StemMixtureBalancerTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Unity_sum_plays_the_mixture` | 1 | stays in C# | stem analysis stays in C# |
| `Muting_a_stem_removes_that_stems_estimate` | 1 | stays in C# | stem analysis stays in C# |
| `Without_a_mixture_the_stems_are_untouched` | 1 | stays in C# | stem analysis stays in C# |
| `Past_the_mixture_end_the_stems_cancel_to_silence` | 1 | stays in C# | stem analysis stays in C# |

### Sholto.App.Audio.Tests/StemMixture/StemMixtureCheckTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Options_defaults_are_pinned` | 1 | stays in C# | stem analysis stays in C# |
| `Matching_stems_agree_and_all_up_play_the_track` | 1 | stays in C# | stem analysis stays in C# |
| `Drums_that_lost_their_level_do_not_agree` | 2 | stays in C# | stem analysis stays in C# |
| `Stems_out_of_time_do_not_agree_and_the_shift_is_found` | 3 | stays in C# | stem analysis stays in C# |
| `Stems_that_do_not_match_keep_the_models_other_and_say_why` | 1 | stays in C# | stem analysis stays in C# |
| `Stems_not_at_their_true_level_are_never_subtracted` | 1 | stays in C# | stem analysis stays in C# |
| `Silence_and_very_short_tracks_are_handled` | 1 | stays in C# | stem analysis stays in C# |

### Sholto.App.Audio.Tests/StemMixture/StemPathProofTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Null_test_all_stems_up_plays_the_original` | 1 | stays in C# | stem separation and balancing stay in C#; the engine sum is `dsp/parity_stems.rs` |
| `Hf_level_stem_path_at_16k_matches_the_original` | 1 | stays in C# | stem separation and balancing stay in C#; the engine sum is `dsp/parity_stems.rs` |

### Sholto.App.Audio.Tests/Stems/StemControlBeforeStemsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_group_muted_before_the_stems_arrive_is_silent_when_they_do` | 1 | Rust (W4-T) | `engine/parity_transport.rs::a_stem_muted_before_the_stems_arrive_is_silent_when_they_do` (the sound; what StemControl remembers is C#) |
| `A_mute_taken_back_before_the_stems_arrive_leaves_them_whole` | 1 | Rust (W4-T) | `engine/parity_transport.rs::a_mute_taken_back_before_the_stems_arrive_leaves_them_whole` (the sound; what StemControl remembers is C#) |
| `A_level_set_before_the_stems_arrive_is_on_them_when_they_do` | 1 | Rust (W4-T) | `engine/parity_transport.rs::a_stem_muted_before_the_stems_arrive_is_silent_when_they_do` (the sound; what StemControl remembers is C#) |
| `A_new_track_forgets_what_was_set_for_the_last_one` | 1 | Rust (W4-T) | `engine/parity_transport.rs::a_new_track_forgets_the_stem_gains_of_the_last_one` (the sound; what StemControl remembers is C#) |

### Sholto.App.Audio.Tests/Stems/StemControlCapTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Stem_cap_multiplies_the_group_gain` | 1 | stays in C# | the app multiplies cap and level into the one gain it sends |
| `A_muted_group_stays_silent_whatever_the_cap` | 1 | stays in C# | the app multiplies cap and level into the one gain it sends |
| `A_cap_set_before_the_stems_arrive_is_on_them_when_they_do` | 1 | stays in C# | the app multiplies cap and level into the one gain it sends |

### Sholto.App.Audio.Tests/Stems/StemControlLevelTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Unity_level_plays_the_stem_at_the_same_output_as_an_untouched_stem` | 1 | stays in C# | the app turns a level into the gain it sends |
| `Zero_level_silences_the_stem_and_half_level_is_in_between` | 1 | stays in C# | the app turns a level into the gain it sends |

### Sholto.App.Audio.Tests/Stems/StemsStatusFactoryTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_step_that_has_not_started_is_queued` | 1 | stays in C# | status text for the screen |
| `Running_with_the_waiting_message_is_queued` | 1 | stays in C# | status text for the screen |
| `Running_is_separating_in_steps_of_five_percent` | 6 | stays in C# | status text for the screen |
| `Running_with_the_loading_message_is_loading` | 1 | stays in C# | status text for the screen |
| `Complete_is_still_loading_until_the_deck_applies_the_stems` | 1 | stays in C# | status text for the screen |
| `Failed_carries_the_reason` | 1 | stays in C# | status text for the screen |

### Sholto.App.Audio.Tests/Tempo/DeckTempoKeyLockTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `KeyLock_is_off_by_default` | 1 | stays in C# | app tempo state; the sound is `dsp/source_key_lock.rs` |
| `Turning_key_lock_on_raises_KeyLockChanged_once` | 1 | stays in C# | app tempo state; the sound is `dsp/source_key_lock.rs` |
| `Setting_the_same_value_again_raises_nothing` | 1 | stays in C# | app tempo state; the sound is `dsp/source_key_lock.rs` |
| `KeyLock_never_changes_PlaybackSpeed` | 1 | stays in C# | app tempo state; the sound is `dsp/source_key_lock.rs` |

### Sholto.App.Audio.Tests/Tempo/VarispeedOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Default_top_speed_is_8x` | 1 | Rust (W4-T) | `dsp/parity_sinc.rs::the_varispeed_defaults_are_the_csharp_options` |
| `Default_sinc_kernel_is_32_taps_by_256_phases_cut_at_0_9_with_Kaiser_beta_9` | 1 | Rust (W4-T) | `dsp/parity_sinc.rs::the_varispeed_defaults_are_the_csharp_options` |

### Sholto.App.Audio.Tests/TimeStretch/KeyLockOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_are_pinned` | 1 | Rust (existing) | `dsp/stretch_branches.rs::the_defaults_are_the_csharp_options` |

### Sholto.App.Audio.Tests/TimeStretch/KeyLockStretcherTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Pitch_stays_put_at_plus_and_minus_8_percent` | 2 | Rust (W4-T) | `dsp/parity_stretch.rs::the_pitch_stays_put_at_plus_and_minus_8_percent` |
| `Position_advances_exactly_by_speed` | 1 | Rust (W4-T) | `dsp/parity_stretch.rs::the_position_advances_exactly_by_the_speed` |
| `Ramped_speed_advances_by_the_ramp` | 1 | Rust (W4-T) | `dsp/parity_stretch.rs::a_ramped_speed_advances_by_the_ramp` |
| `Render_stops_at_the_end_of_the_source` | 1 | Rust (W4-T) | `dsp/parity_stretch.rs::the_render_stops_at_the_end_of_the_source` |
| `First_hop_after_reset_is_the_source_unwindowed` | 1 | Rust (W4-T) | `dsp/parity_stretch.rs::the_first_hop_after_a_reset_is_the_source_unwindowed` |
| `Stretched_low_sine_has_no_clicks` | 2 | Rust (W4-T) | `dsp/parity_stretch.rs::a_stretched_low_sine_has_no_clicks` |
| `Render_allocates_nothing` | 1 | Rust (W4-T) | `dsp/parity_stretch.rs::the_render_allocates_nothing` |

### Sholto.App.Audio.Tests/TimeStretch/PitchMeterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Finds_a_1000_Hz_sine_within_a_tenth_of_a_hertz` | 2 | Rust (W4-T) | `dsp/parity_stretch.rs::the_pitch_meter_finds_a_sine_within_a_tenth_of_a_hertz` |

### Sholto.App.Audio.Tests/Timing/AudioCallbackStampTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `SequenceIsOddOnlyWhileACallbackIsInFlight` | 1 | Rust (W4-T) | `engine/parity_timing.rs::the_stamp_sequence_is_odd_only_while_a_buffer_is_in_flight` |

### Sholto.App.Audio.Tests/Timing/AudioTimingOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_to_on` | 1 | Rust (W4-T) | `engine/parity_gain.rs::timing_is_on_by_default_with_quarter_millisecond_buckets` |
| `Reports_every_minute_and_calls_three_buffers_late` | 1 | stays in C# | the report interval is C#; the late multiple of 3 is also pinned by `engine/parity_gain.rs` |
| `Histogram_buckets_are_a_quarter_millisecond_to_50_ms_for_callbacks_and_100_ms_for_gaps` | 1 | Rust (W4-T) | `engine/parity_gain.rs::timing_is_on_by_default_with_quarter_millisecond_buckets` |

### Sholto.App.Audio.Tests/Timing/AudioTimingQueryHandlerTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `No_open_device_answers_not_available` | 1 | stays in C# | timing reports stay in C# |
| `The_reading_carries_percentiles_misses_and_late_wake_ups` | 1 | stays in C# | timing reports stay in C# |

### Sholto.App.Audio.Tests/Timing/AudioTimingReporterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_line_names_callbacks_misses_percentiles_late_count_and_gc` | 1 | stays in C# | timing reports stay in C# |
| `Stop_without_start_logs_nothing` | 1 | stays in C# | timing reports stay in C# |
| `With_timing_off_no_runtime_listener_is_created` | 1 | stays in C# | timing reports stay in C# |

### Sholto.App.Audio.Tests/Timing/AudioTimingSourceReporterTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Reads_nothing_before_a_device_starts` | 1 | stays in C# | timing reports stay in C# |
| `Reads_what_the_started_source_returns_and_passes_the_start_on` | 1 | stays in C# | timing reports stay in C# |
| `Reads_nothing_again_once_stopped` | 1 | stays in C# | timing reports stay in C# |
| `A_source_that_has_timing_off_reads_as_nothing` | 1 | stays in C# | timing reports stay in C# |

### Sholto.App.Audio.Tests/Timing/CallbackTimingHistogramTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_value_lands_in_the_bucket_whose_range_holds_it` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_value_lands_in_the_bucket_whose_range_holds_it` |
| `The_quarter_millisecond_edge_belongs_to_the_next_bucket` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::the_quarter_millisecond_edge_belongs_to_the_next_bucket` |
| `Values_at_or_past_the_range_go_to_the_overflow_bucket` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::values_at_or_past_the_range_go_to_the_overflow_bucket` |
| `A_negative_value_counts_in_the_first_bucket` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_negative_value_counts_in_the_first_bucket` |
| `Only_values_recorded_as_misses_are_counted_as_misses` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::only_values_recorded_as_misses_are_counted_as_misses` |
| `The_maximum_is_the_largest_value_recorded` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::the_maximum_is_the_largest_value_recorded` |
| `A_snapshot_is_a_copy_that_later_values_do_not_change` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_copy_of_the_buckets_is_not_changed_by_later_values` |
| `A_zero_width_or_empty_histogram_is_refused` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_zero_width_or_empty_histogram_is_refused` |

### Sholto.App.Audio.Tests/Timing/CallbackTimingRecorderTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_callback_within_the_buffer_period_is_not_a_miss` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_callback_within_the_buffer_period_is_not_a_miss` |
| `A_callback_longer_than_the_buffer_period_is_a_miss` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_callback_longer_than_the_buffer_period_is_a_miss` |
| `The_deadline_is_the_period_of_the_latest_buffer` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::the_deadline_is_the_period_of_the_latest_buffer` |
| `A_callback_that_fills_no_frames_has_no_deadline_to_miss` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_callback_that_fills_no_frames_has_no_deadline_to_miss` |
| `The_first_callback_has_no_gap_to_measure` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::the_first_callback_has_no_gap_to_measure` |
| `A_gap_is_the_time_between_two_callback_starts` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_gap_is_the_time_between_two_callback_starts` |
| `A_gap_of_more_than_three_buffers_is_a_late_wake_up` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_gap_of_more_than_three_buffers_is_a_late_wake_up` |
| `A_clock_that_starts_at_zero_still_has_a_first_callback` | 1 | Rust (W4-T) | `dsp/parity_timing.rs::a_clock_that_starts_at_zero_still_has_a_first_callback` |

### Sholto.App.Audio.Tests/Timing/CallbackTimingSnapshotTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `An_empty_snapshot_has_zero_percentiles` | 1 | stays in C# | percentiles stay in C# (amendment 23) |
| `A_percentile_is_the_top_edge_of_the_bucket_holding_its_rank` | 1 | stays in C# | percentiles stay in C# (amendment 23) |
| `The_top_edge_never_passes_the_maximum` | 1 | stays in C# | percentiles stay in C# (amendment 23) |
| `A_rank_in_the_overflow_bucket_answers_the_maximum` | 1 | stays in C# | percentiles stay in C# (amendment 23) |
| `P99_point_9_of_a_thousand_values_is_the_999th_not_the_1000th` | 1 | stays in C# | percentiles stay in C# (amendment 23) |
| `The_count_is_the_sum_of_the_buckets` | 1 | stays in C# | percentiles stay in C# (amendment 23) |

### Sholto.App.Audio.Tests/Timing/RuntimeStopWatcherTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_forced_collection_is_seen_as_a_stop_longer_than_zero` | 1 | stays in C# | .NET garbage collection pauses |
| `Keeps_the_longest_stop_and_counts_gc_and_other_apart_until_taken` | 1 | stays in C# | .NET garbage collection pauses |
| `A_restart_with_no_suspension_seen_is_not_counted` | 1 | stays in C# | .NET garbage collection pauses |
| `Listens_only_between_start_and_stop` | 1 | stays in C# | .NET garbage collection pauses |

### Sholto.App.Audio.Tests/VarispeedAudioThreadModeTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `The_read_sounds_the_same_when_the_audio_thread_compiles_it` | 4 | stays in C# | .NET JIT and CPU float mode; Rust is compiled ahead of time and `sh_render` leaves the CPU flags alone (amendment 22) |

### Sholto.App.Audio.Tests/VarispeedReaderSafetyTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_speed_or_position_it_cannot_read_at_is_silence` | 12 | Rust (W4-T) | `dsp/parity_varispeed.rs::a_speed_or_position_it_cannot_read_at_is_silence` |
| `Any_bit_pattern_of_speed_and_position_reads_without_throwing` | 1 | Rust (W4-T) | `dsp/parity_varispeed.rs::any_bit_pattern_of_speed_and_position_reads_without_panicking` |
| `A_speed_that_is_not_a_number_leaves_the_deck_playing_on_at_its_last_speed` | 2 | Rust (W4-T) | `dsp/parity_varispeed.rs::a_speed_that_is_not_a_number_leaves_the_deck_playing_on_at_its_last_speed` |
| `A_fling_off_the_end_then_normal_speed_is_the_end_of_the_track` | 2 | Rust (existing) | `dsp/source_playback.rs::a_fling_off_the_end_then_normal_speed_is_the_end_of_the_track` |
| `Two_decks_survive_scratches_pauses_and_stem_handovers_while_playing` | 1 | Rust (W4-T) | `engine/parity_threads.rs::two_decks_survive_scratches_pauses_and_stem_handovers_while_playing` |

### Sholto.App.Audio.Tests/VarispeedReaderTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `A_forward_fling_of_40x_reads_at_8x` | 2 | Rust (W4-T) | `dsp/parity_varispeed.rs::a_forward_fling_of_40x_reads_at_8x` |
| `A_backspin_of_minus_40x_reads_at_minus_8x` | 2 | Rust (W4-T) | `dsp/parity_varispeed.rs::a_backspin_of_minus_40x_reads_at_minus_8x` |
| `The_top_speed_comes_from_the_options` | 2 | Rust (W4-T) | `dsp/parity_varispeed.rs::the_top_speed_comes_from_the_options` |
| `A_step_from_1x_to_8x_ramps_across_the_buffer_with_no_jump` | 2 | Rust (W4-T) | `dsp/parity_varispeed.rs::a_step_from_1x_to_8x_ramps_across_the_buffer_with_no_jump` |
| `At_8x_a_tone_above_the_output_Nyquist_is_filtered_far_below_plain_interpolation` | 4 | Rust (W4-T) | `dsp/parity_varispeed.rs::at_8x_a_tone_above_the_output_nyquist_is_filtered_far_below_plain_interpolation` |
| `At_8x_a_tone_below_the_output_Nyquist_passes` | 2 | Rust (W4-T) | `dsp/parity_varispeed.rs::at_8x_a_tone_below_the_output_nyquist_passes` |
| `Steady_1x_reads_the_source_samples_exactly` | 2 | Rust (W4-T) | `dsp/parity_varispeed.rs::steady_1x_reads_the_source_samples_exactly` |
| `Steady_forward_speed_below_1x_reads_the_band_limited_signal_between_samples` | 5 | Rust (W4-T) | `dsp/parity_varispeed.rs::a_steady_forward_speed_below_1x_reads_the_band_limited_signal_between_samples` |
| `Steady_reverse_speed_up_to_1x_reads_the_band_limited_signal_between_samples` | 4 | Rust (W4-T) | `dsp/parity_varispeed.rs::a_steady_reverse_speed_up_to_1x_reads_the_band_limited_signal_between_samples` |
| `A_parked_platter_holds_one_value` | 2 | Rust (W4-T) | `dsp/parity_varispeed.rs::a_parked_platter_holds_one_value` |

### Sholto.App.Audio.Tests/WaveformDetailAnalyzerTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Empty_samples_give_no_columns` | 1 | stays in C# | waveform analysis stays in C# |
| `Columns_are_150_a_second_by_default` | 1 | stays in C# | waveform analysis stays in C# |
| `The_low_band_rises_within_one_column_of_every_kick_and_is_quiet_just_before_it` | 1 | stays in C# | waveform analysis stays in C# |
| `Bands_are_scaled_to_their_own_track_maximum` | 1 | stays in C# | waveform analysis stays in C# |

### Sholto.App.Audio.Tests/WaveformDetailOptionsTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Defaults_are_150_columns_a_second_and_the_planned_releases` | 1 | stays in C# | waveform analysis stays in C# |

### Sholto.App.Audio.Tests/WaveformPeaksTests.cs

| C# test | cases | status | Rust test, or why not |
|---|---:|---|---|
| `Compute_EmptySamples_ReturnsEmpty` | 1 | stays in C# | waveform analysis stays in C# |
| `Compute_SinglePeak_CapturesMinAndMax` | 1 | stays in C# | waveform analysis stays in C# |
| `Compute_MultiplePeaks_CorrectCount` | 1 | stays in C# | waveform analysis stays in C# |
| `Compute_PositiveAndNegative_CapturesBothSides` | 1 | stays in C# | waveform analysis stays in C# |
| `Compute_60HzTone_LandsInLow` | 1 | stays in C# | waveform analysis stays in C# |
| `Compute_1kHzTone_LandsMostlyInMid` | 1 | stays in C# | waveform analysis stays in C# |
| `Compute_10kHzTone_LandsInHigh` | 1 | stays in C# | waveform analysis stays in C# |
