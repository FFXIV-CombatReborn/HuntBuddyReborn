using System;
using System.Collections.Generic;
using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

using ECommons.DalamudServices;

using HuntBuddy.Config;
using HuntBuddy.Data;
using HuntBuddy.Models;
using HuntBuddy.Services;
using HuntBuddy.Utils;

using RebornMaterial;

namespace HuntBuddy.UI.Overlays;

public class LocalHuntsWindow: M3PanelWindow {
	private const int OpenMainActionIndex = 0;

	private static readonly Vector2 defaultSize = new(320f, 200f);

	private static readonly WindowSizeConstraints defaultConstraints = new() {
		MinimumSize = new Vector2(120f, 60f),
		MaximumSize = new Vector2(1200f, 1200f),
	};

	private static readonly M3WindowAction[] windowActions = [
		new("##local_open_main", FontAwesomeIcon.ExpandAlt, "Open the Current Zone page in the full Hunt Buddy Reborn window"),
	];

	private readonly HuntBillService huntBillService;
	private readonly MarkAchievementService markService;
	private Vector2 outerWindowSize;
	private Vector2 fittedSize;
	private bool hasFittedSize;
	private float contentWidth;

	public LocalHuntsWindow(HuntBillService huntBillService, MarkAchievementService markService) : base(
		"Hunts in current area",
		"HBR - Local Hunts",
		defaultSize,
		defaultConstraints) {
		this.huntBillService = huntBillService;
		this.markService = markService;
		this.AllowPinning = true;
		this.AllowClickthrough = true;
		this.BlocksGameInput = false;
		this.RespectCloseHotkey = false;
		this.IsOpen = true;
	}

	protected override string Title => string.Empty;

	protected override M3WindowAction[] WindowActions => windowActions;

	protected override bool PreventResize => true;

	protected override int MinimumActions => windowActions.Length;

	protected override ImGuiWindowFlags ExtraFlags {
		get {
			Configuration cfg = Plugin.Instance.Configuration;
			ImGuiWindowFlags flags = ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNavFocus | ImGuiWindowFlags.NoDocking;
			if (cfg.HideLocalHuntBackground) {
				flags |= ImGuiWindowFlags.NoBackground;
			}

			return flags;
		}
	}

	public override bool DrawConditions() {
		if (!Plugin.Instance.Configuration.ShowLocalHunts
			|| !Svc.PlayerState.IsLoaded
			|| !this.huntBillService.MobHuntEntriesReady
			|| Svc.Condition[ConditionFlag.WatchingCutscene]
			|| Svc.Condition[ConditionFlag.OccupiedInCutSceneEvent]) {
			return false;
		}

		List<MobHuntEntry> entries = this.huntBillService.CurrentAreaMobHuntEntries;
		for (int i = 0; i < entries.Count; i++) {
			if (!entries[i].GetProgress().IsComplete) {
				return true;
			}
		}

		return false;
	}

	protected override void DrawAlways() {
		base.DrawAlways();
		if (this.IsMinimized) {
			return;
		}

		this.outerWindowSize = ImGui.GetWindowSize();
		if (this.hasFittedSize
			&& (MathF.Abs(this.outerWindowSize.X - this.fittedSize.X) > 1f
				|| MathF.Abs(this.outerWindowSize.Y - this.fittedSize.Y) > 1f)) {
			ImGui.SetWindowSize(this.fittedSize, ImGuiCond.Always);
		}
	}

	protected override void DrawBackdrop(float rounding) {
		if (!Plugin.Instance.Configuration.HideLocalHuntBackground) {
			base.DrawBackdrop(rounding);
		}
	}

	protected override void OnCloseRequested() =>
		ConfigStore.Instance.Set(ConfigSchema.Get<bool>(nameof(Configuration.ShowLocalHunts)), false);

	protected override void OnWindowAction(int index) {
		if (index == OpenMainActionIndex) {
			Plugin.Instance.MainWindow.Open(MainWindow.LocalBillsPageId);
		}
	}

