using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Modules.Particles;
using Kethane.Story;
using Kethane.Utilities;
using Kethane.Vessels.Away;
using Kethane.Windows.Map;
using UnityEngine;

namespace Kethane.Modules.Drill;

/// <summary>
/// Drills resources out of the deposit below it.
/// </summary>
public partial class KethaneExtractor : PartModule, IResourceConsumer
{
    public class Resource
    {
        public string Name { get; private set; }
        public float Rate { get; private set; }

        public Resource(ConfigNode node)
        {
            Name = node.GetValue("Name");
            Rate = (float)Misc.Parse(node.GetValue("Rate"), 0.0);
        }
    }

    private class DefaultExtractorAnimator : IExtractorAnimator
    {
        public ExtractorState CurrentState { get; private set; }
        public void Deploy() { CurrentState = ExtractorState.Deployed; }
        public void Retract() { CurrentState = ExtractorState.Retracted; }

        public DefaultExtractorAnimator()
        {
            CurrentState = ExtractorState.Retracted;
        }
    }

    private const string groupName = "KethaneDrill";
    private const string groupTitle = "#autoLOC_Kethane_Drill_Group";

    private IExtractorAnimator animator;
    // only this one can stop turning while it is deployed
    private KethaneDrillAnimator drillAnimator;

    private List<Resource> resources;

    [KSPField(isPersistant = false)]
    public float PowerConsumption;

    // extra yield per engineer level (an engineer without stars is level 1)
    [KSPField(isPersistant = false)]
    public float SpecialistBonus = 0.05f;

    [KSPField(isPersistant = false, guiActive = true, guiName = "#autoLOC_Kethane_Status", groupName = groupName, groupDisplayName = groupTitle)]
    public string Status;

    [KSPField(isPersistant = false, guiActive = false, guiName = "#autoLOC_Kethane_Drill_ExtractionRate", guiFormat = "F2", guiUnits = "/s", groupName = groupName, groupDisplayName = groupTitle)]
    public float ExtractionRate;

