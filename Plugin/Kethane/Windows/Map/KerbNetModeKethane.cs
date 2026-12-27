using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using KerbNet;
using Kethane.Deposits;
using Kethane.Utilities;
using KSP.UI.Dialogs;
using UnityEngine;

namespace Kethane.Windows.Map;

/// <summary>
/// Kethane in the KerbNet window.
/// </summary>
public class KerbNetModeKethane : KerbNetMode
{
    CelestialBody body;
    BodyResourceData bodyResources;
    ResourceDefinition resource;
    List<ResourceDefinition> resourceDefinitions;
    int resourceIndex;

    public KerbNetModeKethane()
    {
    }

    public override void OnInit()
    {
        name = "Kethane";
        displayName = Texts.Get("Window_Title");
        buttonSprite = Resources.Load<Sprite>("Scanners/resource");
        localCoordinateInfoLabel = Texts.Get("KerbNet_Quantity");
        doTerrainContourPass = true;
        doAnomaliesPass = true;
        doCoordinatePass = true;

        resourceDefinitions = KethaneController.ResourceDefinitions.ToList();
        resourceIndex = 0;
        if (resourceDefinitions.Count == 0)
        {
            customButtonCaption = Texts.Format("KerbNet_Resource", Texts.Get("Map_None"));
            return;
        }
        resource = resourceDefinitions[resourceIndex];

        customButtonCaption = Texts.Format("KerbNet_Resource", Texts.ResourceName(resource.Resource));
        customButtonCallback = OnResourceClick;
        customButtonTooltip = Texts.Get("KerbNet_Cycle");
    }

    void OnResourceClick()
    {
        if (resourceDefinitions.Count == 0)
        {
            return;
        }
        if (++resourceIndex >= resourceDefinitions.Count)
        {
            resourceIndex = 0;
        }
        resource = resourceDefinitions[resourceIndex];
        customButtonCaption = Texts.Format("KerbNet_Resource", Texts.ResourceName(resource.Resource));
        KerbNetDialog.Instance.ActivateDisplayMode(this);
    }

    public override void OnPrecache(Vessel vessel)
    {
        body = vessel.mainBody;
        bodyResources = null;
        if (resource != null && KethaneData.Current != null)
        {
            bodyResources = KethaneData.Current.GetBodyData(resource.Resource, body);
        }
    }

    public override Color GetCoordinateColor(Vessel vessel, double currentLatitude, double currentLongitude)
    {
        if (bodyResources == null)
        {
            return Color.clear;
        }
        Cell cell = MapOverlay.GetCellUnder(body, currentLatitude, currentLongitude);
        return MapOverlay.GetCellColor(cell, bodyResources, resource);
    }
}
