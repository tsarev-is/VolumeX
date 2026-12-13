using System.Globalization;
using Android.App;
using Android.Content;
using Android.Graphics.Drawables;
using VolumeX.Audio;

namespace VolumeX.Android.Services;

/// <summary>
/// The notification Android requires for the foreground service, with a button that turns everything off.
/// </summary>
/// <remarks>
/// The app does not hold POST_NOTIFICATIONS, so on Android 13+ the notification never reaches the shade: the
/// service shows up only under "Active apps" in quick settings. On Android 12 it sits silently in the shade with an
/// icon in the status bar: Android raises a foreground service's channel to at least low importance.
/// </remarks>
internal static class BoostNotifications
{
    public const int NotificationId = 1;

    private const string ChannelId = "service";

    private const int TurnOffRequestCode = 1;

    /// <summary>
    /// Creates the channel; on later calls renames it, which keeps it in the current language.
    /// </summary>
    public static void EnsureChannel(Context context)
    {
        var manager = NotificationManager.FromContext(context);
        if (manager is null)
        {
            return;
        }

        var channel = new NotificationChannel(ChannelId, context.GetString(Resource.String.notification_channel_name), NotificationImportance.Low)
        {
            Description = context.GetString(Resource.String.notification_channel_description),
        };
        channel.SetShowBadge(false);
        channel.SetSound(null, null);
        manager.CreateNotificationChannel(channel);
    }

    public static Notification Build(Context context, AudioBoostState state)
    {
        var turnOff = PendingIntent.GetService(
            context,
            TurnOffRequestCode,
            new Intent(context, typeof(BoostForegroundService)).SetAction(BoostForegroundService.ActionStop),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var (title, text) = Describe(context, state);

        var icon = Icon.CreateWithResource(context, Resource.Drawable.ic_notification);
        var builder = new Notification.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_notification)!
            .SetContentTitle(title)!
            .SetContentText(text)!
            .SetContentIntent(MainActivity.CreatePendingIntent(context))!
            .SetOngoing(true)!
            .SetOnlyAlertOnce(true)!
            .SetShowWhen(false)!
            .SetCategory(Notification.CategoryService)!
            .AddAction(new Notification.Action.Builder(icon, context.GetString(Resource.String.notification_turn_off), turnOff).Build())!
            .SetForegroundServiceBehavior((int)NotificationForegroundService.Immediate)!;

        return builder.Build()!;
    }

    private static (string Title, string Text) Describe(Context context, AudioBoostState state)
    {
        if (state.IsEnabled && state.Status == AudioBoostStatus.Error)
        {
            return (context.GetString(Resource.String.notification_boost_error),
                state.Message ?? context.GetString(Resource.String.notification_recovering));
        }

        if (state.Tone.IsEnabled && state.Tone.Status == AudioBoostStatus.Error)
        {
            return (context.GetString(Resource.String.notification_tone_error),
                state.Tone.Message ?? context.GetString(Resource.String.notification_recovering));
        }

        var culture = CultureInfo.CurrentCulture;
        var parts = new List<string>();
        if (state.Status == AudioBoostStatus.Active)
        {
            parts.Add(context.GetString(Resource.String.notification_boost,
                new Java.Lang.String(state.GainPercent.ToString("0", culture)),
                new Java.Lang.String(state.GainDecibels.ToString("0.0", culture))));
        }

        if (state.Tone.Status == AudioBoostStatus.Active && state.Tone.IsBassEnabled)
        {
            parts.Add(context.GetString(Resource.String.notification_bass,
                new Java.Lang.String(state.Tone.BassDecibels.ToString("+0.#;−0.#;0", culture))));
        }

        if (state.Tone.Status == AudioBoostStatus.Active && state.Tone.IsEqualizerEnabled)
        {
            parts.Add(context.GetString(Resource.String.notification_equalizer, new Java.Lang.String(state.Tone.EqualizerPresetName)));
        }

        return parts.Count == 0
            ? ("VolumeX", context.GetString(Resource.String.notification_connecting))
            : (string.Join(" · ", parts), context.GetString(Resource.String.notification_processing));
    }

    public static void Update(Context context, AudioBoostState state)
    {
        NotificationManager.FromContext(context)?.Notify(NotificationId, Build(context, state));
    }
}
