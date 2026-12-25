using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kethane.PartModules
{
    internal static class PartExtensions
    {
        public static void GetConnectedResourceTotals(this Part part, String resourceName, out double amount, out double maxAmount, bool pulling = true)
        {
            var resourceDef = PartResourceLibrary.Instance.GetDefinition(resourceName);
            part.GetConnectedResourceTotals(resourceDef.id, resourceDef.resourceFlowMode, out amount, out maxAmount, pulling);
        }

        // KSP only handles Infinite Electricity in RequestResource itself;
        // Infinite Propellant is up to each module.
        public static bool IsFree(string resourceName)
        {
            return resourceName == "ElectricCharge" ? CheatOptions.InfiniteElectricity : CheatOptions.InfinitePropellant;
        }

        // Uses up a resource (for inputs only), or nothing with the cheats.
        public static double TakeResource(this Part part, string resourceName, double amount)
        {
            return IsFree(resourceName) ? amount : part.RequestResource(resourceName, amount);
        }

        public static AnimationState[] SetUpAnimation(this Part part, string animationName)
        {
            var states = new List<AnimationState>();
            foreach (var animation in part.FindModelAnimators(animationName))
            {
                var animationState = animation[animationName];
                animationState.speed = 0;
                animationState.enabled = true;
                animationState.wrapMode = WrapMode.ClampForever;
                animation.Blend(animationName);
                states.Add(animationState);
            }
            return states.ToArray();
        }

        // Like the stock drills and converters: the best engineer on board
        // makes the equipment work faster. Unlike stock there is no penalty
        // without one.
        public static double GetSpecialistFactor(this Part part, string skill, float bonusPerLevel)
        {
            if (bonusPerLevel <= 0 || part.vessel == null) { return 1; }

            var level = 0;
            foreach (var kerbal in part.vessel.GetVesselCrew())
            {
                if (kerbal.HasEffect(skill))
                {
                    level = Math.Max(level, kerbal.experienceLevel + 1);
                }
            }
            return 1 + level * bonusPerLevel;
        }

        // for GetInfo: the bonus at zero and at five stars
        public static string GetSpecialistInfo(float bonusPerLevel)
        {
            if (bonusPerLevel <= 0) { return ""; }
            return Texts.Format("EngineerBonus", bonusPerLevel.ToString("P0"), (6 * bonusPerLevel).ToString("P0"));
        }

        // for IResourceConsumer (engineer's report and fuel flow overlay)
        public static List<PartResourceDefinition> GetDefinitions(params string[] names)
        {
            var definitions = new List<PartResourceDefinition>();
            foreach (var name in names)
            {
                var definition = name != null ? PartResourceLibrary.Instance.GetDefinition(name) : null;
                if (definition != null) { definitions.Add(definition); }
            }
            return definitions;
        }
    }
}
