using VolumeX.Audio;

namespace VolumeX.Tests.Fakes;

/// <summary>
/// A service whose every operation fails, to check the view model survives it.
/// </summary>
internal sealed class ThrowingAudioBoostService : IAudioBoostService
{
    private readonly Exception _exception;

    public ThrowingAudioBoostService(Exception exception)
    {
        _exception = exception;
    }

    public AudioBoostState State { get; } = new(AudioBoostStatus.Disabled, false, 120);

    public event EventHandler<AudioBoostState>? StateChanged
    {
        add { }
        remove { }
    }

    public Task EnableAsync()
    {
        return Task.FromException(_exception);
    }

    public Task DisableAsync()
    {
        return Task.FromException(_exception);
    }

    public Task ToggleAsync()
    {
        return Task.FromException(_exception);
    }

    public Task SetGainAsync(double percentage)
    {
        return Task.FromException(_exception);
    }

    public Task SetEqualizerEnabledAsync(bool enabled)
    {
        return Task.FromException(_exception);
    }

    public Task SetEqualizerPresetAsync(string presetId)
    {
        return Task.FromException(_exception);
    }

    public Task SetEqualizerGainsAsync(IReadOnlyList<double> gainsDecibels)
    {
        return Task.FromException(_exception);
    }

    public Task SetEqualizerBandCountAsync(int bandCount)
    {
        return Task.FromException(_exception);
    }

    public Task SetBassEnabledAsync(bool enabled)
    {
        return Task.FromException(_exception);
    }

    public Task SetBassAsync(double decibels)
    {
        return Task.FromException(_exception);
    }

    public Task DisableAllAsync()
    {
        return Task.FromException(_exception);
    }

    public Task RestoreAsync()
    {
        return Task.FromException(_exception);
    }

    public void Dispose()
    {
    }
}
