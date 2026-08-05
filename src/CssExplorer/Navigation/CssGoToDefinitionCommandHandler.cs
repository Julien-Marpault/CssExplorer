using System.ComponentModel.Composition;
using System.IO;
using CssExplorer.Indexing;
using Microsoft.VisualStudio.Commanding;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor.Commanding.Commands;
using Microsoft.VisualStudio.Utilities;

namespace CssExplorer.Navigation;

[Export(typeof(ICommandHandler))]
[ContentType(CssContentTypeDefinitions.Css)]
[ContentType(CssContentTypeDefinitions.Scss)]
[ContentType(CssContentTypeDefinitions.Less)]
[ContentType(CssContentTypeDefinitions.Html)]
[Name("CssExplorer.GoToDefinition")]
[method: ImportingConstructor]
internal sealed class CssGoToDefinitionCommandHandler(CssCustomPropertyIndexCache indexCache, INavigationService navigation) : ICommandHandler<GoToDefinitionCommandArgs>
{
    private readonly CssCustomPropertyIndexCache _indexCache = indexCache;
    private readonly INavigationService _navigation = navigation;

    public string DisplayName => "CSS Explorer Go To Definition";

    public CommandState GetCommandState(GoToDefinitionCommandArgs args)
    {
        Log("GetCommandState called");
        return CommandState.Available;
    }

    public bool ExecuteCommand(GoToDefinitionCommandArgs args, CommandExecutionContext executionContext)
    {
        Log($"ExecuteCommand called. ContentType={args.SubjectBuffer.ContentType.TypeName}");

        ITextSnapshot snapshot = args.SubjectBuffer.CurrentSnapshot;
        string text = snapshot.GetText();

        SnapshotPoint caretPoint = args.TextView.Caret.Position.BufferPosition;
        int cursorPosition = caretPoint.Position;

        Log($"Cursor at {cursorPosition}, text length={text.Length}");

        CssCustomPropertyIndex index = _indexCache.GetIndex(args.SubjectBuffer);
        CssGoToDefinitionHandler handler = new(index, _navigation);
        bool result = handler.Execute(text, cursorPosition);

        Log($"Result: {result}");
        return result;
    }

    private static void Log(string message) => Diagnostics.CssLog.Write("Cmd", message);
}
