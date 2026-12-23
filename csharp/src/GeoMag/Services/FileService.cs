using System.Globalization;
using System.Reflection;

namespace GeoMag.Services;

internal static class FileService
{
    private const string EmbeddedResourceName = "GeoMag.Resources.WMM.COF";

    internal static string? FindLatestCofFile(string directory)
    {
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
                if (TryParseEpoch(reader.ReadLine(), out double epoch) && epoch > latestEpoch)
                {
                    latestEpoch = epoch;
                    latestFile = filePath;
                }
            }
            catch
            {
                // Ignore locked or malformed candidate files
            }
        }

        return latestFile;
    }

    internal static string ReadEmbeddedResourceText()
    {
        Assembly assembly = typeof(CofParser).Assembly;
        using Stream? stream = assembly.GetManifestResourceStream(EmbeddedResourceName);
        if (stream is null)
        {
            throw new InvalidOperationException(
                $"Embedded WMM resource '{EmbeddedResourceName}' was not found.");
        }

        using StreamReader reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    internal static bool TryParseEpoch(string? headerLine, out double epoch)
    {
        epoch = 0;
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            return false;
        }

        string[] tokens = headerLine.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        return tokens.Length > 0 &&
               double.TryParse(tokens[0], NumberStyles.Float, CultureInfo.InvariantCulture, out epoch);
    }
}