using System.Collections.Generic;
using CssExplorer.Indexing;
using CssExplorer.Navigation;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace CssExplorer.Tests;

public sealed class CssGoToDefinitionHandlerTests
{
    [Fact]
    public void Handle_OnVarReference_NavigatesToDeclaration()
    {
        Dictionary<string, string> files = new()
        {
            ["vars.css"] = ":root { --color-primary: red; }",
            ["main.css"] = ".btn { color: var(--color-primary); }"
        };
        CssCustomPropertyIndex index = new(files);
        INavigationService navigation = Substitute.For<INavigationService>();
        CssGoToDefinitionHandler handler = new(index, navigation);

        string text = files["main.css"];
        int cursor = text.IndexOf("--color-primary");

        bool handled = handler.Execute(text, cursor);

        handled.Should().BeTrue();
        navigation.Received(1).NavigateTo("vars.css", 0, 8);
    }

    [Fact]
    public void Handle_OnNonVarPosition_DoesNothing()
    {
        Dictionary<string, string> files = new()
        {
            ["main.css"] = ".btn { color: red; }"
        };
        CssCustomPropertyIndex index = new(files);
        INavigationService navigation = Substitute.For<INavigationService>();
        CssGoToDefinitionHandler handler = new(index, navigation);

        string text = files["main.css"];
        int cursor = text.IndexOf("color");

        bool handled = handler.Execute(text, cursor);

        handled.Should().BeFalse();
        navigation.DidNotReceiveWithAnyArgs().NavigateTo(default!, default, default);
    }
}
