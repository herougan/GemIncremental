using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using Util.Maths;
using static EnemiesRig;

/// <summary>Waves for every round the game can reach: the same every time, well formed, and adding up to a smooth curve.</summary>
static class EnemiesWavesTest
{
	static string Write(List<WaveSpawn> wave) => string.Join(" | ", wave.Select(g => $"{g.Count}x{g.Enemy.Id}@{g.Offset:F2}/{g.Period:F2}[{string.Join(",", g.Affixes)}]*{g.HealthFactor:F4}"));

	const int Waves = Balance.WavesPerRound, Last = Waves - 1;

	static double Log(ddouble value) => Math.Log10(value.Mantissa) + value.Exponent;

	static int Main(string[] args)
	{
		if (args.Length > 0) { foreach (string g in args) for (int w = 0; w < Waves; w++) Console.WriteLine($"g{g} w{w + 1}: {Write(WaveComposer.Compose(int.Parse(g), w))}"); return 0; }

		const int last = 6000;
		List<string> first = new();
		for (int g = 0; g <= last; g++) for (int w = 0; w < Waves; w++) first.Add(Write(WaveComposer.Compose(g, w)));
		bool same = true;
		for (int g = last; g >= 0; g--) for (int w = Waves - 1; w >= 0; w--) same &= Write(WaveComposer.Compose(g, w)) == first[g * Waves + w];
		T("the same round and wave always give the same wave, in any order", same);

		Dictionary<string, int> problems = new();
		string example = "";
		void Problem(string what, int g, int w) { if (problems.TryAdd(what, 0)) example += $" {what} at g={g} w={w}: {first[g * Waves + w]}\n"; problems[what]++; }
		double lowest = 9, highest = 0;
		HashSet<string> seen = new();
		HashSet<int> kindsInWave = new();
		for (int g = 0; g <= last; g++)
		{
			int zone = WaveComposer.ZoneOf(g), stage = WaveComposer.StageOf(g), world = WaveComposer.WorldOf(g), lap = WaveComposer.LapOf(g);
			string zoneId = EnemyLibrary.All[zone * 9].Zone;
			for (int w = 0; w < Waves; w++)
			{
				List<WaveSpawn> wave = WaveComposer.Compose(g, w);
				int count = wave.Sum(x => x.Count);
				if (count < Balance.WaveMinCount || count > Balance.WaveMaxCount) Problem($"count {count}", g, w);
				double begins = wave.Min(x => x.Offset), ends = wave.Max(x => x.Offset + (x.Count - 1) * x.Period);
				if (begins != 0) Problem("late start", g, w);
				if (ends < 0.6 || ends > Balance.WaveSecondsLarge + 0.01) Problem("spawns over the wrong time", g, w);
				if (wave.Any(x => x.Count < 1 || x.Period <= 0 || x.Offset < 0)) Problem("bad group", g, w);
				int kinds = wave.Select(x => x.Enemy.Id).Distinct().Count();
				if (kinds > 2) Problem("more than one idea", g, w);
				if (wave[0].Enemy != WaveComposer.LeadOf(g, w)) Problem("LeadOf disagrees", g, w);
				double factor = wave[0].HealthFactor;
				lowest = Math.Min(lowest, factor);
				highest = Math.Max(highest, factor);
				if (factor < 0.5 || factor > 1.65) Problem("health factor out of hand", g, w);
				bool boss = wave.Any(x => x.Enemy.Role == EnemyRole.Boss);
				if (boss != (g % Balance.RoundsPerZone == Balance.RoundsPerZone - 1 && w == Last)) Problem("boss out of place", g, w);
				if (w == Last && wave[0].Enemy.Role < EnemyRole.Elite && g >= Balance.RoundsPerStage) Problem("no elite in the last wave", g, w);
				if (w == Last && WaveComposer.KindOf(g) == WaveComposer.RoundKind.Captain && !wave[0].Affixes.Contains("captain")) Problem("no captain in the last round of a stage", g, w);
				if (world == 0 && wave.Any(x => x.Affixes.Any(a => a != "captain" && a != "leader"))) Problem("affix in World 1", g, w);
				foreach (WaveSpawn group in wave)
				{
					foreach (string affix in group.Affixes) if (EnemyAffixes.Get(affix).Rolls && !EnemyAffixes.Get(affix).Fits(group.Enemy)) Problem("affix that doesn't fit", g, w);
					if (lap == 0 && group.Enemy.Zone == zoneId && WaveComposer.FirstStageOf(group.Enemy) > stage) Problem($"{group.Enemy.Id} before its stage", g, w);
					int from = Enumerable.Range(0, 12).First(z => EnemyLibrary.All[z * 9].Zone == group.Enemy.Zone);
					if (lap == 0 && from > zone) Problem("enemy from a later zone", g, w);
					seen.Add(group.Enemy.Id);
				}
			}
		}
		T($"rounds 0 to {last} are well formed", problems.Count == 0, string.Join(", ", problems) + "\n" + example);
		Console.WriteLine($"  health factor {lowest:F2} to {highest:F2}");
		T("all 108 enemies turn up", seen.Count == 108, string.Join(" ", EnemyLibrary.All.Where(d => !seen.Contains(d.Id)).Select(d => d.Id)));

		HashSet<string> inWorld1 = new();
		for (int g = 0; g < Balance.RoundsPerLap; g++) for (int w = 0; w < Waves; w++) foreach (WaveSpawn group in WaveComposer.Compose(g, w)) inWorld1.Add(group.Enemy.Id);
		T("all of them already the first time through the biomes", inWorld1.Count == 108, string.Join(" ", EnemyLibrary.All.Where(d => !inWorld1.Contains(d.Id)).Select(d => d.Id)));

		// Someone new leads one of the first waves in the first round of its stage, commons before specials.
		bool introduced = true;
		foreach (EnemyDef def in EnemyLibrary.All.Where(d => d.Role <= EnemyRole.Special && d.FirstStage > 0))
		{
			int zone = EnemyLibrary.All.ToList().IndexOf(def) / 9;
			if (WaveComposer.LeadOf(zone * Balance.RoundsPerZone + WaveComposer.FirstStageOf(def) * Balance.RoundsPerStage, def.Role == EnemyRole.Special && def.FirstStage == 2 ? 1 : 0) != def) { introduced = false; Console.WriteLine("  not introduced: " + def.Id); }
		}
		T("every newcomer opens the first round of its stage", introduced);

		// Variety: how many different waves a zone holds, and that a round isn't the same wave four times.
		bool varied = true;
		for (int g = Balance.RoundsPerStage * 4; g < last; g++)
		{
			var leads = Enumerable.Range(0, Last).Select(w => WaveComposer.LeadOf(g, w)).Distinct().Count();
			if (leads < 3) varied = false;
		}
		T("at least three different ideas in every round after the first few stages", varied);

		int affixed = 0, groups = 0;
		HashSet<string> affixes = new();
		for (int g = Balance.RoundsPerWorld; g < Balance.RoundsPerWorld * 2; g++) for (int w = 0; w < Waves; w++) { groups++; var a = WaveComposer.Compose(g, w)[0].Affixes.Where(x => x != "captain").ToList(); if (a.Count > 0) affixed++; affixes.UnionWith(a); }
		T("World 2 puts modifiers on a good part of its waves, all twelve kinds", affixed > groups * 0.3 && affixed < groups * 0.7 && affixes.Count == 12, $"{affixed}/{groups}, {affixes.Count} kinds");

		// The totals.
		bool adds = true, gold = true;
		for (int g = 0; g <= last; g += 7)
		{
			ddouble needed = 0, paid = 0;
			foreach (var fact in WaveComposer.Breakdown(g)) { needed += fact.DamageNeeded * (double)fact.Count * (fact.Flying ? Balance.FlightToughness : 1); paid += fact.Gold * (double)fact.Count; }
			adds &= Math.Abs(ddouble.Ratio(needed, WaveComposer.TotalHealth(g)) - 1) < 1e-6;
			gold &= Math.Abs(ddouble.Ratio(paid, WaveComposer.TotalGold(g)) - 1) < 1e-6;
		}
		T("the groups add up to TotalHealth, flyers counting double", adds);
		T("the groups add up to TotalGold", gold);

		double worst = 0, turn = 0;
		int at = 0;
		for (int g = 0; g < 12000; g++)
		{
			if (WaveComposer.KindOf(g) != WaveComposer.RoundKind.Ordinary) continue;
			int next = g + 1;
			while (WaveComposer.KindOf(next) != WaveComposer.RoundKind.Ordinary) next++;
			double step = (Log(WaveComposer.TotalHealth(next)) - Log(WaveComposer.TotalHealth(g))) / (next - g);
			if (step <= 0) worst = 99;
			if (g > 0 && step > worst) { worst = step; at = g; }
			turn = step;
		}
		T("ordinary rounds only ever get harder, never by a jump", worst < 0.12, $"{Math.Pow(10, worst):F3}x at g={at}");
		T("and settle at 2x every ten rounds", Math.Abs(Math.Pow(10, turn * 10) - 2) < 0.001, $"{Math.Pow(10, turn * 10)}");
		double captain = Log(WaveComposer.TotalHealth(4019)) - (Log(WaveComposer.TotalHealth(4018)) + Log(WaveComposer.TotalHealth(4020))) / 2;
		double bossStep = Log(WaveComposer.TotalHealth(4399)) - (Log(WaveComposer.TotalHealth(4398)) + Log(WaveComposer.TotalHealth(4400))) / 2;
		T("a captain's round is a little over its neighbours and a boss's 1.3x", Math.Abs(Math.Pow(10, captain) - 1.075) < 0.01 && Math.Abs(Math.Pow(10, bossStep) - 1.305) < 0.01, $"{Math.Pow(10, captain):F3} {Math.Pow(10, bossStep):F3}");
		return Bad;
	}
}
