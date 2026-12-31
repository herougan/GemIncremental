// The Arena without anything on screen: what each enemy is worth in a warband, whether better plans win, and how long
// a battle takes. `tune` writes Assets/Scripts/Game/Arena/ArenaWeightTable.cs; see ArenaRig for the bench.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GemTD;

static class ArenaBalanceTest
{
	static int bad;
	static void T(string name, bool ok, string detail = "")
	{
		Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(detail == "" ? "" : $" ({detail})")}");
		if (!ok) bad++;
	}

	/// <summary>How often planners of one rating beat those of another: the numbers they carry should mean something.</summary>
	static double Ladder(int n, bool tell)
	{
		int[] ratings = { 900, 1100, 1300, 1500, 1700, 1900 };
		double Beats(int a, int b)
		{
			double won = 0;
			for (int i = 0; i < n; i++)
			{
				ArenaSetup one = ArenaRivals.Make($"p{i}", a), two = ArenaRivals.Make($"q{i}", b);
				double mine = ArenaRig.Half(one, two).Damage, theirs = ArenaRig.Half(two, one).Damage;
				won += mine > theirs ? 1 : mine == theirs ? 0.5 : 0;
			}
			return won / n;
		}
		double least = 1;
		for (int i = 1; i < ratings.Length; i++)
		{
			double next = Beats(ratings[i], ratings[i - 1]), far = i > 1 ? Beats(ratings[i], ratings[i - 2]) : 1;
			least = Math.Min(least, far);
			if (tell) Console.WriteLine($"{ratings[i]} beats {ratings[i - 1]} {next:P0}, {(i > 1 ? $"{ratings[i - 2]} {far:P0}" : "")}");
		}
		return least;
	}

	/// <summary>What a wave of one kind should do to a sensible defence, out of 100.</summary>
	const double Wanted = 42;

	/// <summary>One defence by a good planner on every ground.</summary>
	static List<ArenaSetup> Defences(int each = 1) => ArenaGrounds.All.SelectMany(z => Enumerable.Range(0, each).Select(i => OnGround(z.Id, i))).ToList();
	static ArenaSetup OnGround(string ground, int nth)
	{
		for (int i = 0, found = 0; ; i++)
		{
			ArenaSetup setup = ArenaRivals.Make($"bench {i}", 1450);
			if (setup.Ground == ground && found++ == nth) return setup;
		}
	}

	/// <summary>The factor at which `damage` comes out as wanted. It rises with the factor, give or take the odd jump.</summary>
	static double Solve(Func<double, double> damage, double wanted, int steps = 6)
	{
		double low = Math.Log(0.12), high = Math.Log(8);
		for (int i = 0; i < steps; i++)
		{
			double middle = (low + high) / 2;
			if (damage(Math.Exp(middle)) < wanted) low = middle; else high = middle;
		}
		return Math.Exp((low + high) / 2);
	}

	static ArenaSetup Horde(string enemy, string charm = "") => new() { Name = "Bench", Band = Enumerable.Range(0, Balance.ArenaWaves).Select(_ => new ArenaWave(enemy, charm)).ToArray() };

	/// <summary>Prints rows of the weight table: "grounds", then "enemies", then "charms", each with the ones before it in place. part and parts split the work.</summary>
	static int Tune(string what, int part, int parts)
	{
		if (what == "grounds")
		{
			List<ArenaSetup> bands = Enumerable.Range(0, 10).Select(i => ArenaRivals.Make($"band {i}", 1450)).ToList();
			foreach (ZoneDef zone in ArenaGrounds.All.Where((_, i) => i % parts == part))
			{
				ArenaWeights.grounds[zone.Id] = 1;
				List<ArenaSetup> fields = Enumerable.Range(0, 5).Select(i => OnGround(zone.Id, i)).ToList();
				double weight = Solve(f => { ArenaWeights.grounds[zone.Id] = f; return bands.Select((b, i) => ArenaRig.Half(b, fields[i % fields.Count]).Damage).Average(); }, Wanted);
				Console.WriteLine($"grounds {zone.Id} {weight:0.00}");
			}
		}
		List<ArenaSetup> defences = Defences();
		if (what == "enemies")
		{
			foreach (EnemyDef def in EnemyLibrary.All.Where((_, i) => i % parts == part))
			{
				double weight = Solve(f => { ArenaWeights.enemies[def.Id] = f; return defences.Select(d => ArenaRig.Half(Horde(def.Id), d).Damage).Average(); }, Wanted);
				Console.WriteLine($"enemies {def.Id} {weight:0.00}");
			}
		}
		if (what == "charms")
		{
			foreach (EnemyAffix charm in EnemyAffixes.All.Where(a => a.Rolls).Where((_, i) => i % parts == part))
			{
				List<string> wearers = new[] { "slimey", "dire_wolf", "jungle_spearman", "mummy", "robot_walker", "stag_beetle", "riot_shield", "cactus_walker", "temple_guardian" }.Where(id => charm.Fits(EnemyLibrary.Get(id))).Take(6).ToList();
				double All(string with) => wearers.SelectMany((w, i) => defences.Where((_, d) => d % 3 == i % 3).Select(d => ArenaRig.Half(Horde(w, with), d).Damage)).Average();
				double plain = All("");
				double weight = Solve(f => { ArenaWeights.charms[charm.Id] = f; return All(charm.Id); }, plain);
				Console.WriteLine($"charms {charm.Id} {weight:0.00}");
			}
		}
		return 0;
	}

	static int Main(string[] args)
	{
		ArenaRig.Boot();
		Stopwatch watch = Stopwatch.StartNew();
		if (args.Length > 0 && args[0] == "one")
		{
			ArenaSetup a = ArenaRivals.Make("a", 1400), b = ArenaRivals.Make("b", 1400);
			for (int i = 0; i < 3; i++) { ArenaHalf half = ArenaRig.Half(a, b); Console.WriteLine($"{half.Damage:0.000} ground {half.Ground:0.0000} [{string.Join(" ", half.Waves.Select(w => w.ToString("0.0")))}] {watch.ElapsedMilliseconds} ms, {ArenaRig.Seconds:0} s of battle"); }
			Console.WriteLine($"{a.Name} on {a.Ground}: {string.Join(", ", a.Gems)}; rocks {string.Join(",", a.Rocks)}; {string.Join(", ", a.Band.Select(w => w.Enemy + " " + w.Charm))}\n{a.Code().Length} {a.Code()}");
			return 0;
		}
		if (args.Length > 0 && args[0] == "level")
		{
			// How much gets through at several strengths, for rivals of three kinds.
			foreach (double health in args.Skip(1).Select(double.Parse))
			{
				Balance.ArenaHealth = health;
				string line = $"{health,6}:";
				foreach (int rating in new[] { 950, 1250, 1800 })
				{
					double total = 0; int n = 24;
					for (int i = 0; i < n; i++) total += ArenaRig.Half(ArenaRivals.Make($"x{i}", rating), ArenaRivals.Make($"y{i}", rating)).Damage;
					line += $"  {rating}: {total / n:0}";
				}
				Console.WriteLine(line + $"  {watch.ElapsedMilliseconds} ms");
			}
			return 0;
		}
		if (args.Length > 0 && args[0] == "ladder") { Ladder(args.Length > 1 ? int.Parse(args[1]) : 24, true); return 0; }
		if (args.Length > 1 && args[0] == "tune") return Tune(args[1], args.Length > 2 ? int.Parse(args[2]) : 0, args.Length > 3 ? int.Parse(args[3]) : 1);
		if (args.Length == 0) Check(); // tune_arena.py builds this with an argument that means nothing
		return bad;
	}

	/// <summary>Without arguments: that all of it still holds, on small samples. After changing gems or enemies, run Headless/tune_arena.py if it doesn't.</summary>
	static void Check()
	{
		ArenaSetup a = ArenaRivals.Make("a", 1400), b = ArenaRivals.Make("b", 1400);
		ArenaHalf once = ArenaRig.Half(a, b), twice = ArenaRig.Half(a, b);
		T("the same battle twice ends the same", once.Damage == twice.Damage && once.Ground == twice.Ground);
		T("and takes a minute or two", ArenaRig.Seconds is > 40 and < 180, $"{ArenaRig.Seconds:0} s");
		double Through(int rating, int n) => Enumerable.Range(0, n).Average(i => ArenaRig.Half(ArenaRivals.Make($"x{i}", rating), ArenaRivals.Make($"y{i}", rating)).Damage);
		double low = Through(950, 16), middle = Through(1250, 16), high = Through(1800, 16);
		T("neither attack nor defence is hopeless in the middle", middle is > 30 and < 85 && low < 95, $"{low:0}, {middle:0}, {high:0} of 100");
		double least = Ladder(14, false);
		T("a rating means something: 400 more nearly always wins", least >= 0.6, $"{least:P0} at worst");

		List<ArenaSetup> fields = Defences().Where((_, i) => i % 3 == 0).ToList();
		List<(string id, double damage)> each = EnemyLibrary.All.Where((_, i) => i % 6 == 0).Select(e => (e.Id, fields.Average(f => ArenaRig.Half(Horde(e.Id), f).Damage))).ToList();
		T("no enemy is a sure thing or a waste", each.All(e => e.damage is > 5 and < 90), string.Join(", ", each.OrderBy(e => e.damage).Select(e => $"{e.id} {e.damage:0}").Where((_, i) => i < 2 || i >= each.Count - 2)));
	}
}
