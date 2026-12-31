// Players who know the game: they go straight to the systems, so hours pass in seconds. The interface is
// still there, listening, and gets redrawn like on a real screen.
using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Map;
using UnityEngine;
using Util.Maths;

/// <summary>Sensible and busy: spends what comes in, keeps the best gems on the board, takes every reward. Habits turn it into other people.</summary>
class Regular
{
	/// <summary>Fuses whatever is offered, sensible or not.</summary>
	public bool FusesAnything;
	/// <summary>Freezes, moves, swaps, stores and lays rocks all the time, without much of a plan.</summary>
	public bool Fidgets;
	/// <summary>Never fuses or scraps: everything piles up.</summary>
	public bool Hoards;
	/// <summary>Only ever farms.</summary>
	public bool Farms;
	/// <summary>Farms for a while when a stage has beaten them this often. 0 for never.</summary>
	public int FarmsAfter = 3;
	public int Speed = 3;
	public double Every = 5;
	public System.Random Dice = new(7);

	public int Defeats, Fusions, Moves, Claims, Errands;
	int inARow;
	double farmUntil;
	readonly HashSet<object> heard = new();

	void Listen()
	{
		if (!heard.Add(Game.Run)) return; // again after a restart
		GameEvents.Defeated += () => { Defeats++; inARow++; };
		GameEvents.StageCleared += _ => { if (!Game.Run.Farming) inARow = 0; };
		GameEvents.GemFused += _ => Fusions++;
	}

	public void Play(double seconds)
	{
		Listen();
		double look = 0;
		for (double end = global::Play.Played + seconds; global::Play.Played < end;)
		{
			Turn();
			global::Play.Pass(Every);
			if ((look += Every) < 15) continue;
			look = 0;
			global::Play.Look();
		}
	}

	/// <summary>One look at the game and everything they'd do about it.</summary>
	public void Turn()
	{
		Listen();
		if (Game.Run.Phase == RunPhase.Idle) { Game.Board.GetType(); ((Board)Game.Board).FillIfEmpty(); Game.Run.StartRun(); }
		if (global::Play.App.Cards.Showing && !Tidy()) return;
		Game.Run.Speed = Math.Min(Speed, Game.Run.MaxSpeed);
		Take();
		if (Farms) { if (!Game.Run.Farming && Game.Run.BestRound >= Balance.RoundsPerStage) Game.Run.Farming = true; }
		else if (Game.Run.Farming) { if (global::Play.Played > farmUntil) { Game.Run.Farming = false; inARow = 0; } }
		else if (FarmsAfter > 0 && inARow >= FarmsAfter && Game.Run.BestRound >= Balance.RoundsPerStage) { Game.Run.Farming = true; farmUntil = global::Play.Played + 900; }
		if (!Hoards) Fuse();
		Arrange();
		Spend();
		if (!Hoards) Scrap();
		if (Fidgets) Fidget();
	}

	/// <summary>Taps whatever card is up away, by its own button.</summary>
	bool Tidy()
	{
		var card = global::Play.App.Cards.Layer;
		string name = global::Play.App.Cards.Name;
		if (global::Play.Tap("Too few gems reach the flyers", card)) return true;
		if (global::Play.Tap("Collect", card) || global::Play.Tap("Take it", card) || global::Play.Tap("Decide later", card) || global::Play.Tap("Try again", card)) return true;
		var go = global::Play.Buttons(card).FirstOrDefault(b => b.ClassListContains("btn--go"));
		if (go != null) { global::Play.Tap(go); return true; }
		global::Play.Fault($"no way out of the '{name}' card");
		return global::Play.App.Cards.Dismiss();
	}

	void Take()
	{
		if (Game.Offline.Pending != null) Game.Offline.Collect();
		if (Game.Daily.IsReady) Game.Daily.Claim();
		foreach (Goal goal in Game.Quests.Daily.Concat(Game.Quests.Weekly).Concat(Game.Achievements.All).Where(g => g.IsDone && !g.Claimed).ToList())
			if (Game.Quests.Claim(goal) || Game.Achievements.Claim(goal)) Claims++;
		for (int i = 0; i < 40 && Game.Quests.Journey is { IsDone: true } step; i++) Game.Quests.Claim(step);
		foreach (Errand errand in Game.Errands.Away.Where(Game.Errands.IsBack).ToList()) if (Game.Errands.Collect(errand) != null) Errands++;
		while (Game.Errands.IsOpen && Game.Errands.Away.Count < Game.Errands.Slots && Game.Errands.Offers.OrderByDescending(o => o.Def.Hours > 20 ? 0 : o.Def.Hours).FirstOrDefault() is Errand next)
			if (!Game.Errands.Send(next, Game.Errands.Best(next))) break;
		while (Game.Mulligan.PendingPicks > 0)
		{
			int best = Enumerable.Range(0, Game.Mulligan.Choices.Count).OrderByDescending(i => Game.Mulligan.Choices[i].Tier).ThenBy(i => Game.Inventory.HasDiscovered(Game.Mulligan.Choices[i].Id)).First();
			if (Game.Mulligan.Pick(best) == null) { global::Play.Fault("a pick that can't be taken"); break; }
		}
	}

