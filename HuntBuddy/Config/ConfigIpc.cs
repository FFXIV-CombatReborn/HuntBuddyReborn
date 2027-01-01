using System;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin;
using ECommons.DalamudServices;

namespace HuntBuddy.Config;

internal sealed class ConfigIpc : IDisposable {
	private const string Prefix = "HuntBuddyReborn.Config.";

	private readonly ConfigStore store;
	private readonly ICallGateProvider<string, string?> get;
	private readonly ICallGateProvider<string, string, bool> set;
	private readonly ICallGateProvider<string, string, string, bool> setTemporary;
	private readonly ICallGateProvider<string, int> clearTemporary;
	private readonly ICallGateProvider<string, bool> reset;
	private readonly ICallGateProvider<string, object> changed;

	public ConfigIpc(IDalamudPluginInterface pluginInterface, ConfigStore store) {
		this.store = store;
		this.get = pluginInterface.GetIpcProvider<string, string?>($"{Prefix}Get");
		this.set = pluginInterface.GetIpcProvider<string, string, bool>($"{Prefix}Set");
		this.setTemporary = pluginInterface.GetIpcProvider<string, string, string, bool>($"{Prefix}SetTemporary");
		this.clearTemporary = pluginInterface.GetIpcProvider<string, int>($"{Prefix}ClearTemporary");
		this.reset = pluginInterface.GetIpcProvider<string, bool>($"{Prefix}Reset");
		this.changed = pluginInterface.GetIpcProvider<string, object>($"{Prefix}Changed");

		this.get.RegisterFunc(this.Get);
		this.set.RegisterFunc(this.Set);
		this.setTemporary.RegisterFunc(this.SetTemporary);
		this.clearTemporary.RegisterFunc(this.ClearTemporary);
		this.reset.RegisterFunc(this.Reset);
		store.Changed += this.OnChanged;
	}

	public void Dispose() {
		this.store.Changed -= this.OnChanged;
		this.get.UnregisterFunc();
		this.set.UnregisterFunc();
		this.setTemporary.UnregisterFunc();
		this.clearTemporary.UnregisterFunc();
		this.reset.UnregisterFunc();
	}

	private string? Get(string path) {
		return ConfigSchema.FindPath(path) is { } setting ? ConfigJson.Format(setting.GetBoxed(this.store.Config)) : null;
	}

	private bool Set(string path, string? value) {
		return value != null
			&& ConfigSchema.FindPath(path) is { } setting
			&& ConfigJson.TryParse(setting, value, out var parsed, out _)
			&& OnFrameworkThread(() => this.store.Set(setting, parsed));
	}

	private bool SetTemporary(string owner, string path, string? value) {
		return value != null
			&& ConfigSchema.FindPath(path) is { } setting
			&& ConfigJson.TryParse(setting, value, out var parsed, out _)
			&& OnFrameworkThread(() => this.store.SetTemporary(owner, setting, parsed));
	}

	private int ClearTemporary(string owner) {
		return OnFrameworkThread(() => this.store.ClearTemporary(owner));
	}

	private bool Reset(string path) {
		if (ConfigSchema.FindPath(path) is not { } setting) {
			return false;
		}

		return OnFrameworkThread(() => {
			this.store.Reset(setting);
			return true;
		});
	}

	private static T OnFrameworkThread<T>(Func<T> action) {
		return Svc.Framework.RunOnFrameworkThread(action).GetAwaiter().GetResult();
	}

	private void OnChanged(ConfigSetting setting) {
		this.changed.SendMessage(setting.Path);
	}
}
