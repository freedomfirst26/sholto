namespace Sholto.Interface.Bench.Soak;

/// <summary>How the allocating thread presses the garbage collector.</summary>
public enum SoakLoad
{
    /// <summary>Steady short-lived garbage over a large heap of standing objects.</summary>
    Garbage,

    /// <summary>A batch of new objects that live on, every few seconds.</summary>
    Lasting,

    /// <summary>A track-sized array every few seconds.</summary>
    Track,

    /// <summary>All three at once.</summary>
    Heavy,
}
