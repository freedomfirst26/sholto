using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Create a set list or replace its name and songs. Command; answered by one <see cref="SetListWriteFinished"/>
/// with the same <paramref name="RequestId"/>.</summary>
/// <param name="SetListId">Empty: create a new set.</param>
/// <param name="Revision">The revision the caller read; an older one is refused.</param>
/// <param name="Name">Null: keep the name.</param>
/// <param name="Songs">The whole running order. Null: keep the songs.</param>
public readonly record struct SaveSetList(Guid RequestId, Guid SetListId, int Revision, string? Name,
    IReadOnlyList<SetSongDraft>? Songs, Origin Origin) : ICommand;
