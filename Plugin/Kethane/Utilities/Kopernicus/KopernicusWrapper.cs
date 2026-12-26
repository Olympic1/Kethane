using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Kethane.Utilities.Kopernicus
{
	public class KopernicusWrapper {
		static bool inited = false;
		static bool haveKopernicus = false;

		public static bool Initialize ()
		{
			if (!inited) {
				inited = true;
				AssemblyLoader.LoadedAssembly kopAsm = null;

				foreach (var la in AssemblyLoader.loadedAssemblies) {
					if (la.assembly.GetName ().Name.Equals ("Kopernicus", StringComparison.InvariantCultureIgnoreCase)) {
						kopAsm = la;
					}
				}
				if (kopAsm != null) {
					Debug.Log ($"[Kethane] found Kopernicus {kopAsm}");
					Events.Initialize (kopAsm.assembly);
					Templates.Initialize (kopAsm.assembly);
					haveKopernicus = true;
				}
			}
			return haveKopernicus;
		}
	}
}
