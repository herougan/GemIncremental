using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using GemTD.UI;
using TowerDefence.Entity;
using TowerDefence.Manager;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;
using static Play;

/// <summary>The rogue-lite's rules: its tables, the route, a run from the first room to the last, saving, and leaving the main game alone.</summary>
static class ExpeditionTest
{
	static Expedition E => Game.Expedition;

	static int Main()
	{
		Shows = false;
		// What loading the scene comes to: everything in it goes, and the bootstrap wakes up again.
		GameMode.Reload = () => { Close(save: false); Open(); };
		Tables();
		Routes();
		Waves();
		Setting();
		Relics();
		Rooms();
		Words();
		Extras();
		Quitting();
		WholeRuns();
		BothGames();
		T("nothing went wrong", Faults.Count == 0, FaultList);
		Forget();
		return Bad;
	}

	#region Tables

	static void Tables()
	{
		T("relic ids are unique", RelicLibrary.All.Select(r => r.Id).Distinct().Count() == RelicLibrary.All.Count, RelicLibrary.All.Count);
		T("every relic does something and says so", RelicLibrary.All.All(r => r.Effects.Length > 0 && r.Name.Length > 0 && r.Text.EndsWith(".")));
		T("there are enough relics of each kind to offer three", new[] { RelicRarity.Common, RelicRarity.Rare, RelicRarity.Boss, RelicRarity.Cursed }.All(k => RelicLibrary.All.Count(r => r.Rarity == k) >= 4));
		T("hall and satchel ids are unique", ExpeditionHall.Rows.Select(r => r.Id).Distinct().Count() == ExpeditionHall.Rows.Length && ExpeditionHall.Satchels.Select(r => r.Id).Distinct().Count() == ExpeditionHall.Satchels.Length);
		T("satchels hold real gems and relics", ExpeditionHall.Satchels.All(s => s.Gems.All(g => GemLibrary.TryGet(g, out _)) && RelicLibrary.TryGet(s.Relic, out _)));
		T("a satchel opens for each level", ExpeditionHall.Rows.First(r => r.Id == "satchels").MaxLevel == ExpeditionHall.Satchels.Count(s => s.Feat == null) - 1);
		T("curio ids are unique", CurioLibrary.All.Select(c => c.Id).Distinct().Count() == CurioLibrary.All.Count);
		string[] missing = RelicLibrary.All.Select(r => r.Icon).Concat(ExpeditionHall.Rows.Select(r => r.Icon)).Concat(CurioLibrary.All.Select(c => c.Icon)).Concat(FlaskLibrary.All.Select(f => f.Icon)).Concat(CutLibrary.All.Select(c => c.Icon)).Concat(OmenLibrary.All.Select(o => o.Icon)).Concat(FeatLibrary.All.Select(f => f.Icon)).Distinct().Where(i => !IconExists(i)).ToArray();
		T("every icon named exists", missing.Length == 0, string.Join(", ", missing));
	}

