using System.Globalization;
using Android.App;
using Android.Content;
using Android.Service.QuickSettings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VolumeX.Audio;

namespace VolumeX.Android.Services;

/// <summary>
/// Quick Settings tile: switches the boost on and off without opening the app.
/// </summary>
[Service(
    Name = "com.volumex.BoostTileService",
    Exported = true,
    Label = "@string/tile_label",
    Icon = "@drawable/ic_notification",
    Permission = "android.permission.BIND_QUICK_SETTINGS_TILE")]
[IntentFilter([ActionQsTile])]
[MetaData("android.service.quicksettings.TOGGLEABLE_TILE", Value = "true")]
public sealed class BoostTileService : TileService
{
    private readonly global::Android.OS.Handler _handler = new(global::Android.OS.Looper.MainLooper!);

    private IAudioBoostService? _boost;
    private BoostServiceLauncher? _launcher;
    private ILogger<BoostTileService>? _logger;
    private bool _isListening;

    public override void OnCreate()
    {
        base.OnCreate();
        var services = MainApplication.Services;
        _boost = services.GetRequiredService<IAudioBoostService>();
        _launcher = services.GetRequiredService<BoostServiceLauncher>();
        _logger = services.GetRequiredService<ILogger<BoostTileService>>();
    }

    public override void OnStartListening()
    {
        base.OnStartListening();
        _isListening = true;
        _boost!.StateChanged += OnBoostStateChanged;
        UpdateTile();
    }

    public override void OnStopListening()
    {
        _isListening = false;
        _boost!.StateChanged -= OnBoostStateChanged;
        base.OnStopListening();
    }

    public override void OnClick()
    {
        base.OnClick();
        _logger!.LogInformation($"Tile clicked; the boost is {(_boost!.State.IsEnabled ? "on" : "off")}.");
        _ = ToggleAsync();
    }

    private async Task ToggleAsync()
    {
        try
        {
            await _boost!.ToggleAsync();

            // Android 14 does not let a tile start a foreground service; the app itself may, so it opens.
            if (!_launcher!.EnsureRunning())
            {
                OpenApp();
            }
        }
        catch (Exception exception)
        {
            _logger!.LogError(exception, "Switching the boost from the tile failed.");
        }
    }

    private void OpenApp()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(34))
        {
            StartActivityAndCollapse(MainActivity.CreatePendingIntent(this));
        }
        else
        {
            StartActivityAndCollapse(MainActivity.CreateIntent(this).AddFlags(ActivityFlags.NewTask));
        }
    }

    private void OnBoostStateChanged(object? sender, AudioBoostState state)
    {
        _handler.Post(UpdateTile);
    }

    private void UpdateTile()
    {
        // Android takes updates only while the tile is on screen.
        if (!_isListening || QsTile is not { } tile)
        {
            return;
        }

        var state = _boost!.State;
        // Never Unavailable: such a tile takes no clicks, so one refusal would be final.
        tile.State = state.IsEnabled ? TileState.Active : TileState.Inactive;
        tile.Label = GetString(Resource.String.tile_label);
        tile.Subtitle = state.Status switch
        {
            AudioBoostStatus.Active => GetString(Resource.String.tile_active, new Java.Lang.String(state.GainPercent.ToString("0", CultureInfo.CurrentCulture))),
            AudioBoostStatus.Error => GetString(Resource.String.tile_error),
            AudioBoostStatus.Unsupported => GetString(Resource.String.tile_unsupported),
            _ => GetString(Resource.String.tile_off),
        };
        tile.UpdateTile();
    }
}
