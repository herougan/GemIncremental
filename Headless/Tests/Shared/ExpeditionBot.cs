// Someone who plays an expedition with sense but no foresight: takes the better gem, fuses, spends all gold on
// levels, rests when hurt. Shared by the rules test and the balance test.
using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Manager;
using TowerDefence.Map;
using UnityEngine;
using Util.Maths;

class ExpeditionBot
{
	public System.Random Dice = new(5);
	/// <summary>Picks, fuses and levels at random, for comparison.</summary>
	public bool Careless;
	/// <summary>Steps the simulation; the balance test skips the interface.</summary>
	public Action<double> Pass = s => Play.Pass(s);
	/// <summary>Called between decisions.</summary>
	public Action Look = () => { };
	/// <summary>Simulated seconds of fighting, for how long a run takes.</summary>
	public double Fought;
	/// <summary>What the Core lost in each fight, by room kind.</summary>
	public readonly List<(int depth, RoomKind room, double lost, double seconds, string what)> Fights = new();

	static Expedition E => Game.Expedition;

	public void PlayRun(int mostTurns = 400)
	{
		for (int i = 0; i < mostTurns && E.Step != ExpeditionStep.Over; i++) { Turn(); Look(); }
	}

	public void Turn()
	{
		Pick();
		switch (E.Step)
		{
			case ExpeditionStep.Route:
				Improve();
				List<int> lanes = E.Route.Onward(E.Row, E.Lane).ToList();
				int lane = Careless ? lanes[Dice.Next(lanes.Count)] : lanes.OrderByDescending(l => Appeal(E.Route[E.Row + 1, l]) + Dice.NextDouble() * 0.1).First();
				if (!E.Enter(lane)) Play.Fault($"can't enter lane {lane}: {E.WhyNotEnter(lane)}");
				break;
			case ExpeditionStep.Fight: Fight(); break;
			case ExpeditionStep.Shop: Shop(); break;
			case ExpeditionStep.Camp:
				if (E.CoreHealth < E.CoreMaxHealth * 0.7) E.Rest(); else if (E.Act == 0 || Careless) E.Train(); else E.Cut();
				break;
			case ExpeditionStep.Curio:
				for (int i = 0; i < E.Curio.Choices.Length; i++) if (E.Choose(Careless ? E.Curio.Choices.Length - 1 - i : i)) break;
				if (E.Outcome == "") Play.Fault($"no way past {E.Curio.Name}");
				if (E.Step == ExpeditionStep.Curio && !E.Leave()) Play.Fault("can't leave a curio");
				break;
		}
	}

	static double Appeal(RoomKind room)
	{
		double hurt = 1 - E.CoreHealth / E.CoreMaxHealth;
		return room switch
		{
			RoomKind.Elite => hurt < 0.35 ? 1.6 : 0.2,
			RoomKind.Shop => (double)Game.Wallet.Get(CurrencyKind.Dust) > 28 ? 2 : 0.3,
			RoomKind.Curio => 1.2,
			_ => 1,
		};
	}

	public void Pick()
	{
		while (E.HasPick)
		{
			if (E.RelicOffer.Count > 0)
			{
				string best = Careless ? E.RelicOffer[Dice.Next(E.RelicOffer.Count)] : E.RelicOffer.OrderByDescending(RelicWorth).First();
				if (!E.TakeRelic(best)) { Play.Fault("a relic that can't be taken"); return; }
			}
			else if (E.CutOffer.Count > 0)
			{
				GemInstance star = Careless ? Game.Inventory.All[Dice.Next(Game.Inventory.All.Count)] : Game.Inventory.OnBoard.OrderByDescending(Worth).FirstOrDefault() ?? Game.Inventory.All.FirstOrDefault();
				string cut = Careless ? E.CutOffer[Dice.Next(E.CutOffer.Count)] : E.CutOffer.OrderByDescending(id => CutLibrary.Get(id).Effects.Sum(f => f.Value * (f.Per?.Invoke(star) ?? 1))).First();
				if (!(star == null ? E.SkipCut() : E.TakeCut(cut, star))) { Play.Fault("a cut that can't be taken"); return; }
			}
			else
			{
				List<GemDef> choices = E.Picks.Choices.ToList();
				if (choices.Count == 0) { Play.Fault("a pick with nothing in it"); return; }
				int at = Careless ? Dice.Next(choices.Count) : Enumerable.Range(0, choices.Count).OrderByDescending(i => GemWorth(choices[i])).First();
				if (E.Picks.Pick(at) == null) { Play.Fault("a gem that can't be taken"); return; }
			}
		}
	}

	static double RelicWorth(string id)
	{
		RelicDef relic = RelicLibrary.Get(id);
		double worth = relic.Rarity == RelicRarity.Common ? 1 : 1.6;
		foreach (RelicEffect effect in relic.Effects)
		{
			if (effect.Stat != null) worth += effect.Value * (effect.Per == null ? 1 : Game.Inventory.OnBoard.Select(g => effect.Per(g)).DefaultIfEmpty(0).Average());
			else if (effect.Knob == Knob.Slots) worth += effect.Value * 0.3;
		}
		return worth;
	}

