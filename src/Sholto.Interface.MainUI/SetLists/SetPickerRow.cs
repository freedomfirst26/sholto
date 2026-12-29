using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>One set in the picker. Its joins are the planned ones: whether each still fits is known only once the set
/// is open.</summary>
public sealed class SetPickerRow(SetListSummary set, bool isCurrent)
{
    private readonly SetListSummary _set = set;

    public Guid Id => _set.Id;
    public string Name => _set.Name;
    public int Songs => _set.Songs;
    public string JoinsText => $"{_set.JoinsPlanned}/{Total}";
    public bool HasJoins => Total > 0;
    public bool IsAllPlanned => _set.JoinsPlanned >= Total;
    public bool IsUnplanned => _set.JoinsPlanned == 0;
    public bool IsPartPlanned => !IsAllPlanned && !IsUnplanned;

    /// <summary>This is the open set.</summary>
    public bool IsCurrent { get; } = isCurrent;

    private int Total => Math.Max(0, _set.Songs - 1);
}
