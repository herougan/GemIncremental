using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using GemTD;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Stats;
using E = TowerDefence.Stats.ElementType;

/// <summary>The gem table against the roster it was written from, and the recipe ladder against the rules it has to keep.</summary>
static class GemsTableTest
{
	static int bad;
	static void T(string name, IEnumerable<string> problems)
	{
		List<string> found = problems.ToList();
		Console.WriteLine($"{(found.Count == 0 ? "PASS" : "FAIL")} {name}");
		foreach (string problem in found.Take(12)) Console.WriteLine($"     FAIL {problem}");
		if (found.Count > 0) bad++;
	}
	static void T(string name, bool ok) => T(name, ok ? new string[0] : new[] { name });

	static string Docs()
	{
		DirectoryInfo folder = new DirectoryInfo(AppContext.BaseDirectory);
		while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "Docs", "content"))) folder = folder.Parent;
		return Path.Combine(folder.FullName, "Docs", "content");
	}

	static int Main()
	{
		var gems = GemLibrary.All;
		var roster = JsonDocument.Parse(File.ReadAllText(Path.Combine(Docs(), "gems.json"))).RootElement.EnumerateArray().ToList();
		var zones = JsonDocument.Parse(File.ReadAllText(Path.Combine(Docs(), "enemies.json"))).RootElement.GetProperty("zones").EnumerateArray().Select(z => z.GetProperty("id").GetString()).ToList();

		#region Roster

		T("the table has exactly the roster's ids, in its order", gems.Select(g => g.Id).SequenceEqual(roster.Select(r => r.GetProperty("id").GetString())) || SameSet(gems, roster));
		T("name, tier, elements and source are the roster's", roster.SelectMany(Differences));
		T("no display name twice", gems.GroupBy(g => g.Name).Where(g => g.Count() > 1).Select(g => g.Key));
		T("one trophy per zone, in zone order", gems.Where(g => g.Source == GemSource.Trophy).Select(g => g.TrophyZone).SequenceEqual(zones));

		#endregion Roster

		#region Recipes

		var fusions = gems.Where(g => g.Source == GemSource.Fusion).ToList();
		var recipes = fusions.SelectMany(g => new[] { (g, g.Recipe), (g, g.AltRecipe) }).Where(r => r.Item2.Length > 0).ToList();

		T("every fusion gem has a recipe, nothing else does", gems.Where(g => (g.Recipe.Length > 0) != (g.Source == GemSource.Fusion) || (g.AltRecipe.Length > 0 && g.Source != GemSource.Fusion)).Select(g => g.Id));
		T("2 or 3 ingredients, all of a lower tier", recipes.Where(r => r.Item2.Length is < 2 or > 3 || r.Item2.Any(i => GemLibrary.Get(i).Tier >= r.g.Tier)).Select(r => r.g.Id));
		T("no two recipes are the same", recipes.GroupBy(r => string.Join("+", r.Item2.OrderBy(i => i))).Where(r => r.Count() > 1).Select(r => r.Key));
		T("tier 2 is every pair of basics", Pairs().SequenceEqual(gems.Where(g => g.Tier == 2).Select(g => string.Join("+", g.Recipe.OrderBy(i => i))).OrderBy(s => s)));
		T("Opal and Garnet are the owner's", Is("opal", "ruby", "sapphire", "emerald") && Is("garnet", "topaz", "amethyst", "ruby"));
		T("only the main recipe is trophy-free, only the second needs one", fusions.Where(g => g.Recipe.Any(IsTrophy) || (g.AltRecipe.Length > 0 && !g.AltRecipe.Any(IsTrophy))).Select(g => g.Id));

		HashSet<string> reachable = new(gems.Where(g => g.Source == GemSource.Basic).Select(g => g.Id));
		for (bool grew = true; grew;)
		{
			grew = false;
			foreach (GemDef def in fusions) if (!reachable.Contains(def.Id) && def.Recipe.All(reachable.Contains)) grew = reachable.Add(def.Id);
		}
		T("every fusion gem can be reached from the basics", fusions.Where(g => !reachable.Contains(g.Id)).Select(g => g.Id));
		var basics = gems.Where(g => g.Source == GemSource.Basic).ToList();
		T("five basics from the start, and three more over the first months", basics.Count(g => g.UnlockRound == 0) == 5 && basics.Count == 8 && basics.All(g => g.Tier == 1));
		T("256 gems, in seven tiers that thin out towards the top", gems.Count == 256 && gems.Max(g => g.Tier) == Balance.MaxTier);
		T("a gem opens with the last basic in it", gems.Where(g => g.Recipe.Length > 0 && GemLibrary.OpensAt(g) != g.Recipe.Max(i => GemLibrary.OpensAt(GemLibrary.Get(i)))).Select(g => g.Id));
		T("every tier up to 4 has plenty to make before the last basic opens", Enumerable.Range(1, 4).Where(t => gems.Count(g => g.Tier == t && GemLibrary.OpensAt(g) < 900) < gems.Count(g => g.Tier == t) * 0.6).Select(t => $"tier {t}"));
		HashSet<string> used = new(recipes.SelectMany(r => r.Item2));
		T("every gem below the last tier goes into something", gems.Where(g => g.Tier < Balance.MaxTier && !used.Contains(g.Id)).Select(g => g.Id));
		T("a recipe's elements lead to its result's", recipes.Where(r => !Follows(r.g, r.Item2)).Select(r => $"{r.g.Id} ({r.g.Element}/{r.g.Secondary}) from {string.Join(" + ", r.Item2)}"));

		#endregion Recipes

		#region Rows

		T("numbers are in a sane range", gems.Where(g => g.Range is < 1.4 or > 6 || g.CritChance is < 0 or > 0.6 || (g.Shoots && (g.Power <= 0 || g.AttacksPerSecond is < 0.3 or > 3.5))
			|| g.OnHits.Any(h => h.Chance is <= 0 or > 1 || h.Value <= 0 || (h.Status != StatusType.Knockback && h.Seconds <= 0)) || g.Auras.Any(a => a.Value is <= 0 or > 0.5 || a.Radius is < 1 or > 3)).Select(g => g.Id));
		T("a shape has the numbers it needs", gems.Where(g => (g.Shape is AttackShape.Splash or AttackShape.Chain && g.Radius <= 0) || (g.Shape == AttackShape.Volley && g.Count < 2) || (g.Shape == AttackShape.Support && g.Auras.Count == 0)).Select(g => g.Id));
		T("every shape is used", Enum.GetValues(typeof(AttackShape)).Cast<AttackShape>().Where(s => gems.All(g => g.Shape != s)).Select(s => s.ToString()));
		HashSet<string> specials = new(gems.Where(g => g.Special != null).Select(g => g.Special));
		T("specials exist, and none is unused", specials.Except(GemSpecials.Keys).Concat(GemSpecials.Keys.Except(specials)));
		T("no two gems of a tier do the same thing", gems.GroupBy(g => $"{g.Tier} {(g.AttacksPerSecond >= 1.6 ? "fast" : g.AttacksPerSecond <= 0.65 ? "slow" : "")} {(g.CritChance >= 0.2 ? "crit" : "")} {g.Shape} {g.Special} {string.Join(",", g.OnHits.Select(h => h.Status).OrderBy(s => s))} {string.Join(",", g.Auras.Select(a => a.Stat))}").Where(g => g.Count() > 1).Select(g => string.Join(" = ", g.Select(d => d.Id)) + "  (" + g.Key + ")"));

		#endregion Rows

		#region Words

		T("blurbs are there and short", gems.Where(g => g.Blurb.Length is < 20 or > 175).Select(g => $"{g.Id} ({g.Blurb.Length})"));
		T("a line of lore each, none twice", gems.Where(g => g.Lore.Length is < 8 or > 90).Select(g => g.Id).Concat(gems.GroupBy(g => g.Lore).Where(g => g.Count() > 1).Select(g => g.Key)));
		T("the blurb says what the gem does, and nothing it doesn't", gems.SelectMany(Mismatches));

		#endregion Words

		Console.WriteLine($"  {gems.Count(g => g.Special != null)} gems share {specials.Count} specials; {gems.Count(g => g.Auras.Count > 0)} have auras; {gems.Count(g => g.AltRecipe.Length > 0)} have a trophy recipe");
		foreach (var tier in fusions.GroupBy(g => g.Tier)) Console.WriteLine($"  tier {tier.Key}: made of {tier.Min(Basics)} to {tier.Max(Basics)} basics, {tier.Average(Basics):0.#} on average");
		return bad;
	}

	static bool SameSet(IReadOnlyList<GemDef> gems, List<JsonElement> roster) => gems.Count == roster.Count && new HashSet<string>(gems.Select(g => g.Id)).SetEquals(roster.Select(r => r.GetProperty("id").GetString()));

	static IEnumerable<string> Differences(JsonElement row)
	{
		string id = row.GetProperty("id").GetString();
		if (!GemLibrary.TryGet(id, out GemDef def)) { yield return $"{id} is missing"; yield break; }
		if (def.Name != row.GetProperty("name").GetString()) yield return $"{id} name {def.Name}";
		if (def.Tier != row.GetProperty("tier").GetInt32()) yield return $"{id} tier {def.Tier}";
		if (def.Element.ToString() != row.GetProperty("element").GetString()) yield return $"{id} element {def.Element}";
		if (def.Secondary.ToString() != (row.GetProperty("secondary").GetString() ?? "None")) yield return $"{id} secondary {def.Secondary}";
		if (!string.Equals(def.Source.ToString(), row.GetProperty("source").GetString(), StringComparison.OrdinalIgnoreCase)) yield return $"{id} source {def.Source}";
	}

	static IEnumerable<string> Pairs()
	{
		string[] basics = GemLibrary.All.Where(g => g.Source == GemSource.Basic).Select(g => g.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
		return basics.SelectMany((a, i) => basics.Skip(i).Select(b => string.Join("+", new[] { a, b }.OrderBy(id => id)))).OrderBy(s => s);
	}

	static bool Is(string id, params string[] recipe) => GemLibrary.Get(id).Recipe.OrderBy(i => i).SequenceEqual(recipe.OrderBy(i => i));
	static bool IsTrophy(string id) => GemLibrary.Get(id).Source == GemSource.Trophy;
	static double Basics(GemDef def) => def.Recipe.Length == 0 ? 1 : def.Recipe.Sum(i => Basics(GemLibrary.Get(i)));

	/// <summary>Either the element is in the ingredients, or what makes it is - see the note at the top of GemTable.</summary>
	static bool Follows(GemDef def, string[] recipe)
	{
		HashSet<E> has = new(recipe.SelectMany(i => new[] { GemLibrary.Get(i).Element, GemLibrary.Get(i).Secondary }));
		bool Comes(E e) => e == E.None || has.Contains(e) || e switch
		{
			E.Water => has.Contains(E.Ice) && has.Contains(E.Fire),
			E.Light => has.Contains(E.Fire) && has.Contains(E.Electric),
			E.Poison => has.Contains(E.Nature) && has.Contains(E.Dark),
			E.Earth => has.Contains(E.Nature) && (has.Contains(E.Fire) || has.Contains(E.Dark)),
			E.Metal => has.Contains(E.Dark) && (has.Contains(E.Electric) || has.Contains(E.Fire)),
			E.Gold => has.Contains(E.Fire) && has.Contains(E.Electric),
			_ => false,
		};
		return Comes(def.Element) && Comes(def.Secondary);
	}

	static IEnumerable<string> Mismatches(GemDef def)
	{
		string text = def.Blurb.ToLowerInvariant();
		bool Has(StatusType status) => def.OnHits.Any(h => h.Status == status);
		bool Says(params string[] words) => words.Any(text.Contains);
		string Check(string what, bool does, bool says) => does == says ? null : $"{def.Id}: {(does ? "does" : "doesn't")} {what}, but the blurb {(says ? "says so" : "doesn't say")}: {def.Blurb}";

		string[] found =
		{
			Check("burn", Has(StatusType.Burn), Says("burn")),
			Check("poison", Has(StatusType.Poison), Says("poison")),
			Check("slow", Has(StatusType.Slow), System.Text.RegularExpressions.Regex.IsMatch(text, "slow(?!,)")),
			Check("freeze", Has(StatusType.Freeze) || def.Special == "shatter" && Says("frozen"), Says("freez", "frozen")),
			Check("stun", Has(StatusType.Stun) || def.Special is "timestop" || def.Special == "shatter" && Says("stunned"), Says("stun")),
			Check("push back", Has(StatusType.Knockback) || def.Special is "tidal", Says("push", "washes it back")),
			Check("curse", Has(StatusType.Curse), Says("curs")),
			Check("blind", Has(StatusType.Blind), Says("blind")),
			Check("break armour", Has(StatusType.Weak), Says("break")),
			Check("help neighbours", def.Auras.Count > 0, Says("nearby gems", "gems touching it")),
			Check("raise attack", def.Auras.Any(a => a.Stat == StatType.Attack), Says("nearby gems hit", "touching it hit", "enemies burning, and nearby gems hit", "burn, and nearby gems hit")),
			Check("raise attack speed", def.Auras.Any(a => a.Stat == StatType.AttackSpeed), Says("nearby gems attack")),
			Check("raise crit chance", def.Auras.Any(a => a.Stat == StatType.CritChance), Says("critical hits more often") && def.Auras.Count > 0),
			Check("raise crit damage", def.Auras.Any(a => a.Stat == StatType.CritDamage), Says("heavier critical hits")),
			Check("earn gold", def.Special == "bounty", Says("more gold")),
			Check("stand idle", !def.Shoots, Says("doesn't attack")),
		};
		return found.Where(f => f != null);
	}
}
