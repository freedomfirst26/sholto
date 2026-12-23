namespace Sholto.Interface.Controller.Model;

/// <summary>Where a deck's loop IN and OUT light values go.</summary>
public interface ILoopLightSink
{
    /// <summary>Drive a deck's loop IN and OUT LEDs. A blinking LED is driven by the caller alternating these values
    /// on the frame clock.</summary>
    void SetLoopLights(int deck, bool inOn, bool outOn);
}
