using System.Globalization;
using GeoMag.Models;

namespace GeoMag.Services;

public static class CofParser
{
    private const int DefaultMaxDegree = 12;
    private const int CoefficientCount = 91;

    public static WmmCoefficients LoadLatestOrDefault(string? searchDirectory = null)
    {
        string directory = searchDirectory ?? AppContext.BaseDirectory;
        string? latestFile = FileService.FindLatestCofFile(directory);
        string content = latestFile is not null
            ? File.ReadAllText(latestFile)
            : FileService.ReadEmbeddedResourceText();

        return ParseContent(content);
    }

    public static async Task<WmmCoefficients> LoadLatestOrDefaultAsync(
        string? searchDirectory = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string directory = searchDirectory ?? AppContext.BaseDirectory;
        string? latestFile = await FindLatestCofFileAsync(directory, cancellationToken).ConfigureAwait(false);
        string content = latestFile is not null
            ? await File.ReadAllTextAsync(latestFile, cancellationToken).ConfigureAwait(false)
            : FileService.ReadEmbeddedResourceText();

        return ParseContent(content);
    }

    public static WmmCoefficients LoadEmbeddedDefault() => ParseContent(FileService.ReadEmbeddedResourceText());

    public static WmmCoefficients Parse(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using StreamReader reader = new StreamReader(stream, leaveOpen: true);

        return ParseContent(reader.ReadToEnd());
    }

    public static async Task<WmmCoefficients> ParseAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using StreamReader reader = new StreamReader(stream, leaveOpen: true);
        string content = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

        return ParseContent(content);
    }

    private static WmmCoefficients ParseContent(string content)
    {
        using StringReader reader = new StringReader(content);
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

            g[index] = double.Parse(tokens[2], CultureInfo.InvariantCulture);
            h[index] = double.Parse(tokens[3], CultureInfo.InvariantCulture);
            gDot[index] = double.Parse(tokens[4], CultureInfo.InvariantCulture);
            hDot[index] = double.Parse(tokens[5], CultureInfo.InvariantCulture);
            index++;
        }

        return new WmmCoefficients(referenceYear, modelName, DefaultMaxDegree, g, h, gDot, hDot);
    }

    private static async Task<string?> FindLatestCofFileAsync(string directory, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Directory.Exists(directory))
        {
            return null;
        }

        double latestEpoch = double.MinValue;
        string? latestFile = null;
        EnumerationOptions options = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive };
        foreach (string filePath in Directory.EnumerateFiles(directory, "WMM*.COF", options))
        {
            try
            {
                using StreamReader reader = new StreamReader(filePath);
                string? firstLine = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (FileService.TryParseEpoch(firstLine, out double epoch) && epoch > latestEpoch)
                {
                    latestEpoch = epoch;
                    latestFile = filePath;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Ignore locked or malformed candidate files
            }
        }

        return latestFile;
    }
}