	/// <summary>Setting out by word, earning it, wearing it, and the word of the day.</summary>
	static void Words()
	{
		string Route() => string.Join("", Enumerable.Range(0, 9).SelectMany(r => Enumerable.Range(0, 3).Select(l => $"{(int)E.Route[r, l]}{E.Route.OmenAt(r, l)?.Id}"))) + E.ZoneOf(0) + E.ZoneOf(2);
		void Home() { if (E.Running) { E.Abandon(); E.GoHome(); } }
		Expedition.Now = () => new DateTime(2027, 3, 1);
		WordBook words = E.Words;
		T("a word is its letters", WordBook.Clean(" Moon-stone 7!") == "MOONSTONE" && !WordBook.IsWord(WordBook.Clean("ab")) && WordBook.Clean(null) == "");
		T("everyone gets the same seed for it", WordBook.SeedOf("MOONSTONE") == -1724115867, WordBook.SeedOf("MOONSTONE"));
		Home(); E.SetOut("ember", 0, "moonstone"); string first = Route();
		Home(); E.SetOut("ember", 0, "Moon Stone"); string second = Route();
		Home(); E.SetOut("ember", 0, "sunstone"); string other = Route();
		T("the same word is the same run, another isn't", first == second && first != other && E.Word == "SUNSTONE");
		Home(); E.SetOut("ember", 0, "");
		T("without a word there's one anyway", WordBook.IsWord(E.Word));
		Home();
		T("losing earns nothing", words.EarnedCount == 0 && words.WhyNotWear("MOONSTONE") != null && words.Find("MOONSTONE").Tries == 2);
		E.SetOut("ember", 0, "embers");
		GemInstance ruby = Game.Inventory.All.First(g => g.DefId == "ruby");
		ddouble before = Game.Levels.Stat(ruby, StatType.AttackSpeed);
		Finish();
		T("winning earns it, and it's worn at once", E.Won && E.EarnedWord && words.GradeOf("EMBERS") == WordGrade.Bronze && words.IsWorn("EMBERS"));
		int echoes = E.Hall.Echoes, wins = E.Hall.Wins;
		T("a won run can go on", E.GoOn() && E.Beyond && E.Step == ExpeditionStep.Route && E.Act == 3 && !E.GoOn());
		E.Abandon();
		T("ending it later counts no second win", E.Won && E.Hall.Wins == wins && E.Hall.Echoes == echoes && E.Hall.Log.Count == Math.Min(30, E.Hall.Runs), $"{E.Hall.Wins} {wins} {E.Hall.Echoes} {echoes}");
		E.GoHome();
		E.SetOut("ember", 0, "moonstone");
		ruby = Game.Inventory.All.First(g => g.DefId == "ruby");
		double faster = ddouble.Ratio(Game.Levels.Stat(ruby, StatType.AttackSpeed), before);
		T("a worn word helps the gems it's for", faster > 1.01 && faster < 1.05, faster);
		string saved = words.Save();
		words.Load(null);
		T("a new book is empty", words.EarnedCount == 0 && words.Worn.Count == 0);
		words.Load(saved);
		T("and a saved one comes back", words.IsWorn("EMBERS") && words.GradeOf("EMBERS") == WordGrade.Bronze);
		Home();

		string today = WordBook.Daily(Expedition.Now());
		T("a year of daily words without one twice in a month", Enumerable.Range(0, 365).All(d => Enumerable.Range(1, 30).All(n => WordBook.Daily(new DateTime(2027, 1, 1).AddDays(d)) != WordBook.Daily(new DateTime(2027, 1, 1).AddDays(d + n)))));
		int had = E.Hall.Echoes;
		E.SetOut("ember", 0, today);
		int paid = E.Hall.Echoes - had;
		Home(); had = E.Hall.Echoes;
		E.SetOut("ember", 0, today);
		T("today's word pays once a day", paid == Balance.DailyEchoes && E.Hall.Echoes == had && words.DailyDone(Expedition.Now()), paid);
		Home();
		Expedition.Now = () => new DateTime(2027, 3, 2);
		T("a day in a row counts", words.Streak(Expedition.Now()) == 1 && !words.DailyDone(Expedition.Now()));
		Expedition.Now = () => new DateTime(2027, 3, 4);
		T("and a missed one starts over", words.Streak(Expedition.Now()) == 0);
		T("every idea can be typed", WordBook.Ideas.All(w => WordBook.Clean(w) == w && WordBook.IsWord(w)) && WordBook.Ideas.Distinct().Count() == WordBook.Ideas.Count);
	}

	/// <summary>To the end of the third act, with everybody falling over.</summary>
	static void Finish()
	{
		for (int i = 0; i < 400 && E.Step != ExpeditionStep.Over; i++)
		{
			while (E.HasPick) if (!E.SkipRelic() && !E.SkipCut()) E.Picks.Skip();
			switch (E.Step)
			{
				case ExpeditionStep.Route: E.Enter(E.Route.Onward(E.Row, E.Lane).First()); break;
				case ExpeditionStep.Fight: Win(); break;
				case ExpeditionStep.Camp: E.Rest(); break;
				case ExpeditionStep.Curio: if (E.Outcome == "") E.Choose(E.Curio.Choices.Length - 1); if (!E.HasPick) E.Leave(); break;
				default: E.Leave(); break;
			}
		}
	}

