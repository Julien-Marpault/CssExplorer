using System.Collections.Generic;
using CssExplorer.Indexing;
using CssExplorer.Parsing;
using FluentAssertions;
using Xunit;

namespace CssExplorer.Tests;

public sealed class CssCustomPropertyIndexTests
{
    [Fact]
    public void Index_FindsDeclarationsInSingleFile()
    {
        Dictionary<string, string> files = new()
        {
            ["styles.css"] = ":root { --a: red; --b: blue; }"
        };
        CssCustomPropertyIndex index = new(files);

        index.AllDeclarations.Should().HaveCount(2);
    }

    [Fact]
    public void Index_FindsDeclarationsAcrossFiles()
    {
        Dictionary<string, string> files = new()
        {
            ["a.css"] = ":root { --x: 1; }",
            ["b.css"] = ":root { --y: 2; --z: 3; }"
        };
        CssCustomPropertyIndex index = new(files);

        index.AllDeclarations.Should().HaveCount(3);
        index.AllDeclarations.Should().Contain(d => d.FilePath == "a.css" && d.Name == "--x");
        index.AllDeclarations.Should().Contain(d => d.FilePath == "b.css" && d.Name == "--y");
    }

    [Fact]
    public void Lookup_ReturnsMatchingDeclaration()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --color-primary: red; --spacing: 8px; }"
        };
        CssCustomPropertyIndex index = new(files);

        IReadOnlyList<CssCustomPropertyLocation> results = index.Lookup("--color-primary");

        results.Should().ContainSingle()
            .Which.FilePath.Should().Be("vars.css");
    }

    [Fact]
    public void Lookup_UnknownProperty_ReturnsEmpty()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --x: 1; }"
        };
        CssCustomPropertyIndex index = new(files);

        IReadOnlyList<CssCustomPropertyLocation> results = index.Lookup("--nonexistent");

        results.Should().BeEmpty();
    }
}
