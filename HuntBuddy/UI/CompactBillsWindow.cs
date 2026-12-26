using System;
using System.Collections.Generic;
using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

using ECommons.DalamudServices;

using HuntBuddy.Data;
using HuntBuddy.Config;
using HuntBuddy.Models;
using HuntBuddy.Services;
using HuntBuddy.Utils;

using RebornMaterial;

namespace HuntBuddy.UI;

public sealed class CompactBillsWindow: M3PanelWindow {
	private const int ReloadActionIndex = 0;
	private const int OpenMainActionIndex = 1;
	private const int FlagNextActionIndex = 2;

	private static readonly Vector2 defaultSize = new(340f, 440f);

	private static readonly WindowSizeConstraints defaultConstraints = new() {
		MinimumSize = new Vector2(260f, 180f),
		MaximumSize = new Vector2(4000f, 4000f),
	};

	private static readonly M3WindowAction[] windowActions = [
		new("##compact_reload", FontAwesomeIcon.Redo, "Reload daily and weekly hunt bill data"),
		new("##compact_open_main", FontAwesomeIcon.ExpandAlt, "Open the full Hunt Buddy Reborn window"),
		new("##compact_flag_next", FontAwesomeIcon.Crosshairs, "Flag the next hunt target (/hbr next)"),
	];

	private static readonly M3WindowAction[] foldedActions = [
		new("##compact_folded_flag_next", FontAwesomeIcon.Crosshairs, "Flag the next hunt target (/hbr next)"),
	];

	private readonly HuntBillService huntBillService;
	private readonly MarkAchievementService markService;

	public CompactBillsWindow(HuntBillService huntBillService, MarkAchievementService markService) : base(
		"Hunt Bills###HuntBuddyRebornCompact",
		"HBR - Hunt Bills",
		defaultSize,
		defaultConstraints) {
		this.huntBillService = huntBillService;
		this.markService = markService;
		this.AllowPinning = true;
		this.AllowClickthrough = true;
		this.RespectCloseHotkey = false;
		this.IsOpen = Plugin.Instance.Configuration.ShowCompactWindow;
	}

	protected override string Title => "Hunt Bills";

	protected override M3WindowAction[] WindowActions => windowActions;

	protected override M3WindowAction[] FoldedActions => foldedActions;

	protected override (string Text, Vector4? Color) Status {
		get {
			if (!this.huntBillService.MobHuntEntriesReady) {
				return ("Reloading hunt bills...", null);
			}

			int total = 0;
			int completed = 0;
			foreach (List<HuntZone> zones in this.huntBillService.MobHuntEntries.Values) {
				foreach (HuntZone zone in zones) {
					total += zone.Entries.Count;
					completed += CountCompleted(zone.Entries);
				}
			}

			if (total == 0) {
				return ("No active hunt bills", null);
			}

			return completed == total
				? ("All targets complete", M3.Scheme.Success)
				: ($"{total - completed} of {total} targets remaining", null);
		}
	}

	public void SetVisible(bool visible) {
		if (visible) {
			this.OpenAndRestore();
		}
		else {
			this.IsOpen = false;
		}

		if (Plugin.Instance.Configuration.ShowCompactWindow != visible) {
			ConfigStore.Instance.Set(ConfigSchema.Get<bool>(nameof(Configuration.ShowCompactWindow)), visible);
		}
	}

	public void ToggleWindow() {
		if (this.IsOpen && this.IsMinimized) {
			this.Restore();
			this.BringToFront();
			return;
		}

		this.SetVisible(!this.IsOpen);
	}

	public override bool DrawConditions() =>
		Svc.PlayerState.IsLoaded
		&& !Svc.Condition[ConditionFlag.WatchingCutscene]
		&& !Svc.Condition[ConditionFlag.OccupiedInCutSceneEvent];

	protected override void OnCloseRequested() => this.SetVisible(false);

	protected override void OnWindowAction(int index) {
		switch (index) {
			case ReloadActionIndex:
				if (this.huntBillService.MobHuntEntriesReady) {
					this.huntBillService.RequestReload();
				}
				break;
			case OpenMainActionIndex:
				Plugin.Instance.MainWindow.Open(MainWindow.BillsPageId);
				break;
			case FlagNextActionIndex:
				this.huntBillService.FlagNextTarget();
				break;
		}
	}

	protected override void OnFoldedAction(int index) => this.huntBillService.FlagNextTarget();

