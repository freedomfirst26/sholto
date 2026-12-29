using Sholto.App.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

/// <summary>Reads back whatever set the test put here; <see cref="Pending"/> makes the next reads wait for the test.</summary>
internal sealed class SettableSetListReader : ISetListReader
{
    public SetListDetail? Detail { get; set; }

    public TaskCompletionSource<SetListDetail?>? Pending { get; set; }

    public Task<SetListDetail?> ReadAsync(Guid setListId) => Pending?.Task ?? Task.FromResult(Detail);
}
