using GameBoost.Core.Display;
using GameBoost.Core.Models;
using Xunit;

namespace GameBoost.Core.Tests;

public class GammaRampBuilderTests
{
    [Fact]
    public void NeutralSettings_ProduceIdentity()
    {
        var ramp = GammaRampBuilder.Build(new DisplaySettings());
        Assert.Equal(GammaRampBuilder.Identity(), ramp);
    }

    [Fact]
    public void Ramp_IsAlwaysMonotonic()
    {
        foreach (var g in new[] { 0.5, 1.0, 2.0, 3.0 })
        foreach (var b in new[] { -0.5, 0.0, 0.5 })
        foreach (var c in new[] { 0.5, 1.0, 2.0 })
        foreach (var s in new[] { 0.0, 0.5, 1.0 })
        {
            var ramp = GammaRampBuilder.Build(g, b, c, s);
            for (int i = 1; i < ramp.Length; i++)
                Assert.True(ramp[i] >= ramp[i - 1], $"g={g} b={b} c={c} s={s} i={i}");
        }
    }

    [Fact]
    public void HigherGamma_BrightensShadows_ButKeepsWhite()
    {
        var neutral = GammaRampBuilder.Identity();
        var bright = GammaRampBuilder.Build(1.5, 0, 1, 0);
        Assert.True(bright[30] > neutral[30]);
        Assert.Equal(0, bright[0]);
        Assert.Equal(65535, bright[255]);
    }

    [Fact]
    public void ShadowLift_AffectsDarksMoreThanHighlights()
    {
        var identity = GammaRampBuilder.Identity();
        var lifted = GammaRampBuilder.Build(1, 0, 1, 1.0);
        int darkGain = lifted[25] - identity[25];
        int brightGain = lifted[230] - identity[230];
        Assert.True(darkGain > 0);
        Assert.True(darkGain > brightGain * 5);
        Assert.Equal(65535, lifted[255]);
    }

    [Fact]
    public void DarkAreasPreset_StaysWithinDefaultWindowsRange()
    {
        // Windows por defecto rechaza curvas muy alejadas de la identidad; el preajuste debe ser seguro.
        var s = new DisplaySettings();
        s.ApplyDarkAreasPreset();
        var ramp = GammaRampBuilder.Build(s);
        Assert.True(GammaRampBuilder.MaxDeviationFromIdentity(ramp) < 0x8000);
    }
}
