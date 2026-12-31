using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

/// <summary>Owning gems: storage and overflow, levels, fusion, scrap and saving. Nothing may ever go missing.</summary>
static class GemsOwnedTest
{
	static int bad;
	static void T(string name, bool ok, string more = "") { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(more == "" ? "" : "  (" + more + ")")}"); if (!ok) bad++; }
	static bool Near(double a, double b, double share = 1e-6) => Math.Abs(a - b) <= share * Math.Max(1e-9, Math.Abs(b));

	class Purse : IWallet
	{
		readonly Dictionary<CurrencyKind, ddouble> has = new();
		public ddouble Get(CurrencyKind kind) => has.TryGetValue(kind, out ddouble amount) ? amount : 0;
		public bool CanAfford(CurrencyKind kind, ddouble amount) => Get(kind) >= amount;
		public void Add(CurrencyKind kind, ddouble amount) { has[kind] = Get(kind) + amount; Changed?.Invoke(kind); }
		public void Set(CurrencyKind kind, ddouble amount) => has[kind] = amount;
		public bool TrySpend(CurrencyKind kind, ddouble amount)
		{
			if (!CanAfford(kind, amount)) return false;
			Add(kind, -amount);
			return true;
		}
		public event Action<CurrencyKind> Changed;
	}

	/// <summary>Answers for any interface, by member name, so these tests don't care what else it grows.</summary>
	class Stand : DispatchProxy
	{
		public Dictionary<string, Func<object[], object>> Answers = new();
		protected override object Invoke(MethodInfo method, object[] args) =>
			Answers.TryGetValue(method.Name, out var answer) ? answer(args) : method.ReturnType.IsValueType && method.ReturnType != typeof(void) ? Activator.CreateInstance(method.ReturnType) : null;
		public static T For<T>(Dictionary<string, Func<object[], object>> answers) where T : class
		{
			T made = Create<T, Stand>();
			((Stand)(object)made).Answers = answers;
			return made;
		}
	}

	static Purse purse;
	static Inventory inventory;
	static GemLevels levels;
	static Fusion fusion;
	static int bestRound;

	static void Fresh()
	{
		if (inventory != null) foreach (GemInstance gem in inventory.All) GemFactory.Remove(gem);
		GemTD.Game.Reset();
		GemTD.Game.Wallet = purse = new Purse();
		GemTD.Game.Inventory = inventory = new Inventory();
		GemTD.Game.Levels = levels = new GemLevels();
		GemTD.Game.Fusion = fusion = new Fusion(inventory);
		bestRound = Balance.RoundsPerLap; // far enough for every fusion
		GemTD.Game.Run = Stand.For<IRunLoop>(new() { ["get_BestRound"] = _ => bestRound });
	}

	static void Architect(double slots, double storage) => GemTD.Game.Forges[ForgeId.Architect] = Stand.For<IForge>(new()
	{
		["get_Nodes"] = _ => new List<ForgeNode> { new ForgeNode { Id = "slots", ValueAt = _ => slots }, new ForgeNode { Id = "storage", ValueAt = _ => storage } },
	});

	static GemInstance Give(string id, int level = 1) => inventory.Grant(id, GrantReason.Other, level);
	static void PutOnBoard(GemInstance gem, int x, int y) { gem.OnBoard = true; gem.X = x; gem.Y = y; GemFactory.Create(gem, new Vector3(x, 0, y)); }
	static FusionOption Option(string result) => fusion.Available().FirstOrDefault(o => o.Result.Id == result);

	static int Main()
	{
		Storage();
		Levels();
		Numbers();
		Fusing();
		Saving();
		RandomPlay();
		return bad;
	}

