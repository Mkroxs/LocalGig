// Stand-ins for the MAUI APIs the data layer touches, so it can run as a desktop test.
public class Color { public static Color FromArgb(string s) => new(); }
public static class FileSystem { public static string AppDataDirectory => Path.Combine(AppContext.BaseDirectory, "data"); }
public static class Preferences
{
    static readonly Dictionary<string, int> D = new();
    public static int Get(string k, int d) => D.TryGetValue(k, out var v) ? v : d;
    public static void Set(string k, int v) => D[k] = v;
    public static void Remove(string k) => D.Remove(k);
}
