using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using static BoardFakes;

/// <summary>The places next door: which one is where, what each does, their levels and goals.</summary>
static class BoardPlacesTest
{
	class Purse : IWallet
	{
		readonly Dictionary<CurrencyKind, Util.Maths.ddouble> have = new();
		public Util.Maths.ddouble Get(CurrencyKind kind) => have.TryGetValue(kind, out var had) ? had : 0;
		public bool CanAfford(CurrencyKind kind, Util.Maths.ddouble amount) => Get(kind) >= amount;
		public void Add(CurrencyKind kind, Util.Maths.ddouble amount) => have[kind] = Get(kind) + amount;
		public bool TrySpend(CurrencyKind kind, Util.Maths.ddouble amount) { if (!CanAfford(kind, amount)) return false; have[kind] = Get(kind) - amount; return true; }
		public event Action<CurrencyKind> Changed { add { } remove { } }
	}

	static Places places;

	/// <summary>On the second map of the first biome that has this place, with everything unlocked.</summary>
	static PlaceDef Visit(string id, params string[] gems)
	{
		NewGame(gems);
		Game.Wallet = new Purse();
		Game.Forges[ForgeId.Architect] = new Forge(ForgeId.Architect, ("slots", 10), ("rocks", 8));
		Game.Places = places = new Places();
		Run.Load("{\"BestRound\":4800}");
		TheBoard.EnterStage(Array.IndexOf(PlaceTable.ByZone, id) * Balance.StagesPerZone + 10);
		places.Attach(TheBoard);
		return PlaceTable.Get(id);
	}

	static Vector3 Inside => TheBoard.TileToWorld(Tiles(TileType.Floor).First(TheBoard.Marks.InPlace));
	static Vector3 Outside => TheBoard.TileToWorld(Tiles(TileType.Floor).First(t => !TheBoard.Marks.InPlace(t)));
	static double Dust => (double)Game.Wallet.Get(CurrencyKind.Dust);
	static double Prisms => (double)Game.Wallet.Get(CurrencyKind.Prism);
	static void Fall(EnemyDef who, int count, bool inside = true) { for (int i = 0; i < count; i++) GameEvents.RaiseEnemyKilled(who, inside ? Inside : Outside); }

