using LocalGig.Models;

namespace LocalGig.Views.Shared;

public partial class EditProfilePage : BasePage
{
    string _photo = "";
    bool _loaded;

    public EditProfilePage() => InitializeComponent();

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        _loaded = true;
        var me = Me;
        Av.Initials = me.Initials;
        Av.Fill = (Color)Application.Current!.Resources[me.Role switch { Roles.Worker => "WorkerBlue", Roles.Admin => "AdminPurple", _ => "Primary" }];
        _photo = me.PhotoPath; Av.Photo = _photo;
        HeaderName.Text = me.FullName;
        NameEntry.Text = me.FullName; PhoneEntry.Text = me.Phone; BrgyEntry.Text = me.Barangay; EmailLabel.Text = me.Email;
        SaveButton.IsEnabled = false;
    }

    void OnChanged(object? sender, TextChangedEventArgs e) => UpdateSave();

    void UpdateSave()
    {
        var me = Me;
        SaveButton.IsEnabled = (NameEntry.Text ?? "").Trim() != me.FullName
                            || (PhoneEntry.Text ?? "").Trim() != me.Phone
                            || (BrgyEntry.Text ?? "").Trim() != me.Barangay
                            || _photo != me.PhotoPath;
    }

    async void OnPhoto(object? sender, EventArgs e)
    {
        var options = new List<string>();
        if (MediaPicker.Default.IsCaptureSupported) options.Add("Take photo");
        options.Add("Choose from gallery");
        var remove = string.IsNullOrEmpty(_photo) ? null : "Remove photo";
        var pick = await DisplayActionSheetAsync("Profile photo", "Cancel", remove, options.ToArray());
        if (pick == "Remove photo") { SetPhoto(""); return; }

        try
        {
            FileResult? file = null;
            if (pick == "Take photo")
            {
                if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
                {
                    await DisplayAlertAsync("Camera blocked", "Allow camera access in your phone settings to take a photo.", "OK");
                    return;
                }
                file = await MediaPicker.Default.CapturePhotoAsync();
            }
            else if (pick == "Choose from gallery")
            {
                file = (await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 }))?.FirstOrDefault();
            }
            if (file is null) return;

            var dir = Path.Combine(FileSystem.AppDataDirectory, "photos");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"user{Me.UserId}_{DateTime.Now.Ticks}{Path.GetExtension(file.FileName)}");
            await using (var src = await file.OpenReadAsync())
            await using (var dst = File.Create(path))
                await src.CopyToAsync(dst);
            SetPhoto(path);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Couldn't load photo", ex.Message, "OK");
        }
    }

    void SetPhoto(string path)
    {
        _photo = path; Av.Photo = path;
        UpdateSave();
    }

    async void OnSave(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (!await Ok(await Auth.UpdateProfileAsync(NameEntry.Text ?? "", PhoneEntry.Text ?? "", BrgyEntry.Text ?? "", _photo))) return;
        Toast("Profile updated");
        await Shell.Current.GoToAsync("..");
    });
}