	protected override void DrawContents() {
		if (!this.huntBillService.MobHuntEntriesReady) {
			M3Widgets.EmptyState(
				"##compact_reloading",
				"Reloading data...",
				"Reading active hunt bills from the game.",
				FontAwesomeIcon.SyncAlt);
			return;
		}

		if (this.huntBillService.MobHuntEntries.Count == 0) {
			M3Widgets.EmptyState(
				"##compact_none",
				"No active hunt bills",
				"Pick up daily or weekly hunt bills from a hunt board to track them here.",
				FontAwesomeIcon.Scroll);
			return;
		}

		Configuration cfg = Plugin.Instance.Configuration;
		bool hideCompleted = cfg.CompactHideCompleted;
		bool canTeleport = Plugin.TeleportConsumer?.IsAvailable == true;
		bool canSearchEsp = cfg.EnableXivEspIntegration && Plugin.EspConsumer?.IsAvailable == true;
		int buttonCount = 1 + (canTeleport ? 1 : 0) + (canSearchEsp ? 1 : 0);
		uint currentTerritory = Svc.ClientState.TerritoryType;
		bool anyShown = false;

		foreach ((string expansionName, List<HuntZone> zones) in this.huntBillService.MobHuntEntries) {
			int total = 0;
			int completed = 0;
			foreach (HuntZone zone in zones) {
				total += zone.Entries.Count;
				completed += CountCompleted(zone.Entries);
			}

			bool expansionComplete = completed == total;
			if (hideCompleted && expansionComplete) {
				continue;
			}

			anyShown = true;
			using M3Tree.Scope expansion = M3Tree.Node(
				$"##compact_expansion_{expansionName}",
				expansionName,
				color: expansionComplete ? M3.Scheme.Success : null,
				defaultOpen: !expansionComplete,
				trailing: $"{completed}/{total}");
			if (!expansion.Open) {
				continue;
			}

			foreach (HuntZone zone in zones) {
				this.DrawZone(zone, zone.TerritoryType == currentTerritory, hideCompleted, buttonCount, canTeleport, canSearchEsp, cfg);
			}
		}

		if (!anyShown) {
			M3Widgets.EmptyState(
				"##compact_all_complete",
				"All hunt bills complete",
				"Every active hunt bill target has been hunted.",
				FontAwesomeIcon.CheckCircle);
		}
	}

	private void DrawZone(
		HuntZone zone,
		bool isCurrentZone,
		bool hideCompleted,
		int buttonCount,
		bool canTeleport,
		bool canSearchEsp,
		Configuration cfg) {
		List<MobHuntEntry> entries = zone.Entries;
		int completed = CountCompleted(entries);
		bool zoneComplete = completed == entries.Count;
		if (hideCompleted && zoneComplete) {
			return;
		}

		FontAwesomeIcon icon = zoneComplete
			? FontAwesomeIcon.CheckCircle
			: isCurrentZone
				? FontAwesomeIcon.MapMarkerAlt
				: FontAwesomeIcon.Map;
		Vector4? color = zoneComplete
			? M3.Scheme.Success
			: isCurrentZone
				? M3.Scheme.Tertiary
				: null;

		using M3Tree.Scope node = M3Tree.Node(
			$"##compact_zone_{zone.TerritoryType}",
			zone.Name,
			icon: icon,
			color: color,
			defaultOpen: !zoneComplete,
			tooltip: isCurrentZone ? $"{zone.Name} (current zone)" : null,
			trailing: $"{completed}/{entries.Count}");
		if (!node.Open) {
			return;
		}

		for (int i = 0; i < entries.Count; i++) {
			MobHuntEntry entry = entries[i];
			MobHuntProgress progress = entry.GetProgress();
			if (hideCompleted && progress.IsComplete) {
				continue;
			}

			this.DrawEntry(entry, progress, buttonCount, canTeleport, canSearchEsp, cfg);
		}
	}

	private void DrawEntry(
		MobHuntEntry entry,
		MobHuntProgress progress,
		int buttonCount,
		bool canTeleport,
		bool canSearchEsp,
		Configuration cfg) {
		using ImRaii.IdDisposable id = ImRaii.PushId((int)entry.MobHuntId);

		float scale = M3.Scale;
		float rowHeight = M3Tree.RowHeight;
		float gap = M3.Space1;
		float actionsWidth = (buttonCount * rowHeight) + ((buttonCount - 1) * gap);
		float available = MathF.Max(1f, ImGui.GetContentRegionAvail().X);
		float labelWidth = MathF.Max(32f * scale, available - actionsWidth - gap);

		Vector2 min = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(labelWidth, rowHeight));
		bool hovered = ImGui.IsItemHovered();

		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float textY = min.Y + ((rowHeight - ImGui.GetTextLineHeight()) * 0.5f);
		float left = min.X + (26f * scale);
		float right = min.X + labelWidth - (8f * scale);

