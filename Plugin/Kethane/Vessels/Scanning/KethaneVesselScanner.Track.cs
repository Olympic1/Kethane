using System;
using Kethane.Deposits;
using Kethane.Story;
using Kethane.Windows.Map;
using UnityEngine;

namespace Kethane.Vessels.Scanning;

/// <remarks>
/// The cells on the track of the vessel.
/// </remarks>
public partial class KethaneVesselScanner
{
    // Scans the track of the last seconds, or only what is below the vessel now
    // if it is not on rails (steps are short then).
    void Scan(KethaneProtoDetector detector, double altitude, double seconds, ref bool found, ref bool foundDeposit)
    {
        var body = vessel.mainBody;
        double halfAngle = ScanArea.GetHalfAngle(body.Radius, altitude, detector.FieldOfView);
        if (!vessel.packed || vessel.LandedOrSplashed || vessel.orbit == null || vessel.orbit.referenceBody != body)
        {
            var direction = body.transform.InverseTransformPoint(vessel.transform.position);
            ScanCells(detector, direction, halfAngle, ref found, ref foundDeposit);
            return;
        }

        double now = Planetarium.GetUniversalTime();
        // about how far the vessel moved over the ground, in radians
        double distance = Math.Max(body.Radius, vessel.orbit.getRelativePositionAtUT(now).magnitude);
        double travelled = seconds * (vessel.orbit.getOrbitalVelocityAtUT(now).magnitude / distance + Math.Abs(TurnRate(body)));
        // overlap the looks, so that the edges of the track are straight
        double spacing = Math.Max(halfAngle * 0.5, Math.PI / 180);
        int looks = (int)Math.Min(MaxLooks, Math.Ceiling(travelled / spacing));
        looks = Math.Max(1, looks);
        for (int i = 0; i < looks; i++)
        {
            double ago = seconds * i / looks;
            var position = vessel.orbit.getRelativePositionAtUT(now - ago);
            double height = position.magnitude - body.Radius;
            // the first look is now, which has been checked already
            if (i > 0 && (height <= 0 || height >= detector.DetectingHeight))
            {
                continue;
            }
            // orbits have y and z swapped
            Vector3 direction = body.transform.InverseTransformDirection(position.xzy);
            direction = TurnBack(direction, ago * TurnRate(body));
            if (i > 0)
            {
                halfAngle = ScanArea.GetHalfAngle(body.Radius, height, detector.FieldOfView);
            }
            ScanCells(detector, direction, halfAngle, ref found, ref foundDeposit);
        }
    }

    // radians per second, to the east
    internal static double TurnRate(CelestialBody body)
    {
        return body.rotates && body.rotationPeriod != 0 ? 2 * Math.PI / body.rotationPeriod : 0;
    }

    // The body was turned less far to the east before, so the same place in the
    // sky was above a place further east.
    static Vector3 TurnBack(Vector3 direction, double angle)
    {
        float sin = (float)Math.Sin(angle);
        float cos = (float)Math.Cos(angle);
        return new Vector3(direction.x * cos - direction.z * sin, direction.y, direction.x * sin + direction.z * cos);
    }

    void ScanCells(KethaneProtoDetector detector, Vector3 direction, double halfAngle, ref bool found, ref bool foundDeposit)
    {
        var body = vessel.mainBody;
        ScanArea.Find(direction, halfAngle, cells);
        for (int j = detector.resources.Count; j-- > 0;)
        {
            var data = KethaneData.Current.GetBodyData(detector.resources[j], body);
            if (data == null)
            {
                continue;
            }
            for (int i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (data.IsCellScanned(cell))
                {
                    continue;
                }
                data.ScanCell(cell);
                found = true;
                if (data.Resources.GetQuantity(cell) != null)
                {
                    foundDeposit = true;
                    Logbook.OnDepositScanned(detector.resources[j], body);
                }
                if (MapOverlay.Instance != null)
                {
                    MapOverlay.Instance.RefreshCellColor(cell, body);
                }
            }
        }
    }
}
