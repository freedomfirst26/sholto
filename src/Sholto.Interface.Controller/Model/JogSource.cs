namespace Sholto.Interface.Controller.Model;

public enum JogSource
{
    TopPlatter, // capacitive top surface — fast scrub / scratch
    SideRing,   // outer ridged ring — slow / fine seek
    ByTouch,    // the wheel sends one message for both: its top while the touch sensor feels a hand, else its ring
}
