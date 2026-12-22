namespace Sholto.Host.Configuration;

public interface IPeekedSetting
{
    string? Load();

    void Save(string value);
}
