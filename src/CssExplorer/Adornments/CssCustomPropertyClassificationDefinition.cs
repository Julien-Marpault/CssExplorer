using System.ComponentModel.Composition;
using System.Windows.Media;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;

namespace CssExplorer.Adornments;

internal static class CssCustomPropertyClassificationDefinition
{
    public const string ClassificationTypeName = "CssExplorer.CustomPropertyReference";

    [Export(typeof(ClassificationTypeDefinition))]
    [Name(ClassificationTypeName)]
    internal static ClassificationTypeDefinition? ClassificationType;
}

[Export(typeof(EditorFormatDefinition))]
[ClassificationType(ClassificationTypeNames = CssCustomPropertyClassificationDefinition.ClassificationTypeName)]
[Name(CssCustomPropertyClassificationDefinition.ClassificationTypeName)]
[UserVisible(true)]
[Order(After = Priority.High)]
internal sealed class CssCustomPropertyClassificationFormat : ClassificationFormatDefinition
{
    public CssCustomPropertyClassificationFormat()
    {
        DisplayName = "CSS Custom Property Reference";
        ForegroundColor = Color.FromRgb(0x4E, 0xC9, 0xB0);
    }
}
