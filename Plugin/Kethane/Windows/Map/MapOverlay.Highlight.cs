using System;
using System.Linq;
using Kethane.Deposits;
using UnityEngine;

namespace Kethane.Windows.Map;

/// <remarks>
/// Shows where a field is: the camera turns to it and it flashes.
/// </remarks>
public partial class MapOverlay
{
    // in real seconds
    private const float highlightTime = 4;
    private const float flashTime = 0.5f;

    // in the radius of the body: close enough to see the field
    private const float highlightDistance = 6;

    private KethaneField highlighted;
    private BodyResourceData highlightedData;
    private float highlightStart;

    internal static void ShowField(CelestialBody body, BodyResourceData data, KethaneField field)
    {
        if (Instance == null) { return; }
        ShowOverlay = true;
        // the player wants to see it, also when the scanning stops
        shownByScan = false;
        Instance.endHighlight();
        Instance.highlighted = field;
        Instance.highlightedData = data;
        Instance.highlightStart = Time.unscaledTime;

        var direction = GetShownCells(data, field).Aggregate(Vector3.zero, (sum, cell) => sum + cell.Position);
        if (direction != Vector3.zero) { turnCamera(body, body.MapObject.transform.TransformDirection(direction).normalized); }
    }

    private void updateHighlight()
    {
        if (highlighted == null || !HasBody) { return; }
        var seconds = Time.unscaledTime - highlightStart;
        if (seconds > highlightTime || KethaneData.Current[resource.Resource][body] != highlightedData)
        {
            endHighlight();
            return;
        }
        var flash = Mathf.PingPong(seconds / flashTime, 1);
        setFieldColor(highlightedData, highlighted, Color32.Lerp(getFieldColor(resource, highlightedData, highlighted), Color.white, flash));
    }

    private void endHighlight()
    {
        if (highlighted == null) { return; }
        // draws it again, if it is still in the map
        fieldColors.Remove(highlighted);
        nextFieldCheck = 0;
        highlighted = null;
        highlightedData = null;
    }

    // The camera is always turned around the middle of its target: first the heading, then the pitch.
    private static void turnCamera(CelestialBody body, Vector3 direction)
    {
        var camera = PlanetariumCamera.fetch;
        if (camera == null) { return; }
        if (camera.target != body.MapObject) { camera.SetTarget(body.MapObject); }
        camera.camPitch = Mathf.Asin(Mathf.Clamp(direction.y, -1, 1));
        camera.camHdg = Mathf.Atan2(-direction.x, -direction.z) - (float)(Planetarium.InverseRotAngle * Math.PI / 180);
        camera.SetDistance(Mathf.Min(camera.Distance, (float)body.Radius * ScaledSpace.InverseScaleFactor * highlightDistance));
    }
}
