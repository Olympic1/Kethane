using System;
using GeodesicGrid;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Deposits
{
    public class BodyResourceData
    {
        private readonly CellSet scans;
        // counted once, and kept up to date by ScanCell
        private uint scannedCells;

        public IBodyResources Resources { get; private set; }

        protected BodyResourceData(IBodyResources resources, CellSet scans)
        {
            Resources = resources;
            this.scans = scans;
            foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
            {
                if (scans[cell]) { scannedCells++; }
            }
        }

        // the scanned part of the body, from 0 to 1
        public double ScannedFraction
        {
            get { return (double)scannedCells / Cell.CountAtLevel(KethaneData.GridLevel); }
        }

        public bool IsCellScanned(Cell cell)
        {
            return scans[cell];
        }

        public void ScanCell(Cell cell)
        {
            if (scans[cell]) { return; }
            scans[cell] = true;
            scannedCells++;
        }

        public static BodyResourceData Load(IResourceGenerator generator, CelestialBody body, ConfigNode bodyNode)
        {
            if (bodyNode == null) { bodyNode = new ConfigNode(); }
            var resources = generator.Load(body, bodyNode.GetNode("GeneratorData"));
            var scans = new CellSet(KethaneData.GridLevel);

            var scanMask = bodyNode.GetValue("ScanMask");
            if (scanMask != null)
            {
                try
                {
                    scans = new CellSet(KethaneData.GridLevel, Misc.FromBase64String(scanMask));
                }
                catch (FormatException e)
                {
                    Debug.LogError(String.Format("[Kethane] Failed to parse {0} scan string, resetting ({1})", body.name, e.Message));
                }
            }

            return new BodyResourceData(resources, scans);
        }

        public void Save(ConfigNode bodyNode)
        {
            bodyNode.AddValue("ScanMask", Misc.ToBase64String(scans.ToByteArray()));

            var node = Resources.Save() ?? new ConfigNode();
            node.name = "GeneratorData";
            bodyNode.AddNode(node);
        }
    }
}
