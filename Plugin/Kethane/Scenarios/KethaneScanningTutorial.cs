using GeodesicGrid;
using Kethane.PartModules;
using Kethane.UserInterface;
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Kethane.Scenarios
{
	public static class TutorialPageExtension
	{
		static FieldInfo dialogField = FindDialogField();
		
		static FieldInfo FindDialogField()
		{
			var mask = BindingFlags.NonPublic | BindingFlags.Instance;
			FieldInfo[] fields = typeof (TutorialScenario.TutorialPage).GetFields(mask);
			foreach (var f in fields) {
				if (f.FieldType == typeof (MultiOptionDialog)) {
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
    public class KethaneScanningTutorial : TutorialScenario
    {
        protected override void OnAssetSetup()
        {
            instructorPrefabName = "Instructor_Gene";
        }

        private const string lockName = "KethaneScanningTutorialLock";

        private float surfaceCoverage = 0;
        private float nextCoverageUpdate = 0;
        private DialogGUILabel surfaceCoverageLabel;

        protected override void OnTutorialSetup()
        {
            TutorialPage introduction, grid, detector, sounds, colors, timewarp, conclusion;

            instructor.CharacterName = "Majiir";

            #region Introduction

            introduction = new TutorialPage("introduction");
            introduction.windowTitle = Texts.Get("Tutorial_WindowTitle");

            introduction.OnEnter = s =>
            {
                instructor.StopRepeatingEmote();
            };

			introduction.SetDialog(new MultiOptionDialog("", "", "", null, dRect,
														new DialogGUIVerticalLayout(true),
														new DialogGUILabel(Texts.Get("Tutorial_Introduction"), false, true),
														new DialogGUIButton(Texts.Get("Tutorial_Next"), delegate { Tutorial.GoToNextPage(); }, true)));

            Tutorial.AddPage(introduction);

            #endregion

            #region Grid

            grid = new TutorialPage("grid");
            grid.windowTitle = Texts.Get("Tutorial_WindowTitle");

            grid.OnEnter = s =>
            {
                MapView.EnterMapView();
                MapOverlay.ShowOverlay = true;
                MapOverlay.SelectedResource = "Kethane";
                instructor.PlayEmote(instructor.anim_idle_lookAround);
            };

			grid.SetDialog(new MultiOptionDialog("", "", "", null, dRect,
												new DialogGUIVerticalLayout(true),
												new DialogGUILabel(Texts.Get("Tutorial_Grid")),
												new DialogGUIButton(Texts.Get("Tutorial_Next"), delegate { Tutorial.GoToNextPage(); }, true)));

            grid.OnLeave = s =>
            {
                MapView.ExitMapView();
            };

            Tutorial.AddPage(grid);

            #endregion

            #region Detector

            detector = new TutorialPage("detector");
            detector.windowTitle = Texts.Get("Tutorial_WindowTitle");

            detector.OnEnter = s =>
            {
                instructor.PlayEmote(instructor.anim_idle_wonder);
                InputLockManager.RemoveControlLock(lockName + "_actions");
            };

			detector.SetDialog(new MultiOptionDialog("", "", "", null, dRect,
													new DialogGUIVerticalLayout(true),
													new DialogGUILabel(Texts.Format("Tutorial_Detector", Texts.Get("Detector_Activate")))));

            detector.SetAdvanceCondition( delegate
            {
                if (FlightGlobals.ActiveVessel.Parts.SelectMany(p => p.Modules.OfType<KethaneDetector>()).Any(d => d.IsDetecting))
                {
                    return true;
                }
				return false;
            });

            detector.OnLeave = s =>
            {
                InputLockManager.SetControlLock(ControlTypes.ACTIONS_SHIP, lockName + "_actions");
                MapView.ExitMapView();
            };

            Tutorial.AddPage(detector);

            #endregion

            #region Sounds

            sounds = new TutorialPage("sounds");
            sounds.windowTitle = Texts.Get("Tutorial_WindowTitle");

            sounds.OnEnter = s =>
            {
                instructor.PlayEmote(instructor.anim_true_thumbsUp);
                InputLockManager.RemoveControlLock(lockName + "_map");
            };

            sounds.SetDialog(new MultiOptionDialog("", "", "", null, dRect,
												   new DialogGUIVerticalLayout(true),
												   new DialogGUILabel(Texts.Get("Tutorial_Sounds"))));

            sounds.SetAdvanceCondition( delegate
            {
                return MapView.MapIsEnabled;
            });

            sounds.OnLeave = s =>
            {
                InputLockManager.SetControlLock(ControlTypes.MAP, lockName + "_map");
            };

            Tutorial.AddPage(sounds);

            #endregion

            #region Colors

            colors = new TutorialPage("colors");
            colors.windowTitle = Texts.Get("Tutorial_WindowTitle");

            colors.OnEnter = s =>
            {
                instructor.PlayEmote(instructor.anim_idle_lookAround);
            };

            colors.SetDialog(new MultiOptionDialog("", "", "", null, dRect,
												   new DialogGUIVerticalLayout(true),
												   new DialogGUILabel(Texts.Get("Tutorial_Colors")),
												   new DialogGUIButton(Texts.Get("Tutorial_Next"), delegate { Tutorial.GoToNextPage(); }, true)));

            Tutorial.AddPage(colors);

            #endregion

            #region Timewarp

            timewarp = new TutorialPage("timewarp");
            timewarp.windowTitle = Texts.Get("Tutorial_WindowTitle");

            timewarp.OnEnter = s =>
            {
                instructor.PlayEmote(instructor.anim_idle_sigh);
                InputLockManager.RemoveControlLock(lockName + "_timewarp");
            };

			surfaceCoverageLabel = new DialogGUILabel("");
			surfaceCoverageLabel.GetString = () =>
			{
				return "<b><color=#14b01a>" + Texts.Format("Tutorial_Coverage", surfaceCoverage.ToString("P2")) + "</color></b>";
			};

            timewarp.SetDialog(new MultiOptionDialog("", "", "", null, dRect,
													 new DialogGUIVerticalLayout(true),
													 new DialogGUILabel(Texts.Get("Tutorial_Timewarp")),
													 surfaceCoverageLabel));

            timewarp.OnUpdate = () =>
            {
                // counting all the cells is slow, so not in every frame
                if (Time.realtimeSinceStartup < nextCoverageUpdate || KethaneData.Current == null) { return; }
                nextCoverageUpdate = Time.realtimeSinceStartup + 0.5f;

                var data = KethaneData.Current.GetBodyData("Kethane", FlightGlobals.currentMainBody);
                if (data == null) { return; }
                surfaceCoverage = (float)Cell.AtLevel(KethaneData.GridLevel).Count(c => data.IsCellScanned(c)) / Cell.CountAtLevel(KethaneData.GridLevel);
            };

            timewarp.SetAdvanceCondition( delegate
            {
                return surfaceCoverage >= 0.02f;
            });

            Tutorial.AddPage(timewarp);

            #endregion

            #region Conclusion

            conclusion = new TutorialPage("conclusion");
            conclusion.windowTitle = Texts.Get("Tutorial_WindowTitle");

            conclusion.OnEnter = s =>
            {
                instructor.PlayEmoteRepeating(instructor.anim_true_smileB, 2);
                InputLockManager.RemoveControlLock(lockName + "_map");
            };

            conclusion.SetDialog(new MultiOptionDialog("", "", "", null, dRect,
													   new DialogGUIVerticalLayout(true),
													   new DialogGUILabel(Texts.Get("Tutorial_Conclusion")),
													   new DialogGUIButton(Texts.Get("Tutorial_Finish"), delegate { CloseTutorialWindow(); }, true)));

            Tutorial.AddPage(conclusion);

            #endregion

            InputLockManager.SetControlLock(ControlTypes.ACTIONS_SHIP, lockName + "_actions");
            InputLockManager.SetControlLock(ControlTypes.ALL_SHIP_CONTROLS & ~ControlTypes.ACTIONS_SHIP, lockName + "_controls");
            InputLockManager.SetControlLock(ControlTypes.MAP, lockName + "_map");
            InputLockManager.SetControlLock(ControlTypes.TIMEWARP, lockName + "_timewarp");

            Tutorial.StartTutorial(introduction);
        }

        public void OnDestroy()
        {
            InputLockManager.RemoveControlLock(lockName + "_actions");
            InputLockManager.RemoveControlLock(lockName + "_controls");
            InputLockManager.RemoveControlLock(lockName + "_map");
            InputLockManager.RemoveControlLock(lockName + "_timewarp");
        }
    }
}
