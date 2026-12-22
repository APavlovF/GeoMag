using GeoMag.Models;
using System.Globalization;
using System.Reflection;

namespace GeoMag.Services;

public static class CofParser
{
    private const int DefaultMaxDegree = 12;
    private const int CoefficientCount = 91; // n * (n + 1) / 2 + m for n=12, m=12 -> 90 (index 0..90)
    private const string EmbeddedResourceName = "GeoMag.Resources.WMM.COF";

    /// <summary>
    /// Searches the application directory for the WMM*.COF file with the latest epoch.
    /// Falls back to the embedded WMM.COF (2025) resource if none is found.
    /// </summary>
    public static WmmCoefficients LoadLatestOrDefault(string? searchDirectory = null)
    {
        string directory = searchDirectory ?? AppContext.BaseDirectory;
        string? latestFile = FindLatestCofFile(directory);
        if (latestFile is null) return LoadEmbeddedDefault();

        using FileStream fileStream = File.OpenRead(latestFile);

        return Parse(fileStream);
    }

    /// <summary>
    /// Loads the built-in WMM.COF (2025) embedded inside the library.
    /// </summary>
    public static WmmCoefficients LoadEmbeddedDefault()
    {
        Assembly assembly = typeof(CofParser).Assembly;
        using Stream? stream = assembly.GetManifestResourceStream(EmbeddedResourceName);
        return stream is null
            ? throw new InvalidOperationException($"Embedded WMM resource '{EmbeddedResourceName}' was not found.")
            : Parse(stream);
    }

    /// <summary>
    /// Parses WMM coefficients from any Stream (file, memory, network, etc.).
    /// </summary>
    public static WmmCoefficients Parse(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using StreamReader reader = new StreamReader(stream, leaveOpen: true);
        string? header = reader.ReadLine();
        if (string.IsNullOrWhiteSpace(header))
        {
            throw new FormatException("WMM*.COF file is empty or missing header.");
        }

        string[] headerTokens = header.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        double referenceYear = double.Parse(headerTokens[0], CultureInfo.InvariantCulture);
        string modelName = headerTokens.Length > 1 ? headerTokens[1] : $"WMM-{referenceYear:F0}";

        double[] g = new double[CoefficientCount];
        double[] h = new double[CoefficientCount];
        double[] gDot = new double[CoefficientCount];
        double[] hDot = new double[CoefficientCount];

        int index = 0;
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith("999999", StringComparison.Ordinal))
            {
                break;
            }

            string[] tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 6)
            {
                continue;
            }

            // tokens[0] = n, tokens[1] = m
            g[index] = double.Parse(tokens[2], CultureInfo.InvariantCulture);
            h[index] = double.Parse(tokens[3], CultureInfo.InvariantCulture);
            gDot[index] = double.Parse(tokens[4], CultureInfo.InvariantCulture);
            hDot[index] = double.Parse(tokens[5], CultureInfo.InvariantCulture);
            index++;
        }

        return new WmmCoefficients(referenceYear, modelName, DefaultMaxDegree, g, h, gDot, hDot);
    }

    private static string? FindLatestCofFile(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return null;
        }

        double latestEpoch = double.MinValue;
        string? latestFile = null;

        // EnumerationOptions makes matching case-insensitive on both Windows and Linux
        EnumerationOptions options = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive };
        foreach (string filePath in Directory.EnumerateFiles(directory, "WMM*.COF", options))
        {
            try
            {
                using StreamReader reader = new StreamReader(filePath);
                string? header = reader.ReadLine();
                if (string.IsNullOrWhiteSpace(header))
                {
                    continue;
                }

                string[] tokens = header.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length <= 0 ||
                    !double.TryParse(tokens[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double epoch) ||
                    !(epoch > latestEpoch)) continue;
                latestEpoch = epoch;
                latestFile = filePath;
            }
            catch
            {
                // Ignore locked or malformed candidate files
            }
        }

        return latestFile;
    }
}