	static double Worth(GemInstance gem) => gem.Def.Shape == AttackShape.Support ? 0.5 : Big.Log(Game.Levels.DamagePerSecond(gem) + 1);

	void Fuse()
	{
		for (int i = 0; i < 10; i++)
		{
			FusionOption option = Game.Fusion.Available().OrderBy(o => Game.Inventory.HasDiscovered(o.Result.Id)).ThenByDescending(o => o.Result.Tier)
				.FirstOrDefault(o => FusesAnything || Game.Inventory.All.Count > Game.Inventory.BoardSlots + 2 || !Game.Inventory.HasDiscovered(o.Result.Id));
			if (option == null) return;
			List<GemInstance> onBoard = option.Slots.SelectMany(s => s).Where(g => g.OnBoard).Distinct().ToList();
			GemInstance anchor = onBoard.Count > 0 && Dice.Next(3) > 0 ? onBoard[Dice.Next(onBoard.Count)] : null;
			List<GemInstance> spent = Game.Fusion.Preview(option, anchor);
			int level = Game.Fusion.ResultLevel(option, anchor), had = Game.Inventory.All.Count, runes = Game.Runeforge.Runes.Count;
			GemInstance made = Game.Fusion.Fuse(option, anchor);
			if (made == null) { global::Play.Fault("a fusion on offer that can't be made"); return; }
			if (made.Level != level || Game.Inventory.All.Count != had - spent.Count + 1 || spent.Any(g => Game.Inventory.All.Contains(g))) global::Play.Fault("a fusion isn't what its preview said");
			if (anchor != null && (!made.OnBoard || made.Tile != anchor.Tile)) global::Play.Fault("a fused gem isn't where its anchor stood");
			if (Game.Runeforge.Runes.Count != runes) global::Play.Fault("a fusion lost a rune");
		}
	}

	void Arrange()
	{
		IInventory bag = Game.Inventory;
		if (bag.OnBoard.Count() < bag.BoardSlots) ((Board)Game.Board).AutoFill();
		GemInstance weakest = bag.OnBoard.OrderBy(Worth).FirstOrDefault(), best = bag.Stored.Concat(bag.Overflow).OrderByDescending(Worth).FirstOrDefault();
		if (!Hoards && Game.Board.NextDoorEmpty) Game.Board.MindNextDoor();
		if (weakest != null && best != null && Worth(best) > Worth(weakest) + 0.05) Game.Board.Place(best, weakest.Tile);
	}

	/// <summary>Buys anything that costs less than a small part of the purse, cheapest first.</summary>
	public void Spend(double part = 0.15)
	{
		for (int round = 0; round < 60; round++)
		{
			ddouble gold = Game.Wallet.Get(CurrencyKind.Gold), dust = Game.Wallet.Get(CurrencyKind.Dust);
			bool bought = false;
			foreach (GemInstance gem in Game.Inventory.OnBoard.ToList())
			{
				if (gem.Level < Game.Levels.MaxLevel(gem) && Game.Levels.Cost(gem) <= gold * part)
				{
					int n = Math.Max(1, Game.Levels.Affordable(gem) / 3);
					bought |= Game.Levels.LevelUp(gem, n);
				}
			}
			foreach (IForge forge in Game.Forges.Values.ToList())
			{
				foreach (ForgeNode node in forge.Nodes.ToList())
				{
					if (node.IsMaxed || !forge.IsUnlocked(node)) continue;
					ddouble cost = forge.Cost(node), have = Game.Wallet.Get(node.Currency);
					if (node.Currency == CurrencyKind.Prism ? node.Id != "slots" && node.Id != "storage" && cost > have * 0.4 : cost > have * (node.Currency is CurrencyKind.Valor or CurrencyKind.Essence or CurrencyKind.Light ? 1 : part)) continue;
					if (forge is IResearchLab lab) { if (lab.Running.Count < lab.QueueSlots) bought |= lab.Start(node); continue; }
					int can = forge.Affordable(node);
					if (can <= 0) continue;
					if (!forge.Buy(node, node.Currency is CurrencyKind.Prism or CurrencyKind.Valor or CurrencyKind.Essence or CurrencyKind.Light ? 1 : Math.Max(1, can / 3))) global::Play.Fault($"{node.Id} is affordable and can't be bought");
					bought = true;
				}
			}
			if (!bought) break;
		}
		Refit();
		Late();
		IRuneforge smith = Game.Runeforge;
		if (smith.Runes.Count < smith.RuneCapacity && smith.CraftCost <= Game.Wallet.Get(CurrencyKind.Dust) * 0.3) smith.Craft();
		foreach (Rune rune in smith.Runes.Where(r => smith.WornBy(r) == null).OrderByDescending(r => r.Rarity).Take(3).ToList())
		{
			GemInstance gem = Game.Inventory.OnBoard.FirstOrDefault(g => g.Runes.Count < smith.SocketsOf(g));
			if (gem == null) break;
			if (!smith.Socket(gem, rune)) global::Play.Fault("a free socket that won't take a free rune");
		}
		if (smith.Runes.Count > smith.RuneCapacity - 3) foreach (Rune rune in smith.Runes.Where(r => smith.WornBy(r) == null).OrderBy(r => r.Rarity).Take(3).ToList()) smith.Melt(rune);
	}

