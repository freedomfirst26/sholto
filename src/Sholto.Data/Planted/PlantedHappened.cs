using Sholto.Data.Messaging;

namespace Sholto.Data.Planted;

public record struct PlantedHappened(int Deck) : IEvent;