	protected override void DrawContents() {
		Configuration cfg = Plugin.Instance.Configuration;
		bool canSearchEsp = cfg.EnableXivEspIntegration && Plugin.EspConsumer?.IsAvailable == true;
		Vector2 bodySize = ImGui.GetWindowSize();
		float blockOffset = MathF.Max(0f, MathF.Floor((ImGui.GetContentRegionAvail().X - this.contentWidth) * 0.5f));
		float measuredWidth = 0f;

		if (blockOffset > 0f) {
			ImGui.Indent(blockOffset);
		}

		List<MobHuntEntry> entries = this.huntBillService.CurrentAreaMobHuntEntries;
		if (entries.Count > 0) {
			float locationStartX = ImGui.GetCursorScreenPos().X;
			M3Text.Draw(entries[0].TerritoryName, M3TextStyle.Title);
			measuredWidth = MathF.Max(measuredWidth, ImGui.GetItemRectMax().X - locationStartX);
			ImGui.Spacing();
		}

		for (int i = 0; i < entries.Count; i++) {
			MobHuntEntry entry = entries[i];
			MobHuntProgress progress = entry.GetProgress();
			if (cfg.HideCompletedHunts && progress.IsComplete) {
				continue;
			}

			using ImRaii.IdDisposable id = ImRaii.PushId((int)entry.MobHuntId);
			float rowStartX = ImGui.GetCursorScreenPos().X;
			bool hasLocation = LocationDatabase.Database.ContainsKey(entry.MobHuntId);
			bool hasSpawnPoints = !hasLocation && SpawnPointDatabase.TryGetSpawnPoints(entry.TerritoryType, out _);
			bool hasButtons = hasLocation || hasSpawnPoints || canSearchEsp;

			if (hasLocation) {
				if (M3Widgets.IconButton("##local_pin", FontAwesomeIcon.MapMarkerAlt, "Place marker on the map")) {
					MapService.CreateMapMarker(
						entry.TerritoryType,
						entry.MapId,
						entry.MobHuntId,
						entry.Name,
						MapService.OpenType.None);
				}

				ImGui.SameLine();

				string openTooltip = cfg.IncludeAreaOnMap
					? "Show hunt area on the map\nHold [SHIFT] to show the location only"
					: "Show hunt location on the map\nHold [SHIFT] to include the area";

				if (M3Widgets.IconButton("##local_open", FontAwesomeIcon.MapMarkedAlt, openTooltip)) {
					bool includeArea = cfg.IncludeAreaOnMap != ImGui.IsKeyDown(ImGuiKey.ModShift);
					MapService.CreateMapMarker(
						entry.TerritoryType,
						entry.MapId,
						entry.MobHuntId,
						entry.Name,
						includeArea ? MapService.OpenType.ShowOpen : MapService.OpenType.MarkerOpen);
				}
			}
			else if (hasSpawnPoints) {
				if (M3Widgets.IconButton("##local_spawn", FontAwesomeIcon.Compass, "Cycle known zone spawn points on the map")) {
					MapService.CycleZoneSpawnMarker(
						entry.TerritoryType,
						entry.MapId,
						entry.Name,
						entry.TerritoryName,
						MapService.OpenType.MarkerOpen);
				}
			}

			if (canSearchEsp) {
				if (hasLocation || hasSpawnPoints) {
					ImGui.SameLine();
				}

				if (M3Widgets.IconButton("##local_esp", FontAwesomeIcon.Search, "Set XivEsp search to this target")) {
					Plugin.EspConsumer?.SearchFor(entry.Name);
				}
			}

			if (hasButtons) {
				ImGui.SameLine();
				ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((M3Widgets.IconButtonSize - ImGui.GetTextLineHeight()) * 0.5f));
			}

			M3Text.Draw(
				$"{entry.Name} ({progress.Kills}/{progress.NeededKills})",
				progress.IsComplete ? M3TextStyle.Success : M3TextStyle.Body);

			if (this.markService.TryGetNeededAchievement(entry.MobHuntId, out MarkAchievementInfo? achievement)) {
				ImGui.SameLine();
				M3Badge.Draw("Achievement", M3.Scheme.Warning, $"Needed for {achievement.Name}");
			}

			measuredWidth = MathF.Max(measuredWidth, ImGui.GetItemRectMax().X - rowStartX);

			if (cfg.ShowLocalHuntIcons && entry.Icon != 0) {
				float iconWidth = InterfaceUtil.GetHuntIconSize(entry).X;
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, MathF.Floor((this.contentWidth - iconWidth) * 0.5f)));
				InterfaceUtil.DrawHuntIcon(entry);
				measuredWidth = MathF.Max(measuredWidth, iconWidth);
			}
		}

		if (blockOffset > 0f) {
			ImGui.Unindent(blockOffset);
		}

		this.contentWidth = MathF.Ceiling(measuredWidth);
		this.UpdateFittedSize(bodySize, ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y);
	}

	private void UpdateFittedSize(Vector2 bodySize, float contentHeight) {
		if (this.outerWindowSize.Y <= 0f || this.outerWindowSize.Y < bodySize.Y) {
			return;
		}

		Vector2 chrome = this.outerWindowSize - bodySize;
		Vector2 pill = M3Widgets.WindowActionsSize(
			this.TotalWindowActionCount,
			this.Brand,
			0f,
			this.ShowCloseButton,
			this.IsPinned,
			this.IsClickthrough,
			this.ShowWindowOptionsMenu);
		float headerWidth = (32f * M3.Scale) + (M3.Space2 * 2f) + pill.X;
		Vector2 viewportMax = ImGui.GetWindowViewport().WorkSize * 0.9f;

		this.fittedSize = new Vector2(
			MathF.Ceiling(MathF.Min(MathF.Max(this.contentWidth, headerWidth) + chrome.X, viewportMax.X)),
			MathF.Ceiling(MathF.Min(contentHeight + chrome.Y, viewportMax.Y)));
		this.hasFittedSize = true;
	}
}
