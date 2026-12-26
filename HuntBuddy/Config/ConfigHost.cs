using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using Dalamud.Plugin;
using HuntBuddy.Models;
using RebornMaterial;

namespace HuntBuddy.Config;

internal sealed class ConfigHost : IDisposable {
	private readonly IDalamudPluginInterface pluginInterface;
	private readonly IFramework framework;
	private readonly INotificationManager notifications;
	private readonly ConfigStore store;
	private readonly WindowSystem windowSystem;
	private readonly M3WindowAppearanceStore appearance = new();
	private readonly Action save;
	private readonly ConfigIpc ipc;

	public ConfigHost(IDalamudPluginInterface pluginInterface, IFramework framework, INotificationManager notifications, ConfigStore store, WindowSystem windowSystem) {
		this.pluginInterface = pluginInterface;
		this.framework = framework;
		this.notifications = notifications;
		this.store = store;
		this.windowSystem = windowSystem;
		save = store.MarkChanged;
		ipc = new ConfigIpc(pluginInterface, store);
		store.Changed += OnChanged;
		framework.Update += OnUpdate;
		pluginInterface.ActivePluginsChanged += OnActivePluginsChanged;
	}

	public void BeforeDraw() {
		appearance.Update(windowSystem, store.Config.WindowOpacities, store.Config.WindowBlurs, save);
	}

	public void AfterDraw() {
		store.ReportUi(ImGui.IsAnyItemActive());
	}

	public void Dispose() {
		pluginInterface.ActivePluginsChanged -= OnActivePluginsChanged;
		framework.Update -= OnUpdate;
		store.Changed -= OnChanged;
		ipc.Dispose();
		appearance.Flush(windowSystem, store.Config.WindowOpacities, store.Config.WindowBlurs, save);
		store.Flush();
	}

	private void OnUpdate(IFramework _) {
		store.Update();
		if (ConfigProblems.Take() is { } problems) {
			notifications.AddNotification(new Notification {
				Title = "Hunt Buddy Reborn settings",
				Content = problems,
				MinimizedText = "Some settings need your attention.",
				Type = NotificationType.Warning,
				InitialDuration = TimeSpan.FromSeconds(30),
			});
		}
	}

	private void OnChanged(ConfigSetting setting) {
		if (store.Detecting || setting.Key is not (nameof(Configuration.WindowOpacities) or nameof(Configuration.WindowBlurs))) {
			return;
		}

		foreach (var window in windowSystem.Windows) {
			if (window is Window known) {
				appearance.Forget(known);
			}
		}
	}

	private void OnActivePluginsChanged(IActivePluginsChangedEventArgs args) {
		if (args.Kind != PluginListInvalidationKind.Unloaded) {
			return;
		}

		foreach (var name in args.AffectedInternalNames) {
			_ = framework.RunOnFrameworkThread(() => store.ClearTemporary(name));
		}
	}
}