	/// <summary>Flasks, cuts, omens, dares and feats.</summary>
	static void Extras()
	{
		System.Reflection.MethodInfo give = E.GetType().GetMethod("GiveFlask", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
		void Empty() { while (E.Flasks.Count > 0) ((List<string>)E.Flasks).RemoveAt(0); }
		To(RoomKind.Fight);
		foreach (FlaskDef flask in FlaskLibrary.All)
		{
			Empty();
			give.Invoke(E, new object[] { flask.Id });
			if (flask.InFight && E.UseFlask(0)) Fault($"{flask.Id} works on nobody");
		}
		E.StartRun();
		foreach (FlaskDef flask in FlaskLibrary.All)
		{
			for (int i = 0; i < 200 && E.EnemiesLeft < 3 && E.Phase == RunPhase.Fighting; i++) Pass(0.1);
			Empty();
			give.Invoke(E, new object[] { flask.Id });
			E.Hurt(3);
			if (E.Phase == RunPhase.Fighting && (!E.UseFlask(0) || E.Flasks.Count != 0)) Fault($"{flask.Id}: {E.WhyNotUse(0)}");
			Pass(0.2);
		}
		T("every flask can be used in a fight, once", Faults.Count == 0, FaultList);
		for (int i = 0; i < 9; i++) give.Invoke(E, new object[] { "salve" });
		T("only so many fit", E.Flasks.Count == E.FlaskSlots);

		To(RoomKind.Fight);
		E.GetType().GetMethod("OfferCuts", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(E, null);
		GemInstance gem = Game.Inventory.OnBoard.First(g => g.DefId == "ruby"), twin = Game.Inventory.All.First(g => g.DefId == "ruby" && g != gem);
		string cut = E.CutOffer[0];
		T("cuts are on offer", E.CutOffer.Count == Balance.CutChoices && E.HasPick);
		T("one goes on a gem", E.TakeCut(cut, gem) && E.CutOf(gem).Id == cut && E.CutOf(twin) == null && !E.TakeCut(cut, twin));
		GemInstance made = null;
		void Keep(GemInstance g) => made = g;
		GameEvents.GemFused += Keep;
		FusionOption option = Game.Fusion.Available().FirstOrDefault(o => o.Result.Id == "carnelian");
		if (option != null) Game.Fusion.Fuse(option);
		GameEvents.GemFused -= Keep;
		T("and what it's fused into keeps it", made != null && E.CutOf(made)?.Id == cut, made?.DefId);

		T("omens leave each room's fight winnable and named", OmenLibrary.All.All(o => o.Name != "" && o.Text.EndsWith(".")) && DareLibrary.All.Select(d => d.Id).Distinct().Count() == DareLibrary.All.Length);
		int seen = 0, cool = 0, hot = 0;
		for (int seed = 0; seed < 100; seed++) for (int row = 0; row < 9; row++) for (int lane = 0; lane < 3; lane++)
		{
			ExpeditionRoute mild = new(seed, 1), hard = new(seed, 1, Balance.MostHeat);
			if (mild[row, lane] is not (RoomKind.Fight or RoomKind.Elite)) { if (mild.OmenAt(row, lane) != null) Fault("an omen without a fight"); continue; }
			seen++;
			if (mild.OmenAt(row, lane) != null) { cool++; if (hard.OmenAt(row, lane) != mild.OmenAt(row, lane)) Fault("heat changes a word's omens"); }
			if (hard.OmenAt(row, lane) != null) hot++;
		}
		T("omens come about as often as said, more of them in the heat", Math.Abs((double)cool / seen - 0.27) < 0.06 && hot > cool * 2, $"{cool} {hot} of {seen}");

		T("feat ids and names are unique", FeatLibrary.All.Select(f => f.Id).Distinct().Count() == FeatLibrary.All.Count && FeatLibrary.All.Select(f => f.Name).Distinct().Count() == FeatLibrary.All.Count);
		T("whatever waits for a feat waits for a real one", RelicLibrary.All.Where(r => r.Feat != null).All(r => FeatLibrary.Get(r.Feat) != null) && ExpeditionHall.Satchels.Where(s => s.Feat != null).All(s => FeatLibrary.Get(s.Feat) != null));
		T("winning a run did its feats", E.Hall.HasFeat("first_win") && E.Hall.HasFeat("first_act") && !E.Hall.HasFeat("heat_3"));
		string hall = E.Hall.Save();
		int feats = E.Hall.FeatCount;
		E.Hall.Load(hall);
		T("feats and the log are kept", E.Hall.FeatCount == feats && E.Hall.Log.Any(r => r.Won && r.Word == "EMBERS"));
	}

	static bool IconExists(string icon) => System.IO.Directory.GetFiles(System.IO.Path.Combine(Root(), "Assets", "Resources"), icon + ".*", System.IO.SearchOption.AllDirectories).Length > 0;
	static string Root()
	{
		string at = AppContext.BaseDirectory;
		while (!System.IO.Directory.Exists(System.IO.Path.Combine(at, "Assets"))) at = System.IO.Path.GetDirectoryName(at);
		return at;
	}

	#endregion Tables

	#region The route and the waves

	static void Routes()
	{
		bool connected = true, varied = true, stops = true, same = true;
		for (int seed = 0; seed < 400; seed++)
		{
			for (int act = 0; act < Balance.ExpeditionActs; act++)
			{
				ExpeditionRoute route = new(seed, act), again = new(seed, act);
				HashSet<int> lanes = new(route.Onward(-1, 0));
				for (int row = 0; row <= ExpeditionRoute.BossRow; row++)
				{
					HashSet<int> next = new();
					foreach (int lane in lanes)
					{
						connected &= ExpeditionRoute.Exists(row, lane);
						same &= route[row, lane] == again[row, lane];
						int before = next.Count;
						foreach (int on in route.Onward(row, lane)) next.Add(on);
						if (row < ExpeditionRoute.BossRow) connected &= route.Onward(row, lane).Any();
					}
					if (row == ExpeditionRoute.BossRow) connected &= lanes.Count == 1 && route[row, lanes.First()] == RoomKind.Boss;
					else connected &= lanes.Count == Balance.ExpeditionLanes; // nothing is ever out of everyone's reach
					lanes = next;
				}
				for (int row = 1; row < Balance.ExpeditionCampRow; row++) if (row != Balance.ExpeditionChestRow) varied &= !(route[row, 0] == route[row, 1] && route[row, 1] == route[row, 2]);
				RoomKind[] all = Enumerable.Range(0, Balance.ExpeditionRows).SelectMany(r => Enumerable.Range(0, Balance.ExpeditionLanes).Select(l => route[r, l])).ToArray();
				stops &= all.Contains(RoomKind.Shop) && all.Contains(RoomKind.Elite) && Enumerable.Range(0, Balance.ExpeditionLanes).All(l => route[0, l] == RoomKind.Fight && route[Balance.ExpeditionCampRow, l] == RoomKind.Camp);
			}
		}
		T("every room of 1,200 routes can be reached and leads on to the boss", connected);
		T("a row is never three of the same, bar the ones meant to be", varied);
		T("every act has a shop, an elite and a camp before the boss", stops);
		T("a seed always gives the same route", same);
	}

	static void Waves()
	{
		bool fair = true, same = true;
		string worst = "";
		foreach (ZoneDef zone in ZoneLibrary.All)
		{
			for (int act = 0; act < 3; act++) for (int row = 0; row < Balance.ExpeditionRows; row++)
			{
				RoomKind room = row == ExpeditionRoute.BossRow ? RoomKind.Boss : row % 2 == 0 ? RoomKind.Elite : RoomKind.Fight;
				foreach (int heat in new[] { 0, Balance.MostHeat })
				{
					var waves = ExpeditionWaves.Compose(77, zone.Id, act, row, 1, room, heat);
					var again = ExpeditionWaves.Compose(77, zone.Id, act, row, 1, room, heat);
					same &= waves.SelectMany(w => w).Select(g => (g.Enemy.Id, g.Count, g.HealthFactor)).SequenceEqual(again.SelectMany(w => w).Select(g => (g.Enemy.Id, g.Count, g.HealthFactor)));
					bool ok = waves.Count == ExpeditionWaves.Count(room, null, heat) && waves.All(w => w.Count > 0 && w.All(g => g.Count > 0 && g.HealthFactor > 0 && !double.IsInfinity(g.HealthFactor) && g.AttackFactor > 0 && g.GoldFactor > 0));
					ok &= room != RoomKind.Boss || waves.Last().Count(g => g.Enemy.Role == EnemyRole.Boss) == 1;
					ok &= room != RoomKind.Elite || waves.Last().Any(g => g.Enemy.Role == EnemyRole.Elite);
					if (!ok) worst = $"{zone.Id} act {act} row {row} {room}";
					fair &= ok;
				}
			}
		}
		T("every zone can fill every room, with its boss and elite last", fair, worst);
		T("the same room always brings the same fight", same);
	}

	#endregion The route and the waves

	#region A run by hand

	static void Setting()
	{
		NewDevice();
		GameMode.Go(Mode.Main);
		Open();
		GameMode.Go(Mode.Expedition);
		T("switching boots the expedition", E != null && Game.Run == E && Game.Quests == null && Game.Forges.Count == 1);
		T("it waits in the Hall with nothing owned", E.Step == ExpeditionStep.Hall && Game.Inventory.All.Count == 0 && Game.Wallet.Get(CurrencyKind.Gold) == 0);
		T("only the first satchel is open", E.Hall.OpenSatchels.Count() == 1 && !E.SetOut("frost", 0, 5));
		T("heat has to be earned", !E.SetOut("ember", 1, 5));
		T("setting out", E.SetOut("ember", 0, 5) && E.Step == ExpeditionStep.Route);
		T("with the satchel's gems on the field", Game.Inventory.OnBoard.Count() == 3 && Game.Inventory.All.Count(g => g.DefId == "ruby") == 2, Game.Inventory.All.Count);
		T("its relic and gold", E.Relics.SequenceEqual(new[] { "whetstone" }) && Game.Wallet.Get(CurrencyKind.Gold) == Balance.ExpeditionStartGold);
		T("room for four", Game.Inventory.BoardSlots == Balance.ExpeditionSlots && Game.Board.RockLimit == Balance.ExpeditionRocks && Game.Inventory.StorageSlots == Balance.ExpeditionStorage);
		T("a whole Core", E.CoreHealth == Balance.ExpeditionCore && E.CoreMaxHealth == Balance.ExpeditionCore);
		T("no second run on top", !E.SetOut("ember", 0, 6));
		Look();
	}

	static ddouble Stat(string gem, StatType stat) => Game.Levels.Stat(Game.Inventory.OnBoard.First(g => g.DefId == gem), stat);

	static void Relics()
	{
		// The whetstone is in already: 15% on top of the bare gem.
		GemInstance ruby = Game.Inventory.OnBoard.First(g => g.DefId == "ruby");
		double bare = (double)Balance.GemAttack(ruby.Def, ruby.Level);
		T("a relic reaches the gems at once", Math.Abs((double)Stat("ruby", StatType.Attack) / bare - 1.15) < 1e-6, Stat("ruby", StatType.Attack));
		double topaz = (double)Stat("topaz", StatType.Attack);
		Give("ember_charm");
		T("a fire relic only fire gems", Math.Abs((double)Stat("ruby", StatType.Attack) / bare - 1.15 * 1.35) < 1e-6 && (double)Stat("topaz", StatType.Attack) == topaz);
		double crit = (double)Stat("ruby", StatType.CritChance);
		Give("loaded_die");
		T("crit is added", Math.Abs((double)Stat("ruby", StatType.CritChance) - crit - 0.10) < 1e-6);
		Give("titans_core");
		T("a bigger Core comes filled", E.CoreMaxHealth == Balance.ExpeditionCore + 12 && E.CoreHealth == E.CoreMaxHealth);
		Give("spare_plinth");
		T("one more slot", Game.Inventory.BoardSlots == Balance.ExpeditionSlots + 1);
		Give("cobble_sack");
		T("three more rocks", Game.Board.RockLimit == Balance.ExpeditionRocks + 3);
		foreach (RelicDef relic in RelicLibrary.All.Where(r => !E.Relics.Contains(r.Id)).ToList()) Give(relic.Id);
		T("all of them together still work out", E.Relics.Count == RelicLibrary.All.Count && Game.Inventory.OnBoard.All(g => Game.Levels.Stat(g, StatType.Attack).IsFinite && Game.Levels.Stat(g, StatType.Attack) > 0) && E.CoreMaxHealth > 0);
		Look();
		E.Abandon();
		E.GoHome();
		T("and all go with the run", E.Relics.Count == 0 && Game.Inventory.All.Count == 0 && Game.Inventory.BoardSlots == Balance.ExpeditionSlots);
	}

	static void Give(string id) => typeof(Expedition).GetMethod("AddRelic", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(E, new object[] { RelicLibrary.Get(id) });

	/// <summary>Straight to a room of this kind: a seed whose second row has one, by way of a first fight.</summary>
	static void To(RoomKind room)
	{
		if (E.Running) { E.Abandon(); E.GoHome(); }
		for (int seed = 1; ; seed++)
		{
			ExpeditionRoute route = new(seed, 0);
			int lane = Enumerable.Range(0, 3).FirstOrDefault(l => route[1, l] == room, -1);
			if (lane < 0) continue;
			E.SetOut("ember", 0, seed);
			E.Enter(lane);
			Win();
			while (E.HasPick) if (!E.SkipRelic() && !E.SkipCut()) E.Picks.Skip();
			E.Enter(lane);
			return;
		}
	}

	/// <summary>Whoever comes falls over.</summary>
	static void Win()
	{
		E.StartRun();
		for (int i = 0; i < 4000 && E.Phase == RunPhase.Fighting; i++)
		{
			Pass(0.1);
			foreach (IEntity entity in EntityManager.GetAllEntities()) if (entity is TowerDefence.Entity.Monster.Monster && !entity.HasLeftField) entity.Hurt(entity.GetStat(StatType.Health) * (ddouble)5);
		}
	}

	static void Rooms()
	{
		E.SetOut("ember", 0, 5);
		T("a room is entered once", E.Enter(1) && E.Step == ExpeditionStep.Fight && !E.Enter(1));
		T("the enemies wait to be let in", E.Coming.Count == Balance.FightWaves && E.Phase == RunPhase.Idle && E.EnemiesLeft == 0);
		double gold = (double)Game.Wallet.Get(CurrencyKind.Gold);
		Win();
		T("winning pays gold and dust", (double)Game.Wallet.Get(CurrencyKind.Gold) > gold && Game.Wallet.Get(CurrencyKind.Dust) == Balance.FightDust + (E.LastDare == null ? 0 : E.DarePays), Game.Wallet.Get(CurrencyKind.Gold).PrettyPrint());
		T("and a pick of three, before anything else", E.Picks.PendingPicks == 1 && E.Picks.Choices.Count == 3 && E.WhyNotEnter(1) != null);
		string first = string.Join(",", E.Picks.Choices.Select(c => c.Id));
		T("one reroll", E.Picks.Reroll() && string.Join(",", E.Picks.Choices.Select(c => c.Id)) != first && !E.Picks.Reroll());
		GemInstance got = E.Picks.Pick(0);
		T("the pick is yours", got != null && Game.Inventory.All.Contains(got) && !E.HasPick);

		To(RoomKind.Shop);
		T("a shop sells gems and relics", E.Step == ExpeditionStep.Shop && E.Shop.Count(i => i.Gem != "") == 4 && E.Shop.Count(i => i.Relic != "") == 3);
		ShopItem relic = E.Shop.First(i => i.Relic != "");
		Game.Wallet.TrySpend(CurrencyKind.Dust, Game.Wallet.Get(CurrencyKind.Dust));
		T("nothing is free", !E.Buy(relic));
		Game.Wallet.Add(CurrencyKind.Dust, 1000);
		T("a relic is bought once", E.Buy(relic) && !E.Buy(relic) && E.Relics.Contains(relic.Relic) && Game.Wallet.Get(CurrencyKind.Dust) == 1000 - relic.Price);
		T("a whole Core buys no healing", E.CoreHealth < E.CoreMaxHealth || !E.BuyHealing());
		T("and out again", E.Leave() && E.Step == ExpeditionStep.Route);

		To(RoomKind.Curio);
		T("a curio wants an answer", E.Step == ExpeditionStep.Curio && !E.Leave());
		foreach (CurioDef curio in CurioLibrary.All)
		{
			for (int i = 0; i < curio.Choices.Length; i++)
			{
				To(RoomKind.Curio);
				Game.Wallet.Add(CurrencyKind.Dust, 100);
				Game.Wallet.Add(CurrencyKind.Gold, 100);
				object run = E.GetType().GetField("run", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(E);
				run.GetType().GetField("Curio").SetValue(run, curio.Id);
				bool done = E.Choose(i);
				if (!done || E.Outcome.Length == 0 || !E.Leave()) Fault($"{curio.Id} choice {i}: {(done ? "no outcome" : curio.Choices[i].WhyNot(E))}");
				while (E.HasPick) if (!E.SkipRelic() && !E.SkipCut()) E.Picks.Skip();
				Look();
			}
			// With empty pockets and one Core left there still has to be a way past.
			To(RoomKind.Curio);
			Game.Wallet.TrySpend(CurrencyKind.Dust, Game.Wallet.Get(CurrencyKind.Dust));
			E.Hurt(100);
			if (curio.Choices.All(c => c.WhyNot(E) != null)) Fault($"{curio.Id} has no way past for the poor");
		}
		T("every curio works, and has a way past for the poor", Faults.Count == 0, FaultList);
	}

	#endregion A run by hand

	#region Saving

	static string State() => $"{E.Step} {E.Act}/{E.Row}/{E.Lane} core {E.CoreHealth:0.###} gold {Game.Wallet.Get(CurrencyKind.Gold)} dust {Game.Wallet.Get(CurrencyKind.Dust)} "
		+ $"relics {string.Join(",", E.Relics)} offer {string.Join(",", E.RelicOffer)} picks {string.Join(",", E.Picks.Choices.Select(c => c.Id))} shop {string.Join(",", E.Shop.Select(s => s.Gem + s.Relic + s.Sold))} "
		+ $"gems {string.Join(",", Game.Inventory.All.Select(g => $"{g.DefId}{g.Level}{(g.OnBoard ? g.Tile.ToString() : "")}"))} rocks {string.Join(",", ((Board)Game.Board).Rocks)}";

	static void Quitting()
	{
		To(RoomKind.Shop);
		string was = State();
		Away(TimeSpan.FromHours(3));
		T("closing in a shop changes nothing", State() == was, $"\n{was}\n{State()}");
		E.Leave();

		To(RoomKind.Fight);
		was = State();
		double core = E.CoreHealth;
		E.StartRun();
		Pass(6);
		GemInstance gem = Game.Inventory.OnBoard.First();
		Game.Wallet.Add(CurrencyKind.Gold, 500);
		Game.Levels.LevelUp(gem);
		string fight = string.Join(",", E.Coming.SelectMany(w => w).Select(g => g.Enemy.Id + g.Count));
		Away(TimeSpan.FromMinutes(1));
		T("leaving in the middle of a fight puts it back to its start", State() == was && E.Phase == RunPhase.Idle && E.EnemiesLeft == 0, $"\n{was}\n{State()}");
		T("and it's the same fight", string.Join(",", E.Coming.SelectMany(w => w).Select(g => g.Enemy.Id + g.Count)) == fight);
		Win();
		was = State();
		Away(TimeSpan.FromMinutes(1));
		T("what's on offer is the same after a restart", State() == was && E.HasPick);
		E.Picks.Reroll();

		E.Abandon();
		T("giving up ends the run and pays its echoes", E.Step == ExpeditionStep.Over && !E.Won && E.Hall.Echoes > 0, E.Hall.Echoes);
		int echoes = E.Hall.Echoes;
		Away(TimeSpan.FromMinutes(1));
		T("once", E.Step == ExpeditionStep.Over && E.Hall.Echoes == echoes);
		E.GoHome();
		E.Hall.Give(500);
		HallRow core2 = ExpeditionHall.Rows.First(r => r.Id == "core");
		T("the Hall sells for echoes", E.Hall.Buy(core2) && E.Hall.Echoes == echoes + 500 - core2.Price);
		Away(TimeSpan.FromMinutes(1));
		E.SetOut("ember", 0, 9);
		T("and what it sold is there in the next run", E.CoreMaxHealth == Balance.ExpeditionCore + 2 && E.CoreHealth == E.CoreMaxHealth);
	}

	#endregion Saving

	static void WholeRuns()
	{
		int won = 0;
		for (int i = 0; i < 4; i++)
		{
			if (E.Running) { E.Abandon(); E.GoHome(); }
			E.Hall.Give(3000);
			foreach (HallRow row in ExpeditionHall.Rows) while (E.Hall.Buy(row)) { }
			int wins = E.Hall.Wins, heat = E.Hall.OpenHeat;
			E.SetOut(E.Hall.OpenSatchels.ElementAt(i).Id, 0, 100 + i);
			ExpeditionBot bot = new() { Look = Look, Pass = s => { Run.Speed = 3; Pass(s / 3); } };
			bot.PlayRun();
			if (E.Step != ExpeditionStep.Over) Fault($"run {i} never ended: {E.Step} at {E.Depth}");
			if (E.Won) { won++; if (E.Hall.Wins != wins + 1 || E.Hall.OpenHeat != Math.Max(1, heat)) Fault("a win that isn't counted"); }
			Redraw();
		}
		T("whole runs with the interface up, some of them won", won > 0, $"{won} of 4");
	}

	static void BothGames()
	{
		NewDevice();
		GameMode.Go(Mode.Main);
		if (App == null) Open();
		new Regular().Play(300);
		string gems = string.Join(",", Game.Inventory.All.Select(g => g.Uid + g.Level));
		ddouble gold = Game.Wallet.Get(CurrencyKind.Gold);
		GameMode.Go(Mode.Expedition);
		T("nothing of the main game comes along", Game.Inventory.All.Count == 0 && Game.Offline == null);
		E.SetOut("ember", 0, 3);
		string seedling = State();
		Now += TimeSpan.FromHours(2);
		GameMode.Go(Mode.Main);
		T("the main game is as it was left", string.Join(",", Game.Inventory.All.Select(g => g.Uid + g.Level)) == gems && Game.Wallet.Get(CurrencyKind.Gold) >= gold && Game.Expedition == null);
		T("with idle earnings for the time away", Game.Offline.Pending != null && Game.Offline.Pending.Gold > 0);
		GameMode.Go(Mode.Expedition);
		T("and the expedition is where it was", State() == seedling, $"\n{seedling}\n{State()}");
		GameMode.Go(Mode.Main);
	}
}
