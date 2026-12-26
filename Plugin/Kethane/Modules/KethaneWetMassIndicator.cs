using System;
using System.Linq;
using Kethane.Utilities;

namespace Kethane.Modules
{
    public class KethaneWetMassIndicator : PartModule
    {
        [KSPField(isPersistant = false)]
        public String Label;

        public override string GetInfo()
        {
            return Texts.Format("WetMass_Info", Label ?? Texts.Get("WetMass"), ((float)this.part.Resources.Cast<PartResource>().Sum(r => r.maxAmount * PartResourceLibrary.Instance.GetDefinition(r.resourceName).density) + this.part.mass).ToString("0.###"));
        }
    }
}
