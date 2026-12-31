// The owner's rules, read literally and tried in the real game: every upgrade does what its line says to gems
// already on the field, rocks can never close the way, limits hold and open, the late game doubles.
using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Tower;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;
using static Play;

static class PlayRulesTest
{
	static int Main(string[] args)
	{
		Shows = false;
		foreach ((string name, Action test) in new (string, Action)[] { ("curves", Curves), ("content", Content), ("upgrades", Upgrades), ("rocks", Rocks), ("freeze", Freezing), ("limits", Limits) })
		{
			if (args.Length > 0 && !args.Contains(name)) continue;
			test();
			T($"{name}: nothing else went wrong", Faults.Count == 0, FaultList);
			Faults.Clear();
		}
		Forget();
		return Bad;
	}

	static void Curves()
	{
		bool health = true, attack = true;
		// Late is from round 900: until then Balance.EarlyRise is still climbing, on purpose.
		for (int g = 1400; g < 40000; g += 137)
		{
			// Of what really walks in, not only of the formula.
			health &= Math.Abs(ddouble.Ratio(WaveComposer.TotalHealth(g + 10), WaveComposer.TotalHealth(g)) / (WaveComposer.SizeOf(g + 10) / WaveComposer.SizeOf(g)) - 2) < 0.01;
			attack &= Math.Abs(ddouble.Ratio(Balance.AttackScale(g + 10), Balance.AttackScale(g)) - 1.1) < 0.005;
		}
		T("late rounds: twice the health and 1.1 times the attack every ten rounds", health && attack);
	}

	static void Content()
	{
		HashSet<string> have = new(GemLibrary.All.Where(d => d.Source == GemSource.Basic).Select(d => d.Id));
		int basics = have.Count;
		for (bool more = true; more;)
		{
			more = false;
			foreach (GemDef def in GemLibrary.All) if (def.Recipe.Length > 0 && !have.Contains(def.Id) && def.Recipe.All(have.Contains)) more = have.Add(def.Id);
		}
		T("two hundred gems and more can be fused from the eight basics", basics == 8 && have.Count >= 200, have.Count);
		HashSet<string> seen = new();
		for (int g = 0; g < Balance.RoundsPerLap; g++) for (int wave = 0; wave < Balance.WavesPerRound; wave++) foreach (WaveSpawn group in WaveComposer.Compose(g, wave)) if (group.Count > 0) seen.Add(group.Enemy.Id);
		T("a hundred enemies and more turn up before the first biome comes round again", seen.Count >= 100, seen.Count);
	}

	#region Upgrades

	static readonly StatType[] stats = { StatType.Attack, StatType.AttackSpeed, StatType.Range, StatType.CritChance, StatType.CritDamage };

	static Dictionary<GemInstance, double[]> Measure() => Game.Inventory.OnBoard.ToDictionary(g => g, g => stats.Select(s => Big.Log(GemFactory.TowerOf(g).GetStat(s))).ToArray());