		string kills = $"{progress.Kills}/{progress.NeededKills}";
		right -= ImGui.CalcTextSize(kills).X;
		drawList.AddText(
			new Vector2(right, textY),
			M3.TextU32(M3Text.ColorOf(progress.IsComplete ? M3TextStyle.Success : M3TextStyle.Muted)),
			kills);
		right -= 12f * scale;

		bool neededForAchievement = this.markService.TryGetNeededAchievement(entry.MobHuntId, out MarkAchievementInfo? achievement);
		if (neededForAchievement) {
			Vector2 trophySize = M3Draw.MeasureIcon(FontAwesomeIcon.Trophy);
			right -= trophySize.X;
			M3Draw.Icon(drawList, FontAwesomeIcon.Trophy, new Vector2(right, min.Y + ((rowHeight - trophySize.Y) * 0.5f)), M3.Scheme.Warning);
			right -= 8f * scale;
		}

		string name = M3Navigation.Truncate(entry.Name, MathF.Max(8f * scale, right - left));
		drawList.AddText(
			new Vector2(left, textY),
			M3.TextU32(M3Text.ColorOf(progress.IsComplete ? M3TextStyle.Muted : M3TextStyle.Body)),
			name);

		bool truncated = name != entry.Name;
		if (hovered && (truncated || neededForAchievement || entry.Icon != 0)) {
			using (ImRaii.Tooltip()) {
				if (truncated) {
					M3Text.Draw(entry.Name, M3TextStyle.Body);
				}

				if (neededForAchievement && achievement != null) {
					M3Text.Draw($"Needed for {achievement.Name}", M3TextStyle.Warning);
				}

				InterfaceUtil.DrawHuntIcon(entry);
			}
		}

		if (progress.IsComplete) {
			return;
		}

		bool hasLocation = LocationDatabase.Database.ContainsKey(entry.MobHuntId);
		ImGui.SameLine(0f, gap);
		if (hasLocation) {
			string openTooltip = cfg.IncludeAreaOnMap
				? "Show hunt area on the map\nHold [SHIFT] to show location only"
				: "Show hunt location on the map\nHold [SHIFT] to include area";
			if (M3Widgets.IconButton("##compact_open", FontAwesomeIcon.MapMarkedAlt, openTooltip, diameter: rowHeight)) {
				bool includeArea = cfg.IncludeAreaOnMap != ImGui.IsKeyDown(ImGuiKey.ModShift);
				MapService.CreateMapMarker(
					entry.TerritoryType,
					entry.MapId,
					entry.MobHuntId,
					entry.Name,
					includeArea ? MapService.OpenType.ShowOpen : MapService.OpenType.MarkerOpen);
			}
		}
		else if (SpawnPointDatabase.TryGetSpawnPoints(entry.TerritoryType, out _)) {
			if (M3Widgets.IconButton("##compact_spawn", FontAwesomeIcon.Compass, "Cycle known zone spawn points on the map", diameter: rowHeight)) {
				MapService.CycleZoneSpawnMarker(entry.TerritoryType, entry.MapId, entry.Name, entry.TerritoryName, MapService.OpenType.MarkerOpen);
			}
		}
		else if (M3Widgets.IconButton("##compact_map", FontAwesomeIcon.Map, $"Open {entry.TerritoryName} map", diameter: rowHeight)) {
			MapService.OpenZoneMap(entry.TerritoryType, entry.MapId);
		}

		if (canTeleport) {
			ImGui.SameLine(0f, gap);
			string teleportTooltip = hasLocation ? "Teleport to nearest aetheryte" : $"Teleport to {entry.TerritoryName}";
			if (M3Widgets.IconButton("##compact_tp", FontAwesomeIcon.StreetView, teleportTooltip, diameter: rowHeight)) {
				if (hasLocation) {
					MapService.TeleportToNearestAetheryte(entry.TerritoryType, entry.MapId, entry.MobHuntId);
				}
				else {
					MapService.TeleportToTerritory(entry.TerritoryType, entry.MapId);
				}
			}
		}

		if (canSearchEsp) {
			ImGui.SameLine(0f, gap);
			if (M3Widgets.IconButton("##compact_esp", FontAwesomeIcon.Search, "Set XivEsp search to this target", diameter: rowHeight)) {
				Plugin.EspConsumer?.SearchFor(entry.Name);
			}
		}
	}

	private static int CountCompleted(List<MobHuntEntry> entries) {
		int count = 0;
		for (int i = 0; i < entries.Count; i++) {
			if (entries[i].GetProgress().IsComplete) {
				count++;
			}
		}

		return count;
	}
}