	static void Storage()
	{
		Fresh();
		int gained = 0, changed = 0;
		List<string> found = new();
		GameEvents.GemGained += (g, r) => gained++;
		GameEvents.GemDiscovered += id => found.Add(id);
		inventory.Changed += () => changed++;
		for (int i = 0; i < 20; i++) Give(i % 2 == 0 ? "ruby" : "topaz");
		T("a gem always arrives: storage first, then overflow", inventory.All.Count == 20 && inventory.Stored.Count() == Balance.StartingStorageSlots && inventory.Overflow.Count == 20 - Balance.StartingStorageSlots);
		T("each arrival is announced, each type found once", gained == 20 && changed == 20 && found.SequenceEqual(new[] { "ruby", "topaz" }) && inventory.DiscoveredCount == 2 && !inventory.HasDiscovered("opal"));

		GemInstance waiting = inventory.Overflow[0];
		inventory.Stored.First().OnBoard = true;
		T("a gem moves in from overflow as soon as there's room", inventory.Stored.Contains(waiting) && inventory.Overflow.Count == 7 && inventory.OnBoard.Count() == 1);
		Architect(3, 5);
		T("the Architect's slots and storage count", inventory.BoardSlots == Balance.StartingBoardSlots + 3 && inventory.StorageSlots == Balance.StartingStorageSlots + 5 && inventory.Overflow.Count == 2);

		GemInstance onBoard = inventory.OnBoard.First(), locked = inventory.Stored.First(), spare = inventory.Stored.Last();
		locked.Locked = true;
		ddouble worth = inventory.ScrapValue(spare);
		T("only a spare, unlocked gem can be scrapped, once", !inventory.Scrap(onBoard) && !inventory.Scrap(locked) && inventory.Scrap(spare) && !inventory.Scrap(spare) && purse.Get(CurrencyKind.Dust) == worth && worth > 0 && inventory.All.Count == 19);
		T("higher tiers and levels are worth more dust", inventory.ScrapValue(Give("opal")) > inventory.ScrapValue(Give("ruby")) && inventory.ScrapValue(Give("ruby", 50)) > inventory.ScrapValue(Give("ruby")));
	}

	static void Levels()
	{
		Fresh();
		GemInstance gem = Give("ruby");
		bestRound = 400;
		double singles = 0;
		for (int i = 0; i < 25; i++) { singles += (double)levels.Cost(gem); gem.Level++; }
		gem.Level = 1;
		T("25 levels cost what 25 single ones do", Near((double)levels.Cost(gem, 25), singles, 0.01), $"{(double)levels.Cost(gem, 25):0} against {singles:0}");

		bool exact = true;
		foreach (double gold in new[] { 0, 9, 10, 11, 21, 22, 500, 12345, 9.9e8, 1.1e9, 1e15, 1e22 })
		{
			foreach (int from in new[] { 1, 2, 30 })
			{
				gem.Level = from;
				purse.Set(CurrencyKind.Gold, gold);
				int n = levels.Affordable(gem);
				bool right = (n == 0 || levels.Cost(gem, n) <= gold) && (gem.Level + n >= levels.MaxLevel(gem) || levels.Cost(gem, n + 1) > gold);
				if (!right) Console.WriteLine($"     FAIL {gold} gold from level {from}: {n} levels cost {(double)levels.Cost(gem, n)}, {n + 1} cost {(double)levels.Cost(gem, n + 1)}");
				exact &= right;
			}
		}
		T("affordable is as many as the gold allows and not one more", exact);
		purse.Set(CurrencyKind.Gold, new ddouble(1, 5000));
		gem.Level = 1;
		T("a hoard past what a double holds buys up to the cap", levels.Affordable(gem) == levels.MaxLevel(gem) - 1);

		purse.Set(CurrencyKind.Gold, levels.Cost(gem, 3));
		int told = 0;
		GameEvents.GemLevelled += g => told++;
		T("levelling spends exactly its cost", levels.LevelUp(gem, 3) && gem.Level == 4 && (double)purse.Get(CurrencyKind.Gold) < 1e-6 && told == 1);
		T("and is refused without the gold", !levels.LevelUp(gem) && gem.Level == 4);
		purse.Set(CurrencyKind.Gold, new ddouble(1, 5000)); // enough, whatever a level is tuned to cost
		T("or past the cap", !levels.LevelUp(gem, levels.MaxLevel(gem) - gem.Level + 1) && levels.LevelUp(gem, levels.MaxLevel(gem) - gem.Level) && levels.Affordable(gem) == 0 && !levels.LevelUp(gem));
		int cap = levels.MaxLevel(gem);
		bestRound = 800;
		T("the cap goes up with the furthest round and with tier", levels.MaxLevel(gem) > cap && levels.MaxLevel(Give("opal")) > levels.MaxLevel(gem));
		T("a level of a higher tier costs more", levels.Cost(Give("opal")) > levels.Cost(Give("ruby")));
	}

