using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace LocalGig.Controls;

/// <summary>Status pill with the design-system colors (Open, Pending, Ongoing, For Confirmation, Completed, …).</summary>
public class StatusPill : Border
{
    static readonly Dictionary<string, (string fg, string bg)> Map = new()
    {
        ["Open"] = ("#B45309", "#FEF3C7"), ["Pending"] = ("#B45309", "#FEF3C7"), ["Hired"] = ("#1D4ED8", "#DBEAFE"),
        ["Ongoing"] = ("#1D4ED8", "#DBEAFE"), ["For Confirmation"] = ("#6D28D9", "#EDE9FE"),
        ["Completed"] = ("#15803D", "#DCFCE7"), ["Accepted"] = ("#15803D", "#DCFCE7"), ["Active"] = ("#15803D", "#DCFCE7"),
        ["Cancelled"] = ("#B91C1C", "#FEE2E2"), ["Rejected"] = ("#B91C1C", "#FEE2E2"), ["Blocked"] = ("#B91C1C", "#FEE2E2"),
        ["Removed"] = ("#B91C1C", "#FEE2E2"), ["Dispute"] = ("#C2410C", "#FFEDD5"),
        ["Client"] = ("#0E7C66", "#E3F4EF"), ["Worker"] = ("#1D4ED8", "#DBEAFE"), ["Admin"] = ("#6D28D9", "#EDE9FE"),
    };
    public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(StatusPill), "", propertyChanged: (b, _, n) => ((StatusPill)b).Apply((string)n));
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    readonly Label _label = new() { FontFamily = "InterBold", FontSize = 11, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
    public StatusPill()
    {
        StrokeThickness = 0; StrokeShape = new RoundRectangle { CornerRadius = 11 };
        Padding = new Thickness(10, 3); HorizontalOptions = LayoutOptions.Start; VerticalOptions = LayoutOptions.Center;
        Content = _label; Apply("");
    }
    void Apply(string s)
    {
        var key = Map.Keys.FirstOrDefault(k => s.StartsWith(k, StringComparison.OrdinalIgnoreCase)) ?? "";
        var (fg, bg) = Map.TryGetValue(key, out var v) ? v : ("#6B7672", "#EEF0EF");
        _label.Text = s; _label.TextColor = Color.FromArgb(fg); BackgroundColor = Color.FromArgb(bg);
        IsVisible = !string.IsNullOrEmpty(s);
    }
}

/// <summary>Circle with initials.</summary>
public class Avatar : Border
{
    public static readonly BindableProperty InitialsProperty = BindableProperty.Create(nameof(Initials), typeof(string), typeof(Avatar), "", propertyChanged: (b, _, n) => ((Avatar)b)._label.Text = (string)n);
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(nameof(Size), typeof(double), typeof(Avatar), 40.0, propertyChanged: (b, _, n) => ((Avatar)b).Resize((double)n));
    public static readonly BindableProperty FillProperty = BindableProperty.Create(nameof(Fill), typeof(Color), typeof(Avatar), Color.FromArgb("#0E7C66"), propertyChanged: (b, _, n) => ((Avatar)b).BackgroundColor = (Color)n);
    public string Initials { get => (string)GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public Color Fill { get => (Color)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    readonly Label _label = new() { FontFamily = "InterBold", TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
    public Avatar()
    {
        StrokeThickness = 0; BackgroundColor = Fill; Content = _label;
        HorizontalOptions = LayoutOptions.Start; VerticalOptions = LayoutOptions.Center; Resize(Size);
    }
    void Resize(double s) { WidthRequest = s; HeightRequest = s; StrokeShape = new Ellipse(); _label.FontSize = s * 0.38; }
}

/// <summary>A horizontally scrolling row of filter chips; one is selected.</summary>
public class ChipGroup : ScrollView
{
    readonly HorizontalStackLayout _row = new() { Spacing = 8 };
    readonly List<Border> _chips = [];
    public event EventHandler<string>? SelectionChanged;
    public string Selected { get; private set; } = "";

    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(nameof(Items), typeof(string), typeof(ChipGroup), "", propertyChanged: (b, _, n) => ((ChipGroup)b).Build(((string)n).Split('|', StringSplitOptions.RemoveEmptyEntries)));
    /// <summary>Chip labels separated by '|', e.g. "All|Open|Completed".</summary>
    public string Items { get => (string)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }

    public ChipGroup() { Orientation = ScrollOrientation.Horizontal; HorizontalScrollBarVisibility = ScrollBarVisibility.Never; Content = _row; }

    public void SetItems(IEnumerable<string> labels, string? selected = null) { Build(labels.ToArray()); if (selected is not null) Select(selected, false); }

    void Build(string[] labels)
    {
        _row.Children.Clear(); _chips.Clear();
        foreach (var l in labels)
        {
            var label = new Label { Text = l, FontSize = 13, VerticalTextAlignment = TextAlignment.Center };
            var chip = new Border { Content = label, Padding = new Thickness(14, 0), HeightRequest = 34, StrokeShape = new RoundRectangle { CornerRadius = 17 }, StrokeThickness = 1, ClassId = l };
            chip.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Select(l, true)) });
            _chips.Add(chip); _row.Children.Add(chip);
        }
        if (labels.Length > 0) Select(labels[0], false);
    }

    public void Select(string label, bool raise)
    {
        Selected = label;
        foreach (var c in _chips)
        {
            var on = c.ClassId == label;
            c.BackgroundColor = on ? Color.FromArgb("#E3F4EF") : Colors.White;
            c.Stroke = Color.FromArgb(on ? "#0E7C66" : "#E3E7E5");
            var lbl = (Label)c.Content!;
            lbl.TextColor = Color.FromArgb(on ? "#0E7C66" : "#1B2421");
            lbl.FontFamily = on ? "InterBold" : "Inter";
        }
        if (raise) SelectionChanged?.Invoke(this, label);
    }
}

// ---------- converters ----------
public class InvertBoolConverter : IValueConverter
{
    public object Convert(object? v, Type t, object? p, CultureInfo c) => v is bool b ? !b : true;
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => v is bool b ? !b : false;
}
public class NotEmptyConverter : IValueConverter
{
    public object Convert(object? v, Type t, object? p, CultureInfo c) => v switch { string s => !string.IsNullOrWhiteSpace(s), int i => i > 0, null => false, _ => true };
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}
/// <summary>true → Success green, false → Danger red (money in / out).</summary>
public class InOutColorConverter : IValueConverter
{
    public object Convert(object? v, Type t, object? p, CultureInfo c) => Color.FromArgb(v is true ? "#15803D" : "#B91C1C");
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}
public class InOutBgConverter : IValueConverter
{
    public object Convert(object? v, Type t, object? p, CultureInfo c) => Color.FromArgb(v is true ? "#DCFCE7" : "#FEE2E2");
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}
