using System;

namespace Kethane.Utilities.Kopernicus;

/// <summary>
/// Finds Kopernicus, so that Kethane can use it without needing it.
/// </summary>
public class KopernicusWrapper
{
    static bool inited = false;
    static bool haveKopernicus = false;

    public static bool Initialize()
    {
        if (!inited)
        {
            inited = true;
            AssemblyLoader.LoadedAssembly kopAsm = null;

            foreach (var la in AssemblyLoader.loadedAssemblies)
            {
                if (la.assembly.GetName().Name.Equals("Kopernicus", StringComparison.InvariantCultureIgnoreCase))
                {
                    kopAsm = la;
                }
            }
            if (kopAsm != null)
            {
                Log.Info($"found Kopernicus {kopAsm}");
                Events.Initialize(kopAsm.assembly);
                Templates.Initialize(kopAsm.assembly);
                haveKopernicus = true;
            }
        }
        return haveKopernicus;
    }
}
