using System.Text.RegularExpressions;

namespace Sholto.App.ProblemReports;

/// <summary>See <see cref="IPersonalDetailsFilter"/>: the home folder's path becomes <c>&lt;home&gt;</c> and the user name,
/// standing on its own and in any case, <c>&lt;user&gt;</c> (it also turns up in <c>/media/name</c> and
/// <c>/run/media/name</c>). A short or common user name takes some harmless words with it; that is the safe side.</summary>
public sealed class PersonalDetailsFilter : IPersonalDetailsFilter
{
    private const string Home = "<home>";
    private const string User = "<user>";
    // Letters and digits only: "name_backup" and "name-pc" still give the name away.
    private const string NotAfterWord = @"(?<![\p{L}\p{N}])";
    private const string NotBeforeWord = @"(?![\p{L}\p{N}])";

    private readonly Regex? _home;
    private readonly Regex? _user;

    public PersonalDetailsFilter(string homeFolder, string userName)
    {
        var home = homeFolder.TrimEnd('/');
        if (home.Length > 0)
            _home = new Regex(Regex.Escape(home) + NotBeforeWord, RegexOptions.CultureInvariant);
        if (!string.IsNullOrWhiteSpace(userName))
            _user = new Regex(NotAfterWord + Regex.Escape(userName) + NotBeforeWord, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    }

    public string Clean(string text)
    {
        if (_user is null)
            return _home?.Replace(text, Home) ?? text;
        // Piece by piece around the home folder, so that a user called "home" does not spoil the placeholder.
        return _home is null ? _user.Replace(text, User) : string.Join(Home, _home.Split(text).Select(piece => _user.Replace(piece, User)));
    }
}
