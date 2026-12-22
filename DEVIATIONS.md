# Deviations from the pooled-buffer plan

- Develop dropped default interface bodies while this branch was open, so `ITrackLoading.Load(string, AudioSamples)`,
  `IAudioFileDecoder.DecodeInto` and `IAudioDecodeStrategy.DecodeInto` have none; each implementer and test fake has its own.
- Develop made `StemDecoder`'s pool required, so its unpooled branch is gone.
- Develop renamed `IPlaybackProviderFactory.Scratch` to `CreateScratch`; the new overload is `CreateScratch(AudioSamples)`.
- `SholtoOptions.SampleBufferPool` is renamed `BufferPool`, and two developer docs are updated.
