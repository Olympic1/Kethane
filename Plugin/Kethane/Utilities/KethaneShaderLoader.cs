using System.Collections.Generic;
using KethaneParticles;
using UnityEngine;

namespace Kethane.Utilities;

/// <summary>
/// Loads the shaders from kethane.ksp.
/// </summary>
[KSPAddon(KSPAddon.Startup.Instantly, true)]
public class KethaneShaderLoader : MonoBehaviour
{
    const string gamedata = "GameData/Kethane/";
    static Dictionary<string, Shader> shaderDictionary = null;
    public static bool loaded = false;

    private void Start()
    {
        ParticleSystemCfg.FindShader = FindShader;
        LoadShaders();
    }

    private void LoadShaders()
    {
        string kethane_bundle = "kethane.ksp";

        if (shaderDictionary == null)
        {
            shaderDictionary = new Dictionary<string, Shader>();
            string root = KSPUtil.ApplicationRootPath;
            string path = root + gamedata + kethane_bundle;

            var bundle = AssetBundle.LoadFromFile(path);
            if (!bundle)
            {
                Log.Info(string.Format("Could not load {0}", kethane_bundle));
                return;
            }

            Shader[] shaders = bundle.LoadAllAssets<Shader>();

            foreach (Shader shader in shaders)
            {
                Log.Info(string.Format("Shader {0} loaded", shader.name));
                shaderDictionary[shader.name] = shader;
            }
            bundle.Unload(false);

            loaded = true;
        }
    }

    public static Shader FindShader(string name)
    {
        if (shaderDictionary == null)
        {
            Log.Info("Trying to find shader before assets loaded");
            return null;
        }
        if (shaderDictionary.ContainsKey(name))
        {
            return shaderDictionary[name];
        }
        Log.Info("Could not find shader " + name);
        return null;
    }
}