	/// <summary>Tier first; then whether something can be made with it.</summary>
	static double GemWorth(GemDef def)
	{
		if (def.Shape == AttackShape.Support) return def.Tier - 0.8;
		int partners = GemLibrary.All.Count(r => r.Recipe.Contains(def.Id) && r.Recipe.Any(id => id != def.Id && Game.Inventory.All.Any(g => g.DefId == id)));
		bool twin = Game.Inventory.All.Any(g => g.DefId == def.Id);
		return def.Tier + Math.Min(0.6, partners * 0.2) + (twin ? 0.3 : 0);
	}

	static double Worth(GemInstance gem) => gem.Def.Shape == AttackShape.Support ? 0.5 : Big.Log(Game.Levels.DamagePerSecond(gem) + 1);

	/// <summary>Everything one does to a board between fights.</summary>
	public void Prepare() => Improve();

	void Improve()
	{
		for (int i = 0; i < 10; i++)
		{
			FusionOption option = Game.Fusion.Available().OrderByDescending(o => o.Result.Tier).FirstOrDefault(o => o.Result.Shape != AttackShape.Support && (Game.Inventory.All.Count > Game.Inventory.BoardSlots - 1 || o.Result.Tier > 2));
			if (option == null || Game.Fusion.Fuse(option) == null) break;
		}
		IInventory bag = Game.Inventory;
		Board board = (Board)Game.Board;
		if (!Careless) LayRocks(board);
		for (int i = 0; i < 12; i++)
		{
			if (bag.OnBoard.Count() < bag.BoardSlots) board.AutoFill();
			GemInstance weakest = bag.OnBoard.OrderBy(Worth).FirstOrDefault(), best = bag.Stored.Concat(bag.Overflow).OrderByDescending(Worth).FirstOrDefault();
			if (weakest == null || best == null || Worth(best) <= Worth(weakest) + 0.02 || !board.Place(best, weakest.Tile)) break;
		}
		while (true)
		{
			List<GemInstance> can = bag.OnBoard.Where(g => g.Def.Shape != AttackShape.Support && Game.Levels.Affordable(g) > 0).ToList();
			if (can.Count == 0) break;
			// Damage gained per gold.
			GemInstance next = Careless ? can[Dice.Next(can.Count)] : can.OrderByDescending(g => ddouble.Ratio(Game.Levels.DamagePerSecond(g), Game.Levels.Cost(g))).First();
			Game.Levels.LevelUp(next);
		}
		while (bag.Stored.Count() + bag.Overflow.Count > bag.StorageSlots - 2)
		{
			if (!bag.Scrap(bag.Stored.OrderBy(g => g.Def.Tier).ThenBy(g => g.Level).First())) break;
		}
	}

	/// <summary>Wherever a rock makes the way longest, while there are rocks and no enemies.</summary>
	static void LayRocks(Board board)
	{
		if (E.Phase == RunPhase.Fighting) return;
		while (board.RocksPlaced < board.RockLimit)
		{
			int now = board.Routes.Sum(r => r.Count), most = now;
			Vector2Int at = default;
			foreach (Vector2Int tile in board.Routes.SelectMany(r => r).Distinct().ToList())
			{
				int longer = board.RoutesWithRock(tile)?.Sum(r => r.Count) ?? 0;
				if (longer > most) (most, at) = (longer, tile);
			}
			if (most == now || !board.PlaceRock(at)) return;
		}
	}

	void Fight()
	{
		Improve();
		double before = E.CoreHealth, began = Fought;
		int depth = E.Depth;
		RoomKind room = E.Room;
		string what = string.Join(", ", E.Coming.SelectMany(w => w).Select(g => $"{g.Count} {g.Enemy.Id}"));
		E.StartRun();
		for (int i = 0; i < 2000 && E.Phase == RunPhase.Fighting; i++)
		{
			Pass(1);
			Fought++;
			if (i % 5 == 0) Improve();
			// One a wave at the most, once the field is full; a careless one forgets they're there.
			if (!Careless && E.Flasks.Count > 0 && i % 6 == 5 && EnemyField.Count >= 5 && (E.Room != RoomKind.Fight || E.Flasks.Count >= E.FlaskSlots || E.Notes.Leaked))
			{
				for (int f = 0; f < E.Flasks.Count; f++) if (E.UseFlask(f)) break;
			}
		}
		if (E.Phase == RunPhase.Fighting) Play.Fault("a fight that never ends");
		Fights.Add((depth, room, E.Step == ExpeditionStep.Over && !E.Won ? before : before - E.CoreHealth, Fought - began, what));
	}

	void Shop()
	{
		if (E.CoreHealth < E.CoreMaxHealth * 0.5) while (E.CoreHealth < E.CoreMaxHealth * 0.8 && E.BuyHealing()) { }
		foreach (ShopItem item in E.Shop.OrderByDescending(i => i.Relic != "" ? 3 : i.Flask != "" ? 1.4 : GemWorth(GemLibrary.Get(i.Gem))).ToList()) E.Buy(item);
		if (!E.Leave()) Play.Fault("can't leave the shop");
	}
}
