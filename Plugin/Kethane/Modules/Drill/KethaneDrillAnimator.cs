using System;
using System.Linq;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Modules.Drill
{
    public class KethaneDrillAnimator : PartModule, IExtractorAnimator
    {
        [KSPField(isPersistant = false)]
        public string DeployAnimation;

        [KSPField(isPersistant = false)]
        public string DrillAnimation;

        [KSPField(isPersistant = true)]
        public string State;

        // a deployed drill that does not turn
        public bool IsPaused { get; set; }

        private AnimationState[] deployStates;
        private AnimationState[] drillStates;

        public override void OnStart(PartModule.StartState state)
        {
            deployStates = this.part.SetUpAnimation(DeployAnimation);
            drillStates = this.part.SetUpAnimation(DrillAnimation);

            if (CurrentState == ExtractorState.Deploying) { CurrentState = ExtractorState.Retracted; }
            else if (CurrentState == ExtractorState.Retracting) { CurrentState = ExtractorState.Deployed; }

            if (CurrentState == ExtractorState.Deployed)
            {
                foreach (var deployState in deployStates)
                {
                    deployState.normalizedTime = 1;
                }
            }

            foreach (var drillState in drillStates)
            {
                drillState.wrapMode = WrapMode.Loop;
            }
            // a drill that was saved while deployed keeps turning
            setDrilling(CurrentState == ExtractorState.Deployed);
        }

        public ExtractorState CurrentState
        {
            get
            {
                try
                {
                    return (ExtractorState)Enum.Parse(typeof(ExtractorState), State);
                }
                catch
                {
                    CurrentState = ExtractorState.Retracted;
                    return CurrentState;
                }
            }
            private set
            {
                State = Enum.GetName(typeof(ExtractorState), value);
            }
        }

        public void Deploy()
        {
            if (CurrentState != ExtractorState.Retracted) { return; }
            CurrentState = ExtractorState.Deploying;
        }

        public void Retract()
        {
            if (CurrentState != ExtractorState.Deployed) { return; }
            CurrentState = ExtractorState.Retracting;
            setDrilling(false);
        }

        private void setDrilling(bool drilling)
        {
            foreach (var state in drillStates)
            {
                state.enabled = drilling;
                state.normalizedTime = 0;
                state.speed = drilling ? 1 : 0;
            }
        }

        public void Update()
        {
            // not started yet
            if (deployStates == null) { return; }

            if (CurrentState == ExtractorState.Deploying && deployStates.All(s => s.normalizedTime >= 1))
            {
                CurrentState = ExtractorState.Deployed;
                setDrilling(true);
            }
            else if (CurrentState == ExtractorState.Retracting && deployStates.All(s => s.normalizedTime <= 0))
            {
                CurrentState = ExtractorState.Retracted;
            }

            // stop where it is, instead of jumping back to the start
            if (CurrentState == ExtractorState.Deployed)
            {
                foreach (var drillState in drillStates)
                {
                    drillState.speed = IsPaused ? 0 : 1;
                }
            }

            foreach (var deployState in deployStates)
            {
                var time = Mathf.Clamp01(deployState.normalizedTime);
                deployState.normalizedTime = time;
                var speed = HighLogic.LoadedSceneIsEditor ? 1 - 10 * (time - 1) * time : 1;
                deployState.speed = (CurrentState == ExtractorState.Deploying || CurrentState == ExtractorState.Deployed) ? speed : -speed;
            }
        }
    }
}
