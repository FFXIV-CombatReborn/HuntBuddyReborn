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

		using (M3Card.Begin(
			"appearance_window",
			"Window",
			FontAwesomeIcon.WindowMaximize,
			M3.Scheme.Secondary,
			subtitle: "Also available from the window options menu in the top-right bar.")) {
			bool pinned = this.IsPinned;
			if (this.AllowPinning && M3Widgets.RowSwitch(
				"Pin window",
				ref pinned,
				"Locks the window in place and keeps Escape from closing it.")) {
				this.IsPinned = pinned;
			}

			bool clickthrough = this.IsClickthrough;
			if (this.AllowClickthrough && M3Widgets.RowSwitch(
				"Clickthrough",
				ref clickthrough,
				"Lets clicks pass through the window. Use the top-right toggle to turn it back off.")) {
				this.IsClickthrough = clickthrough;
			}

			float opacity = (this.WindowOpacity ?? 1f) * 100f;
			if (M3Widgets.RowDragFloat(
				"Window opacity",
				ref opacity,
				10f,
				100f,
				"%.0f%%",
				"Adjusts the transparency of the window and its contents.",
				step: 5f)) {
				float normalized = MathF.Round(opacity) / 100f;
				this.WindowOpacity = normalized >= 0.995f ? null : normalized;
			}

			float blur = (this.BackgroundBlur ?? 0f) * 100f;
			if (this.AllowBackgroundBlur && M3Widgets.RowDragFloat(
				"Background blur",
				ref blur,
				0f,
				100f,
				"%.0f%%",
				"Blurs the game world behind the window.",
				step: 5f)) {
				float normalized = MathF.Round(blur) / 100f;
				this.BackgroundBlur = normalized <= 0.005f ? null : normalized;
			}

			bool hasWindowOverrides = this.IsPinned || this.IsClickthrough || this.IsTopMost || this.BgAlpha.HasValue || this.WindowOpacity.HasValue || this.BackgroundBlur.HasValue;
			if (M3Widgets.Button(
				"##appearance_reset_window",
				"Reset window",
				M3ButtonStyle.Text,
				FontAwesomeIcon.Undo,
				enabled: hasWindowOverrides)) {
				this.IsPinned = false;
				this.IsClickthrough = false;
				this.IsTopMost = false;
				this.BgAlpha = null;
				this.WindowOpacity = null;
				this.BackgroundBlur = null;
			}
		}
	}
}
