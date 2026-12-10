using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace LocalGig.Controls;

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

public class Avatar : Border
{
    public static readonly BindableProperty InitialsProperty = BindableProperty.Create(nameof(Initials), typeof(string), typeof(Avatar), "", propertyChanged: (b, _, n) => ((Avatar)b)._label.Text = (string)n);
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(nameof(Size), typeof(double), typeof(Avatar), 40.0, propertyChanged: (b, _, n) => ((Avatar)b).Resize((double)n));
    public static readonly BindableProperty FillProperty = BindableProperty.Create(nameof(Fill), typeof(Color), typeof(Avatar), Color.FromArgb("#0E7C66"), propertyChanged: (b, _, n) => ((Avatar)b).BackgroundColor = (Color)n);
    public static readonly BindableProperty PhotoProperty = BindableProperty.Create(nameof(Photo), typeof(string), typeof(Avatar), "", propertyChanged: (b, _, n) => ((Avatar)b).ApplyPhoto((string)n));
    public string Initials { get => (string)GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
    public string Photo { get => (string)GetValue(PhotoProperty); set => SetValue(PhotoProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public Color Fill { get => (Color)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    readonly Label _label = new() { FontFamily = "InterBold", TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
    readonly Image _image = new() { Aspect = Aspect.AspectFill, IsVisible = false };
    public Avatar()
    {
        StrokeThickness = 0; BackgroundColor = Fill; Content = new Grid { Children = { _label, _image } };
        HorizontalOptions = LayoutOptions.Start; VerticalOptions = LayoutOptions.Center; Resize(Size);
    }
    void ApplyPhoto(string? photo)
    {
        var has = !string.IsNullOrEmpty(photo) && (!System.IO.Path.IsPathRooted(photo) || File.Exists(photo));
        _image.Source = has ? ImageSource.FromFile(photo) : null;
        _image.IsVisible = has; _label.IsVisible = !has;
    }
    void Resize(double s) { WidthRequest = s; HeightRequest = s; StrokeShape = new Ellipse(); _label.FontSize = s * 0.38; }
}

public class MenuRow : Grid
{
    public static readonly BindableProperty IconProperty = BindableProperty.Create(nameof(Icon), typeof(string), typeof(MenuRow), "", propertyChanged: (b, _, n) => ((MenuRow)b)._icon.Source = (string)n);
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(MenuRow), "", propertyChanged: (b, _, n) => ((MenuRow)b)._title.Text = (string)n);
    public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(nameof(Subtitle), typeof(string), typeof(MenuRow), "", propertyChanged: (b, _, n) => ((MenuRow)b).ApplySubtitle((string)n));
    public static readonly BindableProperty BadgeProperty = BindableProperty.Create(nameof(Badge), typeof(int), typeof(MenuRow), 0, propertyChanged: (b, _, n) => ((MenuRow)b).ApplyBadge((int)n));
    public static readonly BindableProperty IsDangerProperty = BindableProperty.Create(nameof(IsDanger), typeof(bool), typeof(MenuRow), false, propertyChanged: (b, _, n) => ((MenuRow)b).ApplyDanger((bool)n));
    public string Icon { get => (string)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public int Badge { get => (int)GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }
    public bool IsDanger { get => (bool)GetValue(IsDangerProperty); set => SetValue(IsDangerProperty, value); }
    public event EventHandler? Tapped;

    readonly Border _tile = new() { WidthRequest = 40, HeightRequest = 40, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, BackgroundColor = Color.FromArgb("#E3F4EF"), VerticalOptions = LayoutOptions.Center };
    readonly Image _icon = new() { WidthRequest = 20, HeightRequest = 20 };
    readonly Label _title = new() { FontFamily = "InterBold", FontSize = 15, TextColor = Color.FromArgb("#1B2421") };
    readonly Label _subtitle = new() { FontSize = 12, TextColor = Color.FromArgb("#6B7672"), IsVisible = false };
    readonly Label _badgeText = new() { FontFamily = "InterBold", FontSize = 11, TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
    readonly Border _badge;
    readonly Image _chevron = new() { Source = "ic_chevron.png", WidthRequest = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center };

    public MenuRow()
    {
        ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)];
        ColumnSpacing = 14; Padding = new Thickness(14, 12); BackgroundColor = Colors.Transparent;
        _tile.Content = _icon;
        _badge = new Border { Content = _badgeText, BackgroundColor = Color.FromArgb("#DC2626"), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 }, MinimumWidthRequest = 22, HeightRequest = 20, Padding = new Thickness(6, 0), VerticalOptions = LayoutOptions.Center, IsVisible = false };
        var text = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { _title, _subtitle } };
        Place(_tile, 0); Place(text, 1); Place(_badge, 2); Place(_chevron, 3);
        GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () =>
        {
            BackgroundColor = Color.FromArgb("#F1F4F3");
            await Task.Delay(90);
            BackgroundColor = Colors.Transparent;
            Tapped?.Invoke(this, EventArgs.Empty);
        }) });
    }

    void Place(View v, int column) { SetColumn((BindableObject)v, column); Children.Add(v); }
    void ApplySubtitle(string s) { _subtitle.Text = s; _subtitle.IsVisible = !string.IsNullOrEmpty(s); }
    void ApplyBadge(int n) { _badgeText.Text = n > 99 ? "99+" : n.ToString(); _badge.IsVisible = n > 0; }
    void ApplyDanger(bool d)
    {
        _tile.BackgroundColor = Color.FromArgb(d ? "#FEE2E2" : "#E3F4EF");
        _title.TextColor = Color.FromArgb(d ? "#DC2626" : "#1B2421");
        _chevron.IsVisible = !d;
    }
}

public class InfoRow : Grid
{
    public static readonly BindableProperty IconProperty = BindableProperty.Create(nameof(Icon), typeof(string), typeof(InfoRow), "", propertyChanged: (b, _, n) => ((InfoRow)b)._icon.Source = (string)n);
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(InfoRow), "", propertyChanged: (b, _, n) => ((InfoRow)b)._label.Text = (string)n);
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(nameof(Value), typeof(string), typeof(InfoRow), "", propertyChanged: (b, _, n) => ((InfoRow)b)._value.Text = string.IsNullOrWhiteSpace((string)n) ? "Not set" : (string)n);
    public string Icon { get => (string)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    readonly Image _icon = new() { WidthRequest = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center };
    readonly Label _label = new() { FontSize = 12, TextColor = Color.FromArgb("#6B7672") };
    readonly Label _value = new() { FontSize = 15, TextColor = Color.FromArgb("#1B2421"), LineBreakMode = LineBreakMode.TailTruncation };

    void Place(View v, int column) { SetColumn((BindableObject)v, column); Children.Add(v); }

    public InfoRow()
    {
        ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)];
        ColumnSpacing = 14; Padding = new Thickness(0, 10);
        Place(_icon, 0); Place(new VerticalStackLayout { Spacing = 1, Children = { _label, _value } }, 1);
    }
}

public class ChipGroup : ScrollView
{
    readonly HorizontalStackLayout _row = new() { Spacing = 8 };
    readonly List<Border> _chips = [];
    public event EventHandler<string>? SelectionChanged;
    public string Selected { get; private set; } = "";

    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(nameof(Items), typeof(string), typeof(ChipGroup), "", propertyChanged: (b, _, n) => ((ChipGroup)b).Build(((string)n).Split('|', StringSplitOptions.RemoveEmptyEntries)));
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
public class InOutIconConverter : IValueConverter
{
    public object Convert(object? v, Type t, object? p, CultureInfo c) => v is true ? "ic_arrow_in.png" : "ic_arrow_out.png";
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}
