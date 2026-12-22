namespace Sholto.App.ExternalTools.Realtime;

/// <summary>
/// Reads group membership from files: the group and its
/// members from the group file (<c>/etc/group</c>), this session's groups from the gids on the <c>Groups:</c> line of
/// <c>/proc/self/status</c>. Reads files only; the paths are parameters so a test can point them at temp files.
/// </summary>
public sealed class LinuxGroupMembership(string groupFile, string procSelfStatus, string userName) : IGroupMembership
{
    public const string SystemGroupFile = "/etc/group";
    public const string SystemProcSelfStatus = "/proc/self/status";

    private const string GroupsPrefix = "Groups:";

    private readonly string _groupFile = groupFile;
    private readonly string _procSelfStatus = procSelfStatus;
    private readonly string _userName = userName;

    public GroupMembershipState For(string group)
    {
        var entry = Entry(group);
        if (entry is null) return GroupMembershipState.NoGroup;

        if (SessionGids().Contains(entry[2].Trim())) return GroupMembershipState.InSession;
        return Lists(entry) ? GroupMembershipState.ListedNotInSession : GroupMembershipState.NotListed;
    }

    public bool IsListed(string group) => Entry(group) is { } entry && Lists(entry);

    // name:password:gid:member,member
    private string[]? Entry(string group) =>
        SafeLines(_groupFile)
            .Select(l => l.Split(':'))
            .FirstOrDefault(p => p.Length >= 4 && p[0] == group);

    private bool Lists(string[] entry) =>
        entry[3].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(_userName, StringComparer.Ordinal);

    private HashSet<string> SessionGids()
    {
        var line = SafeLines(_procSelfStatus).FirstOrDefault(l => l.StartsWith(GroupsPrefix, StringComparison.Ordinal));
        if (line is null) return [];
        return [.. line[GroupsPrefix.Length..].Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries)];
    }

    private IEnumerable<string> SafeLines(string path)
    {
        try { return File.Exists(path) ? File.ReadAllLines(path) : []; }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }
}
