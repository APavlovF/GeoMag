using GeoMag.Models;

namespace GeoMag.Services;

public interface IMagneticCalculator
{
    WmmCoefficients Coefficients { get; }

    MagneticElements Calculate(Coordinates coordinate, DateTime date);
    MagneticElements Calculate(Coordinates coordinate, double decimalYear);
}