using GeoMag.Models;
using GeoMag.Services;
using Xunit;

namespace tests.TestData;

public class TestCofParserAsync
{
    [Fact]
    public async Task CreateWmmCalculatorAsync_WhenNoExternalFileExists_UsesEmbeddedDefault()
    {
        string emptyDir = Path.Combine(Path.GetTempPath(), $"GeoMagTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(emptyDir);
        try
        {
            WmmCalculator calculator = await WmmCalculator.CreateWmmCalculatorAsync(emptyDir);

            Assert.Equal(2025.0, calculator.Coefficients.Epoch);

            // Verify it produces valid results matching the embedded WMM2025 model
            MagneticElements result = calculator.Calculate(new Coordinates(80.0, 0.0, 0.0), 2025.0);
            Assert.InRange(result.Declination, 1.28 - 0.015, 1.28 + 0.015);
        }
        finally
        {
            Directory.Delete(emptyDir, recursive: true);
        }
    }

    [Fact]
    public async Task CreateWmmCalculatorAsync_WhenMultipleCofFilesExist_PicksLatestEpoch()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"GeoMagTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            // Create two mock .COF files with different epochs
            string olderCof = """
                                  2020.0  WMM-2020     12/10/2019
                                1  0  -29404.8       0.0       5.7       0.0
                              999999999999999999999999999999999999999999999999
                              """;

            string newerCof = """
                                  2030.0  WMM-2030     11/13/2029
                                1  0  -29300.0       0.0      10.0       0.0
                              999999999999999999999999999999999999999999999999
                              """;

            await File.WriteAllTextAsync(Path.Combine(tempDir, "WMM2020.COF"), olderCof);
            await File.WriteAllTextAsync(Path.Combine(tempDir, "wmm2030.cof"), newerCof); // tests case-insensitivity too

            WmmCalculator calculator = await WmmCalculator.CreateWmmCalculatorAsync(tempDir);

            Assert.Equal(2030.0, calculator.Coefficients.Epoch);
            Assert.Equal("WMM-2030", calculator.Coefficients.ModelName);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task ParseAsync_ValidStream_LoadsCoefficients()
    {
        string cofContent = """
                                2025.0  WMM-2025     11/13/2024
                              1  0  -29351.8       0.0      12.0       0.0
                            999999999999999999999999999999999999999999999999
                            """;

        await using MemoryStream stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(cofContent));
        WmmCoefficients coefficients = await CofParser.ParseAsync(stream);

        Assert.Equal(2025.0, coefficients.Epoch);
        Assert.Equal("WMM-2025", coefficients.ModelName);
    }

    [Fact]
    public async Task CreateWmmCalculatorAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        using CancellationTokenSource cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            WmmCalculator.CreateWmmCalculatorAsync(cancellationToken: cts.Token));
    }
}