namespace Sholto.Host;

public interface IPeekedSetting
{
    string? Load();

    void Save(string value);
}
