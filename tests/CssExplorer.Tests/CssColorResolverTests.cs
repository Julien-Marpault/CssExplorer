using System.Collections.Generic;
using System.Windows.Media;
using CssExplorer.Adornments;
using CssExplorer.Indexing;
using FluentAssertions;
using Xunit;

namespace CssExplorer.Tests;

public sealed class CssColorResolverTests
{
    [Fact]
    public void Resolve_DirectColor_ReturnsColor()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --a: #ff0000; }"
        };
        CssCustomPropertyIndex index = new(files);

        Color? result = CssColorResolver.Resolve("--a", index);

        result.Should().Be(Color.FromRgb(255, 0, 0));
    }

    [Fact]
    public void Resolve_SingleIndirection_ReturnsColor()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --a: var(--b); --b: #00ff00; }"
        };
        CssCustomPropertyIndex index = new(files);

        Color? result = CssColorResolver.Resolve("--a", index);

        result.Should().Be(Color.FromRgb(0, 255, 0));
    }

    [Fact]
    public void Resolve_DoubleIndirection_ReturnsColor()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --a: var(--b); --b: var(--c); --c: blue; }"
        };
        CssCustomPropertyIndex index = new(files);

        Color? result = CssColorResolver.Resolve("--a", index);

        result.Should().Be(Color.FromRgb(0, 0, 255));
    }

    [Fact]
    public void Resolve_UnknownProperty_ReturnsNull()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --a: red; }"
        };
        CssCustomPropertyIndex index = new(files);

        Color? result = CssColorResolver.Resolve("--unknown", index);

        result.Should().BeNull();
    }

    [Fact]
    public void Resolve_NonColorValue_ReturnsNull()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --a: 8px; }"
        };
        CssCustomPropertyIndex index = new(files);

        Color? result = CssColorResolver.Resolve("--a", index);

        result.Should().BeNull();
    }

    [Fact]
    public void Resolve_CircularReference_ReturnsNull()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --a: var(--b); --b: var(--a); }"
        };
        CssCustomPropertyIndex index = new(files);

        Color? result = CssColorResolver.Resolve("--a", index);

        result.Should().BeNull();
    }

    [Fact]
    public void Resolve_OklchChain_ReturnsColor()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --a: var(--b); --b: oklch(0.628 0.258 29.23); }"
        };
        CssCustomPropertyIndex index = new(files);

        Color? result = CssColorResolver.Resolve("--a", index);

        result.Should().NotBeNull();
        result!.Value.R.Should().BeGreaterThan(200);
    }
}
