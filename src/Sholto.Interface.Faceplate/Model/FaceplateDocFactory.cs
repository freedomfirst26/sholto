using System.Text.Json;

namespace Sholto.Interface.Faceplate.Model;

public sealed class FaceplateDocFactory(IReadOnlySet<string>? hiddenGestures = null) : IFaceplateDocFactory
{
    /// <summary>Gesture ids left out of the created guide (a feature that is switched off).</summary>
    private readonly IReadOnlySet<string> _hidden = hiddenGestures ?? new HashSet<string>();

    private readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public FaceplateDoc Create(string json, string source)
    {
        try
        {
            return WithoutHidden(JsonSerializer.Deserialize<FaceplateDoc>(json, _json)
                   ?? throw new InvalidDataException($"{source} parsed to null."));
        }
        catch (JsonException ex)
        {
            // A malformed override must say so plainly rather than opening a blank overlay.
            throw new InvalidDataException($"{source} is not valid guide JSON: {ex.Message}", ex);
        }
    }

    private FaceplateDoc WithoutHidden(FaceplateDoc doc) => _hidden.Count == 0 ? doc : doc with
    {
        Controls = [.. doc.Controls.Select(c => c with { Gestures = [.. c.Gestures.Where(g => !_hidden.Contains(g.Id))] })],
    };
}
