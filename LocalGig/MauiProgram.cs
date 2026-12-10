using LocalGig.Data;
using LocalGig.Services;
using Microsoft.Extensions.Logging;

namespace LocalGig;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("Inter-Regular.ttf", "Inter");
                fonts.AddFont("Inter-Bold.ttf", "InterBold");
                fonts.AddFont("Inter-ExtraBold.ttf", "InterExtraBold");
            });

        builder.Services.AddSingleton<AppDatabase>();
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<GigService>();
        builder.Services.AddSingleton<TransactionService>();
        builder.Services.AddSingleton<WalletService>();
        builder.Services.AddSingleton<NotificationService>();
        builder.Services.AddSingleton<AdminService>();
        builder.Services.AddSingleton<ChatService>();

#if ANDROID
        var clear = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (h, _) => h.PlatformView.BackgroundTintList = clear);
        Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoUnderline", (h, _) => h.PlatformView.BackgroundTintList = clear);
        Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("NoUnderline", (h, _) => h.PlatformView.BackgroundTintList = clear);
        Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("NoUnderline", (h, _) => h.PlatformView.BackgroundTintList = clear);
        Microsoft.Maui.Handlers.TimePickerHandler.Mapper.AppendToMapping("NoUnderline", (h, _) => h.PlatformView.BackgroundTintList = clear);
#endif
#if DEBUG
        builder.Logging.AddDebug();
#endif
        var app = builder.Build();
        ServiceHelper.Services = app.Services;
        return app;
    }
}
