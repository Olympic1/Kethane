using System.Linq;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Utilities;

namespace Kethane.Modules.Drill;

/// <remarks>
/// The sample from a test, or later with a button. The stock container in the part keeps, shows and transmits it.
/// </remarks>
public partial class KethaneExtractor
{
    [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_TakeSample", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
    public void TakeSample()
    {
        if (animator.CurrentState != ExtractorState.Deployed) { return; }
        var cell = getCellUnder();
        foreach (var resource in resources)
        {
            var field = getField(getBodyResources(resource.Name), cell);
            if (canTakeSample(resource.Name, field))
            {
                takeSample(resource.Name, field);
                return;
            }
        }
    }

    // An unknown field needs the test first, which gives the sample by itself.
    private bool canTakeSample(string resourceName, KethaneField field)
    {
        return KethaneSamples.CanTakeFrom(resourceName, field) && field.IsKnown && !hasSample(field);
    }

    private void takeSample(string resourceName, KethaneField field)
    {
        var container = getContainer();
        if (container == null || !KethaneSamples.CanTakeFrom(resourceName, field) || hasSample(field)) { return; }
        var sample = KethaneSamples.Take((IFieldResources)getBodyResources(resourceName), field, vessel.mainBody);
        if (sample != null) { container.AddData(sample); }
    }

    // Also true without a container: then there is no place for one.
    private bool hasSample(KethaneField field)
    {
        var container = getContainer();
        if (container == null) { return true; }
        // most of the time it is empty
        if (container.GetScienceCount() == 0) { return false; }
        var id = KethaneSamples.GetSubjectId(field, vessel.mainBody);
        return container.GetData().Any(d => d.subjectID == id);
    }

    private ModuleScienceContainer getContainer()
    {
        return part.FindModuleImplementing<ModuleScienceContainer>();
    }
}
