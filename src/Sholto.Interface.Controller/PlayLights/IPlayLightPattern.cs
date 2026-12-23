namespace Sholto.Interface.Controller.PlayLights;

public interface IPlayLightPattern
{
    /// <param name="beat">Beats since the grid's first downbeat (negative before it).</param>
    /// <param name="beatsPerBar">Beats in a bar.</param>
    /// <param name="boundaryBar">The bar where the next section starts, or -1 when there is none.</param>
    ChaseLights At(double beat, int beatsPerBar, int boundaryBar);
}
