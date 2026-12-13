using Android.Content;
using Microsoft.Extensions.Logging;
using VolumeX.Audio;

namespace VolumeX.Android.Services;

/// <summary>
/// Starts <see cref="BoostForegroundService"/> when anything is switched on; the service stops itself.
/// </summary>
internal sealed class BoostServiceLauncher
{
    private readonly Context _context;
    private readonly IAudioBoostService _boost;
    private readonly ILogger<BoostServiceLauncher> _logger;

    public BoostServiceLauncher(Context context, IAudioBoostService boost, ILogger<BoostServiceLauncher> logger)
    {
        _context = context;
        _boost = boost;
        _logger = logger;
        boost.StateChanged += (_, _) => EnsureRunning();
    }

    /// <summary>
    /// Starts the service if it is needed and not there yet; false when Android refuses, which it may do while the
    /// app is in the background.
    /// </summary>
    public bool EnsureRunning()
    {
        if (!_boost.State.IsAnyEnabled || BoostForegroundService.IsRunning)
        {
            return true;
        }

        try
        {
            var intent = new Intent(_context, typeof(BoostForegroundService)).SetAction(BoostForegroundService.ActionStart);
            _context.StartForegroundService(intent);
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Starting the foreground service failed; the boost lasts only while the app process lives.");
            return false;
        }
    }
}
