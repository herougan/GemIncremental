// What a busy late fight costs: twenty gems with every upgrade, rune and aura, sixty enemies on the field.
// A phone is five to ten times slower than a desktop core and 3x speed runs 150 steps a second, so a step
// has to stay well under a millisecond here, and make next to no garbage. `profile` says where it goes.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Manager;
using UnityEngine;
using Util.Maths;
using static Play;

static class PlaySpeedTest
{
	static int Main(string[] args)
	{
		Shows = false;
		Busy();
		(double middle, double each, double worst, double garbage, double crowd) = Measure(6000);
		Console.WriteLine($"  a step: {middle * 1000:0} us mostly, {each * 1000:0} on average, {worst * 1000:0} us for the slowest hundredth, {garbage:0} bytes of garbage, {crowd:0} enemies");
		if (args.Contains("profile")) Profile();
		if (args.Contains("frame")) Frames();
		T("there is a crowd to speak of", crowd > 45, $"{crowd:0}");
		T("a step in a late fight is cheap", middle < 0.6, $"{middle:0.000} ms"); // half of that on a quiet machine; the rest is for a busy one
		// A hit is about 800 bytes (the Damage and what tells the engine's listeners of it), and this fight lands fifteen or so a step.
		T("and makes little garbage", garbage < 20000, $"{garbage:0} bytes");
		T("nothing went wrong", Faults.Count == 0, FaultList);
		Forget();
		return Bad;
	}

	/// <summary>Everything on, as late as it gets, and a crowd that takes a while to die.</summary>
	static void Busy()
	{
		NewDevice(4);
		Deep.Place(4550, slots: 20, rich: 5);
		foreach (IForge forge in Game.Forges.Values)
		{
			if (forge.Id is ForgeId.Architect) continue;
			Deep.Forge(forge.Id, forge.Nodes.Where(n => !GemLibrary.TryGet(n.Id, out _)).Select(n => (n.Id, n.MaxLevel > 0 ? Math.Max(1, n.MaxLevel / 2) : 40)).Concat(forge.Id == ForgeId.GemCutter ? Game.Inventory.OnBoard.Select(g => g.DefId).Distinct().Select(id => (id, 30)) : Array.Empty<(string, int)>()).ToArray());
		}
		// Three support gems among them, for auras.
		foreach (GemDef support in GemLibrary.All.Where(d => d.Shape == AttackShape.Support).OrderByDescending(d => d.Tier).Take(3))
		{
			GemInstance gem = Game.Inventory.Grant(support.Id, GrantReason.Other, 400);
			Game.Board.Place(gem, Game.Inventory.OnBoard.First(g => g.Def.Shape != AttackShape.Support).Tile);
		}
		Game.Wallet.Add(CurrencyKind.Dust, 1e7);
		foreach (GemInstance gem in Game.Inventory.OnBoard.ToList())
		{
			while (gem.Runes.Count < Game.Runeforge.SocketsOf(gem))
			{
				Rune rune = Game.Runeforge.Craft() ?? ((Runeforge)Game.Runeforge).Gain();
				if (!Game.Runeforge.Socket(gem, rune)) break;
			}
		}
		Deep.Forge(ForgeId.Sanctum, ("core_health", 5000), ("core_regen", 40), ("last_stand", 20), ("vigil", 20), ("beacon", 20), ("hallowed_ground", 50));
		RunLoop run = (RunLoop)Game.Run;
		run.Compose = (g, wave) =>
		{
			List<WaveSpawn> groups = new();
			for (int i = 0; i < 5; i++) foreach (WaveSpawn group in WaveComposer.Compose(1000 + (g * 7 + wave + i * 31) % 190, wave)) groups.Add(new WaveSpawn { Enemy = group.Enemy, Count = group.Count, Affixes = group.Affixes, Offset = group.Offset, Period = group.Period, HealthFactor = group.HealthFactor * 1e6, GoldFactor = group.GoldFactor });
			return groups;
		};
		run.GoToStage(run.FurthestStage);
		Run.Speed = 1;
		Run.Farming = true; // a defeat now and then mustn't send them ten stages back through empty rounds
		while (EnemyField.Count < 55) { Pass(0.5); if (App.Cards.Showing) App.Cards.Dismiss(); }
	}

