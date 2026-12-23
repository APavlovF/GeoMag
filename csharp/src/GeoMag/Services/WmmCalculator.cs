// Copyright (c) 2026 Oleksandr Pavlov. Licensed under the MIT License.
// Incorporates World Magnetic Model 2025 (WMM2025) data (doi:10.25921/aqfd-sd83) and algorithms
// (doi:10.25923/prbc-s316) produced by NOAA/NCEI and BGS, which are public domain under 17 U.S.C. 403.

using GeoMag.Models;

namespace GeoMag.Services;

public sealed class WmmCalculator : IMagneticCalculator
{
    private const double Wgs84SemiMajorAxisMeters = 6378137.0;
    private const double Wgs84Flattening = 1.0 / 298.257223563;
    private const double GeomagneticReferenceRadiusMeters = 6371200.0;
    private const double RadToDeg = 180.0 / Math.PI;
    private const double DegToRad = Math.PI / 180.0;
    internal const int ArraySize = 91; // (12 * 13) / 2 + 12 + 1

    public WmmCoefficients Coefficients { get; }

    /// <summary>
    /// Initializes the calculator using the latest WMM*.COF file in the application folder,
    /// falling back to the embedded WMM.COF resource (2025).
    /// </summary>
    public WmmCalculator() : this(CofParser.LoadLatestOrDefault())
    {
    }

    /// <summary>
    /// Initializes the calculator with explicit WMM coefficients.
    /// </summary>
    public WmmCalculator(WmmCoefficients coefficients)
    {
        Coefficients = coefficients ?? throw new ArgumentNullException(nameof(coefficients));
    }

    public static async Task<WmmCalculator> CreateWmmCalculatorAsync(string? searchDirectory = null,
        CancellationToken cancellationToken = default)
    {
        WmmCoefficients coefficients = await CofParser.LoadLatestOrDefaultAsync(searchDirectory, cancellationToken)
            .ConfigureAwait(false);

        return new WmmCalculator(coefficients);
    }

    public MagneticElements Calculate(Coordinates coordinate, DateTime date)
    {
        return Calculate(coordinate, MathService.ToDecimalYear(date));
    }

