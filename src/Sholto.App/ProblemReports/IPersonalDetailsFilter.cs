namespace Sholto.App.ProblemReports;

/// <summary>Takes personal details out of text.</summary>
public interface IPersonalDetailsFilter
{
    string Clean(string text);
}
