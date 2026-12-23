namespace Sholto.Interface.Faceplate.Model;

/// <summary>Reads a device's guide file. The shipped copy is embedded in the
/// assembly so the single-file release stays self-contained; an override in the
/// user's data directory wins if it exists, so wording can be fixed without a
/// rebuild.</summary>
public sealed class FaceplateDocLoader(IFaceplateDocFactory docs)
{
    private readonly IFaceplateDocFactory _docs = docs;

    /// <summary>Path an override would live at, whether or not it exists.</summary>
    public string OverridePath(string deviceKey) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "sholto", $"{deviceKey}.guide.json");

    public FaceplateDoc Load(IDeviceFaceplate device)
    {
        var overridePath = OverridePath(device.DeviceKey);
        if (File.Exists(overridePath))
            return _docs.Create(File.ReadAllText(overridePath), overridePath);

        using var stream = device.OpenGuide();
        using var reader = new StreamReader(stream);
        return _docs.Create(reader.ReadToEnd(), $"{device.DeviceKey} embedded guide");
    }
}
