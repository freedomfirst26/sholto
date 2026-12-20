using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Sholto.App.Library.Rekordbox;

/// <inheritdoc cref="IRekordboxCollectionFactory"/>
/// <remarks>Streams with <see cref="XmlReader"/> (a big collection is 100 MB+): only each <c>COLLECTION/TRACK</c>
/// and each playlist <c>NODE</c> is materialised, via <see cref="XNode.ReadFrom"/>. Folder nodes are walked by the
/// reader itself so the playlist tree is never held whole. DTDs are prohibited (no entity expansion).</remarks>
public sealed class RekordboxCollectionFactory : IRekordboxCollectionFactory
{
    private const string Root = "DJ_PLAYLISTS";
    private const string CollectionElement = "COLLECTION";
    private const string PlaylistsElement = "PLAYLISTS";
    private const string TrackElement = "TRACK";
    private const string NodeElement = "NODE";
    private const string TempoElement = "TEMPO";
    private const string MarkElement = "POSITION_MARK";
    private const string PlaylistNodeType = "1";
    private const string LocationKeyType = "1";
    private const string LocalhostScheme = "file://localhost";
    private const string FileScheme = "file://";
    private const int NoPad = -1;

    public RekordboxCollection Create(Stream xml)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
        };
        try
        {
            using var reader = XmlReader.Create(xml, settings);
            return Read(reader);
        }
        catch (XmlException e)
        {
            throw new RekordboxFormatException(e);
        }
    }

    private RekordboxCollection Read(XmlReader reader)
    {
        if (reader.MoveToContent() != XmlNodeType.Element || reader.LocalName != Root)
            throw new RekordboxFormatException();

        var tracks = new List<RekordboxTrack>();
        var pending = new List<PendingPlaylist>();
        var folders = new List<string>();
        var folderDepths = new Stack<int>();
        string? section = null;
        var sectionDepth = -1;

        reader.Read();
        while (!reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element)
            {
                if (reader.Depth == 1)
                {
                    section = reader.LocalName;
                    sectionDepth = reader.Depth;
                    if (reader.IsEmptyElement) section = null;
                }
                else if (section == CollectionElement && reader.Depth == sectionDepth + 1 && reader.LocalName == TrackElement)
                {
                    if (Track((XElement)XNode.ReadFrom(reader)) is { } track) tracks.Add(track);
                    continue;
                }
                else if (section == PlaylistsElement && reader.LocalName == NodeElement)
                {
                    if (reader.GetAttribute("Type") == PlaylistNodeType)
                    {
                        pending.Add(Playlist((XElement)XNode.ReadFrom(reader), folderDepths.Count == 0 ? [] : folders.Skip(1).ToList()));
                        continue;
                    }
                    if (!reader.IsEmptyElement)
                    {
                        folders.Add(reader.GetAttribute("Name") ?? "");
                        folderDepths.Push(reader.Depth);
                    }
                }
            }
            else if (reader.NodeType == XmlNodeType.EndElement)
            {
                if (folderDepths.Count > 0 && reader.LocalName == NodeElement && reader.Depth == folderDepths.Peek())
                {
                    folderDepths.Pop();
                    folders.RemoveAt(folders.Count - 1);
                }
                else if (reader.Depth == 1)
                {
                    section = null;
                }
            }
            reader.Read();
        }

        return new RekordboxCollection(tracks, Resolve(pending, tracks));
    }

    private RekordboxTrack? Track(XElement e)
    {
        if (Text(e, "Location") is not { } location) return null;
        return new RekordboxTrack(
            TrackId: Text(e, "TrackID") ?? "",
            Location: DecodeLocation(location),
            Name: Text(e, "Name") ?? "",
            Artist: Text(e, "Artist") ?? "",
            TotalTimeSec: Int(e, "TotalTime") ?? 0,
            Rating: Int(e, "Rating") ?? 0,
            Tempos: e.Elements(TempoElement).Select(Tempo).ToList(),
            Marks: e.Elements(MarkElement).Select(Mark).OfType<RekordboxMark>().ToList());
    }

    private RekordboxTempo Tempo(XElement e) => new(
        InizioSec: Double(e, "Inizio") ?? 0,
        Bpm: Double(e, "Bpm") ?? 0,
        Metro: Text(e, "Metro") ?? "",
        Battito: Int(e, "Battito") ?? 0);

    private RekordboxMark? Mark(XElement e)
    {
        if (Double(e, "Start") is not { } start) return null;
        var type = Int(e, "Type") ?? (int)RekordboxMarkType.Cue;
        if (!Enum.IsDefined(typeof(RekordboxMarkType), type)) return null;
        var markType = (RekordboxMarkType)type;
        RekordboxRgb? colour = Byte(e, "Red") is { } r && Byte(e, "Green") is { } g && Byte(e, "Blue") is { } b
            ? new RekordboxRgb(r, g, b)
            : null;
        var name = Text(e, "Name");
        return new RekordboxMark(
            Type: markType,
            Num: Int(e, "Num") ?? NoPad,
            StartSec: start,
            EndSec: markType == RekordboxMarkType.Loop ? Double(e, "End") : null,
            Name: string.IsNullOrEmpty(name) ? null : name,
            Colour: colour);
    }

    private PendingPlaylist Playlist(XElement e, IReadOnlyList<string> folderPath) => new(
        folderPath,
        Text(e, "Name") ?? "",
        Text(e, "KeyType") == LocationKeyType,
        e.Elements(TrackElement).Select(t => Text(t, "Key")).OfType<string>().ToList());

    private List<RekordboxPlaylist> Resolve(List<PendingPlaylist> pending, List<RekordboxTrack> tracks)
    {
        var ids = tracks.Select(t => t.TrackId).ToHashSet(StringComparer.Ordinal);
        var byLocation = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var t in tracks) byLocation.TryAdd(t.Location, t.TrackId);

        return pending.Select(p => new RekordboxPlaylist(
            p.FolderPath,
            p.Name,
            p.Keys
                .Select(key => p.KeysAreLocations
                    ? byLocation.GetValueOrDefault(DecodeLocation(key))
                    : ids.Contains(key) ? key : null)
                .OfType<string>()
                .ToList())).ToList();
    }

    private string DecodeLocation(string raw)
    {
        var path = raw;
        if (path.StartsWith(LocalhostScheme, StringComparison.OrdinalIgnoreCase)) path = path[LocalhostScheme.Length..];
        else if (path.StartsWith(FileScheme, StringComparison.OrdinalIgnoreCase)) path = path[FileScheme.Length..];
        path = Uri.UnescapeDataString(path).Replace('\\', '/');
        if (path.Length >= 3 && path[0] == '/' && char.IsAsciiLetter(path[1]) && path[2] == ':') path = path[1..];
        return path.Normalize(NormalizationForm.FormC);
    }

    private string? Text(XElement e, string name) => e.Attribute(name)?.Value;

    private int? Int(XElement e, string name) =>
        int.TryParse(Text(e, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;

    private double? Double(XElement e, string name) =>
        double.TryParse(Text(e, name), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) ? v : null;

    private byte? Byte(XElement e, string name) =>
        byte.TryParse(Text(e, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
}
