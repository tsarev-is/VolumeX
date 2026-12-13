namespace VolumeX.Audio;

/// <summary>
/// Changes every app's sound: gain on top of the system media volume, an equalizer and a bass level,
/// each switched on and off on its own.
/// </summary>
public interface IAudioBoostService : IDisposable
{
    /// <summary>
    /// Current state; never claims Active unless the platform accepted and handed over the effect.
    /// </summary>
    AudioBoostState State { get; }

    /// <summary>
    /// Raised after every state change, possibly on a background thread.
    /// </summary>
    event EventHandler<AudioBoostState>? StateChanged;

    /// <summary>
    /// Switches the volume boost on: attaches the gain effect and ramps up to the selected gain.
    /// </summary>
    Task EnableAsync();

    /// <summary>
    /// Switches the volume boost off, cutting short a gradual rise; the equalizer and the bass level keep working.
    /// The system volume is not touched.
    /// </summary>
    Task DisableAsync();

    /// <summary>
    /// Switches the volume boost over. Switching it on in a fresh process also brings back the equalizer and the
    /// bass level the user left on.
    /// </summary>
    Task ToggleAsync();

    /// <summary>
    /// Selects the volume percentage; it is clamped and snapped to the slider steps.
    /// </summary>
    Task SetGainAsync(double percentage);

    /// <summary>
    /// Switches the equalizer on or off; the volume boost and the bass level are not affected.
    /// </summary>
    Task SetEqualizerEnabledAsync(bool enabled);

    /// <summary>
    /// Selects an equalizer preset or, with <see cref="EqualizerPresets.CustomId"/>, the user's own curve;
    /// unknown identifiers select the default preset.
    /// </summary>
    Task SetEqualizerPresetAsync(string presetId);

    /// <summary>
    /// Sets the user's own equalizer curve, a gain for every reference frequency, and selects it.
    /// </summary>
    Task SetEqualizerGainsAsync(IReadOnlyList<double> gainsDecibels);

    /// <summary>
    /// Selects 5, 7 or 10 band sliders; the current curve is carried over to the new bands.
    /// </summary>
    Task SetEqualizerBandCountAsync(int bandCount);

    /// <summary>
    /// Switches the bass level on or off; the volume boost and the equalizer are not affected.
    /// </summary>
    Task SetBassEnabledAsync(bool enabled);

    /// <summary>
    /// Selects the bass level in decibels, negative to cut the bass; it is clamped and snapped to the slider steps.
    /// </summary>
    Task SetBassAsync(double decibels);

    /// <summary>
    /// Switches everything off and releases every effect.
    /// </summary>
    Task DisableAllAsync();

    /// <summary>
    /// Re-applies the saved preferences: switches on whatever the user left switched on, and keeps trying when the
    /// effect is not available at the moment.
    /// </summary>
    Task RestoreAsync();
}
