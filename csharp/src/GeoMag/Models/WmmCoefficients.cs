using GeoMag.Services;

namespace GeoMag.Models;

public class WmmCoefficients(
    double epoch,
    string modelName,
    int maxDegree,
    double[] g,
    double[] h,
    double[] gDot,
    double[] hDot)
{
    public double Epoch { get; } = epoch;
    public string ModelName { get; } = modelName;
    public int MaxDegree { get; } = maxDegree; // 12 for WMM
    internal double[] G { get; } = g;
    internal double[] H { get; } = h;
    internal double[] GDot { get; } = gDot;
    internal double[] HDot { get; } = hDot;

    public static WmmCoefficients LoadDefault() => CofParser.LoadLatestOrDefault();
}