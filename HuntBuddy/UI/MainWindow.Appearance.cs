using System;
using System.Numerics;

using Dalamud.Interface;

using ECommons.DalamudServices;

using HuntBuddy.Models;

using RebornMaterial;

namespace HuntBuddy.UI;

public partial class MainWindow {
	private const float ScaleStep = 0.05f;
	private const float MotionStepPercent = 5f;

	private static readonly M3ColorChoice[] accentPresets = M3Appearance.AccentPresets("Gold", Configuration.DefaultAccent);

	private void DrawAppearancePage() {
		Configuration cfg = Plugin.Instance.Configuration;

		using (M3Card.Begin(
			"appearance_theme",
			"Theme",
			FontAwesomeIcon.Palette,
			subtitle: "Applies to every Hunt Buddy Reborn window.")) {
			Vector4 accent = cfg.UiAccentColor;
			if (M3Widgets.RowColorChoices(
				"Accent color",
				ref accent,
				accentPresets,
				"The whole color scheme is built from this one color. Pick a preset, or the last swatch for your own color.")) {
				cfg.UiAccentColor = accent with { W = 1f };
				this.savePending = true;
			}

			float textScale = cfg.UiTextScale;
			if (M3Widgets.RowDragFloat(
				"Text size",
				ref textScale,
				0.75f,
				2f,
				"%.2fx",
				"Scales the text, on top of Dalamud's own font size.",
				step: ScaleStep)) {
				cfg.UiTextScale = MathF.Round(textScale, 2);
				this.savePending = true;
			}

			float elementScale = cfg.UiElementScale;
			if (M3Widgets.RowDragFloat(
				"Control size",
				ref elementScale,
				0.75f,
				2f,
				"%.2fx",
				"Scales buttons, switches, fields and the other controls.",
				step: ScaleStep)) {
				cfg.UiElementScale = MathF.Round(elementScale, 2);
				this.savePending = true;
			}

			float paddingScale = cfg.UiPaddingScale;
			if (M3Widgets.RowDragFloat(
				"Spacing",
				ref paddingScale,
				0.5f,
				2f,
				"%.2fx",
				"Scales the space around and between things, without resizing them.",
				step: ScaleStep)) {
				cfg.UiPaddingScale = MathF.Round(paddingScale, 2);
				this.savePending = true;
			}

			bool dalamudReducedMotion = Svc.PluginInterface.UiBuilder.ShouldUseReducedMotion;
			float motionPercent = cfg.UiMotionScale * 100f;
			if (M3Widgets.RowDragFloat(
				"Animation length",
				ref motionPercent,
				0f,
				200f,
				"%.0f%%",
				dalamudReducedMotion
					? "Dalamud's Reduced Motion setting is active, so animations are currently off."
					: "How long animations take, such as folding a window or opening a card. 0% turns them off.",
				step: MotionStepPercent,
				enabled: !dalamudReducedMotion)) {
				cfg.UiMotionScale = MathF.Round(motionPercent) / 100f;
				this.savePending = true;
			}

			bool compactLayout = cfg.UiCompactLayout;
			if (M3Widgets.RowSwitch(
				"Compact layout",
				ref compactLayout,
				"Tighter padding and shorter rows, so more fits on screen.")) {
				cfg.UiCompactLayout = compactLayout;
				this.savePending = true;
			}

			bool inlineDescriptions = cfg.UiInlineDescriptions;
			if (M3Widgets.RowSwitch(
				"Inline descriptions",
				ref inlineDescriptions,
				"Show each setting's description under its name. Turn it off to show descriptions on hover instead.")) {
				cfg.UiInlineDescriptions = inlineDescriptions;
				this.savePending = true;
			}

			bool iconSidebar = cfg.UiIconSidebar;
			if (M3Widgets.RowSwitch(
				"Icons-only sidebar",
				ref iconSidebar,
				"Turn the sidebar into a narrow strip of icons. Hover an icon to see its name.")) {
				cfg.UiIconSidebar = iconSidebar;
				this.savePending = true;
			}

			bool isDefault = cfg is { UiTextScale: 1f, UiElementScale: 1f, UiPaddingScale: 1f, UiMotionScale: 1f };
			if (M3Widgets.Button(
				"##appearance_reset_sizes",
				"Reset sizes",
				M3ButtonStyle.Text,
				FontAwesomeIcon.Undo,
				enabled: !isDefault)) {
				cfg.UiTextScale = 1f;
				cfg.UiElementScale = 1f;
				cfg.UiPaddingScale = 1f;
				cfg.UiMotionScale = 1f;
				this.savePending = true;
			}
		}

		DrawWindowAppearanceCard(
			"appearance_window",
			"Window",
			FontAwesomeIcon.WindowMaximize,
			"Also available from the window options menu in the top-right bar.",
			this);

		DrawWindowAppearanceCard(
			"appearance_compact_window",
			"Compact Window",
			FontAwesomeIcon.CompressAlt,
			"Also available from the compact window's options menu in its top-right bar.",
			Plugin.Instance.CompactWindow);

		DrawWindowAppearanceCard(
			"appearance_local_window",
			"Local Hunts Window",
			FontAwesomeIcon.LayerGroup,
			"Also available from the local hunts window's options menu in its top-right bar.",
			Plugin.Instance.LocalHuntsWindow);
	}

