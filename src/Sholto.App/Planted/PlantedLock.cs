namespace Sholto.App.Planted;

public sealed class PlantedLock(int size)
{
    private readonly object _gate = new();
    public int Double() { lock (_gate) return size * 2; }
}
