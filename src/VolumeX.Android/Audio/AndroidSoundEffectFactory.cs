using Android.Content;
using Android.Media.Audiofx;
using Microsoft.Extensions.Logging;
using VolumeX.Audio;

namespace VolumeX.Android.Audio;

/// <summary>
/// Puts DynamicsProcessing on the global output mix, falling back to LoudnessEnhancer for the volume alone.
/// </summary>
internal sealed class AndroidSoundEffectFactory : ISoundEffectFactory
{
    private readonly Context _context;
    private readonly ILogger<AndroidSoundEffectFactory> _logger;

    public AndroidSoundEffectFactory(Context context, ILogger<AndroidSoundEffectFactory> logger)
    {
        _context = context;
        _logger = logger;
    }

    public ISoundEffect Create()
    {
        var failures = new List<string>();
        var isControlledElsewhere = false;

        foreach (var (name, type, create) in Candidates())
        {
            ISoundEffect effect;
            try
            {
                effect = create();
            }
            catch (Java.Lang.Exception exception)
            {
                // UnsupportedOperationException: the effect takes no parameters from this app, because another one with
                // a higher priority holds it, or there is no such effect; RuntimeException: the global session was refused.
                _logger.LogWarning(exception, $"{name} on the global output is unavailable.");
                isControlledElsewhere |= exception is Java.Lang.UnsupportedOperationException && IsPresent(type);
                failures.Add($"{name}: {exception.Message}");
                continue;
            }

            if (effect.HasControl)
            {
                _logger.LogInformation($"{name} created on the global output (session 0).");
                return effect;
            }

            _logger.LogWarning($"{name} on the global output is controlled by another app.");
            isControlledElsewhere = true;
            effect.Dispose();
        }

        if (isControlledElsewhere)
        {
            throw new InvalidOperationException(_context.GetString(Resource.String.effect_controlled_elsewhere));
        }

        throw new EffectUnavailableException(_context.GetString(Resource.String.effect_unavailable, new Java.Lang.String(string.Join("; ", failures))));
    }

    private static IEnumerable<(string Name, Java.Util.UUID? Type, Func<ISoundEffect> Create)> Candidates()
    {
        yield return ("Dynamics Processing", AudioEffect.EffectTypeDynamicsProcessing, () => new DynamicsProcessingEffect());
        yield return ("Loudness Enhancer", AudioEffect.EffectTypeLoudnessEnhancer, () => new LoudnessEnhancerEffect());
    }

    private static bool IsPresent(Java.Util.UUID? type)
    {
        return AudioEffect.QueryEffects()?.Any(descriptor => descriptor.Type?.Equals(type) == true) == true;
    }
}
