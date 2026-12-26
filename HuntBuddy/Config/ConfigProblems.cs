using System.Collections.Generic;
using System.Threading;
using ECommons.DalamudServices;

namespace HuntBuddy.Config;

internal static class ConfigProblems {
	private static readonly List<string> Problems = [];
	private static int count;

	public static void Report(string problem) {
		Svc.Log.Warning($"[Config] {problem}");
		lock (Problems) {
			Problems.Add(problem);
			Volatile.Write(ref count, Problems.Count);
		}
	}

	public static string? Take() {
		if (Volatile.Read(ref count) == 0) {
			return null;
		}

		lock (Problems) {
			var text = string.Join("\n", Problems);
			Problems.Clear();
			Volatile.Write(ref count, 0);
			return text;
		}
	}
}
