using KethaneParticles;
using UnityEngine;

namespace Kethane.Modules.Particles;

/// <summary>
/// A place on a part where particles come out, such as the gas of a drill.
/// </summary>
public class KethaneParticleEmitter : PartModule
{
    ParticleManager.Emitter emitter;

    bool bad;
    public bool Emit
    {
        get
        {
            if (emitter != null)
            {
                return emitter.enabled;
            }
            return false;
        }
        set
        {
            if (!bad && value && emitter == null)
            {
                emitter = ParticleManager.CreateEmitter(System);
                if (emitter == null)
                {
                    bad = true;
                    return;
                }
                emitter.position = position;
                SetDirection(direction);
            }
            if (emitter != null)
            {
                emitter.enabled = value;
            }
        }
    }

    public float Rate
    {
        get
        {
            if (emitter != null)
            {
                return emitter.rate;
            }
            return 0;
        }
        set
        {
            if (emitter == null)
            {
                Emit = false;
            }
            if (emitter != null)
            {
                emitter.rate = value;
            }
        }
    }

    public Vector3 Position
    {
        get
        {
            if (emitter != null)
            {
                return emitter.position;
            }
            return position;
        }
        set
        {
            if (emitter == null)
            {
                Emit = false;
            }
            if (emitter != null)
            {
                emitter.position = value;
            }
            position = value;
        }
    }

    public Vector3 Direction
    {
        get
        {
            if (emitter != null)
            {
                return emitter.direction;
            }
            return Vector3.up;
        }
        set
        {
            if (emitter == null)
            {
                Emit = false;
            }
            if (emitter != null)
            {
                SetDirection(value);
            }
            direction = value;
        }
    }

    // The spread axes are perpendicular to the direction, so they have
    // to follow it whenever it changes.
    void SetDirection(Vector3 dir)
    {
        dir = dir.normalized;
        emitter.direction = dir;
        Utils.CalcAxes(dir, out emitter.spreadX, out emitter.spreadY);
        emitter.spreadX *= spread.x;
        emitter.spreadY *= spread.y;
    }

    [KSPField(isPersistant = false)]
    public string Label;

    [KSPField(isPersistant = false)]
    public string System;

    [KSPField(isPersistant = false)]
    public Vector3 position;

    [KSPField(isPersistant = false)]
    public Vector3 direction = Vector3.up;

    [KSPField(isPersistant = false)]
    public Vector2 spread;

    public override void OnLoad(ConfigNode config)
    {
    }

    public override void OnSave(ConfigNode config)
    {
    }

    public override void OnStart(StartState state)
    {
        if (!HighLogic.LoadedSceneIsFlight) { return; }
    }

    // Without this a destroyed part keeps emitting at its last position.
    void OnDestroy()
    {
        ParticleManager.DestroyEmitter(emitter);
        emitter = null;
    }
}
