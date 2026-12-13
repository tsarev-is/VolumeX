using Android.App;
using Android.Content;
using Android.Content.Res;
using Android.OS;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VolumeX.Audio;

namespace VolumeX.Android.Services;

/// <summary>
/// Keeps the app process, and with it the audio effect, alive while other apps play.
/// </summary>
/// <remarks>
/// The effect belongs to the process: when Android kills a background process, AudioFlinger drops its effects
/// and the sound silently returns to normal. A foreground service is the supported way to stay alive.
/// It holds no wake lock and does no work of its own; type "specialUse" because none of the predefined
/// types fits an app that processes, but does not play, audio (declared in AndroidManifest.xml).
/// The service stops itself as soon as the boost, the equalizer and the bass level are all switched off.
/// Its notification is required by Android but stays hidden, see <see cref="BoostNotifications"/>.
/// </remarks>
[Service(Name = "com.volumex.BoostForegroundService", Exported = false)]
public sealed class BoostForegroundService : Service
{
    public const string ActionStart = "com.volumex.action.START";
    public const string ActionStop = "com.volumex.action.STOP";

    private IAudioBoostService? _boost;
    private ILogger<BoostForegroundService>? _logger;
    private Handler? _handler;
    private int _lastStartId;
    private bool _isDestroyed;

    private static volatile bool _isRunning;

    /// <summary>
    /// The service is there and stays: false as soon as it decides to stop, so that switching the sound back on
    /// right then starts it again.
    /// </summary>
    public static bool IsRunning => _isRunning;

    public override IBinder? OnBind(Intent? intent)
    {
        return null;
    }

    public override void OnCreate()
    {
        base.OnCreate();
        _isRunning = true;

        var services = MainApplication.Services;
        _boost = services.GetRequiredService<IAudioBoostService>();
        _logger = services.GetRequiredService<ILogger<BoostForegroundService>>();
        _handler = new Handler(Looper.MainLooper!);
        _boost.StateChanged += OnBoostStateChanged;
        BoostNotifications.EnsureChannel(this);
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        _lastStartId = startId;
        var boost = _boost!;
        if (!TryStartForeground(boost.State))
        {
            _isRunning = false;
            StopSelfResult(startId);
            return StartCommandResult.NotSticky;
        }

        _isRunning = true;
        if (intent?.Action == ActionStop)
        {
            _logger!.LogInformation("Turn off requested from the notification.");
            _ = boost.DisableAllAsync();
        }
        else
        {
            // After the process was killed the system starts the service again, with no intent or with the last one:
            // the boost is then still to be restored. Otherwise there is nothing to restore.
            _ = RestoreAsync(boost);
        }

        return StartCommandResult.Sticky;
    }

    public override void OnConfigurationChanged(Configuration? newConfig)
    {
        base.OnConfigurationChanged(newConfig);

        // The language may have changed; the application has already switched the culture by now.
        BoostNotifications.EnsureChannel(this);
        var state = _boost!.State;
        if (state.IsAnyEnabled)
        {
            BoostNotifications.Update(this, state);
        }
    }

    public override void OnDestroy()
    {
        _isRunning = false;
        _isDestroyed = true;
        if (_boost is not null)
        {
            _boost.StateChanged -= OnBoostStateChanged;
        }

        base.OnDestroy();
    }

    private bool TryStartForeground(AudioBoostState state)
    {
        try
        {
            // The service type comes from the manifest.
            StartForeground(BoostNotifications.NotificationId, BoostNotifications.Build(this, state));
            return true;
        }
        catch (Exception exception)
        {
            // ForegroundServiceStartNotAllowedException: Android refused a start from the background.
            _logger!.LogWarning(exception, "Could not enter the foreground; the boost lasts only while the app process lives.");
            return false;
        }
    }

    private async Task RestoreAsync(IAudioBoostService boost)
    {
        try
        {
            await boost.RestoreAsync();
        }
        catch (Exception exception)
        {
            _logger!.LogError(exception, "Restoring the boost failed.");
        }

        _handler!.Post(FollowBoost);
    }

    private void OnBoostStateChanged(object? sender, AudioBoostState state)
    {
        _handler!.Post(FollowBoost);
    }

    /// <summary>
    /// Shows the current state in the notification, or stops the service when nothing is switched on any more.
    /// </summary>
    private void FollowBoost()
    {
        if (_isDestroyed)
        {
            return;
        }

        // First this, then the state: whatever is switched on from here on starts the service again.
        _isRunning = false;
        var state = _boost!.State;
        if (state.IsAnyEnabled)
        {
            _isRunning = true;
            BoostNotifications.Update(this, state);
            return;
        }

        // With the id a start that is already on its way keeps the service; a plain StopSelf would drop it, and
        // Android crashes an app whose foreground service never came up.
        StopForeground(StopForegroundFlags.Remove);
        StopSelfResult(_lastStartId);
    }
}
