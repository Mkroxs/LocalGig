namespace LocalGig.Models;

public static class Places
{
    public static readonly (double Lat, double Lng) City = (6.1164, 125.1716);

    static readonly Dictionary<string, (double, double)> Barangays = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Apopong"] = (6.1310, 125.1540), ["Baluan"] = (6.1050, 125.2300), ["Bula"] = (6.1010, 125.2010),
        ["Calumpang"] = (6.0795, 125.1460), ["City Heights"] = (6.1290, 125.1690), ["Conel"] = (6.1750, 125.2230),
        ["Dadiangas East"] = (6.1150, 125.1800), ["Dadiangas North"] = (6.1200, 125.1740), ["Dadiangas South"] = (6.1080, 125.1720),
        ["Dadiangas West"] = (6.1140, 125.1650), ["Fatima"] = (6.0940, 125.1880), ["Katangawan"] = (6.1330, 125.2350),
        ["Labangal"] = (6.1010, 125.1490), ["Lagao"] = (6.1290, 125.1830), ["Ligaya"] = (6.1600, 125.1450),
        ["Mabuhay"] = (6.1840, 125.1500), ["San Isidro"] = (6.1380, 125.1960), ["Siguel"] = (6.0700, 125.1050),
        ["Sinawal"] = (6.1500, 125.1150), ["Tambler"] = (6.0640, 125.1240), ["Tinagacan"] = (6.2100, 125.1200),
        ["Upper Labay"] = (6.2350, 125.2400),
    };

    public static (double Lat, double Lng) Center(string? barangay) =>
        barangay is not null && Barangays.TryGetValue(barangay.Replace("Brgy.", "").Trim(), out var p) ? p : City;

    public static double DistanceKm(double lat1, double lng1, double lat2, double lng2)
    {
        double R(double d) => d * Math.PI / 180;
        var a = Math.Pow(Math.Sin(R(lat2 - lat1) / 2), 2) + Math.Cos(R(lat1)) * Math.Cos(R(lat2)) * Math.Pow(Math.Sin(R(lng2 - lng1) / 2), 2);
        return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
