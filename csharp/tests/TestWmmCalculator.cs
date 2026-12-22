using GeoMag.Models;
using GeoMag.Services;
using System.Globalization;
using Xunit;

namespace tests;

public class TestWmmCalculator
{
    private readonly WmmCalculator _calculator;

    public TestWmmCalculator()
    {
        // Load the embedded WMM2025 coefficients
        WmmCoefficients coefficients = CofParser.LoadEmbeddedDefault();
        _calculator = new WmmCalculator(coefficients);
    }

    public static IEnumerable<object[]> GetNoaaTestCases()
    {
        string filePath = Path.Combine(AppContext.BaseDirectory, "TestData", "test_data_2025.txt");
        foreach (string line in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            string[] tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 19)
            {
                continue;
            }

            yield return
            [
                new NoaaTestCase(
                    DecimalYear: ParseDouble(tokens[0]),
                    HeightKm: ParseDouble(tokens[1]),
                    LatitudeDeg: ParseDouble(tokens[2]),
                    LongitudeDeg: ParseDouble(tokens[3]),
                    ExpectedX: ParseDouble(tokens[4]),
                    ExpectedY: ParseDouble(tokens[5]),
                    ExpectedZ: ParseDouble(tokens[6]),
                    ExpectedH: ParseDouble(tokens[7]),
                    ExpectedF: ParseDouble(tokens[8]),
                    ExpectedInclination: ParseDouble(tokens[9]),
                    ExpectedDeclination: ParseDouble(tokens[10]),
                    ExpectedGridVariation: ParseNullableDouble(tokens[11]),
                    ExpectedXDot: ParseDouble(tokens[12]),
                    ExpectedYDot: ParseDouble(tokens[13]),
                    ExpectedZDot: ParseDouble(tokens[14]),
                    ExpectedHDot: ParseDouble(tokens[15]),
                    ExpectedFDot: ParseDouble(tokens[16]),
                    ExpectedIDot: ParseDouble(tokens[17]),
                    ExpectedDDot: ParseDouble(tokens[18]))
            ];
            continue;

            static double? ParseNullableDouble(string token) => token.Equals("NaN", StringComparison.OrdinalIgnoreCase)
                ? null
                : double.Parse(token, CultureInfo.InvariantCulture);

            static double ParseDouble(string token) => double.Parse(token, CultureInfo.InvariantCulture);
        }
    }

    [Theory, MemberData(nameof(GetNoaaTestCases))]
    public void Calculate_MatchesNoaaWmm2025TestValues(NoaaTestCase testCase)
    {
        Coordinates coordinate =
            new Coordinates(testCase.LatitudeDeg, testCase.LongitudeDeg, testCase.HeightKm * 1000.0);
        MagneticElements actual = _calculator.Calculate(coordinate, testCase.DecimalYear);
        // Magnetic field components (nT) — NOAA file rounds to 0.1 nT
        const double fieldToleranceNt = 0.15;
        Assert.InRange(actual.NorthComponent, testCase.ExpectedX - fieldToleranceNt, testCase.ExpectedX + fieldToleranceNt);
        Assert.InRange(actual.EastComponent, testCase.ExpectedY - fieldToleranceNt, testCase.ExpectedY + fieldToleranceNt);
        Assert.InRange(actual.VerticalComponent, testCase.ExpectedZ - fieldToleranceNt, testCase.ExpectedZ + fieldToleranceNt);
        Assert.InRange(actual.HorizontalIntensity, testCase.ExpectedH - fieldToleranceNt, testCase.ExpectedH + fieldToleranceNt);
        Assert.InRange(actual.TotalIntensity, testCase.ExpectedF - fieldToleranceNt, testCase.ExpectedF + fieldToleranceNt);

        // Angles (degrees) — NOAA file rounds to 0.01 deg
        const double angleToleranceDeg = 0.015;
        Assert.InRange(actual.Inclination, testCase.ExpectedInclination - angleToleranceDeg, testCase.ExpectedInclination + angleToleranceDeg);
        Assert.InRange(actual.Declination, testCase.ExpectedDeclination - angleToleranceDeg, testCase.ExpectedDeclination + angleToleranceDeg);

        if (testCase.ExpectedGridVariation.HasValue)
        {
            Assert.NotNull(actual.GridVariation);
            Assert.InRange(
                actual.GridVariation.Value,
                testCase.ExpectedGridVariation.Value - angleToleranceDeg,
                testCase.ExpectedGridVariation.Value + angleToleranceDeg);
        }
        else
        {
            Assert.Null(actual.GridVariation);
        }

        // Secular variation rates (nT/yr and deg/yr)
        Assert.InRange(actual.NorthChange, testCase.ExpectedXDot - fieldToleranceNt, testCase.ExpectedXDot + fieldToleranceNt);
        Assert.InRange(actual.EastChange, testCase.ExpectedYDot - fieldToleranceNt, testCase.ExpectedYDot + fieldToleranceNt);
        Assert.InRange(actual.VerticalChange, testCase.ExpectedZDot - fieldToleranceNt, testCase.ExpectedZDot + fieldToleranceNt);
        Assert.InRange(actual.HorizontalChange, testCase.ExpectedHDot - fieldToleranceNt, testCase.ExpectedHDot + fieldToleranceNt);
        Assert.InRange(actual.TotalIntensityChange, testCase.ExpectedFDot - fieldToleranceNt, testCase.ExpectedFDot + fieldToleranceNt);
        Assert.InRange(actual.InclinationChange, testCase.ExpectedIDot - angleToleranceDeg, testCase.ExpectedIDot + angleToleranceDeg);
        Assert.InRange(actual.DeclinationChange, testCase.ExpectedDDot - angleToleranceDeg, testCase.ExpectedDDot + angleToleranceDeg);
    }

    public sealed record NoaaTestCase(
        double DecimalYear,
        double HeightKm,
        double LatitudeDeg,
        double LongitudeDeg,
        double ExpectedX,
        double ExpectedY,
        double ExpectedZ,
        double ExpectedH,
        double ExpectedF,
        double ExpectedInclination,
        double ExpectedDeclination,
        double? ExpectedGridVariation,
        double ExpectedXDot,
        double ExpectedYDot,
        double ExpectedZDot,
        double ExpectedHDot,
        double ExpectedFDot,
        double ExpectedIDot,
        double ExpectedDDot)
    {
        public override string ToString() => $"Year={DecimalYear}, Alt={HeightKm}km, Lat={LatitudeDeg}, Lon={LongitudeDeg}";
    }
}