    [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "#autoLOC_Kethane_Drill_Mode", groupName = groupName, groupDisplayName = groupTitle)]
    [UI_ChooseOption(affectSymCounterparts = UI_Scene.All, options = new[] { "Careful", "Normal", "Maximum" })]
    public string Mode = "Normal";

    // the field below the drill, while it is deployed
    [KSPField(isPersistant = false, guiActive = false, guiName = "#autoLOC_Kethane_Drill_Field", groupName = groupName, groupDisplayName = groupTitle)]
    public string FieldName;

    [KSPField(isPersistant = false, guiActive = false, guiName = "#autoLOC_Kethane_Drill_Health", groupName = groupName, groupDisplayName = groupTitle)]
    public string FieldHealth;

    [KSPField(isPersistant = false, guiActive = false, guiName = "#autoLOC_Kethane_Drill_Forecast", groupName = groupName, groupDisplayName = groupTitle)]
    public string Forecast;

    // deployed, but switched off by the player
    [KSPField(isPersistant = true)]
    public bool IsStopped;

    [KSPField(isPersistant = false)]
    public string HeadTransform;

    [KSPField(isPersistant = false)]
    public string TailTransform;

    [KSPField(isPersistant = false)]
    public float HeadOffset;

    [KSPField(isPersistant = false)]
    public float TailOffset;

    public string configString;

    private Transform headTransform;
    private Transform tailTransform;

    private KethaneParticleEmitter[] emitters = new KethaneParticleEmitter[0];

    // what the deployed drill is doing, for the status field
    private string drillStatus;

    public override void OnStart(PartModule.StartState state)
    {
        this.part.force_activate();
        animator = part.Modules.OfType<IExtractorAnimator>().FirstOrDefault();

        drillAnimator = animator as KethaneDrillAnimator;

        if (animator == null)
        {
            animator = new DefaultExtractorAnimator();
        }
        else
        {
            Events["DeployDrill"].guiActiveEditor = true;
            Events["RetractDrill"].guiActiveEditor = true;
        }

        showModes();

        headTransform = this.part.FindModelTransform(HeadTransform);
        tailTransform = this.part.FindModelTransform(TailTransform);

        if (state == StartState.Editor) { return; }

        emitters = part.Modules.OfType<KethaneParticleEmitter>().ToArray();
    }

    public override void OnLoad(ConfigNode config)
    {
        if (this.configString == null)
        {
            this.configString = config.ToString();
        }
        config = Misc.Parse(configString).GetNode("MODULE");

        resources = config.GetNodes("Resource").Select(n => new Resource(n)).ToList();
    }

    // per second, without any bonus
    internal double GetRate(string resourceName)
    {
        return resources != null ? resources.Where(r => r.Name == resourceName).Sum(r => (double)r.Rate) : 0;
    }

    private bool canStop()
    {
        return drillAnimator != null && drillAnimator.CurrentState == ExtractorState.Deployed;
    }

    public override string GetModuleDisplayName()
    {
        return Texts.Get("Drill_Group");
    }

    public override string GetInfo()
    {
        return String.Concat(resources.Select(r => Texts.Format("Drill_Rate", Texts.ResourceName(r.Name), r.Rate.ToString("F2")) + "\n").ToArray())
            + Texts.Format("Drill_Power", PowerConsumption.ToString("F2"))
            + "\n"
            + PartExtensions.GetSpecialistInfo(SpecialistBonus);
    }

    public List<PartResourceDefinition> GetConsumedResources()
    {
        return PartExtensions.GetDefinitions(PowerConsumption > 0 ? "ElectricCharge" : null);
    }

    public void Update()
    {
        // not started yet
        if (animator == null) { return; }

        var state = animator.CurrentState;
        var retracted = (state == ExtractorState.Retracted);
        var deployed = (state == ExtractorState.Deployed);
        if (Events["DeployDrill"].active != retracted || Events["RetractDrill"].active != deployed)
        {
            Events["DeployDrill"].active = retracted;
            Events["RetractDrill"].active = deployed;
            Fields["ExtractionRate"].guiActive = deployed;
            MonoUtilities.RefreshPartContextWindow(part);
        }
        var canStart = canStop() && IsStopped;
        var canStopNow = canStop() && !IsStopped;
        if (Events["StartDrill"].active != canStart || Events["StopDrill"].active != canStopNow)
        {
            Events["StartDrill"].active = canStart;
            Events["StopDrill"].active = canStopNow;
            MonoUtilities.RefreshPartContextWindow(part);
        }
        if (drillAnimator != null) { drillAnimator.IsPaused = IsStopped; }
        updateMode();

        Status = canStart ? Texts.Get("Drill_Stopped") : deployed && drillStatus != null ? drillStatus : Texts.Get("Drill_" + state);

        if (!HighLogic.LoadedSceneIsFlight) { return; }

        updateField(deployed);
        showWarnings();

        RaycastHit hitInfo = default(RaycastHit);
        var hit = !retracted && !canStart && raycastGround(out hitInfo);
        var gas = hit && deployed && isOverDeposit();

        foreach (var emitter in emitters)
        {
            if (hit)
            {
                emitter.Position = hitInfo.point;
                emitter.Direction = tailTransform.position - headTransform.position;
                emitter.Rate = 20;
            }
            emitter.Emit = emitter.Label == "gas" ? gas : hit;
        }
    }

    public override void OnFixedUpdate()
    {
        ExtractionRate = 0;
        drillStatus = null;
        if (animator == null || animator.CurrentState != ExtractorState.Deployed || IsStopped) { return; }
        // first the time that the vessel was away
        if (KethaneAwayWorker.IsBehind(vessel)) { return; }

        RaycastHit hitInfo;
        if (!raycastGround(out hitInfo))
        {
            drillStatus = Texts.Get("Drill_NoGround");
            return;
        }

        var mode = DrillModes.Parse(Mode);
        var speed = part.GetSpecialistFactor("DrillSkill", SpecialistBonus) * mode.GetSpeed() * TimeWarp.fixedDeltaTime;
        var cell = getCellUnder();

        work.Clear();
        tests.Clear();
        KethaneField deadField = null;
        foreach (var resource in resources)
        {
            var bodyResources = getBodyResources(resource.Name);
            var quantity = bodyResources != null ? bodyResources.GetQuantity(cell) : null;
            if (quantity == null) { continue; }

            var field = getField(bodyResources, cell);
            if (field != null && field.IsDead)
            {
                deadField = field;
                continue;
            }
            if (needsTest(field))
            {
                tests.Add(new DrillWork { Name = resource.Name, Field = field });
                continue;
            }
            // an empty field still grows, other deposits do not
            if (field == null && quantity.Value <= 0) { continue; }

            var item = new DrillWork { Name = resource.Name, Resources = bodyResources, Field = field, Wanted = resource.Rate * speed, Available = quantity.Value };
            if (field != null)
            {
                item.Wanted *= field.GetPressure(quantity.Value);
                item.Available = Math.Max(0, quantity.Value - getMinFill(field, mode) * field.InitialQuantity);
                // only a rounding error, after another drill took what had grown
                if (item.Available < 1e-4 * item.Wanted) { item.Available = 0; }
            }
            work.Add(item);
        }

        // done, or not over an unknown field
        if (tests.Count == 0) { IsTesting = false; }

        // a drill that waits for the field to grow also uses less power
        var load = tests.Count > 0 ? 1 : work.Select(w => w.Wanted > 0 ? Math.Min(1, w.Available / w.Wanted) : 0).DefaultIfEmpty(1).Max();
        double energyRequest = PowerConsumption * (tests.Count > 0 && work.Count == 0 ? 1 : mode.GetPower()) * load * TimeWarp.fixedDeltaTime;
        double energyRatio = energyRequest > 0 ? this.part.RequestResource("ElectricCharge", energyRequest) / energyRequest : 1;

        updateTestPower(tests.Count > 0 ? energyRatio : 1);
        foreach (var item in tests) { test(item.Name, item.Field, cell, getTestSpeed() * energyRatio * TimeWarp.fixedDeltaTime); }

        double extracted = 0;
        foreach (var item in work)
        {
            var amount = Math.Min(item.Wanted * energyRatio, item.Available);
            var taken = amount > 0 ? item.Resources.Extract(cell, -this.part.RequestResource(item.Name, -amount)) : 0;
            extracted += taken;
            if (taken > 0) { Logbook.Report(StoryEvent.Drilled, item.Name, vessel.mainBody, item.Field); }
            if (item.Field != null && mode.CanKill()) { checkDying(item.Field, taken > 0); }
        }

        ExtractionRate = (float)(extracted / TimeWarp.fixedDeltaTime);
        drillStatus = work.Count == 0 && tests.Count == 0 ? Texts.Get(deadField != null ? "Drill_FieldDead" : "Drill_NoDeposit")
            : energyRatio <= 0 ? Texts.Get("NoPower")
            : tests.Count > 0 ? getTestStatus(tests[0].Field)
            : extracted <= 0 && work.Any(w => w.Available > 0) ? Texts.Get("Drill_TanksFull")
            : load < 0.999 ? Texts.Get(work.Any(w => w.Field != null && w.Field.Fill < getMinFill(w.Field, mode) - 0.001) ? "Drill_Recovering" : "Drill_Following")
            : mode.CanKill() && work.Any(w => w.Field != null && w.Field.Fill < KethaneField.DormantFill) ? Texts.Get("Drill_Dying")
            : Texts.Get("Drill_Drilling");
    }

    // what the drill can take out of one deposit in this step
    private struct DrillWork
    {
        public string Name;
        public IBodyResources Resources;
        public KethaneField Field;
        public double Wanted;
        public double Available;
    }

    private readonly List<DrillWork> work = new List<DrillWork>();
    // the fields that have to be tested first
    private readonly List<DrillWork> tests = new List<DrillWork>();

    // Also in time warp, a field stays above the border until the player has been warned.
    private static double getMinFill(KethaneField field, DrillMode mode)
    {
        return mode.CanKill() && !field.IsWarned ? KethaneField.DormantFill : mode.GetMinFill();
    }

    // Update tells the player about these: stopping time warp in the middle of a step would upset the time.
    private KethaneField dyingField;
    private KethaneField diedField;

    // A field that was almost empty before it could die first recovers a bit. Otherwise it would die right after the
    // warning.
    private const double minWarningFill = 2 * KethaneField.DeathFill;

    private void checkDying(KethaneField field, bool drilled)
    {
        var fill = field.Fill;
        if (!field.IsWarned)
        {
            if (fill >= minWarningFill && fill <= KethaneField.DormantFill + 1e-6) { dyingField = field; }
        }
        else if (fill < KethaneField.DeathFill)
        {
            if (!drilled) { return; }
            field.Kill();
            diedField = field;
        }
        // recovered: warn again the next time
        else if (fill > KethaneField.DormantFill + 0.05)
        {
            field.IsWarned = false;
        }
    }

    private void showWarnings()
    {
        // another drill may have been first
        if (dyingField != null && !dyingField.IsWarned)
        {
            dyingField.IsWarned = true;
            warn(Texts.Format("Field_Dying", dyingField.Name));
        }
        if (diedField != null) { warn(Texts.Format("Field_Died", diedField.Name)); }
        dyingField = null;
        diedField = null;
    }

    private static void warn(string text)
    {
        if (TimeWarp.CurrentRateIndex > 0) { TimeWarp.SetRate(0, true); }
        ScreenMessages.PostScreenMessage(text, 10, ScreenMessageStyle.UPPER_CENTER);
        Log.Info(text);
    }

    private static KethaneField getField(IBodyResources bodyResources, Cell cell)
    {
        var fields = bodyResources as IFieldResources;
        return fields != null ? fields.GetField(cell) : null;
    }

    // For the time the vessel was away: the same work as in OnFixedUpdate.
    internal void AddWork(AwayWork work)
    {
        RaycastHit hitInfo;
        if (animator == null || animator.CurrentState != ExtractorState.Deployed || IsStopped || !raycastGround(out hitInfo)) { return; }

        var mode = DrillModes.Parse(Mode);
        var speed = part.GetSpecialistFactor("DrillSkill", SpecialistBonus) * mode.GetSpeed();
        var cell = getCellUnder();
        foreach (var resource in resources)
        {
            var bodyResources = getBodyResources(resource.Name);
            var deposit = bodyResources != null ? bodyResources.GetQuantity(cell) : null;
            if (deposit == null) { continue; }
            var field = getField(bodyResources, cell);
            if (field != null ? field.IsDead : deposit.Value <= 0) { continue; }

            var process = work.AddProcess();
            var isTest = needsTest(field);
            var store = isTest ? null : work.GetStore(part, resource.Name);
            if (isTest)
            {
                addTestWork(work, process, resource.Name, field, cell);
            }
            else if (field != null)
            {
                work.AddDrill(process, field, store, resource.Rate * speed, mode.GetMinFillAway());
            }
            else
            {
                process.Add(work.GetDeposit(bodyResources, cell, deposit.Value), -resource.Rate * speed);
                process.Add(store, resource.Rate * speed);
            }
            if (!CheatOptions.InfiniteElectricity)
            {
                process.Add(work.GetStore(part, "ElectricCharge"), -PowerConsumption * (isTest ? 1 : mode.GetPower()) / resources.Count);
            }
        }
    }

    private bool isOverDeposit()
    {
        var cell = getCellUnder();
        foreach (var resource in resources)
        {
            var bodyResources = getBodyResources(resource.Name);
            if (bodyResources != null && bodyResources.GetQuantity(cell) > 0) { return true; }
        }
        return false;
    }

    // the cell under the drill itself, not under the middle of the vessel
    private Cell getCellUnder()
    {
        return MapOverlay.GetCellUnder(this.vessel.mainBody, this.part.transform.position);
    }

    private IBodyResources getBodyResources(string resourceName)
    {
        if (KethaneData.Current == null) { return null; }
        var data = KethaneData.Current.GetBodyData(resourceName, this.vessel.mainBody);
        return data != null ? data.Resources : null;
    }

    private bool raycastGround(out RaycastHit hitInfo)
    {
        var mask = 1 << 15;
        var direction = headTransform.position - tailTransform.position;
        return Physics.Raycast(tailTransform.position - direction.normalized * TailOffset, direction, out hitInfo, direction.magnitude + HeadOffset + TailOffset, mask);
    }
}
