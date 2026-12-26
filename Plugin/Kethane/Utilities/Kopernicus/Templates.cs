using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Kethane.Utilities.Kopernicus
{
	public class Templates {
		static Type KopernicusTemplates_class;
		static FieldInfo kop_menuBody;

		public static String MenuBody
		{
			get { return (String)kop_menuBody.GetValue(null); }
		}

		internal static bool Initialize (Assembly kopAsm)
		{
			var types = kopAsm.GetTypes ();

			foreach (var t in types) {
				if (t.Name == "Templates") {
					KopernicusTemplates_class = t;
					kop_menuBody = KopernicusTemplates_class.GetField ("MenuBody", BindingFlags.Public | BindingFlags.Static);
					Debug.Log ($"[Kethane] Kopernicus.Templates `{kop_menuBody}'");
					return true;
				}
			}
			return false;
		}
	}
}
