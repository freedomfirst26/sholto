using System.Text.Json;
using Sholto.App.Audio.Effects;

namespace Sholto.App.Audio.Tests.Effects;

/// <summary>
/// Pins the JSON copy of <see cref="DeckEffectCatalog"/> that the Rust engine's tests read
/// (tests/golden-corpus/effect-catalog.json) to the catalogue; the Rust tests pin the engine's chain to the file. The file is <c>{"effects": [{"id", "params": [{"id",
/// "name", "min", "max", "default", "curve"}]}]}</c>, effects in chain order, curve as the enum member's name.
/// </summary>
public class DeckEffectCatalogTests
{
    [Fact]
    public void The_catalog_matches_its_json_copy()
    {
        var catalog = new DeckEffectCatalog().Entries;
        var json = Serialize(catalog);
        var path = JsonPath();
        if (Environment.GetEnvironmentVariable("SHOLTO_GOLDEN_REGEN") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json);
            return;
        }

        Assert.Equal(json, File.ReadAllText(path));
    }

    private string Serialize(IReadOnlyList<DeckEffectCatalogEntry> catalog)
    {
        var document = new
        {
            effects = catalog.Select(e => new
            {
                id = e.EffectId,
                @params = e.Params.Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    min = p.Min,
                    max = p.Max,
                    @default = p.Default,
                    curve = p.Curve.ToString(),
                }),
            }),
        };
        return JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true, NewLine = "\n" }) + "\n";
    }

    /// <summary>The checked-in file, found from this source file so a regeneration writes into the source tree.</summary>
    private string JsonPath([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "golden-corpus", "effect-catalog.json"));
}
