namespace Sholto.App.Audio.Recording;

/// <summary>Chooses the file a new recording goes to. Runs on the app thread.</summary>
public interface IMixRecordingPaths
{
    /// <summary>The folder recordings go to when none was chosen: <see cref="MixRecordingOptions.Folder"/>, or else the
    /// OS Music folder.</summary>
    string DefaultFolder { get; }

    /// <summary>A path in <paramref name="folder"/> (created if missing) that does not exist yet, named from
    /// <paramref name="localNow"/>. Throws when the folder cannot be created.</summary>
    string Next(string folder, DateTime localNow);
}
