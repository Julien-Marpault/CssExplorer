using System.Windows.Media;
using CssExplorer.Parsing;
using FluentAssertions;
using Xunit;

namespace CssExplorer.Tests;

public sealed class CssColorParserTests
{
    // 2A — Hex

    [Fact]
    public void TryParse_Hex6_ReturnsColor()
    {
        bool result = CssColorParser.TryParse("#4267b2", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(66, 103, 178));
    }

    [Fact]
    public void TryParse_Hex3_ReturnsColor()
    {
        bool result = CssColorParser.TryParse("#f00", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(255, 0, 0));
    }

    [Fact]
    public void TryParse_Hex8_ReturnsColorWithAlpha()
    {
        bool result = CssColorParser.TryParse("#4267b2cc", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(204, 66, 103, 178));
    }

    [Fact]
    public void TryParse_Hex4_ReturnsColorWithAlpha()
    {
        bool result = CssColorParser.TryParse("#f00a", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(170, 255, 0, 0));
    }

    [Fact]
    public void TryParse_HexCaseInsensitive()
    {
        bool result = CssColorParser.TryParse("#FF0000", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(255, 0, 0));
    }

    // 2B — Named colors

    [Fact]
    public void TryParse_NamedColor()
    {
        bool result = CssColorParser.TryParse("red", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(255, 0, 0));
    }

    [Fact]
    public void TryParse_NamedColorCaseInsensitive()
    {
        bool result = CssColorParser.TryParse("RebeccaPurple", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(102, 51, 153));
    }

    [Fact]
    public void TryParse_Transparent()
    {
        bool result = CssColorParser.TryParse("transparent", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(0, 0, 0, 0));
    }

    // 2C — rgb() / rgba()

