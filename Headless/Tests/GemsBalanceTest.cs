using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using UnityEngine;

/// <summary>
/// Is every gem worth about as much as the others of its tier? Measured, not calculated: each gem joins a
/// team of five plain ones beside a road, enemies walk past, and what counts is how much more damage the
/// whole team does than without it. So slowing, freezing, pushing, cursing, breaking armour and auras all
/// count for exactly what they're worth. Two kinds of traffic: one enemy alone, and a group of eight.
///
/// Walkers here never die, so what only shows on a kill, against a boss, or as gold is credited by hand
/// (Credit).
///
/// With "tune" as argument it prints the Power that would put each gem on its mark.
/// </summary>
static class GemsBalanceTest
{
	const float Lane = 14, Speed = 1.2f, Armour = 25;
	const double Lowest = 0.6, Highest = 1.6;

	static int bad;
	static void T(string name, bool ok, string more = "") { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(more == "" ? "" : "  (" + more + ")")}"); if (!ok) bad++; }

	#region Measuring

	/// <summary>Runs per measurement: tuning wants the luck averaged out, checking for outliers doesn't need to.</summary>
	static int care = 1;

	static readonly (float x, float z)[] team = { (6, 1), (8, 1), (6, 2), (7, 2), (8, 2) };

	/// <summary>Damage the team does while the traffic goes by, in plain gem's worth of it. Null leaves the gem's place empty.</summary>
	static double Team(string id, int tier, bool group)
	{
		double total = 0;
		int runs = 0;
		for (int seed = 1; seed <= (group ? 1 : 2) * care; seed++, runs++)
		{
			GemsRig.Clear(seed);
			string plain = GemsRig.Plain(tier).Id;
			foreach (var (x, z) in team) GemsRig.Gem(plain, x, z);
			if (id != null) GemsRig.Gem(id, 7, 1);

			var traffic = Enumerable.Range(0, group ? 8 : 1).Select(i => GemsRig.Walker(new Vector3(-i * 0.7f, 0, i % 2 * 0.4f - 0.2f), new Vector3(Lane, 0, i % 2 * 0.4f - 0.2f), 1e18, Speed, Armour, Armour)).ToList();
			for (int i = 0; i < 3000 && traffic.Any(t => !t.HasLeftField); i++) GemsRig.Step();
			total += GemsRig.Dealt.Values.Sum();
		}
		return total / runs;
	}

	static readonly Dictionary<(int, bool), double> bare = new();
	static double Bare(int tier, bool group) => bare.TryGetValue((tier, group), out double known) ? known : bare[(tier, group)] = Team(null, tier, group);

	/// <summary>What the gem brings, in plain gems of its tier.</summary>
	static double Worth(GemDef def, bool group)
	{
		double one = Bare(def.Tier, group) / team.Length;
		return (Team(def.Id, def.Tier, group) - Bare(def.Tier, group)) / one * Credit(def, group);
	}

	/// <summary>One number for both kinds of traffic: being good at either is worth the same.</summary>
	static double Score(GemDef def) => Mean(Worth(def, false), Worth(def, true));
	static double Mean(double single, double group) => Math.Sqrt(Math.Max(0, single) * Math.Max(0, group));

	/// <summary>What walkers that never die can't show.</summary>
	static double Credit(GemDef def, bool group)
	{
		double v = def.SpecialValue;
		switch (def.Special)
		{
			// Time to kill with the last 30% going V times as fast.
			case "execute": return 1 / (0.7 + 0.3 / v);
			case "reap": return 1 / (1 - v);
			// About one in three of a group's deaths is this gem's, and a burst reaches three others.
			case "burst": return group ? 1 + 0.25 * v : 1;
			case "grow": return 1 + v * def.SpecialCount * 0.5;
			case "frenzy": return 1 + v * def.SpecialCount * (group ? 0.7 : 0.3);
			case "giant": return 1 + v * 0.4;
			// It stands among others here, which is what it doesn't want.
			case "loner": return 1 + v * 0.6;
			case "mimic": return 1.25;
			case "bounty": return 1 + v * 0.7;
			case "opener": return 1 / (0.8 + 0.2 / v); // time to kill, the first fifth of it V times as fast
			case "overkill": return group ? 1 + 0.12 * v : 1; // a few blows in ten kill, with half of themselves to spare
			case "kin": return 1 + v * 0.8; // it stands among plain gems of one element here; at home it has two or three of its own
			case "mosaic": return 1 + v * 2; // as above: three or four elements about it instead of one
			case "gather": return group ? 1.15 : 1;
			default: return def.OnHits.Any(h => h.Status == StatusType.Blind) ? 1.1 : 1;
		}
	}

	/// <summary>Straight damage a second at level 1 against targets that stand still: alone, and eight in a bunch.</summary>
	static (double single, double group) PerSecond(GemDef def)
	{
		double Measure(int count, double seconds)
		{
			GemsRig.Clear(3);
			GemInstance gem = GemsRig.Gem(def.Id, 0, 0);
			for (int i = 0; i < count; i++) GemsRig.Dummy(1.2f + i % 4 * 0.35f, i / 4 * 0.35f, ahead: 10 + i);
			GemsRig.Run(seconds);
			return GemsRig.DealtBy(gem) / seconds;
		}
		return def.Shoots ? (Measure(1, 40), Measure(8, 12)) : (0, 0);
	}

	#endregion Measuring

