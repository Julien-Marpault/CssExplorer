using System.Collections.Generic;
using CssExplorer.Parsing;
using FluentAssertions;
using Xunit;

namespace CssExplorer.Tests;

public sealed class CssCustomPropertyParserTests
{
    [Fact]
    public void Parse_SingleDeclaration_ReturnsOne()
    {
        string css = ":root { --color-primary: red; }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().ContainSingle()
            .Which.Name.Should().Be("--color-primary");
    }

    [Fact]
    public void Parse_MultipleDeclarations_ReturnsAll()
    {
        string css = @":root {
  --color-primary: red;
  --color-secondary: blue;
  --spacing-md: 1rem;
}";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().HaveCount(3);
        results[0].Name.Should().Be("--color-primary");
        results[1].Name.Should().Be("--color-secondary");
        results[2].Name.Should().Be("--spacing-md");
    }

    [Fact]
    public void Parse_ReturnsCorrectLineNumber()
    {
        string css = @"body { color: red; }
:root {
  --my-var: blue;
}";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().ContainSingle()
            .Which.Line.Should().Be(2);
    }

    [Fact]
    public void Parse_ReturnsCorrectColumn()
    {
        string css = ":root {\n  --my-var: blue;\n}";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().ContainSingle()
            .Which.Column.Should().Be(2);
    }

    [Fact]
    public void Parse_IgnoresVarReferences()
    {
        string css = ".btn { color: var(--color-primary); }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().BeEmpty();
    }

    [Fact]
    public void Parse_HandlesScssInterpolation()
    {
        string css = ":root { --#{$theme}-color: red; }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().BeEmpty();
    }

    [Fact]
    public void Parse_EmptyInput_ReturnsEmpty()
    {
        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse("");

        results.Should().BeEmpty();
    }

    [Fact]
    public void Parse_NoCustomProperties_ReturnsEmpty()
    {
        string css = "body { color: red; font-size: 16px; }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().BeEmpty();
    }

    [Fact]
    public void Parse_SingleDeclaration_ReturnsValue()
    {
        string css = ":root { --color: red; }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().ContainSingle()
            .Which.Value.Should().Be("red");
    }

    [Fact]
    public void Parse_ValueIsTrimmed()
    {
        string css = ":root { --color:  #ff0000 ; }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().ContainSingle()
            .Which.Value.Should().Be("#ff0000");
    }

    [Fact]
    public void Parse_ValueWithVarReference()
    {
        string css = ":root { --color: var(--other); }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().ContainSingle()
            .Which.Value.Should().Be("var(--other)");
    }

    [Fact]
    public void Parse_ValueWithImportant()
    {
        string css = ":root { --color: red !important; }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().ContainSingle()
            .Which.Value.Should().Be("red !important");
    }

    [Fact]
    public void Parse_ValueWithFallback()
    {
        string css = ":root { --color: var(--x, blue); }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().ContainSingle()
            .Which.Value.Should().Be("var(--x, blue)");
    }

    [Fact]
    public void Parse_MultipleDeclarations_EachHasValue()
    {
        string css = ":root { --a: red; --b: blue; }";

        IReadOnlyList<CssCustomPropertyDeclaration> results = CssCustomPropertyParser.Parse(css);

        results.Should().HaveCount(2);
        results[0].Value.Should().Be("red");
        results[1].Value.Should().Be("blue");
    }
}
