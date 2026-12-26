using HuntBuddy.Models;

using Newtonsoft.Json.Linq;

namespace HuntBuddy.Config;

internal static class LegacyConfig {
	private const int AccentVersion = 1;

	public static JObject Convert(JObject root) {
		if (root["Version"] is not { Type: JTokenType.Integer } version || version.Value<long>() < AccentVersion) {
			root.Remove(nameof(Configuration.UiAccentColor));
		}

		return root;
	}
}
