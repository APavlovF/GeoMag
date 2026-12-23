GeoMag

A lightweight, thread-safe, zero-dependency .NET library for calculating Earth's magnetic field components and magnetic declination (variation) using the World Magnetic Model 2025 (WMM2025).
Validated against all official NOAA/NCEI WMM2025 reference test values across multiple epochs, altitudes, and global coordinates.

Install NUGET

`dotnet add package GeoMag.WMM --version 1.1.0`

Quick Start
```
using GeoMag.Models;
using GeoMag.Services;

// Uses embedded WMM2025 coefficients (or auto-loads WMM*.COF from the app directory)
IMagneticCalculator calculator = new WmmCalculator();

// Define coordinates (Latitude, Longitude, optional Altitude in meters)
var location = new Coordinates(-26.9078, -48.6619, 15.0);

// Calculate for a specific DateTime (or decimal year, e.g., 2026.5)
MagneticElements result = calculator.Calculate(location, DateTime.UtcNow);

Console.WriteLine($"Magnetic Declination: {result.Declination:F2}° ({result.DeclinationChange:F3}°/yr)");
Console.WriteLine($"Magnetic Inclination: {result.Inclination:F2}° ({result.InclinationChange:F3}°/yr)");
Console.WriteLine($"Total Intensity (F):  {result.TotalIntensity:F1} nT");
Console.WriteLine($"Horizontal (H):       {result.HorizontalIntensity:F1} nT");
Console.WriteLine($"Components (X, Y, Z): {result.NorthComponent:F1}, {result.EastComponent:F1}, {result.VerticalComponent:F1} nT");
```


Loading Custom .COF Files
```
using GeoMag.Models;
using GeoMag.Parsing;
using GeoMag.Services;

using FileStream stream = File.OpenRead("path/to/WMM2030.COF");
WmmCoefficients customCoefficients = CofParser.Parse(stream);

var calculator = new WmmCalculator(customCoefficients);
```

Async overloads

`WmmCalculator calculator = await WmmCalculator.CreateWmmCalculatorAsync()`

```
await using MemoryStream stream = new MemoryStream(bytes);
WmmCoefficients coefficients = await CofParser.ParseAsync(stream);
var calculator = new WmmCalculator(coefficients);
```
