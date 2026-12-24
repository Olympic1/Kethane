using System;
using UnityEngine;

namespace KethaneParticles
{

	public class GradientCfg
	{
		public Gradient gradient { get; private set; }

		public Color this [int index]
		{
			get {
				Color c = gradient.colorKeys[index].color;
				c.a = gradient.alphaKeys[index].alpha;
				return c;
			}
			set {
				// colorKeys/alphaKeys return copies: change them and
				// assign them back, or nothing happens
				var colors = gradient.colorKeys;
				var alphas = gradient.alphaKeys;
				colors[index].color = value;
				alphas[index].alpha = value.a;
				gradient.SetKeys (colors, alphas);
			}
		}

		public GradientCfg ()
		{
			gradient = new Gradient ();
		}

		public void Load (ConfigNode node)
		{
			var keys = node.GetValues ("key");
			var colors = new GradientColorKey[keys.Length];
			var alphas = new GradientAlphaKey[keys.Length];
			for (int i = 0; i < keys.Length; i++) {
				var vals = Utils.ParseFloatArray (keys[i]);
				if (vals == null || vals.Length < 4) {
					Debug.Log ($"[GradientCfg] key {i}: need at least 4 numbers: x, r, g, b[, a]: {keys[i]}");
				} else {
					var c = new Color (vals[1], vals[2], vals[3]);
					float a = 1;
					if (vals.Length > 4) {
						a = vals[4];
					}
					if (vals.Length > 5) {
						Debug.Log ($"[GradientCfg] key {i}: ignoring excess values: {keys[i]}");
					}
					colors[i] = new GradientColorKey (c, vals[0]);
					alphas[i] = new GradientAlphaKey (a, vals[0]);
				}
			}
			gradient.colorKeys = colors;
			gradient.alphaKeys = alphas;
		}
	}

}
