using Android.Content;
using Android.Content.PM;
using Android.OS;
using Avalonia.Android;
using Microsoft.Extensions.DependencyInjection;
using VolumeX.Android.Services;
using VolumeX.Audio;
using VolumeX.Diagnostics;

namespace VolumeX.Android;

[Activity(
    Label = "VolumeX",
    Theme = "@style/AppTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    // One narrow column of controls: turning the phone adds nothing. Android 16 ignores this on tablets and foldables.
    ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.Orientation
        | ConfigChanges.ScreenSize
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.FontScale
        | ConfigChanges.Density
        | ConfigChanges.KeyboardHidden)]
public class MainActivity : AvaloniaMainActivity
{
    /// <summary>
    /// Opens the app, or brings the open one to the front.
    /// </summary>
    public static Intent CreateIntent(Context context)
    {
        return new Intent(context, typeof(MainActivity)).SetFlags(ActivityFlags.SingleTop);
    }

    /// <summary>
    /// <see cref="CreateIntent"/> for the system to send: from the notification and the tile.
    /// </summary>
    public static PendingIntent CreatePendingIntent(Context context)
    {
        return PendingIntent.GetActivity(context, 0, CreateIntent(context), PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Opening the app re-applies whatever the user left on (e.g. after a reboot); nothing starts on its own.
        _ = MainApplication.Services.GetRequiredService<IAudioBoostService>().RestoreAsync();
    }

    protected override void OnResume()
    {
        base.OnResume();

        // Android may have refused the service while the app was in the background.
        MainApplication.Services.GetRequiredService<BoostServiceLauncher>().EnsureRunning();
        MainApplication.Services.GetRequiredService<IAudioDiagnosticsProvider>().Refresh();
    }
}
