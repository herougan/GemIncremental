using System;
using System.Diagnostics;
using System.Linq;
using GemTD;
using TowerDefence.Entity.Monster;
using UnityEngine;

/// <summary>
/// The busiest board there will be: twenty high-tier gems at full attack speed against sixty enemies.
/// Counts processor time and garbage per simulation step. This is a desktop core running .NET, not a
/// phone running IL2CPP, so it can say that nothing is wildly slow, not that 3x is smooth on a phone.
/// </summary>
static class GemsLoadTest
{
	static int bad;
	static void T(string name, bool ok, string more = "") { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(more == "" ? "" : "  (" + more + ")")}"); if (!ok) bad++; }

	static int Main()
	{
		string[] team = { "socerorium", "seraphium", "oricahclum", "dark_crystallum", "philosophine", "electrum", "stormlord_topaz", "phoenix_ruby", "singularity", "gaia_emerald",
			"reaper_amethyst", "aurora_opal", "chronolite", "prism", "tempest_agate", "coral_crown", "magma_core", "nightshade_opal", "lightning_quartz", "star_sapphire" };
		(double ms, double bytes, int shots) Measure(int seconds)
		{
			GemsRig.Clear();
			for (int i = 0; i < team.Length; i++)
			{
				GemInstance gem = GemsRig.Gem(team[i], 1 + i % 10 * 1.2f, i < 10 ? 1.2f : -1.2f);
				GemsRig.Tower(gem).RegisterStatMod(new TowerDefence.Stats.StatMod(2.5, TowerDefence.Stats.StatType.AttackSpeed, Util.Maths.MathOperation.Multiply));
			}
			var wave = Enumerable.Range(0, 60).Select(i => GemsRig.Walker(new Vector3(i * 0.2f, 0, 0), new Vector3(13, 0, 0), 1e18, 0.02)).ToArray();
			GemsRig.Run(2); // Warm up: pools filled, code compiled.
			long bytes = GC.GetAllocatedBytesForCurrentThread();
			TimeSpan busy = Process.GetCurrentProcess().TotalProcessorTime;
			int steps = seconds * 50, most = 0;
			for (int i = 0; i < steps; i++) { GemsRig.Step(); most = Math.Max(most, TowerDefence.Manager.CombatLoop.ShotCount); }
			busy = Process.GetCurrentProcess().TotalProcessorTime - busy;
			return (busy.TotalMilliseconds / steps, (GC.GetAllocatedBytesForCurrentThread() - bytes) / (double)steps, most);
		}
		Measure(4);
		var (ms, bytes, shots) = Measure(20);
		Console.WriteLine($"  20 gems at 2.5x attack speed, 60 enemies: {ms:0.000} ms and {bytes / 1024:0.0} KB a step, {shots} shots in the air at most. At 3x that's {ms * 150 / 10:0.0}% of one core here and {bytes * 150 / 1048576:0.0} MB of garbage a second.");
		T("a step is quick", ms < 1.5, $"{ms:0.000} ms");
		T("and makes little garbage", bytes < 150 * 1024, $"{bytes / 1024:0.0} KB");
		return bad;
	}
}
