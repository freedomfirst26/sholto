namespace Sholto.Interface.Bench.Vectors;

internal sealed class VectorExporter(IReadOnlyList<IVectorUnit> units, VectorNumbers numbers) : IVectorExporter
{
    private readonly IReadOnlyList<IVectorUnit> _units = units;
    private readonly VectorNumbers _numbers = numbers;

    public VectorSummary Export(string directory)
    {
        int files = 0;
        long bytes = 0;
        foreach (var unit in _units)
        {
            string folder = Path.Combine(directory, unit.Name);
            // A case that was renamed or dropped must not leave its old files behind.
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            Directory.CreateDirectory(folder);

            var writer = new VectorUnitWriter(folder, unit.Name, _numbers);
            unit.Export(writer);
            writer.Save();

            foreach (var file in new DirectoryInfo(folder).EnumerateFiles())
            {
                files++;
                bytes += file.Length;
            }
        }
        return new VectorSummary(_units.Count, files, bytes);
    }
}