	/// <summary>Whom they believe in, which stars they follow, and what they melt. Nobody here ever starts over by themselves.</summary>
	void Late()
	{
		if (Game.Champion is { IsOpen: true } hall)
		{
			GemInstance best = Game.Inventory.OnBoard.Where(g => g.Def.Shape != AttackShape.Support).OrderByDescending(Worth).FirstOrDefault();
			if (best != null && (hall.Gem is not { OnBoard: true } || Worth(best) > Worth(hall.Gem) + 0.5)) hall.Name(best);
		}
		if (Game.StarChart is { IsOpen: true } chart)
		{
			var sky = chart.Sky.GroupBy(c => c.Element).ToDictionary(g => g.Key, g => Game.Inventory.OnBoard.Where(o => o.Def.Element == g.Key || o.Def.Secondary == g.Key).Sum(Worth) * Math.Sqrt(chart.Worth(g.Key) / (chart.Followed.Contains(g.Key) ? 2 : 1)));
			var want = sky.OrderByDescending(p => p.Value).Take(chart.Signs).Select(p => p.Key).ToList();
			if (chart.Followed.Count < chart.Signs || global::Play.Total - followed > 7200) { followed = global::Play.Total; foreach (var element in want) chart.Follow(element); }
		}
		if (Game.Crucible is { IsOpen: true } pot && !Hoards)
			foreach (GemInstance gem in Game.Inventory.Stored.Where(g => pot.WhyNotMelt(g) == null).OrderBy(Worth).Take(Math.Max(0, Game.Inventory.Stored.Count() - 12)).ToList())
				if (!pot.Melt(gem)) global::Play.Fault("a gem that should melt and doesn't");
	}

	double refitted, followed;
	/// <summary>Puts in whichever part does the most just now, and looks again every quarter of an hour.</summary>
	void Refit()
	{
		if (Game.Works == null) return;
		bool again = global::Play.Total - refitted > 900;
		if (again) refitted = global::Play.Total;
		foreach (Machine machine in Game.Works.Machines.Where(m => m.IsOpen && (again || m.Fitted == null)))
		{
			double Worth(Fitting fitting) => fitting == null ? 0 : Game.Works.Worth(fitting) is var worth && double.IsNaN(worth) ? 1 : worth;
			Fitting best = Fittings.For(machine.Id).OrderByDescending(Worth).First();
			if (Worth(best) > Worth(machine.Fitted) * 1.15) Game.Works.Fit(best);
		}
	}

	void Scrap()
	{
		IInventory bag = Game.Inventory;
		while (bag.Stored.Count() > bag.StorageSlots - 2)
		{
			GemInstance least = bag.Stored.OrderBy(g => g.Def.Tier).ThenBy(g => g.Level).First();
			int before = bag.All.Count;
			if (!bag.Scrap(least)) { global::Play.Fault("a stored gem that can't be scrapped"); return; }
			if (bag.All.Count != before - 1) global::Play.Fault("scrapping took more than one gem");
		}
	}