	static void Numbers()
	{
		Fresh();
		GemInstance gem = Give("citrine", 10);
		ddouble stored = levels.Stat(gem, StatType.Attack), storedPerSecond = levels.DamagePerSecond(gem);
		T("a stored gem has numbers too", Near((double)stored, (double)Balance.GemAttack(gem.Def, 10)) && storedPerSecond > 0 && Near((double)levels.Stat(gem, StatType.Range), gem.Def.Range) && Near((double)levels.Stat(gem, StatType.CritChance), gem.Def.CritChance));
		PutOnBoard(gem, 0, 0);
		T("the same as on the board, when it stands alone", levels.Stat(gem, StatType.Attack) == stored && Near((double)levels.DamagePerSecond(gem), (double)storedPerSecond));
		GemInstance howlite = Give("howlite");
		PutOnBoard(howlite, 1, 0);
		T("a neighbour's aura shows at once", Near((double)levels.DamagePerSecond(gem) / (double)storedPerSecond, 1 + howlite.Def.Auras[0].Value));
		T("a support gem does no damage and says so", levels.DamagePerSecond(howlite) == 0 && levels.Stat(howlite, StatType.Attack) == 0);
		GemFactory.TowerOf(gem).RegisterStatMod(new StatMod(2, StatType.AttackSpeed, MathOperation.Multiply));
		T("a bonus on the live gem shows too", Near((double)levels.Stat(gem, StatType.AttackSpeed), 2 * gem.Def.AttacksPerSecond));

		GameObject manager = new GameObject("game");
		var game = manager.AddComponent<TowerDefence.Manager.GameManager>();
		ddouble before = levels.DamagePerSecond(gem);
		game.Player.GlobalDamageMultiplier = 3;
		T("bonuses in the damage tree count", Near((double)levels.DamagePerSecond(gem), 3 * (double)before));
		World.Kill(manager);
	}