    public MagneticElements Calculate(Coordinates coordinate, double decimalYear)
    {
        const double eSquared = Wgs84Flattening * (2.0 - Wgs84Flattening);

        double latRad = coordinate.Latitude * DegToRad;
        double lonRad = coordinate.Longitude * DegToRad;
        double altMeters = coordinate.Altitude;

        // 1. Geodetic to Spherical Geocentric Coordinates (WGS-84)
        double sinLat = Math.Sin(latRad);
        double cosLat = Math.Cos(latRad);
        double rc = Wgs84SemiMajorAxisMeters / Math.Sqrt(1.0 - eSquared * sinLat * sinLat);
        double p = (rc + altMeters) * cosLat;
        double z = (rc * (1.0 - eSquared) + altMeters) * sinLat;
        double r = Math.Sqrt(p * p + z * z);
        double geocentricLatRad = Math.Asin(z / r);

        // 2. Schmidt Quasi-Normalized Associated Legendre Functions
        Span<double> pCup = stackalloc double[ArraySize];
        Span<double> dPCup = stackalloc double[ArraySize];
        MathService.ComputeLegendre(geocentricLatRad, Coefficients.MaxDegree, pCup, dPCup);

        // 3. Spherical Harmonic Summation (Main Field & Secular Variation)
        double dt = decimalYear - Coefficients.Epoch;
        double ratio = GeomagneticReferenceRadiusMeters / r;

        double xM = 0.0, yM = 0.0, zM = 0.0;
        double dxM = 0.0, dyM = 0.0, dzM = 0.0;

        // Precompute ratio^(n+2) iteratively instead of calling Math.Pow in the inner loop
        double ratioPower = ratio * ratio; // n = 0 -> ratio^2

        for (int n = 1; n <= Coefficients.MaxDegree; n++)
        {
            ratioPower *= ratio; // ratio^(n+2)

            for (int m = 0; m <= n; m++)
            {
                int index = n * (n + 1) / 2 + m;
                int coeffIdx = index - 1;

                double gDot = Coefficients.GDot[coeffIdx];
                double hDot = Coefficients.HDot[coeffIdx];
                double gNow = Coefficients.G[coeffIdx] + dt * gDot;
                double hNow = Coefficients.H[coeffIdx] + dt * hDot;

                double cosMLon = Math.Cos(m * lonRad);
                double sinMLon = Math.Sin(m * lonRad);

                double ghCosSin = gNow * cosMLon + hNow * sinMLon;
                double ghSinCos = gNow * sinMLon - hNow * cosMLon;

                double dghCosSin = gDot * cosMLon + hDot * sinMLon;
                double dghSinCos = gDot * sinMLon - hDot * cosMLon;

                xM -= ratioPower * ghCosSin * dPCup[index];
                yM += ratioPower * m * ghSinCos * pCup[index];
                zM -= (n + 1) * ratioPower * ghCosSin * pCup[index];

                dxM -= ratioPower * dghCosSin * dPCup[index];
                dyM += ratioPower * m * dghSinCos * pCup[index];
                dzM -= (n + 1) * ratioPower * dghCosSin * pCup[index];
            }
        }

        double cosGeocentricLat = Math.Cos(geocentricLatRad);
        if (Math.Abs(cosGeocentricLat) > 1e-10)
        {
            yM /= cosGeocentricLat;
            dyM /= cosGeocentricLat;
        }
        else
        {
            // Singular at exact geographic poles (lat = ±90°): handle via L'Hôpital / limit if needed
            yM = 0.0;
            dyM = 0.0;
        }

        // 4. Rotate from Geocentric back to Geodetic Reference Frame
        double psi = geocentricLatRad - latRad;
        double cosPsi = Math.Cos(psi);
        double sinPsi = Math.Sin(psi);

        double x = xM * cosPsi - zM * sinPsi;
        double y = yM;
        double zField = xM * sinPsi + zM * cosPsi;

        double dx = dxM * cosPsi - dzM * sinPsi;
        double dy = dyM;
        double dz = dxM * sinPsi + dzM * cosPsi;

        // 5. Compute Magnetic Elements & Secular Variation Rates
        double h = Math.Sqrt(x * x + y * y);
        double f = Math.Sqrt(h * h + zField * zField);

        double declinationDeg = Math.Atan2(y, x) * RadToDeg;
        double inclinationDeg = Math.Atan2(zField, h) * RadToDeg;

        double dh = (x * dx + y * dy) / h;
        double df = (x * dx + y * dy + zField * dz) / f;
        double dDeclinationDeg = ((x * dy - y * dx) / (h * h)) * RadToDeg;
        double dInclinationDeg = ((h * dz - zField * dh) / (f * f)) * RadToDeg;

        // Grid Variation (defined for |latitude| >= 55°)
        double? gridVariation = null;
        if (coordinate.Latitude >= 55.0)
        {
            gridVariation = MathService.NormalizeAngle180(declinationDeg - coordinate.Longitude);
        }
        else if (coordinate.Latitude <= -55.0)
        {
            gridVariation = MathService.NormalizeAngle180(declinationDeg + coordinate.Longitude);
        }

        return new MagneticElements
        {
            Declination = declinationDeg,
            Inclination = inclinationDeg,
            HorizontalIntensity = h,
            TotalIntensity = f,
            NorthComponent = x,
            EastComponent = y,
            VerticalComponent = zField,
            GridVariation = gridVariation,
            DeclinationChange = dDeclinationDeg,
            InclinationChange = dInclinationDeg,
            HorizontalChange = dh,
            TotalIntensityChange = df,
            NorthChange = dx,
            EastChange = dy,
            VerticalChange = dz
        };
    }
}