using System.Collections.Generic;
using Kethane.Windows.Map;
using KSP.UI;
using KSP.UI.Screens.Flight;
using KSP.UI.Screens.Mapview;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Kethane.Windows;

/// <summary>
/// Is the mouse over a part of the game's UI (and not over the map)?
/// </summary>
internal static class StockUI
{
    // the space that a stock dialog keeps free, on the left and right together
    public const float DialogMargins = 12;

    // the metal ring around the ball, relative to the ball itself
    private const float NavBallFrame = 1.25f;

    private static readonly List<RaycastResult> results = new List<RaycastResult>();
    private static MeshFilter ball;

    public static bool IsPointerOver()
    {
        return PauseMenu.exists && PauseMenu.isOpen || MapWindow.IsPointerOver() || LogbookWindow.IsPointerOver() || FieldsWindow.IsPointerOver() || isOverWindow() || isOverNavBall();
    }

    // Windows, panels, buttons, ... of the game and of mods that use the
    // same UI system.
    private static bool isOverWindow()
    {
        var events = EventSystem.current;
        if (events == null) { return false; }

        results.Clear();
        events.RaycastAll(new PointerEventData(events) { position = Input.mousePosition }, results);
        foreach (var result in results)
        {
            // the icons of vessels and orbits belong to the map
            if (result.gameObject.GetComponentInParent<MapNode>() == null) { return true; }
        }
        return false;
    }

    // The ball is a 3D model, which the event system does not see.
    private static bool isOverNavBall()
    {
        if (!HighLogic.LoadedSceneIsFlight || UIMasterController.Instance == null) { return false; }
        if (ball == null)
        {
            var navBall = Object.FindObjectOfType<NavBall>();
            if (navBall == null || navBall.navBall == null) { return false; }
            ball = navBall.navBall.GetComponentInChildren<MeshFilter>();
        }
        var camera = UIMasterController.Instance.uiCamera;
        if (ball == null || ball.sharedMesh == null || camera == null) { return false; }

        // from the mesh, because the renderer's bounds grow as the ball turns
        var bounds = ball.sharedMesh.bounds;
        var middle = ball.transform.TransformPoint(bounds.center);
        var radius = bounds.extents.x * Mathf.Abs(ball.transform.lossyScale.x);
        Vector2 center = camera.WorldToScreenPoint(middle);
        Vector2 edge = camera.WorldToScreenPoint(middle + camera.transform.right * radius);
        return Vector2.Distance(center, Input.mousePosition) <= Vector2.Distance(center, edge) * NavBallFrame;
    }
}
