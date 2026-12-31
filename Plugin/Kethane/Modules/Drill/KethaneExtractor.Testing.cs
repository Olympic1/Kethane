using System;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Utilities;
using Kethane.Vessels.Away;
using Kethane.Windows.Map;

namespace Kethane.Modules.Drill;

/// <remarks>
/// Test drilling: it takes nothing out of the field, but finds out what it holds and how deep it is. It also
/// gives a sample.
/// </remarks>
public partial class KethaneExtractor
{
    // the player asked for a test
    [KSPField(isPersistant = true)]
    public bool IsTesting;

    // How much of the power it gets while it tests. The average of a short time: a panel can give it in bursts.
    private double testPower = 1;
    private const double lowPower = 0.95;

    [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_StartTest", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
    public void StartTest()
    {
        if (animator.CurrentState != ExtractorState.Deployed) { return; }
        IsTesting = true;
        IsStopped = false;
    }

    [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_StopTest", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
    public void StopTest()
    {
        IsTesting = false;
    }

    [KSPAction("#autoLOC_Kethane_Drill_StartTest")]
    public void StartTestAction(KSPActionParam param)
    {
        StartTest();
    }

    // The realistic play style always needs a test first.
    private bool needsTest(KethaneField field)
    {
        return field != null && !field.IsKnown && (IsTesting || KethaneParameters.CurrentStyle == PlayStyle.Realistic);
    }

    // The test itself takes as long in each drill mode, but an engineer makes it faster.
    private double getTestSpeed()
    {
        return part.GetSpecialistFactor("DrillSkill", SpecialistBonus);
    }

    private void test(string resourceName, KethaneField field, Cell cell, double seconds)
    {
        if (field.AddTestTime(seconds)) { finishTest(resourceName, field, cell); }
    }

    private void updateTestPower(double energyRatio)
    {
        testPower += (energyRatio - testPower) * 0.05;
    }

    private string getTestStatus(KethaneField field)
    {
        // not yet 100% while it is still busy
        var done = (Math.Floor(100 * field.TestedTime / KethaneField.TestTime) / 100).ToString("P0");
        return Texts.Format(testPower < lowPower ? "Drill_TestingLowPower" : "Drill_Testing", done);
    }

    private void addTestWork(AwayWork work, AwayWork.Process process, string resourceName, KethaneField field, Cell cell)
    {
        process.Add(work.GetTest(field, seconds => test(resourceName, field, cell, seconds)), -getTestSpeed());
    }

    private void finishTest(string resourceName, KethaneField field, Cell cell)
    {
        // the map only shows the result in a cell that has been scanned
        KethaneData.Current.GetBodyData(resourceName, vessel.mainBody).ScanCell(cell);
        if (MapOverlay.Instance != null) { MapOverlay.Instance.RefreshCellColor(cell, vessel.mainBody); }

        var text = Texts.Format("Field_Tested", field.Name) + "\n" + Texts.Format("Field_Tested_Contents", Texts.FieldAmount(field));
        if (field.Depth > 0) { text += "\n" + Texts.Format("Map_Depth", field.Depth.ToString("N0")); }
        ScreenMessages.PostScreenMessage(text, 10, ScreenMessageStyle.UPPER_CENTER);
        Log.Info(text);
        takeSample(resourceName, field);
    }

    // when all drills of this vessel that test the field are done
    private string getTestForecast(KethaneField field, string resourceName)
    {
        var speed = vessel.FindPartModulesImplementing<KethaneExtractor>().Where(d => d.isTestingIn(field, resourceName)).Sum(d => d.getTestSpeed() * d.testPower);
        // almost no power: there is no end in sight
        return speed > 0.01 ? Texts.Format("Drill_Forecast_Tested", Texts.Duration(field.RemainingTestTime / speed, true)) : null;
    }

    private bool isTestingIn(KethaneField field, string resourceName)
    {
        return animator != null && animator.CurrentState == ExtractorState.Deployed && !IsStopped && needsTest(field)
            && resources.Any(r => r.Name == resourceName) && getField(getBodyResources(resourceName), getCellUnder()) == field;
    }
}
