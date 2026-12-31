using System;
using System.Linq;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Utilities;

namespace Kethane.Modules.Drill;

/// <remarks>
/// The part menu and the action groups.
/// </remarks>
public partial class KethaneExtractor
{
    [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_Deploy", active = true, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
    public void DeployDrill()
    {
        // a newly deployed drill starts right away
        if (animator.CurrentState == ExtractorState.Retracted) { IsStopped = false; }
        animator.Deploy();
    }

    [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_Retract", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
    public void RetractDrill()
    {
        IsTesting = false;
        animator.Retract();
    }

    [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_Start", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
    public void StartDrill()
    {
        if (canStop()) { IsStopped = false; }
    }

    [KSPEvent(guiActive = true, guiName = "#autoLOC_Kethane_Drill_Stop", active = false, externalToEVAOnly = true, guiActiveUnfocused = true, unfocusedRange = 1.5f, groupName = groupName, groupDisplayName = groupTitle)]
    public void StopDrill()
    {
        if (canStop()) { IsStopped = true; }
    }

    [KSPAction("#autoLOC_Kethane_Drill_Start")]
    public void StartDrillAction(KSPActionParam param)
    {
        StartDrill();
    }

    [KSPAction("#autoLOC_Kethane_Drill_Stop")]
    public void StopDrillAction(KSPActionParam param)
    {
        StopDrill();
    }

    [KSPAction("#autoLOC_Kethane_Drill_StartStop")]
    public void StartStopDrillAction(KSPActionParam param)
    {
        if (IsStopped) { StartDrill(); } else { StopDrill(); }
    }

    [KSPAction("#autoLOC_Kethane_Drill_ModeCareful")]
    public void CarefulModeAction(KSPActionParam param)
    {
        Mode = DrillMode.Careful.ToString();
    }

    [KSPAction("#autoLOC_Kethane_Drill_ModeNormal")]
    public void NormalModeAction(KSPActionParam param)
    {
        Mode = DrillMode.Normal.ToString();
    }

    [KSPAction("#autoLOC_Kethane_Drill_ModeMaximum")]
    public void MaximumModeAction(KSPActionParam param)
    {
        Mode = DrillMode.Maximum.ToString();
    }

    [KSPAction("#autoLOC_Kethane_Drill_Deploy")]
    public void DeployDrillAction(KSPActionParam param)
    {
        DeployDrill();
    }

    [KSPAction("#autoLOC_Kethane_Drill_Retract")]
    public void RetractDrillAction(KSPActionParam param)
    {
        RetractDrill();
    }

    [KSPAction("#autoLOC_Kethane_Drill_Toggle")]
    public void ToggleDrillAction(KSPActionParam param)
    {
        if (animator.CurrentState == ExtractorState.Deployed || animator.CurrentState == ExtractorState.Deploying)
        {
            RetractDrill();
        }
        else
        {
            DeployDrill();
        }
    }

    // the names of the modes in the language of the player
    private void showModes()
    {
        var names = Enum.GetNames(typeof(DrillMode)).Select(n => Texts.Get("Drill_Mode_" + n)).ToArray();
        foreach (var control in new[] { Fields["Mode"].uiControlFlight, Fields["Mode"].uiControlEditor }.OfType<UI_ChooseOption>())
        {
            control.display = names;
        }
    }

    // The player can change the play style at any time.
    private void updateMode()
    {
        if (Mode != shownMode)
        {
            shownMode = Mode;
            showMode();
        }

        var show = KethaneParameters.CurrentStyle != PlayStyle.Simple;
        if (Fields["Mode"].guiActive == show) { return; }
        Fields["Mode"].guiActive = Fields["Mode"].guiActiveEditor = show;
        MonoUtilities.RefreshPartContextWindow(part);
    }

    private string shownMode;

    // KSP does not show it in an open menu when something else changes the mode: the menu of a drill that was placed
    // in symmetry with this one, or an action group.
    private void showMode()
    {
        var menus = UIPartActionController.Instance;
        var menu = menus != null ? menus.GetItem(part, false) : null;
        if (menu == null) { return; }
        var item = menu.ListItems.OfType<UIPartActionChooseOption>().FirstOrDefault(i => i.Field == Fields["Mode"]);
        // not the menu that the player is using: it already shows the mode, and would be made again
        if (item != null && (int)item.slider.value != Array.IndexOf(Enum.GetNames(typeof(DrillMode)), Mode)) { menu.displayDirty = true; }
    }

    private void updateField(bool deployed)
    {
        // only while someone looks at it
        var menus = UIPartActionController.Instance;
        if (deployed && (menus == null || !menus.ItemListContains(part, true))) { return; }

        string name = null;
        KethaneField shownField = null;
        var canSample = false;
        if (deployed)
        {
            var cell = getCellUnder();
            foreach (var resource in resources)
            {
                var bodyResources = getBodyResources(resource.Name);
                var field = getField(bodyResources, cell);
                if (field == null) { continue; }
                name = Texts.FieldName((IFieldResources)bodyResources, field);
                FieldHealth = Texts.FieldHealth(field);
                shownField = field;
                canSample = canTakeSample(resource.Name, field);
                updateForecast(field, resource);
                break;
            }
        }
        FieldName = name;
        if (shownField == null) { Forecast = null; }

        // the realistic play style tests by itself
        var canTest = shownField != null && !shownField.IsKnown && KethaneParameters.CurrentStyle == PlayStyle.Standard;
        if (show("FieldName", name != null) | show("FieldHealth", name != null) | show("Forecast", Forecast != null)
            | allow("StartTest", canTest && !IsTesting) | allow("StopTest", canTest && IsTesting)
            | allow("TakeSample", canSample))
        {
            MonoUtilities.RefreshPartContextWindow(part);
        }
    }

    // both return whether that is a change
    private bool show(string field, bool visible)
    {
        if (Fields[field].guiActive == visible) { return false; }
        Fields[field].guiActive = visible;
        return true;
    }

    private bool allow(string name, bool active)
    {
        if (Events[name].active == active) { return false; }
        Events[name].active = active;
        return true;
    }
}
