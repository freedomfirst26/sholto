namespace Sholto.App.Setup.Releases;

public interface IReleaseAssetFactory
{
    ReleaseAsset? Create(string json, string archiveName, out string tag);
}
