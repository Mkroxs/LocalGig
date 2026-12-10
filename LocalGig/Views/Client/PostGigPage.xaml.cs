using LocalGig.Models;

namespace LocalGig.Views.Client;

public partial class PostGigPage : BasePage, IQueryAttributable
{
    List<Category> _cats = [];
    Gig _gig = new();
    bool _editing, _loaded;

    public PostGigPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("gigId", out var v) && int.TryParse(v?.ToString(), out var id)) { _editing = true; _gig = new Gig { GigId = id }; Shell.SetNavBarIsVisible(this, true); PageHeader.IsVisible = false; }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        _loaded = true;
        _cats = await Gigs.GetCategoriesAsync();
        CategoryChips.SetItems(_cats.Select(c => c.Name));
        if (_editing && await Gigs.GetGigAsync(_gig.GigId) is { } g)
        {
            _gig = g;
            Title = "Edit Gig"; SaveButton.Text = "Save Changes";
            TitleEntry.Text = g.Title; BudgetEntry.Text = g.Budget.ToString("0.##"); LocationEntry.Text = g.Location; BrgyEntry.Text = g.Barangay;
            DateBox.Date = g.ScheduleDate.Date; TimeBox.Time = g.ScheduleDate.TimeOfDay; DescEditor.Text = g.Description;
            CategoryChips.Select(_cats.FirstOrDefault(c => c.CategoryId == g.CategoryId)?.Name ?? "", false);
            _media = await Gigs.GetMediaAsync(g.GigId);
            RenderMedia();
            if (g.Latitude != 0) { _pinned = true; SetPin(g.Latitude, g.Longitude); } else CenterOnBarangay();
        }
        else Clear();
    }

    void Clear()
    {
        _gig = new Gig();
        TitleEntry.Text = BudgetEntry.Text = LocationEntry.Text = DescEditor.Text = "";
        BrgyEntry.Text = Me.Barangay;
        DateBox.MinimumDate = DateTime.Today;
        DateBox.Date = DateTime.Today.AddDays(1); TimeBox.Time = new TimeSpan(9, 0, 0);
        ErrorLabel.IsVisible = false;
        if (_cats.Count > 0) CategoryChips.Select(_cats[0].Name, false);
        _pinned = false;
        CenterOnBarangay();
        _media = [];
        RenderMedia();
    }

    // photos and videos
    List<GigMedia> _media = [];

    void RenderMedia()
    {
        MediaRow.Children.Clear();
        foreach (var m in _media.ToList())
            MediaRow.Add(Views.MediaTiles.Tile(m, 96, 96, async () => await Views.MediaTiles.OpenAsync(m), () => { _media.Remove(m); RenderMedia(); }));
        if (_media.Count < Services.GigService.MaxMedia)
        {
            var add = new Border
            {
                WidthRequest = 96, HeightRequest = 96, StrokeThickness = 1.5, Stroke = (Color)Application.Current!.Resources["Primary"], StrokeDashArray = [4, 3],
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 }, BackgroundColor = (Color)Application.Current.Resources["PrimaryLight"],
                Content = new VerticalStackLayout
                {
                    Spacing = 4, VerticalOptions = LayoutOptions.Center,
                    Children = { new Image { Source = "ic_m_media.png", WidthRequest = 26, HeightRequest = 26 }, new Label { Text = "Add", FontFamily = "InterBold", FontSize = 13, TextColor = (Color)Application.Current.Resources["Primary"], HorizontalTextAlignment = TextAlignment.Center } },
                },
            };
            add.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await AddMediaAsync()) });
            MediaRow.Add(add);
        }
        MediaCount.Text = $"{_media.Count}/{Services.GigService.MaxMedia}";
    }

    async Task AddMediaAsync()
    {
        var options = new List<string>();
        if (MediaPicker.Default.IsCaptureSupported) { options.Add("Take photo"); options.Add("Record video"); }
        options.Add("Choose photos"); options.Add("Choose video");
        var pick = await DisplayActionSheetAsync("Add to your gig", "Cancel", null, options.ToArray());
        if (pick is null or "Cancel") return;
        try
        {
            var left = Services.GigService.MaxMedia - _media.Count;
            List<FileResult> files = [];
            var video = pick is "Record video" or "Choose video";
            if (pick is "Take photo" or "Record video")
            {
                if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted) { await Ok("Allow camera access in your phone settings.", "Camera blocked"); return; }
                var f = video ? await MediaPicker.Default.CaptureVideoAsync() : await MediaPicker.Default.CapturePhotoAsync();
                if (f is not null) files.Add(f);
            }
            else if (pick == "Choose photos") files = (await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = left }))?.ToList() ?? [];
            else files = (await MediaPicker.Default.PickVideosAsync(new MediaPickerOptions { SelectionLimit = 1 }))?.ToList() ?? [];

            var dir = Path.Combine(FileSystem.AppDataDirectory, "gigmedia");
            Directory.CreateDirectory(dir);
            foreach (var f in files.Take(left))
            {
                var path = Path.Combine(dir, $"u{Me.UserId}_{DateTime.Now.Ticks}{Path.GetExtension(f.FileName)}");
                await using (var src = await f.OpenReadAsync())
                await using (var dst = File.Create(path))
                    await src.CopyToAsync(dst);
                if (video && new FileInfo(path).Length > Services.GigService.MaxVideoBytes)
                {
                    File.Delete(path);
                    await Ok("Videos can be up to 50 MB. Try a shorter clip.", "Video too large");
                    continue;
                }
                _media.Add(new GigMedia { Path = path, IsVideo = video });
            }
            RenderMedia();
        }
        catch (Exception ex) { await Ok(ex.Message, "Couldn't add file"); }
    }

    // map pin
    bool _pinned;
    double _lat, _lng;

    void SetPin(double lat, double lng)
    {
        _lat = lat; _lng = lng;
        PinTitle.Text = _pinned ? "Pinned to your exact location" : $"Center of Brgy. {(string.IsNullOrWhiteSpace(BrgyEntry.Text) ? "—" : BrgyEntry.Text.Trim())}";
        PinNote.Text = _pinned ? $"{lat:0.00000}, {lng:0.00000}" : "Tap \"Use my location\" while you're at the job site for an exact pin.";
    }

    void CenterOnBarangay()
    {
        if (_pinned) return;
        var (lat, lng) = Places.Center(BrgyEntry.Text);
        SetPin(lat, lng);
    }

    void OnBrgyChanged(object? sender, FocusEventArgs e) => CenterOnBarangay();

    async void OnCheckMap(object? sender, EventArgs e)
    {
        try { await Microsoft.Maui.ApplicationModel.Map.Default.OpenAsync(_lat, _lng, new MapLaunchOptions { Name = string.IsNullOrWhiteSpace(TitleEntry.Text) ? "Job location" : TitleEntry.Text }); }
        catch { await Ok("Install Google Maps to view the location."); }
    }

    async void OnMyLocation(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (await Permissions.RequestAsync<Permissions.LocationWhenInUse>() != PermissionStatus.Granted) { await Ok("Allow location access to use your current location."); return; }
        var here = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10)));
        if (here is null) { await Ok("Couldn't get your location. Tap the map instead."); return; }
        _pinned = true;
        SetPin(here.Latitude, here.Longitude);
        Toast("Location pinned");
    });

    async void OnSave(object? sender, EventArgs e) => await Busy(async () =>
    {
        _gig.ClientId = Me.UserId;
        _gig.Title = TitleEntry.Text ?? "";
        _gig.CategoryId = _cats.FirstOrDefault(c => c.Name == CategoryChips.Selected)?.CategoryId ?? 0;
        _gig.Budget = ParseMoney(BudgetEntry.Text) ?? 0;
        _gig.Location = (LocationEntry.Text ?? "").Trim();
        _gig.Barangay = (BrgyEntry.Text ?? "").Trim();
        _gig.ScheduleDate = (DateBox.Date ?? DateTime.Today) + (TimeBox.Time ?? TimeSpan.Zero);
        _gig.Description = (DescEditor.Text ?? "").Trim();
        _gig.Latitude = _lat; _gig.Longitude = _lng;

        var error = await Gigs.SaveGigAsync(_gig);
        ErrorLabel.Text = error; ErrorLabel.IsVisible = error is not null;
        if (error is not null) return;
        await Gigs.SetMediaAsync(_gig.GigId, _media);

        if (_editing) { Toast("Gig updated"); await Shell.Current.GoToAsync(".."); }
        else { Toast("Gig posted successfully"); Clear(); await Shell.Current.GoToAsync("//client/mygigs"); }
    });
}
