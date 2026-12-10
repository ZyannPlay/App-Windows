using System.Text.Json;
using GameBoost.Core.Display;
using GameBoost.Core.Models;
using GameBoost.Core.Optimization;
using GameBoost.Core.Services;
using Xunit;

namespace GameBoost.Core.Tests;

public class VibranceMathTests
{
    [Theory]
    [InlineData(50, 0)]
    [InlineData(100, 63)]
    [InlineData(75, 32)]
    [InlineData(10, 0)]
    public void PercentToLevel(int percent, int expected) =>
        Assert.Equal(expected, VibranceMath.PercentToLevel(percent, 0, 63));

    [Fact]
    public void RoundTrip()
    {
        for (int p = 50; p <= 100; p++)
            Assert.InRange(VibranceMath.LevelToPercent(VibranceMath.PercentToLevel(p, 0, 63), 0, 63), p - 1, p + 1);
    }
}

public class PowerPlanTests
{
    [Theory]
    [InlineData("Power Scheme GUID: 381b4222-f694-41f0-9685-ff5bb260df2e  (Balanced)")]
    [InlineData("GUID del esquema de energía: 381B4222-F694-41F0-9685-FF5BB260DF2E  (Equilibrado)")]
    public void ParsesGuidInAnyLanguage(string output) =>
        Assert.Equal(PowerPlan.Balanced, PowerPlan.ParseGuid(output));

    [Fact]
    public void ReturnsNullWithoutGuid() => Assert.Null(PowerPlan.ParseGuid("Error"));
}

public class GameProfileTests
{
    [Theory]
    [InlineData(@"C:\Games\Foo\foo.exe", "", "foo")]
    [InlineData(@"C:\Games\Foo\launcher.exe", "FooGame.exe", "FooGame")]
    [InlineData("steam://rungameid/730", "", "")]
    [InlineData("steam://rungameid/730", "cs2", "cs2")]
    public void EffectiveProcessName(string exe, string watch, string expected)
    {
        var p = new GameProfile { ExecutablePath = exe, WatchProcessName = watch };
        Assert.Equal(expected, p.EffectiveProcessName);
    }

    [Fact]
    public void RegistryKeySplit()
    {
        var (path, name) = RegistryTweaks.Split(@"HKCU\System\GameConfigStore|GameDVR_Enabled");
        Assert.Equal(@"System\GameConfigStore", path);
        Assert.Equal("GameDVR_Enabled", name);
    }
}

public class PersistenceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "gb-tests-" + Guid.NewGuid().ToString("N"));

    public PersistenceTests() => AppPaths.OverrideDataDir(_dir);

    public void Dispose()
    {
        AppPaths.OverrideDataDir(null);
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    [Fact]
    public void SettingsRoundTrip()
    {
        var s = new AppSettings();
        var p = new GameProfile { Name = "Test", ExecutablePath = @"C:\x\game.exe" };
        p.Display.Enabled = true;
        p.Display.Gamma = 1.6;
        p.Optimization.PowerPlan = PowerPlanMode.UltimatePerformance;
        s.Profiles.Add(p);
        SettingsStore.Save(s);

        var loaded = SettingsStore.Load();
        var lp = Assert.Single(loaded.Profiles);
        Assert.Equal("Test", lp.Name);
        Assert.Equal(1.6, lp.Display.Gamma);
        Assert.True(lp.Display.Enabled);
        Assert.Equal(PowerPlanMode.UltimatePerformance, lp.Optimization.PowerPlan);
        Assert.Contains("UltimatePerformance", File.ReadAllText(AppPaths.SettingsFile));
    }

    [Fact]
    public void CorruptSettings_FallBackToDefaults()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(AppPaths.SettingsFile, "{ esto no es json");
        var loaded = SettingsStore.Load();
        Assert.Empty(loaded.Profiles);
    }

    [Fact]
    public void PendingRestore_PersistsAndClears()
    {
        var b = StateBackup.LoadOrCreate();
        b.State.OriginalPowerScheme = PowerPlan.Balanced;
        b.State.RegistryValues = new() { ["HKCU\\A|B"] = null };
        b.Save();
        Assert.True(File.Exists(AppPaths.PendingRestoreFile));

        var reloaded = StateBackup.LoadOrCreate();
        Assert.Equal(PowerPlan.Balanced, reloaded.State.OriginalPowerScheme);
        Assert.True(reloaded.State.RegistryValues!.ContainsKey("HKCU\\A|B"));

        reloaded.State.OriginalPowerScheme = null;
        reloaded.State.RegistryValues = null;
        reloaded.Save();
        Assert.False(File.Exists(AppPaths.PendingRestoreFile));
    }
}
