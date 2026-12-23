namespace Sholto.App.SetLists;

/// <summary>The set list side of the core, built together.</summary>
public sealed class SetListStack(ISetListStoreHolder stores, ISetListReader reader, ISetListQueries queries,
    ISetListCommands commands, ISongAnalysis analysis)
{
    /// <summary>Takes the database's stores once it has opened.</summary>
    public ISetListStoreHolder Stores { get; } = stores;
    public ISetListReader Reader { get; } = reader;
    public ISetListQueries Queries { get; } = queries;
    public ISetListCommands Commands { get; } = commands;
    public ISongAnalysis Analysis { get; } = analysis;
}