	private static void DrawWindowAppearanceCard(string id, string title, FontAwesomeIcon icon, string subtitle, M3FoldWindow window) {
		using (M3Card.Begin(
			id,
			title,
			icon,
			M3.Scheme.Secondary,
			subtitle: subtitle)) {
			bool pinned = window.IsPinned;
			if (window.AllowPinning && M3Widgets.RowSwitch(
				$"Pin window##{id}_pin",
				ref pinned,
				"Locks the window in place and keeps Escape from closing it.")) {
				window.IsPinned = pinned;
			}

			bool clickthrough = window.IsClickthrough;
			if (window.AllowClickthrough && M3Widgets.RowSwitch(
				$"Clickthrough##{id}_clickthrough",
				ref clickthrough,
				"Lets clicks pass through the window. Use the top-right toggle to turn it back off.")) {
				window.IsClickthrough = clickthrough;
			}

			float opacity = (window.WindowOpacity ?? 1f) * 100f;
			if (M3Widgets.RowDragFloat(
				$"Window opacity##{id}_opacity",
				ref opacity,
				10f,
				100f,
				"%.0f%%",
				"Adjusts the transparency of the window and its contents.",
				step: 5f)) {
				float normalized = MathF.Round(opacity) / 100f;
				window.WindowOpacity = normalized >= 0.995f ? null : normalized;
			}

			float blur = (window.BackgroundBlur ?? 0f) * 100f;
			if (window.AllowBackgroundBlur && M3Widgets.RowDragFloat(
				$"Background blur##{id}_blur",
				ref blur,
				0f,
				100f,
				"%.0f%%",
				"Blurs the game world behind the window.",
				step: 5f)) {
				float normalized = MathF.Round(blur) / 100f;
				window.BackgroundBlur = normalized <= 0.005f ? null : normalized;
			}

			bool hasWindowOverrides = window.IsPinned || window.IsClickthrough || window.IsTopMost || window.BgAlpha.HasValue || window.WindowOpacity.HasValue || window.BackgroundBlur.HasValue;
			if (M3Widgets.Button(
				$"##{id}_reset",
				"Reset window",
				M3ButtonStyle.Text,
				FontAwesomeIcon.Undo,
				enabled: hasWindowOverrides)) {
				window.IsPinned = false;
				window.IsClickthrough = false;
				window.IsTopMost = false;
				window.BgAlpha = null;
				window.WindowOpacity = null;
				window.BackgroundBlur = null;
			}
		}
	}
}
