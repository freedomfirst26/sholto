using Sholto.Data.Messaging;

namespace Sholto.Data.Output;

/// <summary>The controller's USB connection came up or went down; the App republishes it as <see cref="DeviceConnectionChanged"/>.</summary>
public readonly record struct ReportDeviceConnection(
    bool Connected, Origin Origin, string? DeviceName = null, bool IsExperimental = false) : ICommand;