	static (double middle, double each, double worst, double garbage, double crowd) Measure(int steps)
	{
		List<double> times = new();
		double crowd = 0;
		for (int i = 0; i < 1500; i++) Pass(0.02); // warm
		long before = GC.GetAllocatedBytesForCurrentThread();
		long inSteps = 0;
		Stopwatch watch = new();
		for (int i = 0; i < steps; i++)
		{
			long bytes = GC.GetAllocatedBytesForCurrentThread();
			watch.Restart();
			TickManager.Step(0.02f);
			watch.Stop();
			inSteps += GC.GetAllocatedBytesForCurrentThread() - bytes;
			times.Add(watch.Elapsed.TotalMilliseconds);
			crowd += EnemyField.Count;
			foreach (UnityEngine.Object gone in World.Doomed.ToArray()) World.Kill(gone);
			World.Doomed.Clear();
		}
		times.Sort();
		return (times[times.Count / 2], times.Average(), times[(int)(times.Count * 0.99)], inSteps / (double)steps, crowd / steps);
	}

	/// <summary>Time and garbage of every listener to the tick, by itself.</summary>
	static void Profile()
	{
		System.Reflection.FieldInfo field = typeof(TickManager).GetField("OnTick", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
		Dictionary<string, (double ms, long bytes, long calls)> costs = new();
		void Time(string what, Action act)
		{
			long bytes = GC.GetAllocatedBytesForCurrentThread();
			long start = Stopwatch.GetTimestamp();
			act();
			double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
			(double m, long b, long c) = costs.GetValueOrDefault(what);
			costs[what] = (m + ms, b + GC.GetAllocatedBytesForCurrentThread() - bytes, c + 1);
		}
		const int Steps = 4000;
		for (int i = 0; i < Steps; i++)
		{
			List<IEntity> all = null;
			Time("list of entities", () => all = EntityManager.GetAllEntities());
			foreach (IEntity entity in all) if (!entity.HasLeftField) Time(entity.GetType().Name + ".Tick", () => entity.Tick(0.02f));
			foreach (Delegate listener in ((Action<float>)field.GetValue(null)).GetInvocationList()) Time(listener.Method.DeclaringType.Name + "." + listener.Method.Name, () => ((Action<float>)listener)(0.02f));
			Time("forget leavers", EntityManager.ForgetLeavers);
			foreach (UnityEngine.Object gone in World.Doomed.ToArray()) World.Kill(gone);
			World.Doomed.Clear();
		}
		foreach (var cost in costs.OrderByDescending(c => c.Value.ms).Take(14)) Console.WriteLine($"  {cost.Key,-36} {cost.Value.ms / Steps * 1000,7:0.0} us a step, {cost.Value.bytes / Steps,6} bytes, {cost.Value.calls / (double)Steps,5:0.0} calls");
	}

	/// <summary>The interface's share: ten beats a second, with a list open.</summary>
	static void Frames()
	{
		foreach ((string name, Func<GemTD.UI.Sheet> make) in new (string, Func<GemTD.UI.Sheet>)[] { ("nothing open", null), ("goals", () => new GemTD.UI.GoalsSheet()), ("achievements", () => new GemTD.UI.GoalsSheet(2)), ("forges", () => new GemTD.UI.ForgesSheet()), ("foundry", () => GemTD.UI.ForgesSheet.For(ForgeId.Foundry)), ("gem cutter", () => GemTD.UI.ForgesSheet.For(ForgeId.GemCutter)), ("a gem", () => new GemTD.UI.GemSheet(Game.Inventory.OnBoard.First())), ("gems", () => new GemTD.UI.GemsSheet()), ("fuse", () => new GemTD.UI.FuseSheet()) })
		{
			App.Cards.Dismiss();
			if (make == null) App.Close(); else App.Open(make());
			double ms = 0, most = 0;
			long bytes = 0;
			for (int i = 0; i < 100; i++)
			{
				for (int s = 0; s < 5; s++) TickManager.Step(0.02f);
				if (i % 2 == 0) MetaSystems.Tick(0.2);
				long b = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
				Headless.UiSim.Pass(App.App, 100);
				double one = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
				ms += one; most = Math.Max(most, one);
				bytes += GC.GetAllocatedBytesForCurrentThread() - b;
			}
			Console.WriteLine($"  interface, {name,-14} {ms / 100:0.00} ms a beat, {most:0.0} at most, {bytes / 100 / 1024} KB");
		}
		App.Close();
	}
}
