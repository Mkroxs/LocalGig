namespace LocalGig.Views.Shared;

public partial class ChangePasswordPage : BasePage
{
    public ChangePasswordPage() => InitializeComponent();

    void OnChanged(object? sender, TextChangedEventArgs e)
    {
        var next = NewPw.Text ?? "";
        var confirm = ConfirmPw.Text ?? "";
        MatchLabel.IsVisible = confirm.Length > 0 && confirm != next;
        SaveButton.IsEnabled = (CurrentPw.Text ?? "").Length > 0 && next.Length >= 6 && confirm == next;
    }

    void OnShowPw(object? sender, CheckedChangedEventArgs e)
    {
        CurrentPw.IsPassword = NewPw.IsPassword = ConfirmPw.IsPassword = !e.Value;
    }

    async void OnSave(object? sender, EventArgs e) => await Busy(async () =>
    {
        if (!await Ok(await Auth.ChangePasswordAsync(CurrentPw.Text ?? "", NewPw.Text ?? ""))) return;
        Toast("Password updated");
        await Shell.Current.GoToAsync("..");
    });
}
