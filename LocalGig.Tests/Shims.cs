public class Color { public static Color FromArgb(string s) => new(); }
public static class FileSystem { public static string AppDataDirectory => Path.Combine(AppContext.BaseDirectory, "data"); }
public static class Preferences
{
    static readonly Dictionary<string, int> D = new();
    public static int Get(string k, int d) => D.TryGetValue(k, out var v) ? v : d;
    public static void Set(string k, int v) => D[k] = v;
    public static void Remove(string k) => D.Remove(k);
}
public static class Colors { public static readonly Color White = new(); }
public struct LayoutOptions { public static readonly LayoutOptions Start = new(), End = new(); }
public struct Thickness { public Thickness(double l, double t, double r, double b) { } }
