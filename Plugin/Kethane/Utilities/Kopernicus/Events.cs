using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Kethane.Utilities.Kopernicus
{
	public class Events {
		static Type KopernicusEvents_class;
		static PropertyInfo kop_oruum;

		public static EventVoid OnRuntimeUtilityUpdateMenu
		{
			get { return (EventVoid)kop_oruum.GetValue(null, null); }
		}

		internal static bool Initialize (Assembly kopAsm)
		{
			var types = kopAsm.GetTypes ();

			foreach (var t in types) {
				if (t.Name == "Events") {
					KopernicusEvents_class = t;
					kop_oruum = KopernicusEvents_class.GetProperty ("OnRuntimeUtilityUpdateMenu", BindingFlags.Public | BindingFlags.Static);
					Debug.Log ($"[Kethane] Kopernicus.Events `{kop_oruum}'");
					return true;
				}
			}
			return false;
		}
	}
}
