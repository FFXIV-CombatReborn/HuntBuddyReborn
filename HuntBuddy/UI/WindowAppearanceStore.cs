using System;
using System.Collections.Generic;

using Dalamud.Interface.Windowing;

using RebornMaterial;

namespace HuntBuddy.UI;

internal sealed class WindowAppearanceStore {
	private readonly Dictionary<string, (float? Opacity, float? Blur)> known = [];

	public bool Sync(WindowSystem windowSystem, Dictionary<string, float> opacities, Dictionary<string, float> blurs) {
		bool changed = false;
		foreach (Window window in windowSystem.Windows) {
			if (window is not M3FoldWindow fold) {
				continue;
			}

			string id = StableId(window.WindowName);
			if (!this.known.TryGetValue(id, out (float? Opacity, float? Blur) last)) {
				fold.WindowOpacity = opacities.TryGetValue(id, out float opacity) ? NormalizeOpacity(opacity) : null;
				fold.BackgroundBlur = blurs.TryGetValue(id, out float blur) ? NormalizeBlur(blur) : null;
				this.known[id] = (fold.WindowOpacity, fold.BackgroundBlur);
				continue;
			}

			(float? Opacity, float? Blur) current = (fold.WindowOpacity, fold.BackgroundBlur);
			if (current == last) {
				continue;
			}

			this.known[id] = current;
			Store(opacities, id, NormalizeOpacity(current.Opacity));
			Store(blurs, id, NormalizeBlur(current.Blur));
			changed = true;
		}

		return changed;
	}

	public static Dictionary<string, float> NormalizeOpacities(Dictionary<string, float>? values) => Normalize(values, NormalizeOpacity);

	public static Dictionary<string, float> NormalizeBlurs(Dictionary<string, float>? values) => Normalize(values, NormalizeBlur);

	private static Dictionary<string, float> Normalize(Dictionary<string, float>? values, Func<float?, float?> normalize) {
		Dictionary<string, float> result = [];
		if (values == null) {
			return result;
		}

		foreach ((string id, float value) in values) {
			if (!string.IsNullOrEmpty(id) && normalize(value) is { } normalized) {
				result[id] = normalized;
			}
		}

		return result;
	}

	private static float? NormalizeOpacity(float? value) =>
		value is not { } opacity || float.IsNaN(opacity) || opacity >= 0.995f ? null : Math.Clamp(opacity, 0.1f, 1f);

	private static float? NormalizeBlur(float? value) =>
		value is not { } blur || float.IsNaN(blur) || blur <= 0.005f ? null : Math.Clamp(blur, 0f, 1f);

	private static void Store(Dictionary<string, float> values, string id, float? value) {
		if (value is { } stored) {
			values[id] = stored;
		}
		else {
			values.Remove(id);
		}
	}

	private static string StableId(string windowName) {
		int index = windowName.IndexOf("###", StringComparison.Ordinal);
		return index >= 0 ? windowName[(index + 3)..] : windowName;
	}
}
