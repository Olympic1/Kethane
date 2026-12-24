using System;
using System.Globalization;
using UnityEngine;

namespace KethaneParticles
{

	public static class Utils
	{
		public static TEnum ToEnum<TEnum> (this string strEnumValue, TEnum defaultValue)
		{
			if (!Enum.IsDefined (typeof (TEnum), strEnumValue)) {
				return defaultValue;
			}

			return (TEnum) Enum.Parse (typeof (TEnum), strEnumValue);
		}

		static readonly char []comma = {','};

		// Config files always use '.' as the decimal separator, whatever
		// the user's locale is.
		public static bool TryParseFloat (string text, out float value)
		{
			return float.TryParse (text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
		}

		public static string []ParseArray (string text)
		{
			string []array = text.Split(comma, StringSplitOptions.RemoveEmptyEntries);
			for (int i = array.Length; i-- > 0; ) {
				array[i] = array[i].Trim();
			}
			return array;
		}

		// Returns null if any element is not a number.
		public static float []ParseFloatArray (string text)
		{
			if (text == null) {
				return null;
			}
			string []elements = ParseArray(text);
			float []values = new float[elements.Length];
			for (int i = elements.Length; i-- > 0; ) {
				if (!TryParseFloat (elements[i], out values[i])) {
					return null;
				}
			}
			return values;
		}

		// The Parse* helpers return defaultValue when the key is missing
		// or its value cannot be parsed.

		public static bool ParseBool (ConfigNode node, string name, bool defaultValue)
		{
			if (node.HasValue (name)) {
				bool val;
				if (bool.TryParse (node.GetValue (name), out val)) {
					return val;
				}
			}
			return defaultValue;
		}

		public static float ParseFloat (ConfigNode node, string name, float defaultValue)
		{
			if (node.HasValue (name)) {
				float val;
				if (TryParseFloat (node.GetValue (name), out val)) {
					return val;
				}
			}
			return defaultValue;
		}

		public static int ParseInt (ConfigNode node, string name, int defaultValue)
		{
			if (node.HasValue (name)) {
				int val;
				if (int.TryParse (node.GetValue (name), NumberStyles.Integer, CultureInfo.InvariantCulture, out val)) {
					return val;
				}
			}
			return defaultValue;
		}

		public static LayerMask ParseLayerMask (ConfigNode node, string name, LayerMask defaultValue)
		{
			if (node.HasValue (name)) {
				int val;
				if (!int.TryParse (node.GetValue (name), NumberStyles.Integer, CultureInfo.InvariantCulture, out val)) {
					return LayerMask.NameToLayer (node.GetValue (name));
				}
				return val;
			}
			return defaultValue;
		}

		public static Vector2 ParseVector2 (ConfigNode node, string name, Vector2 defaultValue)
		{
			if (node.HasValue (name)) {
				var values = ParseFloatArray (node.GetValue (name));
				if (values != null && values.Length >= 2) {
					return new Vector2 (values[0], values[1]);
				}
			}
			return defaultValue;
		}

		public static Vector3 ParseVector3 (ConfigNode node, string name, Vector3 defaultValue)
		{
			if (node.HasValue (name)) {
				var values = ParseFloatArray (node.GetValue (name));
				if (values != null && values.Length >= 3) {
					return new Vector3 (values[0], values[1], values[2]);
				}
			}
			return defaultValue;
		}

		public static void CalcAxes (Vector3 norm, out Vector3 X, out Vector3 Y)
		{
			Vector3 axis = Vector3.right;
			float n = Mathf.Abs (Vector3.Dot (norm, axis));
			if (Mathf.Abs (Vector3.Dot (norm, Vector3.forward)) < n) {
				axis = Vector3.forward;
				n = Mathf.Abs (Vector3.Dot (norm, axis));
			}
			if (Mathf.Abs (Vector3.Dot (norm, Vector3.up)) < n) {
				axis = Vector3.up;
				n = Mathf.Abs (Vector3.Dot (norm, axis));
			}
			// unit axes, so a caller's spread factors mean the same thing
			// whatever the length of norm
			Y = Vector3.Cross (norm, axis).normalized;
			X = Vector3.Cross (Y, norm).normalized;
		}
	}

}
