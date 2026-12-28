using System.Text.Json;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.Effects;

/// <summary>
/// Pins <see cref="DeckEffectCatalog"/> to the real deck chain, and the JSON copy of it that the Rust engine's tests read
/// (tests/golden-corpus/effect-catalog.json) to the catalogue. The file is <c>{"effects": [{"id", "params": [{"id",
/// "name", "min", "max", "default", "curve"}]}]}</c>, effects in chain order, curve as the enum member's name.
/// </summary>
public class DeckEffectCatalogTests
{
    private readonly TestSignals _s = new();

    [Fact]
    public void The_catalog_matches_the_real_chain_and_its_json_copy()
    {
        var catalog = new DeckEffectCatalog().Entries;
        var chain = new DeckEffectFactoryBuilder().Build().DeckChain
            .Select(f => f(null!, _s.Format)).Cast<IDeckEffectInfo>().ToArray();

        Assert.Equal(chain.Select(e => e.EffectId), catalog.Select(e => e.EffectId));
        foreach (var (effect, entry) in chain.Zip(catalog))
            Assert.Equal(effect.Params.ToArray(), entry.Params);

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
