using System;
using System.IO;
using UnityEngine;

namespace Kethane.Utilities
{
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    internal class SettingsManager : MonoBehaviour
    {
        private static ConfigNode node;

        public static string GetValue(string key)
        {
            load();
            return node.GetValue(key);
        }

        public static void SetValue(string key, object value)
        {
            load();
            if (node.HasValue(key))
            {
                node.RemoveValue(key);
            }
            node.AddValue(key, value);
        }

        public static void Save()
        {
            load();
            Debug.Log("[Kethane] Saving settings");
            Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
            node.Save(settingsFile);
        }

        private static void load()
        {
            if (node != null) { return; }
            Debug.Log("[Kethane] Loading settings");
            moveOldFile();
            node = ConfigNode.Load(settingsFile) ?? new ConfigNode();
        }

        // Older versions kept the file next to the configs, where
        // ModuleManager took every changed setting for a changed config.
        private static void moveOldFile()
        {
            var oldFile = KSPUtil.ApplicationRootPath + "GameData/Kethane/settings.cfg";
            try
            {
                if (!File.Exists(oldFile) || File.Exists(settingsFile)) { return; }
                Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
                File.Move(oldFile, settingsFile);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kethane] Could not move the settings file: " + e.Message);
            }
        }

        private static string settingsFile
        {
            get { return KSPUtil.ApplicationRootPath + "GameData/Kethane/PluginData/settings.cfg"; }
        }

        public void Awake()
        {
            MonoBehaviour.DontDestroyOnLoad(this);
            load();
        }

        // Unity calls this on exit; the old Destroy() was never called.
        // Settings changed outside the map overlay (e.g. the scanning sound)
        // were only saved if the overlay happened to save later.
        public void OnApplicationQuit()
        {
            if (node != null)
            {
                Save();
            }
        }
    }
}
