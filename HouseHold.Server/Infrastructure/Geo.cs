using NetTopologySuite.Geometries;

namespace HouseHold.Server.Infrastructure;

public static class Geo
{
    public const int Wgs84 = 4326;

    public static Point? Point(double? latitude, double? longitude) =>
        latitude is null || longitude is null ? null : new Point(longitude.Value, latitude.Value) { SRID = Wgs84 };

    /// <summary>Great-circle distance in kilometres (haversine).</summary>
    public static double? DistanceKm(Point? a, Point? b)
    {
        if (a is null || b is null) return null;
        const double r = 6371.0;
        double ToRad(double d) => d * Math.PI / 180;
        var dLat = ToRad(b.Y - a.Y);
        var dLon = ToRad(b.X - a.X);
        var h = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(ToRad(a.Y)) * Math.Cos(ToRad(b.Y)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return Math.Round(2 * r * Math.Asin(Math.Sqrt(h)), 1);
    }
}