	static void Upgrades()
	{
		NewDevice(3);
		Deep.Place(4760, slots: 12);
		foreach (GemInstance gem in Game.Inventory.OnBoard.ToList()) Ground.Store(gem);
		foreach (GemInstance gem in Game.Inventory.All.ToList()) Game.Inventory.Scrap(gem);
		foreach (string id in new[] { "ruby", "sapphire", "emerald", "topaz", "amethyst", "opal", "garnet", "moonstone", "hematite", "aquamarine", "citrine", "ruby" }) Game.Inventory.Grant(id, GrantReason.Other, 40);
		Ground.AutoFill();
		foreach (CurrencyKind kind in Enum.GetValues(typeof(CurrencyKind))) Game.Wallet.Add(kind, new ddouble(1, kind == CurrencyKind.Gold ? 60 : 9));
		Pass(1);
		Run.Frozen = true; // so that nothing but the purchase changes anything

		int tried = 0;
		foreach (IForge forge in Game.Forges.Values)
		{
			foreach (ForgeNode node in forge.Nodes.ToList())
			{
				if (node.IsMaxed || forge is IGemCutter && GemLibrary.TryGet(node.Id, out _)) continue; // masteries below
				tried++;
				string where = $"{forge.Name}, {node.Name} ('{node.EffectAt(node.Level + 1)}')";
				if (!forge.IsUnlocked(node)) { Fault(where + " isn't open near the end of the first World"); continue; }
				Dictionary<GemInstance, double[]> before = Measure();
				double was = node.Value;
				if (forge is IResearchLab lab)
				{
					if (!lab.Start(node)) { Fault(where + " can't be started"); continue; }
					Now += TimeSpan.FromDays(5);
					_ = lab.Running;
					while (Game.Offline.Pending != null) Game.Offline.Collect();
				}
				else if (!forge.Buy(node)) { Fault(where + " can't be bought"); continue; }
				Dictionary<GemInstance, double[]> after = Measure();
				string wrong = Promise(forge, node, was, before, after);
				if (wrong != null) Fault($"{where}: {wrong}");
			}
		}
		T("every upgrade of the nine forges changes what it says, at once, for gems already placed", Faults.Count == 0, Faults.Count == 0 ? $"{tried} upgrades" : FaultList);

		// One gem type, and one gem.
		GemInstance ruby = Game.Inventory.OnBoard.First(g => g.DefId == "ruby");
		ForgeNode mastery = Game.GemCutter.MasteryOf("ruby");
		Dictionary<GemInstance, double[]> then = Measure();
		Game.GemCutter.Buy(mastery);
		Dictionary<GemInstance, double[]> now = Measure();
		double lineage = Game.GemCutter.Nodes.First(n => n.Id == "lineage").Value;
		T("mastery of a type lifts every copy, its descendants a little, and nothing else", now.All(g => g.Key.DefId == "ruby" ? Close(g.Value[0] - then[g.Key][0], Math.Log10(1 + mastery.ValueAt(1))) : Heirs("ruby").Contains(g.Key.DefId) ? lineage > 0 == g.Value[0] > then[g.Key][0] : g.Value[0] == then[g.Key][0]));
		then = now;
		Game.Levels.LevelUp(ruby, 1);
		now = Measure();
		T("a level lifts that one gem and no other", now.All(g => g.Key == ruby ? Close(g.Value[0] - then[g.Key][0], Math.Log10(Balance.GemAttackPerLevel)) : g.Value[0] == then[g.Key][0]));
		Run.Frozen = false;
	}

	static HashSet<string> Heirs(string id)
	{
		HashSet<string> heirs = new() { id };
		for (bool more = true; more;) { more = false; foreach (GemDef def in GemLibrary.All) if (!heirs.Contains(def.Id) && def.Recipe.Any(heirs.Contains)) more |= heirs.Add(def.Id); }
		return heirs;
	}

	static bool Close(double a, double b) => Math.Abs(a - b) < 1e-6;

	/// <summary>Null if the purchase did what its line promises, else what happened instead.</summary>
	static string Promise(IForge forge, ForgeNode node, double was, Dictionary<GemInstance, double[]> before, Dictionary<GemInstance, double[]> after)
	{
		double now = node.Value;
		if (node.Level < 1 || now <= was) return $"level {node.Level}, value {was} to {now}";
		string Changed(StatType stat, Func<GemInstance, bool> whom, bool adds = false)
		{
			int s = Array.IndexOf(stats, stat);
			foreach (GemInstance gem in before.Keys)
			{
				double a = Math.Pow(10, before[gem][s]), b = Math.Pow(10, after[gem][s]), log = after[gem][s] - before[gem][s];
				bool moved = Math.Abs(log) > 1e-9;
				if (moved != whom(gem)) return $"{gem.DefId} {stat} {(moved ? "changed" : "didn't change")}";
				if (moved && (adds ? Math.Abs(b - a - (now - was)) > 1e-6 : Math.Abs(log - Math.Log10((1 + now) / (1 + was))) > 1e-6)) return $"{gem.DefId} {stat} {a} to {b} for {was} to {now}";
				for (int other = 0; other < stats.Length; other++) if (other != s && Math.Abs(after[gem][other] - before[gem][other]) > 1e-9) return $"{gem.DefId} {stats[other]} changed too";
			}
			return null;
		}
		bool All(GemInstance gem) => true;
		bool Beside(GemInstance gem) => Share.BesideRock(gem) > 0;
		double slots = Game.NodeValue(forge.Id, node.Id);
		switch (node.Id)
		{
			case "attack": case "masterwork": case "perfection": case "harmony": case "grand_design": case "theory": return Changed(StatType.Attack, All);
			case "attack_speed": return Changed(StatType.AttackSpeed, All);
			case "range": return Changed(StatType.Range, All);
			case "crit_chance": return Changed(StatType.CritChance, All, adds: true);
			case "crit_damage": return Changed(StatType.CritDamage, All, adds: true);
			case "fire": case "ice": case "nature": case "electric": case "dark": case "water": case "earth": case "metal": case "light": case "poison": case "gold":
				ElementType element = Enum.GetValues(typeof(ElementType)).Cast<ElementType>().First(e => e.ToString().ToLowerInvariant() == node.Id);
				// The better of a gem's two elements counts, so a second one bought just as high changes nothing for it.
				return Changed(StatType.Attack, g => g.Def.IsOf(element) && !(Other(g.Def, element) is ElementType o && ((Attunement)forge).Bonus(o) >= now));
			case "cornerstone": return Changed(StatType.Attack, Beside);
			case "slots": return Game.Inventory.BoardSlots == Balance.StartingBoardSlots + (int)slots && ((Board)Game.Board).GemSlots == Game.Inventory.BoardSlots ? null : "slots " + Game.Inventory.BoardSlots;
			case "storage": return Game.Inventory.StorageSlots == Balance.StartingStorageSlots + (int)slots ? null : "storage " + Game.Inventory.StorageSlots;
			case "rocks": return Game.Board.RockLimit == Balance.StartingRocks + (int)slots ? null : "rocks " + Game.Board.RockLimit;
			case "sockets": return Game.Runeforge.SocketsOf(before.Keys.First(g => g.Def.Tier == 1)) == 1 + (int)slots ? null : "sockets";
			case "core_health": return Math.Abs(Run.CoreMaxHealth - Balance.StartingCoreHealth * (1 + now)) < 1e-6 ? null : "Core " + Run.CoreMaxHealth;
			case "offline_rate": return Math.Abs(Offline.Efficiency - Balance.OfflineEfficiency - now) < 1e-9 ? null : "rate " + Offline.Efficiency;
			case "offline_cap": return Offline.Cap == TimeSpan.FromHours(Balance.OfflineCapHours + now) ? null : "cap " + Offline.Cap;
			case "rune_capacity": return Game.Runeforge.RuneCapacity == RuneTable.StartingCapacity + (int)now ? null : "capacity";
			case "desk": return Game.Research.Desks == 1 + (int)now ? null : "desks";
			default: return null; // what depends on a kill, a hit or a round is tried in ForgesEffectsTest
		}
	}

