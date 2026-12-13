using Microsoft.Extensions.Logging.Abstractions;
using VolumeX.Audio;
using VolumeX.Settings;
using VolumeX.Tests.Fakes;

namespace VolumeX.Tests;

/// <summary>
/// Operations that overlap a gradual rise, and switches left over from an earlier process.
/// </summary>
public sealed class AudioBoostServiceConcurrencyTests
{
    private static readonly ApplicationSettings EverythingOn = new(
        GainPercent: 150, IsEnabled: true, IsWarningAcknowledged: true, IsEqualizerEnabled: true, EqualizerPresetId: "rock", IsBassEnabled: true, BassDecibels: 5);

    private FakeSoundEffectFactory _factory = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new FakeSoundEffectFactory();
    }

    [Test]
    public async Task Disable_DuringTheRise_StopsItAtOnce()
    {
        using var service = CreateService(new InMemorySettingsStore(new ApplicationSettings(GainPercent: 150)), rampStepMilliseconds: 20);

        var enabling = service.EnableAsync();
        await service.DisableAsync();
        await enabling;

        Assert.That(_factory.Last!.AppliedGains.Max(), Is.LessThan(2));
        Assert.That(_factory.Last.IsDisposed, Is.True);
        Assert.That(service.State.IsEnabled, Is.False);
    }

    [Test]
    public async Task DisableBoost_DuringTheRise_StillBringsTheToneInFully()
    {
        var settings = new InMemorySettingsStore(EverythingOn);
        using var service = CreateService(settings, rampStepMilliseconds: 5);

        var restoring = service.RestoreAsync();
        await service.DisableAsync();
        await restoring;

        Assert.That(_factory.Last!.Gain, Is.Zero);
        Assert.That(_factory.Last.BandLevels, Is.EqualTo(ToneCurve.Levels(EqualizerLayout.Ten.Frequencies, service.State.Tone)));
        Assert.That(service.State.Tone.Status, Is.EqualTo(AudioBoostStatus.Active));
        Assert.That(settings.Settings.IsEnabled, Is.False);
        Assert.That(settings.Settings.IsBassEnabled, Is.True);
    }

    [Test]
    public async Task Restore_QueuedBehindDisable_LeavesTheBoostOff()
    {
        var settings = new InMemorySettingsStore(new ApplicationSettings(GainPercent: 110));
        using var service = CreateService(settings, rampStepMilliseconds: 5);
        await service.EnableAsync();

        var rising = service.SetGainAsync(150);
        var disabling = service.DisableAsync();
        var restoring = service.RestoreAsync();
        await Task.WhenAll(rising, disabling, restoring);

        Assert.That(service.State.IsEnabled, Is.False);
        Assert.That(settings.Settings.IsEnabled, Is.False);
        Assert.That(_factory.Created, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Restore_WhileTheEffectIsUnavailable_KeepsTheSwitchesAndRetries()
    {
        var settings = new InMemorySettingsStore(EverythingOn);
        using var service = CreateService(settings);
        _factory.Exception = new EffectUnavailableException("Audio server is restarting.");

        await service.RestoreAsync();

        Assert.That(service.State.Status, Is.EqualTo(AudioBoostStatus.Error));
        Assert.That(service.State.IsEnabled, Is.True);
        Assert.That(settings.Settings, Is.EqualTo(EverythingOn));

        _factory.Exception = null;
        await service.VerifyAsync();

        Assert.That(service.State.Status, Is.EqualTo(AudioBoostStatus.Active));
        Assert.That(service.State.Tone.Status, Is.EqualTo(AudioBoostStatus.Active));
    }

    [Test]
    public async Task Toggle_InAFreshProcess_BringsBackTheToneToo()
    {
        var settings = new InMemorySettingsStore(EverythingOn with { IsEnabled = false });
        using var service = CreateService(settings);

        await service.ToggleAsync();

        Assert.That(service.State.Status, Is.EqualTo(AudioBoostStatus.Active));
        Assert.That(service.State.Tone.IsEqualizerEnabled, Is.True);
        Assert.That(service.State.Tone.IsBassEnabled, Is.True);
        Assert.That(settings.Settings, Is.EqualTo(EverythingOn));
    }

    [Test]
    public async Task Toggle_InAFreshProcess_SwitchesOnWhatWasOn()
    {
        using var service = CreateService(new InMemorySettingsStore(EverythingOn));

        await service.ToggleAsync();

        Assert.That(service.State.IsEnabled, Is.True);
    }

    [Test]
    public async Task Toggle_TwiceInARow_EndsOff()
    {
        using var service = CreateService(new InMemorySettingsStore(new ApplicationSettings(GainPercent: 150)), rampStepMilliseconds: 5);

        await Task.WhenAll(service.ToggleAsync(), service.ToggleAsync());

        Assert.That(service.State.IsEnabled, Is.False);
        Assert.That(_factory.Last!.IsDisposed, Is.True);
    }

    [Test]
    public async Task LevelOnlyEffectAfterARecovery_KeepsTheSavedToneSwitches()
    {
        var settings = new InMemorySettingsStore(EverythingOn);
        using var service = CreateService(settings);
        await service.RestoreAsync();
        _factory.Last!.HasControl = false;
        _factory.Configure = effect => effect.BandFrequencies = [];

        await service.VerifyAsync();
        await service.SetGainAsync(120);

        Assert.That(service.State.Status, Is.EqualTo(AudioBoostStatus.Active));
        Assert.That(service.State.Tone.Status, Is.EqualTo(AudioBoostStatus.Unsupported));
        Assert.That(settings.Settings.IsEqualizerEnabled, Is.True);
        Assert.That(settings.Settings.IsBassEnabled, Is.True);
    }

    [Test]
    public async Task LevelOnlyEffectAfterARecovery_WithOnlyTheToneOn_RetriesUntilBandsAreBack()
    {
        using var service = CreateService(new InMemorySettingsStore(EverythingOn with { IsEnabled = false }));
        await service.RestoreAsync();
        _factory.Last!.HasControl = false;
        _factory.Configure = effect => effect.BandFrequencies = [];

        await service.VerifyAsync();
        Assert.That(service.State.Tone.Status, Is.EqualTo(AudioBoostStatus.Error));
        Assert.That(service.State.Tone.IsEnabled, Is.True);

        _factory.Configure = null;
        await service.VerifyAsync();
        Assert.That(service.State.Tone.Status, Is.EqualTo(AudioBoostStatus.Active));
    }

    [Test]
    public async Task DisableAll_InAFreshProcess_ForgetsTheSavedSwitches()
    {
        var settings = new InMemorySettingsStore(EverythingOn);
        using var service = CreateService(settings);

        await service.DisableAllAsync();

        Assert.That(settings.Settings, Is.EqualTo(EverythingOn with { IsEnabled = false, IsEqualizerEnabled = false, IsBassEnabled = false }));
    }

    [Test]
    public async Task Dispose_WithAQueuedOperation_LeavesNoEffectAttached()
    {
        var service = CreateService(new InMemorySettingsStore(new ApplicationSettings(GainPercent: 150)), rampStepMilliseconds: 20);
        var enabling = service.EnableAsync();
        var queued = service.SetBassEnabledAsync(true);

        service.Dispose();

        await enabling;
        Assert.That(async () => await queued, Throws.InstanceOf<ObjectDisposedException>());
        Assert.That(_factory.Created.Select(effect => effect.IsDisposed), Is.All.True);
    }

    private AudioBoostService CreateService(ISettingsStore settings, int rampStepMilliseconds = 0)
    {
        var options = new AudioBoostServiceOptions { RampStepDelay = TimeSpan.FromMilliseconds(rampStepMilliseconds), HealthCheckInterval = null };
        return new AudioBoostService(_factory, settings, options, TimeProvider.System, NullLogger<AudioBoostService>.Instance);
    }
}
