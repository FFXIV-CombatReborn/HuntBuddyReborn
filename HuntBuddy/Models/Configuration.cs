using System.Collections.Generic;
using System.Numerics;

using HuntBuddy.Config;

using RebornMaterial;

namespace HuntBuddy.Models;

[ConfigNode("general")]
[ConfigNode("alerts")]
[ConfigNode("local")]
[ConfigNode("compact")]
[ConfigNode("icons")]
[ConfigNode("marks")]
[ConfigNode("esp")]
[ConfigNode("interface")]
public class Configuration: IM3Settings {
	public static readonly Vector4 DefaultAccent = M3ColorMath.FromRgb(0x8B5917);

	[Node("general")]
	[Setting("Include hunt area on map by default", "Show an approximate general area around the flagged location. Hold [SHIFT] when clicking a map button to toggle.")]
	public bool IncludeAreaOnMap { get; set; }

	[Node("general")]
	[Setting("Suppress chat warning about B-rank locations", "Hide the chat notice when '/hbr next' picks a B-rank mark.")]
	public bool SuppressEliteMarkLocationWarning { get; set; }

	[Node("general")]
	[Setting("Ignore close hotkey", "Prevent Escape from closing the Hunt Buddy Reborn window.")]
	public bool IgnoreCloseHotkey { get; set; }

	[Node("general")]
	[Setting("Auto-flag next target on bill completion", "Automatically flag the next incomplete hunt target when you finish a target in your current zone.")]
	public bool AutoFlagNextOnComplete { get; set; }

	[Node("alerts")]
	[Setting("Alert when a needed achievement mark spawns", "Show a toast and echo a clickable map link when a needed B, A, or S-rank mark is detected in your zone.")]
	public bool AlertOnNeededMarkSpawn { get; set; } = true;

	[Node("alerts")]
	[DependsOn(nameof(AlertOnNeededMarkSpawn))]
	[Setting("Play sound on needed mark spawn", "Play an in-game chat sound effect alongside the spawn alert.")]
	public bool PlaySoundOnNeededMarkSpawn { get; set; }

	[Node("alerts")]
	[DependsOn(nameof(PlaySoundOnNeededMarkSpawn))]
	[SettingRange(1, 16, 1)]
	[Setting("Alert sound effect ID", "In-game chat sound effect ID (1-16) played for needed mark alerts.")]
	public int AlertSoundEffectId { get; set; } = 6;

	[Node("local")]
	[Setting("Show hunts in local area", "Display an overlay window with active hunt targets in your current zone.")]
	public bool ShowLocalHunts { get; set; }

	[Node("local")]
	[DependsOn(nameof(ShowLocalHunts))]
	[Setting("Show icons of hunts in local area", "Display the hunt mark bill illustration below each entry in the local hunts overlay.")]
	public bool ShowLocalHuntIcons { get; set; }

	[Node("local")]
	[DependsOn(nameof(ShowLocalHunts))]
	[Setting("Hide background of local hunts window", "Make the local hunts overlay transparent.")]
	public bool HideLocalHuntBackground { get; set; }

	[Node("local")]
	[DependsOn(nameof(ShowLocalHunts))]
	[Setting("Hide completed targets in local hunts window", "Automatically hide targets once their required kills are reached.")]
	public bool HideCompletedHunts { get; set; }

	[Node("compact")]
	[Setting("Show compact hunt bills window", "Display a small window listing every active hunt bill target with kill progress and quick map, teleport, and XivEsp buttons.")]
	public bool ShowCompactWindow { get; set; }

	[Node("compact")]
	[Setting("Hide completed targets in compact window", "Hide targets, zones, and expansions once all their required kills are reached.")]
	public bool CompactHideCompleted { get; set; }

	[Node("icons")]
	[SettingRange(0.2, 2, 0.05, Format = "%.2fx")]
	[Setting("Hunt icon scale", "Scale factor for hunt mark preview icons.")]
	public float IconScale { get; set; } = 1f;

