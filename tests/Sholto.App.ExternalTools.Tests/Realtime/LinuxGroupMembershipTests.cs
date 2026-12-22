namespace Sholto.App.ExternalTools.Tests.Realtime;

public sealed class LinuxGroupMembershipTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("group").FullName;

    public void Dispose() => Directory.Delete(_folder, true);

    [Fact]
    public void A_gid_on_the_session_groups_line_is_in_session() =>
        Assert.Equal(GroupMembershipState.InSession, Membership("pipewire:x:121:\n", "Groups:\t4 24 121 \n").For("pipewire"));

    [Fact]
    public void Listed_but_not_in_the_session_needs_a_new_log_in() =>
        Assert.Equal(GroupMembershipState.ListedNotInSession,
            Membership("pipewire:x:121:alice,dj\n", "Groups:\t4 24\n").For("pipewire"));

    [Fact]
    public void Not_a_member_is_not_listed() =>
        Assert.Equal(GroupMembershipState.NotListed, Membership("pipewire:x:121:alice\n", "Groups:\t4 24\n").For("pipewire"));

    [Fact]
    public void A_group_missing_from_the_group_file_is_no_group() =>
        Assert.Equal(GroupMembershipState.NoGroup, Membership("audio:x:29:dj\n", "Groups:\t29\n").For("pipewire"));

    [Theory]
    [InlineData("pipewire:x:121:alice, dj\n", true)]
    [InlineData("pipewire:x:121:alice\n", false)]
    [InlineData("audio:x:29:dj\n", false)]
    public void Listed_reads_the_members_of_that_group_only(string groupFile, bool listed) =>
        Assert.Equal(listed, Membership(groupFile, "Groups:\t121\n").IsListed("pipewire"));

    private LinuxGroupMembership Membership(string groupFile, string groupsLine)
    {
        var groups = Path.Combine(_folder, "group");
        var status = Path.Combine(_folder, "status");
        File.WriteAllText(groups, "root:x:0:\n" + groupFile);
        File.WriteAllText(status, "Name:\tsholto-setup\nUid:\t1000\t1000\t1000\t1000\n" + groupsLine);
        return new LinuxGroupMembership(groups, status, "dj");
    }
}