	/// <summary>Everything one can do to a board, mostly while it's frozen, in no particular order.</summary>
	void Fidget()
	{
		IBoard board = Game.Board;
		bool freeze = Dice.Next(4) > 0;
		if (freeze) Game.Run.Frozen = true;
		List<Vector2Int> plots = board.Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position).ToList(), floor = board.Map.AllTiles().Where(t => t.Type == TileType.Floor || t.Type == TileType.Rock).Select(t => t.Position).ToList();
		for (int i = Dice.Next(1, 7); i > 0; i--)
		{
			List<GemInstance> gems = Game.Inventory.All.ToList();
			GemInstance gem = gems[Dice.Next(gems.Count)];
			switch (Dice.Next(6))
			{
				case 0: case 1: case 2:
				{
					Vector2Int to = plots[Dice.Next(plots.Count)];
					string why = board.WhyNotPlace(gem, to);
					if (board.Place(gem, to) != (why == null)) global::Play.Fault("placing and its reason disagree");
					Moves++;
					break;
				}
				case 3:
				{
					string why = board.WhyNotStore(gem);
					if (board.Store(gem) != (why == null)) global::Play.Fault("storing and its reason disagree");
					break;
				}
				default:
				{
					Vector2Int at = floor[Dice.Next(floor.Count)];
					if (board.HasRock(at)) { if (!board.RemoveRock(at)) global::Play.Fault("a rock that won't lift"); break; }
					bool shown = board.RoutesWithRock(at) != null;
					string why = board.WhyNotRock(at);
					if (shown != (why == null) || board.PlaceRock(at) != (why == null)) global::Play.Fault("a rock, its preview and its reason disagree");
					break;
				}
			}
			if (!freeze) global::Play.Pass(0.1);
		}
		global::Play.Look();
		if (freeze) { global::Play.Pass(0.2); Game.Run.Frozen = false; }
	}
}

static class Deep
{
	/// <summary>Someone who has got this far, with the gems, money and upgrades that go with it. They still have to spend it (Regular.Spend).</summary>
	public static void Place(int round, int slots = 0, double rich = 1)
	{
		Board board = global::Play.Ground;
		RunLoop run = (RunLoop)Game.Run;
		foreach (GemInstance gem in Game.Inventory.OnBoard.ToList()) board.Store(gem);
		run.Load($"{{\"Stage\":{round / Balance.RoundsPerStage},\"Round\":{round % Balance.RoundsPerStage},\"BestRound\":{round},\"Core\":1,\"Speed\":1}}");
		((ISaveable)Game.Mulligan).Load($"{{\"StagesPaid\":{round / Balance.RoundsPerStage},\"RepeatsSince\":{(global::Play.Now.Ticks)}}}");

		int most = slots > 0 ? slots : Math.Clamp(4 + round / 65, 4, 20);
		int tier = Balance.GiftTier(round);
		List<GemDef> fitting = GemLibrary.All.Where(d => d.Tier <= tier && d.Tier >= tier - 1).ToList();
		System.Random dice = new(round);
		int level = Math.Max(1, (int)(round * 0.42));
		Forge(ForgeId.Architect, ("slots", most - 4), ("storage", Math.Min(12, round / 80)), ("rocks", Math.Min(12, round / 90)));
		for (int i = 0; i < most + 6; i++) Game.Inventory.Grant(fitting[dice.Next(fitting.Count)].Id, GrantReason.Other, level);
		foreach (GemDef def in GemLibrary.All.Where(d => d.Tier < tier).Take(round / 10)) if (!Game.Inventory.HasDiscovered(def.Id)) Game.Inventory.Scrap(Game.Inventory.Grant(def.Id, GrantReason.Other));

		// Everything earned so far would have gone into the forges. Gold grows so fast that the last two hundred rounds are nearly all of it.
		ddouble gold = 0;
		double dust = 0;
		for (int g = Math.Max(0, round - 200); g < round; g++) gold += WaveComposer.TotalGold(g) * 2.5;
		for (int g = 0; g < round; g++) dust += (double)Balance.DustPerRound(g) * 2;
		Game.Wallet.Add(CurrencyKind.Gold, gold * rich);
		Game.Wallet.Add(CurrencyKind.Dust, dust * rich);
		board.AutoFill();
	}

	/// <summary>Sets node levels outright, as a save would.</summary>
	public static void Forge(ForgeId id, params (string id, int level)[] levels)
	{
		string nodes = string.Join(",", levels.Where(l => l.level > 0).Select(l => $"{{\"Id\":\"{l.id}\",\"Level\":{l.level}}}"));
		((ISaveable)Game.Forges[id]).Load($"{{\"Nodes\":[{nodes}]}}");
	}
}
