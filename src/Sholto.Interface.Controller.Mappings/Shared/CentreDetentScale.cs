namespace Sholto.Interface.Controller.Mappings.Shared;

/// <summary>A centre-detented control's 7-bit MSB as 0..1 with the detent (64) at exactly 0.5: 0..64 over 128
/// steps, 64..127 over 126, so 0 → 0, 64 → 0.5, 127 → 1 and the map stays strictly increasing. (A plain
/// value / 127 puts the detent at 0.504: +0.07 dB on an EQ band, +0.05 dB of trim, +0.05 % of tempo.)</summary>
public sealed class CentreDetentScale
{
    private const int CentreDetent = 64;
    private const double CentredPosition = 0.5;
    private const double StepsPerUnitBelowCentre = 128.0;
    private const double StepsPerUnitAboveCentre = 126.0;

    public double ToUnit(int value) => value <= CentreDetent
        ? value / StepsPerUnitBelowCentre
        : CentredPosition + (value - CentreDetent) / StepsPerUnitAboveCentre;
}
