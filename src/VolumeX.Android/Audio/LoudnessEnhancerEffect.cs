using Android.Media.Audiofx;
using VolumeX.Audio;

namespace VolumeX.Android.Audio;

/// <summary>
/// LoudnessEnhancer on the global output mix, the fallback for devices without DynamicsProcessing: it changes
/// only the level, so the equalizer and the bass level are unavailable with it.
/// </summary>
/// <remarks>
/// It is a compressor, not a plain gain: quiet input gets the full target gain, loud input is pulled down
/// toward a knee that drops as the gain grows, so loud music gains less than with DynamicsProcessing.
/// </remarks>
internal sealed class LoudnessEnhancerEffect : AndroidSoundEffect<LoudnessEnhancer>
{
    public LoudnessEnhancerEffect()
        : base(new LoudnessEnhancer(GlobalOutputMix))
    {
        // Without control the audio server refuses every parameter; the factory reports who is in the way.
        if (HasControl)
        {
            Effect.SetTargetGain(0);
        }
    }

    public override string Name => "Loudness Enhancer";

    public override IReadOnlyList<double> BandFrequencies => [];

    public override void SetGain(double decibels)
    {
        Effect.SetTargetGain(GainCalculator.DecibelsToMillibels(decibels));
    }

    public override void SetBandLevels(IReadOnlyList<double> decibels)
    {
        throw new NotSupportedException("LoudnessEnhancer changes only the level.");
    }
}