	static int Main()
	{
		T("every biome has a place, and every place a biome", PlaceTable.ByZone.Length == 12 && PlaceTable.ByZone.All(id => PlaceTable.Get(id) != null) && PlaceTable.All.All(p => PlaceTable.ByZone.Contains(p.Id)));
		T("each is met later than the one before", PlaceTable.All.Zip(PlaceTable.All.Skip(1), (a, b) => a.FromRound < b.FromRound).All(x => x), string.Join(" ", PlaceTable.All.Select(p => p.FromRound)));
		T("and each has its own three goals", PlaceTable.All.SelectMany(p => p.Goals).Select(g => g.Id).Distinct().Count() == 15);

		PlaceDef garden = Visit(PlaceTable.Garden, "ruby");
		T("it knows where it is", places.Here == garden && Visit(PlaceTable.Market).Id == places.Here.Id);

		Visit(PlaceTable.Market);
		Fall(Walker, 100, inside: false);
		T("nothing happens for those who fall elsewhere", Dust == 0 && places.Fallen(places.Here) == 0);
		Fall(Walker, 100);
		T("the market leaves Dust", Dust > 2 && places.Fallen(places.Here) == 100, Dust.ToString("0.0"));
		Fall(Brute, 9);
		T("nine big spenders aren't ten", !places.IsDone(places.Here, places.Here.Goals[0]) && places.Progress(places.Here, places.Here.Goals[0]) == 9);
		int gems = Bag.Gems.Count;
		Fall(Brute, 1);
		T("the tenth pays a gem", places.IsDone(places.Here, places.Here.Goals[0]) && Bag.Gems.Count == gems + 1);
		Fall(Brute, 30);
		T("once", Bag.Gems.Count == gems + 1);

		PlaceDef hothouse = Visit(PlaceTable.Hothouse, "ruby", "topaz", "emerald", "sapphire", "amethyst");
		Vector2Int[] beds = Tiles(TileType.Buildable).Where(TheBoard.Marks.InPlace).ToArray();
		TheBoard.Place(Bag.Gems[0], Tiles(TileType.Buildable).First(t => !TheBoard.Marks.InPlace(t)));
		double Stat(GemInstance gem, StatType stat) => (double)GemFactory.TowerOf(gem).GetStat(stat);
		double plain = Stat(Bag.Gems[0], StatType.Attack);
		TheBoard.Place(Bag.Gems[0], beds[0]);
		T("a gem moved into the hothouse hits harder at once", Math.Abs(Stat(Bag.Gems[0], StatType.Attack) / plain - 1 - Balance.HothouseAttack) < 1e-6, $"{Stat(Bag.Gems[0], StatType.Attack) / plain}");
		for (int i = 1; i < 5; i++) TheBoard.Place(Bag.Gems[i], beds[i]);
		T("five beds taken", places.IsDone(hothouse, hothouse.Goals[0]));
		TheBoard.Place(Bag.Gems[0], Tiles(TileType.Buildable).First(t => !TheBoard.Marks.InPlace(t)));
		T("and moved out again it doesn't", Math.Abs(Stat(Bag.Gems[0], StatType.Attack) / plain - 1) < 1e-6);
		int levels = 0;
		places.Levelled += _ => levels++;
		Fall(Walker, (int)Places.Needs(0));
		T("its first level, and every gem anywhere is stronger", levels == 1 && places.Level(hothouse) == 1 && Math.Abs(Stat(Bag.Gems[0], StatType.Attack) / plain - 1 - Balance.HothouseGift) < 1e-6);
		TheBoard.EnterStage(0);
		T("also where it isn't next door", places.Here == null && Math.Abs(Stat(Bag.Gems[0], StatType.Attack) / plain - 1 - Balance.HothouseGift) < 1e-6);

		Visit(PlaceTable.Observatory, "ruby");
		TheBoard.Place(Bag.Gems[0], Tiles(TileType.Buildable).First(t => !TheBoard.Marks.InPlace(t)));
		double near = Stat(Bag.Gems[0], StatType.Range);
		TheBoard.Place(Bag.Gems[0], Tiles(TileType.Buildable).First(TheBoard.Marks.InPlace));
		T("a gem at the observatory sees further", Stat(Bag.Gems[0], StatType.Range) > near * 1.25, $"{near} to {Stat(Bag.Gems[0], StatType.Range)}");
		Fall(Walker, 40); Fall(Bird, 29);
		T("only flyers are shooting stars", !places.IsDone(places.Here, places.Here.Goals[0]));
		Fall(Bird, 1);
		T("thirty of them", places.IsDone(places.Here, places.Here.Goals[0]));

		PlaceDef clockworks = Visit(PlaceTable.Clockworks);
		T("the clockworks count three times", Places.CountsFor(Inside) == Balance.ClockworkCount && Places.CountsFor(Outside) == 1);
		int g = Run.GlobalRound;
		GameEvents.RaiseRoundStarted(100); Fall(Walker, 200);
		GameEvents.RaiseRoundStarted(120); Fall(Walker, 200);
		T("two stages' worth don't add up", !places.IsDone(clockworks, clockworks.Goals[0]));
		GameEvents.RaiseRoundStarted(121); Fall(Walker, 100);
		T("one stage's do", places.IsDone(clockworks, clockworks.Goals[0]));

		garden = Visit(PlaceTable.Garden);
		void Round(int number, bool leak) { GameEvents.RaiseRoundStarted(number); Fall(Walker, 1); if (leak) GameEvents.RaiseGatePassed(Walker); GameEvents.RaiseRoundCleared(number); }
		for (int i = 0; i < 9; i++) Round(300 + i, false);
		Round(309, true);
		T("one through the gate and the count starts over", places.Progress(garden, garden.Goals[1]) == 0);
		for (int i = 0; i < 10; i++) Round(310 + i, false);
		T("ten rounds shut pay Prisms", places.IsDone(garden, garden.Goals[1]) && Prisms == 2);
		GameEvents.RaiseRoundCleared(500);
		Visit(PlaceTable.Market);
		for (int i = 0; i < 10; i++) { GameEvents.RaiseRoundStarted(700 + i); GameEvents.RaiseRoundCleared(700 + i); }
		T("a round nobody came by in doesn't count", places.Progress(places.Here, places.Here.Goals[1]) == 0);
		garden = Visit(PlaceTable.Garden, "ruby", "topaz", "emerald", "sapphire");
		foreach (GemInstance gem in Bag.Gems) if (!gem.OnBoard) TheBoard.Place(gem, Tiles(TileType.Buildable).First(t => !TheBoard.Marks.InPlace(t) && TheBoard.GemAt(t) == null));
		foreach (GemInstance gem in Bag.Gems.Where(g => TheBoard.Marks.InPlace(g.Tile)).ToList()) TheBoard.Place(gem, Tiles(TileType.Buildable).First(t => !TheBoard.Marks.InPlace(t) && TheBoard.GemAt(t) == null));
		bool empty = TheBoard.NextDoorEmpty;
		int gap = TheBoard.SkyGap;
		GemInstance sent = TheBoard.MindNextDoor();
		T("with nobody there, one gem is sent, and the flyers' road keeps its own", empty && sent != null && TheBoard.Marks.InPlace(sent.Tile) && !TheBoard.NextDoorEmpty && TheBoard.SkyGap <= gap && TheBoard.MindNextDoor() == null);
		foreach (Vector2Int tile in Tiles(TileType.Floor).Where(TheBoard.Marks.InPlace)) if (TheBoard.Rocks.Count < 4) TheBoard.PlaceRock(tile);
		T("a rock garden", places.IsDone(garden, garden.Goals[0]), TheBoard.Rocks.Count.ToString());

		string save = places.Save();
		Fall(Walker, 77);
		string later = places.Save();
		Places loaded = new();
		loaded.Load(later);
		T("a save keeps it all", loaded.Save() == later && loaded.IsDone(garden, garden.Goals[0]) && loaded.Fallen(garden) == 77);
		loaded.Load(null);
		T("and a new game has none of it", loaded.Fallen(garden) == 0 && !loaded.IsDone(garden, garden.Goals[0]));

		// Someone walking the whole way, through a real gate.
		Visit(PlaceTable.Clockworks);
		int came = 0;
		GameEvents.GatePassed += _ => came++;
		Run.GoToStage(4 * Balance.StagesPerZone + 10);
		Run.Farming = true;
		Run.StartRun();
		for (int i = 0; i < 4000 && came == 0; i++) World.Frame();
		T("whoever comes through the gate is noticed", came > 0);
		return Bad;
	}
}