	[Node("icons")]
	[Setting("Hunt icon background colour", "Background colour drawn behind hunt mark icons.", Keywords = "color", AllowTransparency = true)]
	public Vector4 IconBackgroundColour { get; set; } = new(0.76f, 0.75f, 0.76f, 0.8f);

	[Node("marks")]
	[Setting("Hide completed Mark achievements", "Leave finished achievements out of the Mark Achievements pages.")]
	public bool HideCompletedMarkAchievements { get; set; }

	[Node("marks")]
	public Dictionary<ulong, CharacterMarkProgress> CharacterMarkProgress { get; set; } = [];

	[Node("esp")]
	[Setting("Enable XivEsp plugin integration", "Add quick XivEsp search buttons next to hunt marks.")]
	public bool EnableXivEspIntegration { get; set; }

	[Node("esp")]
	[DependsOn(nameof(EnableXivEspIntegration))]
	[Setting("Set XivEsp search on '/hbr next'", "Automatically update XivEsp's search to the mark selected by '/hbr next'.")]
	public bool AutoSetEspSearchOnNextHuntCommand { get; set; }

	[Node("interface")]
	[Setting("Accent color", "The whole color scheme is built from this one color. Pick a preset, or the last swatch for your own color.", Keywords = "theme colour")]
	public Vector4 UiAccentColor { get; set; } = DefaultAccent;

	[Node("interface")]
	[SettingRange(M3Appearance.MinTextScale, M3Appearance.MaxTextScale, 0.05, Format = "%.2fx")]
	[Setting("Text size", "Scales the text, on top of Dalamud's own font size.", Keywords = "font scale")]
	public float UiTextScale { get; set; } = 1f;

	[Node("interface")]
	[SettingRange(M3.MinTextContrast, M3.MaxTextContrast, 0.05, Format = "%.0f%%", DisplayFactor = 100f)]
	[Setting("Text contrast", "Brightens text and descriptions against the background. 0% is the standard look.")]
	public float UiTextContrast { get; set; }

	[Node("interface")]
	[SettingRange(M3Appearance.MinElementScale, M3Appearance.MaxElementScale, 0.05, Format = "%.2fx")]
	[Setting("Control size", "Scales buttons, switches, fields and the other controls.")]
	public float UiElementScale { get; set; } = 1f;

	[Node("interface")]
	[SettingRange(M3Appearance.MinPaddingScale, M3Appearance.MaxPaddingScale, 0.05, Format = "%.2fx")]
	[Setting("Spacing", "Scales the space around and between things, without resizing them.", Keywords = "padding")]
	public float UiPaddingScale { get; set; } = 1f;

	[Node("interface")]
	[SettingRange(M3Appearance.MinMotionScale, M3Appearance.MaxMotionScale, 0.05, Format = "%.0f%%", DisplayFactor = 100f)]
	[Setting("Animation length", "How long animations take, such as folding a window or opening a card. 0% turns them off.", Keywords = "motion")]
	public float UiMotionScale { get; set; } = 1f;

	[Node("interface")]
	[Setting("Compact layout", "Tighter padding and shorter rows, so more fits on screen.")]
	public bool UiCompactLayout { get; set; }

	[Node("interface")]
	[Setting("Inline descriptions", "Show each setting's description under its name. Turn it off to show descriptions on hover instead.")]
	public bool UiInlineDescriptions { get; set; } = true;

	[Node("interface")]
	[Setting("Icons-only sidebar", "Turn the sidebar into a narrow strip of icons. Hover an icon to see its name.")]
	public bool UiIconSidebar { get; set; }

	[Node("interface")]
	public Dictionary<string, float> WindowOpacities {
		get;
		set => field = M3WindowAppearanceStore.NormalizeOpacities(value);
	} = [];

	[Node("interface")]
	public Dictionary<string, float> WindowBlurs {
		get;
		set => field = M3WindowAppearanceStore.NormalizeBlurs(value);
	} = [];

	bool IM3Settings.UiDescriptionTooltips => !this.UiInlineDescriptions;

	public static void Save() => ConfigStore.Instance?.MarkChanged();
}
