namespace Sholto.App.ExternalTools.Realtime;

/// <summary>Tells whether the user running this program is in a group.</summary>
public interface IGroupMembership
{
    /// <summary>The user's membership of <paramref name="group"/>.</summary>
    GroupMembershipState For(string group);

    bool IsListed(string group);
}
