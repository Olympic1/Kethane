using System;
using System.Linq;
using System.Reflection;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Modules.Detector;
using Kethane.Utilities;
using Kethane.Windows.Map;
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
}
