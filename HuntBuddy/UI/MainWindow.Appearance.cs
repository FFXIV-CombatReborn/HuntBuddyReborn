using System;

using Dalamud.Interface;

using HuntBuddy.Models;

using RebornMaterial;

namespace HuntBuddy.UI;

public partial class MainWindow {
	private static readonly M3SettingsPage appearancePage = AppearanceSettings.CreatePage(AppearancePageId, "Gold", Configuration.DefaultAccent);

	private void DrawAppearancePage() {
		appearancePage.Draw();
		_ = M3Appearance.WindowCard(this);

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
				"Fades the window and its controls. Text stays solid so it remains readable.",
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