    [Fact]
    public void TryParse_RgbModern()
    {
        bool result = CssColorParser.TryParse("rgb(66 103 178)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(66, 103, 178));
    }

    [Fact]
    public void TryParse_RgbLegacy()
    {
        bool result = CssColorParser.TryParse("rgb(66, 103, 178)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(66, 103, 178));
    }

    [Fact]
    public void TryParse_RgbWithAlpha()
    {
        bool result = CssColorParser.TryParse("rgb(66 103 178 / 0.5)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(128, 66, 103, 178));
    }

    [Fact]
    public void TryParse_RgbaLegacy()
    {
        bool result = CssColorParser.TryParse("rgba(66, 103, 178, 0.5)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(128, 66, 103, 178));
    }

    [Fact]
    public void TryParse_RgbPercent()
    {
        bool result = CssColorParser.TryParse("rgb(100% 0% 0%)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(255, 0, 0));
    }

    // 2D — hsl() / hsla()

    [Fact]
    public void TryParse_HslModern()
    {
        bool result = CssColorParser.TryParse("hsl(0 100% 50%)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(255, 0, 0));
    }

    [Fact]
    public void TryParse_HslWithDeg()
    {
        bool result = CssColorParser.TryParse("hsl(120deg 100% 50%)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(0, 255, 0));
    }

    [Fact]
    public void TryParse_HslWithAlpha()
    {
        bool result = CssColorParser.TryParse("hsl(240 100% 50% / 0.5)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(128, 0, 0, 255));
    }

    [Fact]
    public void TryParse_HslaLegacy()
    {
        bool result = CssColorParser.TryParse("hsla(0, 100%, 50%, 0.8)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(204, 255, 0, 0));
    }

    // 2E — hwb()

    [Fact]
    public void TryParse_Hwb()
    {
        bool result = CssColorParser.TryParse("hwb(0 0% 0%)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(255, 0, 0));
    }

    [Fact]
    public void TryParse_HwbWithAlpha()
    {
        bool result = CssColorParser.TryParse("hwb(120 0% 0% / 0.5)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(128, 0, 255, 0));
    }

    [Fact]
    public void TryParse_HwbWithWhitenessBlackness()
    {
        bool result = CssColorParser.TryParse("hwb(0 50% 50%)", out Color color);

        result.Should().BeTrue();
        color.R.Should().Be(128);
        color.G.Should().Be(128);
        color.B.Should().Be(128);
    }

    // 2F — lab()

    [Fact]
    public void TryParse_Lab()
    {
        bool result = CssColorParser.TryParse("lab(50% 0 0)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeCloseTo(119, 2);
        color.G.Should().BeCloseTo(119, 2);
        color.B.Should().BeCloseTo(119, 2);
    }

    [Fact]
    public void TryParse_LabWithAlpha()
    {
        bool result = CssColorParser.TryParse("lab(50% 0 0 / 0.5)", out Color color);

        result.Should().BeTrue();
        color.A.Should().BeCloseTo(128, 1);
    }

    // 2G — lch()

    [Fact]
    public void TryParse_Lch()
    {
        bool result = CssColorParser.TryParse("lch(50% 0 0)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeCloseTo(119, 2);
        color.G.Should().BeCloseTo(119, 2);
        color.B.Should().BeCloseTo(119, 2);
    }

    [Fact]
    public void TryParse_LchWithChromaAndHue()
    {
        bool result = CssColorParser.TryParse("lch(50% 100 30)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeGreaterThan(150);
    }

    // 2H — oklab()

    [Fact]
    public void TryParse_Oklab()
    {
        bool result = CssColorParser.TryParse("oklab(0.5 0 0)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeCloseTo(99, 5);
        color.G.Should().BeCloseTo(99, 5);
        color.B.Should().BeCloseTo(99, 5);
    }

    [Fact]
    public void TryParse_OklabWithAlpha()
    {
        bool result = CssColorParser.TryParse("oklab(0.5 0 0 / 0.5)", out Color color);

        result.Should().BeTrue();
        color.A.Should().BeCloseTo(128, 1);
    }

    // 2I — oklch()

    [Fact]
    public void TryParse_Oklch()
    {
        bool result = CssColorParser.TryParse("oklch(0.5 0 0)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeCloseTo(99, 5);
        color.G.Should().BeCloseTo(99, 5);
        color.B.Should().BeCloseTo(99, 5);
    }

    [Fact]
    public void TryParse_OklchWithChromaHue()
    {
        bool result = CssColorParser.TryParse("oklch(0.628 0.258 29.23)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeGreaterThan(200);
        color.G.Should().BeLessThan(50);
    }

    [Fact]
    public void TryParse_OklchPercent()
    {
        bool result = CssColorParser.TryParse("oklch(50% 50% 180)", out Color color);

        result.Should().BeTrue();
        color.G.Should().BeGreaterThan(color.R);
    }

    // 2J — color()

    [Fact]
    public void TryParse_ColorSrgb()
    {
        bool result = CssColorParser.TryParse("color(srgb 1 0 0)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromRgb(255, 0, 0));
    }

    [Fact]
    public void TryParse_ColorDisplayP3()
    {
        bool result = CssColorParser.TryParse("color(display-p3 1 0 0)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeGreaterThan(200);
    }

    [Fact]
    public void TryParse_ColorWithAlpha()
    {
        bool result = CssColorParser.TryParse("color(srgb 1 0 0 / 0.5)", out Color color);

        result.Should().BeTrue();
        color.Should().Be(Color.FromArgb(128, 255, 0, 0));
    }

    // 2K — color-mix()

    [Fact]
    public void TryParse_ColorMixSrgb()
    {
        bool result = CssColorParser.TryParse("color-mix(in srgb, red 50%, blue 50%)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeCloseTo(128, 2);
        color.G.Should().Be(0);
        color.B.Should().BeCloseTo(128, 2);
    }

    [Fact]
    public void TryParse_ColorMixDefaultPercent()
    {
        bool result = CssColorParser.TryParse("color-mix(in srgb, red, blue)", out Color color);

        result.Should().BeTrue();
        color.R.Should().BeCloseTo(128, 2);
        color.G.Should().Be(0);
        color.B.Should().BeCloseTo(128, 2);
    }

    // 2L — Rejets

    [Fact]
    public void TryParse_NonColorValue_ReturnsFalse()
    {
        CssColorParser.TryParse("8px", out _).Should().BeFalse();
    }

    [Fact]
    public void TryParse_EmptyString_ReturnsFalse()
    {
        CssColorParser.TryParse("", out _).Should().BeFalse();
    }

    [Fact]
    public void TryParse_CurrentColor_ReturnsFalse()
    {
        CssColorParser.TryParse("currentColor", out _).Should().BeFalse();
    }

    [Fact]
    public void TryParse_LightDark_ReturnsFalse()
    {
        CssColorParser.TryParse("light-dark(white, black)", out _).Should().BeFalse();
    }

    [Fact]
    public void TryParse_Inherit_ReturnsFalse()
    {
        CssColorParser.TryParse("inherit", out _).Should().BeFalse();
    }
}