	static int Main(string[] args)
	{
		if (args.Contains("tune")) { Tune(args.Skip(1).ToHashSet()); return 0; }

		Dictionary<string, double> scores = new();
		Dictionary<string, (double single, double group)> perSecond = new();
		foreach (var tier in GemLibrary.All.GroupBy(g => g.Tier))
		{
			foreach (GemDef def in tier)
			{
				scores[def.Id] = Score(def);
				perSecond[def.Id] = PerSecond(def);
			}
			double median = Median(tier.Select(g => scores[g.Id]));
			double each = (double)Balance.TierPower(tier.Key) * Balance.GemBaseAttack;
			Console.WriteLine($"  tier {tier.Key}: median worth {median:0.00} plain gems. Worth relative to the median, then damage a second in tier units (alone / group of 8):");
			foreach (GemDef def in tier) Console.WriteLine($"    {def.Id,-20} {scores[def.Id] / median,5:0.00}   {perSecond[def.Id].single / each,5:0.00} / {perSecond[def.Id].group / each,5:0.00}");
			var outliers = tier.Where(g => scores[g.Id] / median is < Lowest or > Highest).Select(g => $"{g.Id} {scores[g.Id] / median:0.00}").ToList();
			T($"tier {tier.Key} has no outliers", outliers.Count == 0, string.Join(", ", outliers));
		}

		// Per board slot: one fused gem in the place of one of what went into it.
		double Power(string id) => scores[id] * (double)Balance.TierPower(GemLibrary.Get(id).Tier);
		var weak = GemLibrary.All.Where(g => g.Recipe.Length > 0)
			.SelectMany(g => new[] { g.Recipe, g.AltRecipe }.Where(r => r.Length > 0).Select(r => (g, best: r.OrderByDescending(Power).First())))
			.Where(r => Power(r.g.Id) < 1.35 * Power(r.best)).Select(r => $"{r.g.Id} is {Power(r.g.Id) / Power(r.best):0.00}x {r.best}").ToList();
		T("a fused gem is clearly better than the best that went into it", weak.Count == 0, string.Join(", ", weak));
		var ratios = GemLibrary.All.Where(g => g.Recipe.Length > 0).Select(g => Power(g.Id) / g.Recipe.Max(Power)).OrderBy(r => r).ToList();
		Console.WriteLine($"  fused against best ingredient: {ratios[0]:0.00}x to {ratios[^1]:0.00}x, median {ratios[ratios.Count / 2]:0.00}x");

		// The number on the gem's card against what it really did, alone with one enemy that can't die. Left out:
		// specials that answer to the situation, which the card can only average.
		string[] depends = { "sniper", "mimic", "loner", "devour", "execute", "reap", "burst", "windup", "bomb", "opener", "overkill" };
		GemLevels levels = new GemLevels();
		var off = GemLibrary.All.Where(g => g.Shoots && !depends.Contains(g.Special)).Select(g =>
		{
			GemsRig.Clear();
			double card = (double)levels.DamagePerSecond(GemsRig.Gem(g.Id, 0, 0));
			return (g.Id, ratio: card / perSecond[g.Id].single);
		}).ToList();
		T("damage per second on the card is what it does", off.All(o => o.ratio is > 0.85 and < 1.2), string.Join(", ", off.Where(o => o.ratio is <= 0.85 or >= 1.2).Select(o => $"{o.Id} {o.ratio:0.00}")));
		foreach (var tier in GemLibrary.All.Where(g => g.Shoots).GroupBy(g => g.Tier))
		{
			double each = (double)Balance.TierPower(tier.Key) * Balance.GemBaseAttack;
			Console.WriteLine($"  tier {tier.Key}: median damage a second at level 1 is {Median(tier.Select(g => perSecond[g.Id].single)):0} alone ({Median(tier.Select(g => perSecond[g.Id].single)) / each:0.00} tier units), {Median(tier.Select(g => perSecond[g.Id].group)):0} against eight ({Median(tier.Select(g => perSecond[g.Id].group)) / each:0.00})");
		}

		return bad;
	}

	static double Median(IEnumerable<double> values)
	{
		var sorted = values.OrderBy(v => v).ToList();
		return sorted[sorted.Count / 2];
	}

	#region Tuning

	/// <summary>
	/// What a gem should come to, in plain gems of its tier. More than 1 because a plain gem has nothing going
	/// for it, a little more with every tier ("plus something new to do"), and a trophy more again, for being
	/// one of a kind.
	/// </summary>
	static double Mark(GemDef def) => 1.7 * Math.Pow(1.09, def.Tier - 1) * (def.Source == GemSource.Trophy ? 1.1 : 1);

	static void Tune(HashSet<string> only)
	{
		care = 2;
		foreach (GemDef def in GemLibrary.All)
		{
			if (only.Count > 0 && !only.Contains(def.Id) && !only.Contains($"t{def.Tier}")) continue;
			if (!def.Shoots) { Console.WriteLine($"{def.Id} - {Score(def) / Mark(def):0.00} of its mark; it has no Power, only its auras"); continue; }
			double was = def.Power;
			// Damage goes with Power and everything else doesn't, so two measurements give the line.
			(double, double) At(double power) { def.Power = power; return (Worth(def, false), Worth(def, true)); }
			var (s0, g0) = At(0.01);
			var (s1, g1) = At(1);
			def.Power = was;
			double low = 0.02, high = 20;
			for (int i = 0; i < 60; i++)
			{
				double mid = Math.Sqrt(low * high);
				if (Mean(s0 + (s1 - s0) * mid, g0 + (g1 - g0) * mid) < Mark(def)) low = mid; else high = mid;
			}
			Console.WriteLine($"{def.Id} {low:0.00}   (alone {s0:0.00} + {s1 - s0:0.00} P, group {g0:0.00} + {g1 - g0:0.00} P)");
		}
	}

	#endregion Tuning
}