	static void Fusing()
	{
		Fresh();
		GemInstance one = Give("ruby");
		T("one ruby isn't two", Option("carnelian") == null && fusion.Available().Count == 0);
		GemInstance two = Give("ruby", 9), best = Give("ruby", 30);
		FusionOption option = Option("carnelian");
		T("three rubies can fill either place", option != null && option.Slots.Count == 2 && option.Slots.All(s => s.Count == 3));
		T("the least valuable go first", fusion.Preview(option).SequenceEqual(new[] { one, two }));
		T("unless one is picked, which comes first", fusion.Preview(option, best).SequenceEqual(new[] { best, one }));
		one.Locked = true;
		T("a locked gem is neither used nor offered", fusion.Preview(option).SequenceEqual(new[] { two, best }) && Option("carnelian").Slots.All(s => !s.Contains(one)) && fusion.Preview(option, one) == null);
		two.Locked = true;
		T("an option that no longer holds makes nothing", fusion.Preview(option) == null && fusion.Fuse(option) == null && fusion.ResultLevel(option) == 0 && inventory.All.Count == 3);

		// One from the board, one from storage, one from overflow.
		Fresh();
		GemInstance ruby = Give("ruby", 12);
		PutOnBoard(ruby, 4, 5);
		GemInstance sapphire = Give("sapphire", 3);
		for (int i = 0; i < Balance.StartingStorageSlots; i++) Give("topaz");
		GemInstance emerald = Give("emerald");
		bool fromEverywhere = inventory.Overflow.Contains(emerald);
		int fused = 0, changes = 0;
		bool whole = true;
		GameEvents.GemFused += g => fused++;
		inventory.Changed += () => { changes++; whole &= inventory.All.Count == Balance.StartingStorageSlots + 1; };
		bestRound = 0;
		T("tier 3 can't be fused on the first round", Option("opal") == null);
		bestRound = Balance.RoundsPerLap;
		GemInstance opal = fusion.Fuse(Option("opal"), ruby);
		T("ingredients come from board, storage and overflow alike", fromEverywhere && opal != null && !inventory.All.Contains(ruby) && !inventory.All.Contains(sapphire) && !inventory.All.Contains(emerald));
		T("the result takes the picked gem's place on the board", opal.OnBoard && opal.X == 4 && opal.Y == 5 && GemFactory.TowerOf(ruby) == null);
		T("it's one change, announced once", fused == 1 && changes == 1 && whole && inventory.HasDiscovered("opal") && fusion.HasMade("opal") && fusion.Count == 1);
		T("it keeps the best level", opal.Level == 12, $"{opal.Level}");

		Fresh();
		GemInstance a = Give("ruby"), b = Give("emerald");
		PutOnBoard(a, 1, 1);
		GemInstance made = fusion.Fuse(Option("alexandrite"), b);
		T("picked from storage, it lands in storage", !made.OnBoard && inventory.Stored.Contains(made));

		var weaker = new List<string>();
		foreach (GemDef def in GemLibrary.All.Where(g => g.Recipe.Length > 0))
		{
			foreach (string[] recipe in new[] { def.Recipe, def.AltRecipe }.Where(r => r.Length > 0))
			{
				foreach (int level in new[] { 1, 7, 40, 200, 900 })
				{
					Fresh();
					List<GemInstance> parts = recipe.Select((id, i) => Give(id, i == 0 ? level : 1 + level / 2)).ToList();
					FusionOption way = fusion.Available().First(o => o.Result == def && parts.All(p => o.Slots.Any(s => s.Contains(p))));
					int promised = fusion.ResultLevel(way);
					GemInstance result = fusion.Fuse(way);
					if (result.Level != promised || promised < level - Balance.FusionLossMost || parts.Any(p => Balance.GemStrength(p.Def, p.Level) > Balance.GemStrength(result.Def, result.Level))) weaker.Add($"{def.Id} at {level}");
				}
			}
		}
		T("whatever goes in, what comes out is as strong as promised and stronger than any part", weaker.Count == 0, string.Join(", ", weaker.Take(5)));

		Fresh();
		Give("royal_honeycomb"); Give("amberina");
		T("a trophy opens the second way", Option("sunforged_amber") != null && fusion.UsesOf("royal_honeycomb").Single().Id == "sunforged_amber");
		T("uses are listed whether or not they can be made", fusion.UsesOf("ruby").Any(g => g.Id == "pigeon_ruby") && fusion.UsesOf("seraphium").Count == 0);

		// Runes come off what's consumed and go onto the result, as far as it has room.
		Fresh();
		a = Give("ruby"); b = Give("sapphire");
		List<Rune> runes = new() { new Rune { Rarity = 1 }, new Rune { Rarity = 3 } };
		a.Runes.Add(runes[0].Uid); b.Runes.Add(runes[1].Uid);
		GemTD.Game.Runeforge = Stand.For<IRuneforge>(new()
		{
			["get_Runes"] = _ => runes,
			["SocketsOf"] = _ => 1,
			["Socket"] = args => { ((GemInstance)args[0]).Runes.Add(((Rune)args[1]).Uid); return true; },
			["Unsocket"] = args => ((GemInstance)args[0]).Runes.Remove(((Rune)args[1]).Uid),
		});
		made = fusion.Fuse(Option("tanzanite"));
		T("the best rune that fits moves to the result, the rest come back", made.Runes.SequenceEqual(new[] { runes[1].Uid }) && a.Runes.Count == 0 && b.Runes.Count == 0);
	}

