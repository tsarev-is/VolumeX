using Android.Media.Audiofx;
using VolumeX.Audio;

namespace VolumeX.Android.Audio;

/// <summary>
/// What the <see cref="AudioEffect"/> wrappers have in common: control, switching on and off, and release.
/// </summary>
internal abstract class AndroidSoundEffect<TEffect> : ISoundEffect
    where TEffect : AudioEffect
{
    /// <summary>
    /// Audio session 0: the global output mix.
    /// </summary>
    protected const int GlobalOutputMix = 0;

    private volatile bool _hasLostControl;

    protected AndroidSoundEffect(TEffect effect)
    {
        Effect = effect;
        effect.ControlStatus += OnControlStatusChanged;
    }

    public abstract string Name { get; }

    public abstract IReadOnlyList<double> BandFrequencies { get; }

    /// <summary>
    /// False when another app took the effect over, the audio server dropped it or it was released. Control that
    /// came back does not count: the other app may have left its own settings in the shared effect.
    /// </summary>
    public bool HasControl
    {
        get
        {
            try
            {
                return !_hasLostControl && Effect.HasControl;
            }
            catch (Java.Lang.IllegalStateException)
            {
                return false;
            }
        }
    }

    protected TEffect Effect { get; }

    public abstract void SetGain(double decibels);

    public abstract void SetBandLevels(IReadOnlyList<double> decibels);

    public void SetEnabled(bool enabled)
    {
        var status = Effect.SetEnabled(enabled);
        if (status != AudioEffectStatus.Success)
        {
            throw new InvalidOperationException($"The audio server rejected {(enabled ? "enabling" : "disabling")} the effect: {status}.");
        }
    }

    public void Dispose()
    {
        Effect.ControlStatus -= OnControlStatusChanged;
        Effect.Release();
        Effect.Dispose();
    }

    private void OnControlStatusChanged(object? sender, AudioEffect.ControlStatusChangeEventArgs e)
    {
        if (!e.ControlGranted)
        {
            _hasLostControl = true;
        }
    }
}