	static ElementType? Other(GemDef def, ElementType element) => def.Secondary == ElementType.None ? null : def.Element == element ? def.Secondary : def.Element;

	#endregion Upgrades

	/// <summary>On every map there is: rocks go down one after another in a fight until no more fit. Whoever walks always gets through, and never through a rock.</summary>
	static void Rocks()
	{
		System.Random dice = new(11);
		int maps = 0, laid = 0, refused = 0, twoWays = 0, flyers = 0;
		for (int zone = 0; zone < Balance.ZoneCount; zone++)
		{
			for (int second = 0; second < ZoneLibrary.All[zone].Maps.Length; second++)
			{
				int round = zone * Balance.RoundsPerZone + 162 + second * 200;
				NewDevice(round);
				Deep.Place(round, slots: 4);
				Deep.Forge(ForgeId.Architect, ("rocks", 12));
				foreach (GemInstance gem in Game.Inventory.OnBoard.ToList()) gem.Level = 1; // so there's a crowd to get in the way
				EntityManager.MarkEnhancementsDirty();
				Deep.Forge(ForgeId.Sanctum, ("core_health", 5000));
				Run.StartRun();
				maps++;
				if (Game.Board.Routes.Count > 1) twoWays++;
				List<Vector2Int> floor = Game.Board.Map.AllTiles().Where(t => t.Type != TileType.Buildable && t.Type != TileType.Wall).Select(t => t.Position).ToList();
				for (int turn = 0; turn < 60; turn++)
				{
					Run.Frozen = turn % 3 == 0;
					for (int i = 0; i < 6; i++)
					{
						Vector2Int at = floor[dice.Next(floor.Count)];
						if (Game.Board.HasRock(at)) { if (dice.Next(3) == 0) Game.Board.RemoveRock(at); continue; }
						if (Game.Board.PlaceRock(at)) laid++; else refused++;
						if (Game.Board.Routes.Any(r => r.Count < 2 || r.Any(Game.Board.HasRock))) Fault("a route through a rock, or none");
					}
					Run.Frozen = false;
					Pass(1);
					Look();
					foreach (EnemyUnit unit in EnemyField.Units)
					{
						if (unit.HasLeft) continue;
						if (unit.Body.Airborne) { flyers++; continue; }
						if (Game.Board.HasRock(Game.Board.WorldToTile(unit.Position)) && Math.Abs(unit.Body.Sway) < 0.01f) Fault($"{unit.Def.Id} walks through a rock");
					}
				}
				// Everyone still gets home: with nobody shooting, the field empties by itself.
				foreach (GemInstance gem in Game.Inventory.OnBoard.ToList()) Game.Board.Store(gem);
				int leaks = 0;
				GameEvents.EnemyLeaked += (_, _) => leaks++;
				for (int i = 0; i < 900 && leaks < 5; i++) Pass(1);
				if (leaks < 5) Fault($"nobody reaches the Core on {ZoneLibrary.All[zone].Id} {second}");
			}
		}
		T("rocks on every map: the way stays open for every source and every walker", Faults.Count == 0 && laid > 300 && refused > 100, Faults.Count > 0 ? FaultList : $"{maps} maps, {twoWays} with two sources, {laid} laid, {refused} refused, flyers seen {flyers} times");
	}