	static void Saving()
	{
		Fresh();
		for (int i = 0; i < 15; i++) Give(i % 3 == 0 ? "opal" : "ruby", i + 1);
		inventory.All[2].Locked = true;
		inventory.All[4].OnBoard = true; inventory.All[4].X = 7; inventory.All[4].Y = 3;
		inventory.All[5].Runes.Add("a-rune");
		fusion.Fuse(Option("carnelian"));
		string Picture() => string.Join("|", inventory.All.Select(g => $"{g.Uid},{g.DefId},{g.Level},{g.OnBoard},{g.X},{g.Y},{g.Locked},{string.Join("+", g.Runes)}"));
		string was = Picture(), json = inventory.Save(), made = fusion.Save();
		int found = inventory.DiscoveredCount;
		Fresh();
		inventory.Load(json);
		fusion.Load(made);
		T("everything owned comes back as it was", Picture() == was && inventory.DiscoveredCount == found && fusion.HasMade("carnelian") && fusion.Count == 1);

		string fromLater = json.Replace("\"opal\"", "\"kryptonite\"");
		inventory.Load(fromLater);
		int without = inventory.All.Count;
		inventory.Load(inventory.Save().Replace("kryptonite", "opal"));
		T("a gem this version doesn't know is kept for one that does", without == 9 && inventory.All.Count == 14, $"{without} {inventory.All.Count}");
		inventory.Load(null);
		T("a new game starts with its one gem", inventory.All.Count == 1 && inventory.All[0].DefId == Balance.StarterGem && inventory.DiscoveredCount == 1);
	}

	/// <summary>A player doing whatever comes to mind, a few thousand times over.</summary>
	static void RandomPlay()
	{
		Fresh();
		System.Random dice = new System.Random(5);
		HashSet<string> owned = new();
		int granted = 0, scrapped = 0, fusions = 0, spent = 0;
		bool sound = true;
		void Check()
		{
			int stored = inventory.Stored.Count(), over = inventory.Overflow.Count, board = inventory.OnBoard.Count();
			sound &= stored + over + board == inventory.All.Count && (over == 0 || stored == inventory.StorageSlots);
			sound &= inventory.All.Count == granted + fusions - spent - scrapped && inventory.All.Select(g => g.Uid).Distinct().Count() == inventory.All.Count;
		}
		for (int i = 0; i < 4000; i++)
		{
			GemInstance any = inventory.All.Count == 0 ? null : inventory.All[dice.Next(inventory.All.Count)];
			switch (dice.Next(6))
			{
				case 0: case 1: Give(GemLibrary.All[dice.Next(20)].Id, 1 + dice.Next(9)); granted++; break;
				case 2: if (any != null && inventory.Scrap(any)) scrapped++; break;
				case 3: if (any != null) any.Locked = !any.Locked; break;
				case 4: if (any != null && (any.OnBoard || inventory.OnBoard.Count() < 4)) any.OnBoard = !any.OnBoard; break;
				case 5:
				{
					var options = fusion.Available();
					if (options.Count == 0) break;
					FusionOption option = options[dice.Next(options.Count)];
					List<GemInstance> slot = option.Slots[dice.Next(option.Slots.Count)];
					GemInstance anchor = dice.Next(2) == 0 ? null : slot[dice.Next(slot.Count)];
					var used = fusion.Preview(option, anchor);
					bool lockedUsed = used == null || used.Any(g => g.Locked) || used.Distinct().Count() != used.Count;
					sound &= !lockedUsed;
					if (fusion.Fuse(option, anchor) == null) { sound = false; break; }
					fusions++;
					spent += used.Count;
					break;
				}
			}
			Check();
		}
		T("4,000 random moves lose nothing and double nothing", sound, $"{granted} given, {fusions} fused, {scrapped} scrapped, {inventory.All.Count} left, best tier {inventory.All.Max(g => g.Def.Tier)}");
	}
}
