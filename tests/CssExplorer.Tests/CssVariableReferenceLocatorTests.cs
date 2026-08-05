using CssExplorer.Navigation;
using FluentAssertions;
using Xunit;

namespace CssExplorer.Tests;

public sealed class CssVariableReferenceLocatorTests
{
    [Fact]
    public void Locate_CursorOnPropertyName_ReturnsName()
    {
        string text = ".btn { color: var(--color-primary); }";
        int cursor = text.IndexOf("--color-primary");

        string? result = CssVariableReferenceLocator.Locate(text, cursor);

        result.Should().Be("--color-primary");
    }

    [Fact]
    public void Locate_CursorOnVar_ReturnsName()
    {
        string text = ".btn { color: var(--x); }";
        int cursor = text.IndexOf("var");

        string? result = CssVariableReferenceLocator.Locate(text, cursor);

        result.Should().Be("--x");
    }

    [Fact]
    public void Locate_CursorOutside_ReturnsNull()
    {
        string text = ".btn { color: var(--x); }";
        int cursor = text.IndexOf("color");

        string? result = CssVariableReferenceLocator.Locate(text, cursor);

        result.Should().BeNull();
    }

    [Fact]
    public void Locate_CursorOnDeclaration_ReturnsNull()
    {
        string text = ":root { --x: red; }";
        int cursor = text.IndexOf("--x");

        string? result = CssVariableReferenceLocator.Locate(text, cursor);

        result.Should().BeNull();
    }

    [Fact]
    public void Locate_NestedVar_ReturnsCorrectName()
    {
        string text = ".btn { color: var(--x, var(--y)); }";
        int cursor = text.IndexOf("--y");

        string? result = CssVariableReferenceLocator.Locate(text, cursor);

        result.Should().Be("--y");
    }
}
