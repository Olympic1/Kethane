using System;
using System.Collections.Generic;
using Kethane.Utilities;
using KethaneParticles;
using UnityEngine;

namespace Kethane.Modules.Particles;

/// <summary>
/// The particle systems of the flight, shared by all emitters of the same kind. Made when the first emitter needs
/// one.
/// </summary>
[KSPAddon(KSPAddon.Startup.Flight, false)]
public class ParticleManager : MonoBehaviour
{
    public class System
    {
        public ParticleSystem psystem;
        public ParticlePhysics physics;
    }

    public class Emitter
    {
        public bool enabled;
        public float rate;
        public Vector3 position;
        public Vector3 direction;
        public Vector3 spreadX;
        public Vector3 spreadY;
        public System system;

        public float emission;
    }

    static Dictionary<string, ConfigNode> systemCfg;
    static ParticleManager instance;

    Dictionary<string, System> systems;

    Emitter createEmitter(string system)
    {
        System sys;
        if (!systems.TryGetValue(system, out sys))
        {
            sys = createSystem(system);
            if (sys == null)
            {
                return null;
            }
            systems[system] = sys;
        }
        var emitter = new Emitter();
        emitter.system = sys;
        sys.physics.AddEmitter(emitter);
        return emitter;
    }

    public static Emitter CreateEmitter(string system)
    {
        if (instance == null)
        {
            return null;
        }
        return instance.createEmitter(system);
    }

    public static void DestroyEmitter(Emitter emitter)
    {
        if (emitter == null)
        {
            return;
        }
        emitter.enabled = false;
        // the system may already be gone during a scene change
        if (emitter.system != null && emitter.system.physics != null)
        {
            emitter.system.physics.RemoveEmitter(emitter);
        }
        emitter.system = null;
    }

    static System createSystem(string name)
    {
        ConfigNode node;
        System sys;

        if (!systemCfg.TryGetValue(name, out node))
        {
            Log.Info($"Particles: unknown system: {name}");
            return null;
        }

        var go = new GameObject($"KethaneParticleSystem:{name}");
        Log.Info($"Particles: creating {go.name}");
        var psys = new ParticleSystemCfg(go);
        psys.Load(node.GetNode("Particles"));
        sys = new System();
        sys.psystem = psys.psystem;
        sys.physics = go.AddComponent<ParticlePhysics>();
        sys.physics.psystem = psys.psystem;
        sys.physics.Load(node.GetNode("Physics"));
        sys.psystem.Play();
        return sys;
    }

    static void LoadSystemConfigs()
    {
        var dbase = GameDatabase.Instance;
        var node_list = dbase.GetConfigNodes("KethaneParticleSystem");

        systemCfg = new Dictionary<string, ConfigNode>();
        for (int i = 0; i < node_list.Length; i++)
        {
            var node = node_list[i];
            string name = node.GetValue("name");
            if (String.IsNullOrEmpty(name))
            {
                Log.Info($"Particles: skipping unnamed system");
                continue;
            }
            if (systemCfg.ContainsKey(name))
            {
                Log.Info($"Particles: duplicate system name: {name}");
                continue;
            }
            systemCfg[name] = node;
        }
    }

    // The particle systems simulate in world space, so they have to be
    // moved along with everything else when the origin shifts.
    void onFloatingOriginShift(Vector3d refPos, Vector3d nonFrame)
    {
        // same shift as KSP gives its own world space particles
        // (FloatingOrigin.offsetNonKrakensbane)
        Vector3 offset = -(Vector3)(refPos + nonFrame);
        foreach (var sys in systems.Values)
        {
            if (sys.physics != null)
            {
                sys.physics.Shift(offset);
            }
        }
    }

    void Awake()
    {
        instance = this;
        systems = new Dictionary<string, System>();
        if (systemCfg == null)
        {
            LoadSystemConfigs();
        }
        GameEvents.onFloatingOriginShift.Add(onFloatingOriginShift);
    }

    void OnDestroy()
    {
        Log.Info($"Particles: OnDestroy");
        GameEvents.onFloatingOriginShift.Remove(onFloatingOriginShift);
        if (instance == this)
        {
            instance = null;
        }
    }
}
