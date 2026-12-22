namespace GeoMag.Models;

public class Coordinates
{
    public double Altitude { get; set; } = 0.0;
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public Coordinates(double latitude, double longitude, double altitude)
    {
        Altitude = altitude;
        Latitude = latitude;
        Longitude = longitude;
    }
}