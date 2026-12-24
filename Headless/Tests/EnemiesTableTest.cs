using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using GemTD;
using TowerDefence.Stats;
using static EnemiesRig;

/// <summary>The enemy table against the fixed roster, and against itself.</summary>
static class EnemiesTableTest
{
	static int Main()
	{
		using JsonDocument json = JsonDocument.Parse(File.ReadAllText("../Docs/content/enemies.json"));
		var roster = json.RootElement.GetProperty("enemies").EnumerateArray()
			.Select(e => (id: e.GetProperty("id").GetString(), zone: e.GetProperty("zone").GetString(), role: e.GetProperty("role").GetString(), body: e.GetProperty("body").GetString())).ToList();
		var table = EnemyLibrary.All.Select(d => (id: d.Id, zone: d.Zone, role: d.Role.ToString().ToLowerInvariant(), body: d.Body)).ToList();
		T("108 rows, ids, zones, roles, bodies and order as in the roster", roster.Count == 108 && roster.SequenceEqual(table),
			string.Join(" ", roster.Zip(table).Where(p => p.First != p.Second).Take(3)));

		T("every body has a way of moving", EnemyLibrary.All.All(d => EnemyBody.Knows(d.Body)));
		T("flyers and only flyers fly", EnemyLibrary.All.All(d => d.Flying == (d.Body == "flyer")));

		foreach (EnemyDef def in EnemyLibrary.All)
		{
			List<string> wrong = new();
			if (def.Blurb.Length < 10 || def.Blurb.Length > 220 || !def.Blurb.EndsWith(".")) wrong.Add($"blurb of {def.Blurb.Length}");
			if (def.Lore.Length < 8 || def.Lore.Length > 110) wrong.Add($"lore of {def.Lore.Length}");
			if (def.Speed < 0.4 || def.Speed > 2.6) wrong.Add("speed");
			if (def.Weakness.Count == 0 && !def.Behaviours.Any(b => b.StartsWith("shift"))) wrong.Add("no weakness");
			if (def.Weakness.Values.All(v => v <= 1) && !def.Behaviours.Any(b => b.StartsWith("shift"))) wrong.Add("nothing it's weak to");
			double health = def.Health;
			bool fits = def.Role switch
			{
				EnemyRole.Common => health is >= 0.35 and <= 1.5,
				EnemyRole.Special => health is >= 1 and <= 4.5,
				EnemyRole.Elite => health is >= 5 and <= 10,
				_ => health is >= 33 and <= 50,
			};
			if (!fits) wrong.Add($"health {health:F2} for a {def.Role}");
			foreach (string trick in def.Behaviours)
			{
				try { if (EnemyBehaviours.ExtraHealth(trick, 1) < 0 || EnemyBehaviours.ArmourKept(trick) is < 0 or > 1) wrong.Add("bad estimate for " + trick); }
				catch (Exception e) { wrong.Add(e.Message); }
			}
			if (wrong.Count > 0) T(def.Id, false, string.Join(", ", wrong));
		}
		T("every row is in shape", Bad == 0);
		T("no two blurbs or lores alike", EnemyLibrary.All.Select(d => d.Blurb).Distinct().Count() == 108 && EnemyLibrary.All.Select(d => d.Lore).Distinct().Count() == 108);

		// A different profile each: nobody is another enemy with a new name.
		var profiles = EnemyLibrary.All.GroupBy(d => $"{d.Health:F3} {d.Speed} {d.Armour} {d.MagicResist} {d.Attack} {d.Dodge} {d.Regen} {string.Join(";", d.Behaviours)}").Where(g => g.Count() > 1).ToList();
		T("no two stat profiles alike", profiles.Count == 0, string.Join(" ", profiles.Select(g => string.Join("=", g.Select(d => d.Id)))));

		foreach (var zone in EnemyLibrary.All.GroupBy(d => d.Zone))
		{
			bool ok = zone.Count(d => d.Role == EnemyRole.Common && d.FirstStage == 0) == 2
				&& new[] { 1, 2, 3 }.All(s => zone.Any(d => d.FirstStage == s && d.Role == EnemyRole.Common))
				&& zone.Count(d => d.Role == EnemyRole.Special && d.FirstStage is 2 or 4) == 2
				&& zone.Single(d => d.Role == EnemyRole.Elite).FirstStage == 1;
			if (!ok) T($"{zone.Key} introduces two at once, then one kind a stage", false);
		}

		HashSet<string> used = new(EnemyLibrary.All.SelectMany(d => d.Behaviours).Concat(EnemyAffixes.All.SelectMany(a => a.Behaviours)).Select(b => BehaviourSpec.Of(b).Key));
		T("every behaviour in the library is used", EnemyBehaviours.Keys.All(used.Contains), string.Join(" ", EnemyBehaviours.Keys.Where(k => !used.Contains(k))));

		T("12 affixes roll", EnemyAffixes.All.Count(a => a.Rolls) == 12);
		T("every affix is told apart by colour", EnemyAffixes.All.Select(a => (a.Tint.r, a.Tint.g, a.Tint.b)).Distinct().Count() == EnemyAffixes.All.Count);
		T("every enemy but a boss can carry at least 8 affixes", EnemyLibrary.All.Where(d => d.Role != EnemyRole.Boss).All(d => EnemyAffixes.All.Count(a => a.Rolls && a.Fits(d)) >= 8));

		Console.WriteLine("  toughness: " + string.Join("  ", EnemyLibrary.All.GroupBy(d => d.Role).Select(g => $"{g.Key} {g.Min(d => WaveComposer.Toughness(d)):F2} to {g.Max(d => WaveComposer.Toughness(d)):F2}")));
		return Bad;
	}
}
