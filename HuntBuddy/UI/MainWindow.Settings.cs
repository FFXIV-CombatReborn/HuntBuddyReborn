using System;
using System.Collections.Generic;
using System.Numerics;

using Dalamud.Interface;

using FFXIVClientStructs.FFXIV.Client.UI;

using HuntBuddy.Config;
using HuntBuddy.Models;

using RebornMaterial;

namespace HuntBuddy.UI;

public partial class MainWindow {
	private static readonly ConfigSetting<int> alertSoundSetting = ConfigSchema.Get<int>(nameof(Configuration.AlertSoundEffectId));
	private static readonly ConfigSetting<Vector4> iconBackgroundSetting = ConfigSchema.Get<Vector4>(nameof(Configuration.IconBackgroundColour));

	private static readonly M3SettingsPage settingsPage = new(
		SettingsPageId,
		"General",
		FontAwesomeIcon.SlidersH,
		"Map flags, local overlay, icons, and integrations",
		new M3SettingsGroup(
			"behavior",
			"Behavior & Map",
			FontAwesomeIcon.MapMarkedAlt,
			"Controls map flags, hotkeys, and next-target automation.",
			SettingRows.SwitchEntry(nameof(Configuration.IncludeAreaOnMap)),
			SettingRows.SwitchEntry(nameof(Configuration.SuppressEliteMarkLocationWarning)),
			SettingRows.SwitchEntry(nameof(Configuration.IgnoreCloseHotkey)),
			SettingRows.SwitchEntry(nameof(Configuration.AutoFlagNextOnComplete))),
		new M3SettingsGroup(
			"alerts",
			"Needed Mark Alerts",
			FontAwesomeIcon.Bell,
			"Alerts when an uncollected ARR, Heavensward, or Stormblood achievement mark spawns nearby.",
			SettingRows.SwitchEntry(nameof(Configuration.AlertOnNeededMarkSpawn)),
			SettingRows.SwitchEntry(nameof(Configuration.PlaySoundOnNeededMarkSpawn)),
			SettingRows.IntSliderEntry(nameof(Configuration.AlertSoundEffectId)),
			new M3SettingsEntry("Test alert sound", DrawTestSoundButton)),
		new M3SettingsGroup(
			"local",
			"Local Hunts Overlay",
			FontAwesomeIcon.LayerGroup,
			"Controls the compact HUD window for targets in your current map zone.",
			SettingRows.SwitchEntry(nameof(Configuration.ShowLocalHunts)),
			SettingRows.SwitchEntry(nameof(Configuration.ShowLocalHuntIcons)),
			SettingRows.SwitchEntry(nameof(Configuration.HideLocalHuntBackground)),
			SettingRows.SwitchEntry(nameof(Configuration.HideCompletedHunts))),
		new M3SettingsGroup(
			"compact",
			"Compact Window",
			FontAwesomeIcon.CompressAlt,
			"A small hunt bills tree grouped by expansion and zone. Toggle it with '/hbr mini'.",
			SettingRows.SwitchEntry(nameof(Configuration.ShowCompactWindow)),
			SettingRows.SwitchEntry(nameof(Configuration.CompactHideCompleted))),
		new M3SettingsGroup(
			"marks",
			"Mark Achievements",
			FontAwesomeIcon.Trophy,
			"Controls the Mark Achievements pages.",
			SettingRows.SwitchEntry(nameof(Configuration.HideCompletedMarkAchievements))),
		new M3SettingsGroup(
			"icons",
			"Hunt Icons",
			FontAwesomeIcon.Image,
			"Adjusts hunt bill icon tooltips and local overlay previews.",
			SettingRows.SliderEntry(nameof(Configuration.IconScale)),
			SettingRows.Entry(iconBackgroundSetting, static () => SettingRows.Color(iconBackgroundSetting))),
		new M3SettingsGroup(
			"esp",
			"Integrations",
			FontAwesomeIcon.Plug,
			"Third-party plugin integrations.",
			EspEntry(nameof(Configuration.EnableXivEspIntegration)),
			EspEntry(nameof(Configuration.AutoSetEspSearchOnNextHuntCommand))));

	private readonly List<M3SettingsSearchResult> settingsResults = [];

	private static M3SettingsEntry EspEntry(string key) {
		ConfigSetting<bool> setting = ConfigSchema.Get<bool>(key);
		return SettingRows.Entry(setting, () => DrawEspRow(setting));
	}

	private static void DrawEspRow(ConfigSetting<bool> setting) {
		bool available = Plugin.EspConsumer?.IsAvailable == true;
		SettingRows.Switch(setting, available, available ? null : "Needs the XivEsp plugin, which isn't installed or enabled.");
	}

	private static void DrawTestSoundButton() {
		Configuration cfg = Plugin.Instance.Configuration;
		if (M3Widgets.Button(
			"##test_alert_sound",
			"Test alert sound",
			M3ButtonStyle.Text,
			FontAwesomeIcon.VolumeUp,
			enabled: alertSoundSetting.Blocker(cfg) == null)) {
			UIGlobals.PlayChatSoundEffect((uint)Math.Clamp(cfg.AlertSoundEffectId, 1, 16));
		}
	}

	protected override void OnSearchChanged(string text) =>
		M3SettingsSearch.Find([settingsPage, appearancePage], text, this.settingsResults);
}
