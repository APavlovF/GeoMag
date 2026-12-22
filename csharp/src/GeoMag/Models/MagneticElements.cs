namespace GeoMag.Models;

public class MagneticElements
{
    // Main Field Elements
    public double Declination { get; init; }          // D (degrees, +East / -West)
    public double Inclination { get; init; }          // I (degrees, +Down / -Up)
    public double HorizontalIntensity { get; init; }  // H (nT)
    public double TotalIntensity { get; init; }       // F (nT)
    public double NorthComponent { get; init; }       // X (nT)
    public double EastComponent { get; init; }        // Y (nT)
    public double VerticalComponent { get; init; }    // Z (nT)
    public double? GridVariation { get; init; }       // GV (degrees, applicable near poles > 55°)

    // Annual Secular Variation (Change per year)
    public double DeclinationChange { get; init; }    // dD/dt (degrees/year)
    public double InclinationChange { get; init; }    // dI/dt (degrees/year)
    public double HorizontalChange { get; init; }     // dH/dt (nT/year)
    public double TotalIntensityChange { get; init; } // dF/dt (nT/year)
    public double NorthChange { get; init; }          // dX/dt (nT/year)
    public double EastChange { get; init; }           // dY/dt (nT/year)
    public double VerticalChange { get; init; }       // dZ/dt (nT/year)
}