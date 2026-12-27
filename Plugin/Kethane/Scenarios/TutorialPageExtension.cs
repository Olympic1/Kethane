using System.Reflection;

namespace Kethane.Scenarios;

/// <summary>
/// Sets the dialog of a tutorial page, which KSP keeps private.
/// </summary>
public static class TutorialPageExtension
{
    static FieldInfo dialogField = FindDialogField();

    static FieldInfo FindDialogField()
    {
        var mask = BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo[] fields = typeof(TutorialScenario.TutorialPage).GetFields(mask);
        foreach (var f in fields)
        {
            if (f.FieldType == typeof(MultiOptionDialog))
            {
                return f;
            }
        }
        return null;
    }

    public static MultiOptionDialog SetDialog(this TutorialScenario.TutorialPage page, MultiOptionDialog dialog)
    {
        dialogField.SetValue(page, dialog);
        return dialog;
    }
}