	/// <summary>Freezing at any moment stops everything, and everything can be moved.</summary>
	static void Freezing()
	{
		NewDevice(8);
		Deep.Place(330, rich: 5);
		new Regular().Turn();
		System.Random dice = new(8);
		int stopped = 0, moved = 0, tries = 0;
		HashSet<RunPhase> phases = new();
		for (int i = 0; i < 60; i++)
		{
			Pass(dice.NextDouble() * 6);
			Run.Frozen = true;
			phases.Add(Run.Phase);
			string before = Everything();
			Pass(3);
			if (Everything() == before) stopped++;
			List<Vector2Int> plots = Game.Board.Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position).OrderBy(_ => dice.Next()).ToList();
			foreach (GemInstance gem in Game.Inventory.OnBoard.ToList()) { tries++; if (Game.Board.Place(gem, plots.First(p => Game.Board.GemAt(p) == null))) moved++; }
			Look();
			if (App.Cards.Showing) App.Cards.Dismiss();
			Run.Frozen = false;
		}
		T("frozen is frozen", stopped == 60, $"{stopped} of 60, in {string.Join(", ", phases)}");
		T("and every gem can go anywhere", moved == tries && tries > 200, $"{moved} of {tries}");
	}

	static string Everything() => $"{Run.CoreHealth} {Run.EnemiesLeft} {Game.Wallet.Get(CurrencyKind.Gold)} {string.Join(" ", EnemyField.Units.Select(u => $"{u.Position} {u.Health}"))}";

	static void Limits()
	{
		NewDevice(6);
		T("a new game: four slots, twelve in storage, three rocks", Game.Inventory.BoardSlots == 4 && Game.Inventory.StorageSlots == 12 && Game.Board.RockLimit == 3);
		for (int i = 0; i < 30; i++) Game.Inventory.Grant("topaz", GrantReason.Other);
		List<Vector2Int> plots = Game.Board.Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position).ToList();
		foreach (GemInstance gem in Game.Inventory.All.ToList()) if (!gem.OnBoard) Game.Board.Place(gem, plots.First(p => Game.Board.GemAt(p) == null));
		T("no fifth gem goes down", Game.Inventory.OnBoard.Count() == 4);
		T("and none goes back into a full storage", !Game.Board.Store(Game.Inventory.OnBoard.First()) && Game.Inventory.Stored.Count() == 12 && Game.Inventory.Overflow.Count == 15);
		Look();
		((RunLoop)Run).Load("{\"BestRound\":" + Balance.MapWholeRound + "}"); // the ground as large as it was drawn: the first is too small for many
		plots = Game.Board.Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position).ToList();
		Game.Wallet.Add(CurrencyKind.Prism, 2000);
		IForge architect = Game.Forges[ForgeId.Architect];
		foreach (string id in new[] { "slots", "storage", "rocks" }) { ForgeNode node = architect.Nodes.First(n => n.Id == id); while (architect.Buy(node)) { } }
		foreach (GemInstance gem in Game.Inventory.All.ToList()) if (!gem.OnBoard && plots.Any(p => Game.Board.GemAt(p) == null)) Game.Board.Place(gem, plots.First(p => Game.Board.GemAt(p) == null));
		T("the Architect opens them, all the way", Game.Inventory.BoardSlots >= 20 && Game.Inventory.OnBoard.Count() == Game.Inventory.BoardSlots && Game.Inventory.Overflow.Count == 0 && Game.Board.RockLimit >= 10, $"{Game.Inventory.BoardSlots} slots, {Game.Inventory.StorageSlots} storage, {Game.Board.RockLimit} rocks, {Game.Inventory.OnBoard.Count()} placed");
		int least = ZoneLibrary.All.SelectMany(z => z.Maps).Min(m => MapGenerator.LoadMap(m).GetTilesOfType(TileType.Buildable).Count());
		T("and every map has room for them", least >= Game.Inventory.BoardSlots, least);
		Look();
	}
}
