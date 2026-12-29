using Sholto.App.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

/// <summary>The home folder and the user name never reach a report; other words stay as they are.</summary>
public class PersonalDetailsFilterTests
{
    private readonly PersonalDetailsFilter _filter = new("/home/user", "user");

    [Theory]
    [InlineData("opened /home/user/.local/share/sholto/library.db", "opened <home>/.local/share/sholto/library.db")]
    [InlineData("scanning /media/user/Data/Music", "scanning /media/<user>/Data/Music")]
    [InlineData("/run/media/User/USB", "/run/media/<user>/USB")]
    [InlineData("user's file user_backup.wav", "<user>'s file <user>_backup.wav")]
    [InlineData("/home/username/x", "/home/username/x")]
    [InlineData("Users at Dawn", "Users at Dawn")]
    [InlineData("nothing personal", "nothing personal")]
    public void It_replaces_the_home_folder_and_the_user_name(string text, string cleaned) =>
        Assert.Equal(cleaned, _filter.Clean(text));

    [Fact]
    public void A_user_called_home_does_not_spoil_the_placeholder() =>
        Assert.Equal("<home>/x by <user>", new PersonalDetailsFilter("/srv/home", "home").Clean("/srv/home/x by home"));

    [Fact]
    public void A_home_folder_somewhere_else_is_replaced_too() =>
        Assert.Equal("<home>/x", new PersonalDetailsFilter("/srv/people.d/r+1/", "r+1").Clean("/srv/people.d/r+1/x"));

    [Fact]
    public void With_nothing_known_the_text_stays() =>
        Assert.Equal("/etc/x", new PersonalDetailsFilter("/", "").Clean("/etc/x"));
}
