using CssExplorer.Parsing;
using FluentAssertions;
using Xunit;

namespace CssExplorer.Tests;

public sealed class CssNumericTokenTests
{
    // 11.1 — Parsing and base properties

    [Fact]
    public void Parse_PlainNumber_ReturnsValue()
    {
        CssNumericToken token = CssNumericToken.Parse("42.5");

        token.Value.Should().Be(42.5);
        token.Unit.Should().Be(CssUnit.None);
        token.IsPercent.Should().BeFalse();
    }

    [Fact]
    public void Parse_Percentage_SetsIsPercent()
    {
        CssNumericToken token = CssNumericToken.Parse("75%");

        token.Value.Should().Be(75);
        token.Unit.Should().Be(CssUnit.Percent);
        token.IsPercent.Should().BeTrue();
    }

    [Fact]
    public void Parse_DegUnit_SetsUnit()
    {
        CssNumericToken token = CssNumericToken.Parse("180deg");

        token.Value.Should().Be(180);
        token.Unit.Should().Be(CssUnit.Deg);
    }

    [Fact]
    public void Parse_RadUnit_SetsUnit()
    {
        CssNumericToken token = CssNumericToken.Parse("3.14rad");

        token.Value.Should().Be(3.14);
        token.Unit.Should().Be(CssUnit.Rad);
    }

    [Fact]
    public void Parse_TurnUnit_SetsUnit()
    {
        CssNumericToken token = CssNumericToken.Parse("0.5turn");

        token.Value.Should().Be(0.5);
        token.Unit.Should().Be(CssUnit.Turn);
    }

    [Fact]
    public void Parse_GradUnit_SetsUnit()
    {
        CssNumericToken token = CssNumericToken.Parse("200grad");

        token.Value.Should().Be(200);
        token.Unit.Should().Be(CssUnit.Grad);
    }

    [Fact]
    public void Parse_InvalidToken_ReturnsZero()
    {
        CssNumericToken token = CssNumericToken.Parse("abc");

        token.Value.Should().Be(0);
        token.Unit.Should().Be(CssUnit.None);
    }

    [Fact]
    public void ParseAll_CommaSeparated_SplitsCorrectly()
    {
        CssNumericToken[] tokens = CssNumericToken.ParseAll("255, 128, 0");

        tokens.Should().HaveCount(3);
        tokens[0].Value.Should().Be(255);
        tokens[1].Value.Should().Be(128);
        tokens[2].Value.Should().Be(0);
    }

    [Fact]
    public void ParseAll_SpaceSeparated_SplitsCorrectly()
    {
        CssNumericToken[] tokens = CssNumericToken.ParseAll("50% 30% 10%");

        tokens.Should().HaveCount(3);
        tokens[0].Value.Should().Be(50);
        tokens[0].IsPercent.Should().BeTrue();
        tokens[1].Value.Should().Be(30);
        tokens[2].Value.Should().Be(10);
    }

    [Fact]
    public void ParseAll_InvalidToken_ReturnsEmpty()
    {
        CssNumericToken[] tokens = CssNumericToken.ParseAll("255 abc 0");

        tokens.Should().BeEmpty();
    }

    // 11.2 — Conversion methods

    [Fact]
    public void ToByte_DirectValue_ClampsByte()
    {
        CssNumericToken token = CssNumericToken.Parse("128");

        token.ToByte().Should().Be(128);
    }

    [Fact]
    public void ToByte_Percentage_ScalesTo255()
    {
        CssNumericToken token = CssNumericToken.Parse("50%");

        token.ToByte().Should().Be(128);
    }

    [Fact]
    public void ToByte_Over255_Clamps()
    {
        CssNumericToken token = CssNumericToken.Parse("300");

        token.ToByte().Should().Be(255);
    }

    [Fact]
    public void ToAngle_Radians_ConvertsToDegrees()
    {
        CssNumericToken token = CssNumericToken.Parse("3.141592653589793rad");

        token.ToAngle().Should().BeApproximately(180.0, 0.001);
    }

    [Fact]
    public void ToAngle_Turns_ConvertsToDegrees()
    {
        CssNumericToken token = CssNumericToken.Parse("0.5turn");

        token.ToAngle().Should().Be(180.0);
    }

    [Fact]
    public void ToAngle_Gradians_ConvertsToDegrees()
    {
        CssNumericToken token = CssNumericToken.Parse("200grad");

        token.ToAngle().Should().Be(180.0);
    }

    [Fact]
    public void ToAngle_Degrees_Passthrough()
    {
        CssNumericToken token = CssNumericToken.Parse("90deg");

        token.ToAngle().Should().Be(90.0);
    }

    [Fact]
    public void ToAngle_NoUnit_Passthrough()
    {
        CssNumericToken token = CssNumericToken.Parse("45");

        token.ToAngle().Should().Be(45.0);
    }

    [Fact]
    public void ToScaled_Percentage_ScalesToMax()
    {
        CssNumericToken token = CssNumericToken.Parse("50%");

        token.ToScaled(100.0).Should().Be(50.0);
    }

    [Fact]
    public void ToScaled_Plain_Passthrough()
    {
        CssNumericToken token = CssNumericToken.Parse("0.7");

        token.ToScaled(1.0).Should().Be(0.7);
    }

    [Fact]
    public void ToByteScaled_FractionalValue_ScalesTo255()
    {
        CssNumericToken token = CssNumericToken.Parse("0.5");

        token.ToByteScaled().Should().Be(128);
    }
}
