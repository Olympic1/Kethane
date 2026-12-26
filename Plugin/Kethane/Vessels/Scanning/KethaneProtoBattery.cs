namespace Kethane.Vessels.Scanning;

/// <summary>
/// The electric charge in a saved part, of a vessel that is not loaded.
/// </summary>
public class KethaneProtoBattery : IKethaneBattery
{
    ProtoPartResourceSnapshot protoResource;

    public KethaneProtoBattery(ProtoPartResourceSnapshot res)
    {
        protoResource = res;
    }

    public double amount
    {
        get { return protoResource.amount; }
        set { protoResource.amount = value; }
    }

    public double maxAmount
    {
        get { return protoResource.maxAmount; }
        // no plan on setting at this stage
        //set { protoResource.maxAmount = value; }
    }

    public bool flowState
    {
        get { return protoResource.flowState; }
        // no plan on setting at this stage
        //set { protoResource.flowState = value; }
    }
}
