namespace Sholto.App.Audio.Native;

/// <summary>One playback device as the library lists it.</summary>
internal readonly record struct NativeDeviceInfo(string Name, int MaxChannels, bool IsDefault);
