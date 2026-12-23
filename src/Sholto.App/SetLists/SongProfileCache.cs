using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>The last profiles worked out, one per file, least recently used dropped first. Several songs are read at once off
/// the app thread, so it locks.</summary>
internal sealed class SongProfileCache(int size)
{
    private readonly int _size = size;
    private readonly Lock _gate = new();
    private readonly Dictionary<string, LinkedListNode<(SongProfileInputs Inputs, SongProfile Profile)>> _byPath = [];
    private readonly LinkedList<(SongProfileInputs Inputs, SongProfile Profile)> _newestFirst = new();

    /// <summary>The kept profile, or null when there is none or it was made from other inputs.</summary>
    public SongProfile? Find(SongProfileInputs inputs)
    {
        lock (_gate)
        {
            if (!_byPath.TryGetValue(inputs.Song.FilePath, out var node) || !node.Value.Inputs.Matches(inputs)) return null;
            _newestFirst.Remove(node);
            _newestFirst.AddFirst(node);
            return node.Value.Profile;
        }
    }

    public void Keep(SongProfileInputs inputs, SongProfile profile)
    {
        lock (_gate)
        {
            if (_byPath.Remove(inputs.Song.FilePath, out var old)) _newestFirst.Remove(old);
            _byPath[inputs.Song.FilePath] = _newestFirst.AddFirst((inputs, profile));
            while (_byPath.Count > _size && _newestFirst.Last is { } oldest)
            {
                _newestFirst.RemoveLast();
                _byPath.Remove(oldest.Value.Inputs.Song.FilePath);
            }
        }
    }
}
