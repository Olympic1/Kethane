namespace Kethane.VesselModules
{
public interface IKethaneBattery
{
	double amount { get; set; }

	// no plan on setting at this stage
	double maxAmount { get; /*set;*/ }

	// no plan on setting at this stage
	bool flowState { get; /*set;*/ }
}
}
