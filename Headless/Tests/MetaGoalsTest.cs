using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using MetaTests;
using TowerDefence.Stats;
using Util.Maths;

/// <summary>The Journey, quests, achievements and the Compendium: all doable, all counted once, all paid once.</summary>
static class MetaGoalsTest
{
	static readonly Checks t = new();
	static double Money(CurrencyKind kind) => (double)Game.Wallet.Get(kind);

	static int Main()
	{
		Tables();
		Journey();
		EveryQuest();
		QuestDays();
		HalfWeeks();
		Achieving();
		Counting();
		Bestiary();
		return t.Failed;
	}

	/// <summary>Does the thing a key counts, once, the way a player with little to spare would.</summary>
	static void Do(Pretend p, string key)
	{
		int here = p.Round;
		switch (key.Split(':')[0])
		{
			case "kills" when key == "kills:Boss": p.Play(Balance.RoundsPerZone - 1); p.Round = here; break; // Any zone already reached can be gone back to.
			case "kills": case "hits": case "crits": case "rounds": case "clean_rounds": case "gold_earned": case "compendium_levels": case "kill": case "seen": p.Play(here); break;
			case "farm_rounds": p.Farming = true; p.Play(here); p.Farming = false; break;
			case "fast_rounds": p.Speed = 2; p.Play(here); p.Speed = 1; break;
			case "best_round": p.Play(p.Best); break;
			case "stages": case "clean_stages": case "best_stage": for (int r = 0; r < Stage; r++) p.Play((key == "best_stage" ? p.Best : here) / Stage * Stage + r); break;
			case "zones": case "best_zone": case "clean_zone_ends": while (p.Best % Balance.RoundsPerZone != Balance.RoundsPerZone - 1) p.Play(p.Best); for (int r = p.Best - Stage + 1, last = p.Best; r <= last; r++) p.Play(r); break;
			case "levels": p.Level(p.Gems.OrderBy(g => g.Level).First()); break;
			case "top_level": p.Level(p.Gems.OrderByDescending(g => g.Level).First()); break;
			case "fused": Give(p); p.Fuse(); break;
			case "frozen_fused": Give(p); p.Freeze(true); p.Fuse(); p.Freeze(false); break;
			case "top_fused": GemDef next = GemLibrary.All.First(d => d.Recipe.Length > 0 && d.Tier == Math.Clamp((int)MetaSystems.Tally["top_fused"] + 1, 2, 7)); foreach (string id in next.Recipe) p.Grant(id, GrantReason.Other); p.Fuse(next); break;
			case "forge": p.Buy(key == "forge" ? ForgeId.Foundry : Enum.Parse<ForgeId>(key.Split(':')[1])); break;
			case "forges_used": foreach (ForgeId id in Enum.GetValues<ForgeId>()) p.Buy(id); break;
			case "runes": p.Craft(); break;
			case "teams": p.TeamsMade++; MetaSystems.Tally.Look(); break;
			case "scrapped": if (p.Gems.All(g => g.OnBoard)) p.Grant("ruby", GrantReason.Mulligan); p.Scrap(p.Gems.First(g => !g.OnBoard)); break;
			case "freezes": p.Freeze(true); p.Freeze(false); break;
			case "frozen_placed": p.Freeze(true); p.Place(p.Gems[0]); p.Freeze(false); break;
			case "placed": p.Place(p.Gems[0]); break;
			case "most_placed": while (p.Gems.Count < p.Slots) p.Grant("ruby", GrantReason.Mulligan); foreach (GemInstance gem in p.Gems.Take(p.Slots).ToList()) p.Place(gem); break;
			case "stored": p.Place(p.Gems[0]); p.Tick(); p.Gems[0].OnBoard = false; break;
			case "rocks": p.Rock(); break;
			case "mono_rounds": Board(p, p.Gems.Where(g => g.Def.Element == p.Gems[0].Def.Element)); p.Play(here); break;
			case "spare_rounds": Board(p, p.Gems.Take(1)); p.Play(here); break;
			case "full_rounds": Board(p, p.Gems.Take(p.Slots)); p.Play(here); break;
			case "rainbow_rounds": Board(p, p.Gems.GroupBy(g => g.Def.Element).Select(g => g.First()).Take(p.Slots)); p.Play(here); break;
			case "new_types": Give(p); p.Fuse(); break;
			case "discovered": p.Grant(GemLibrary.All.First(d => !p.Found.Contains(d.Id)).Id, GrantReason.Mulligan); break;
			case "days": case "streak": case "daily": Game.Daily.Claim(); p.Wait(24); break;
			case "offline": p.GoldRate = 100; p.Wait(1); Game.Offline.Collect(); break;
			case "gems": p.Grant("ruby", GrantReason.Mulligan); break;
			case "most_socketed": p.Gems[0].Runes.Add("rune"); break;
			case "research_started": p.Buy(ForgeId.Research); break;
			case "goals" when key == "goals:day":
				Goal quest = Game.Quests.Daily.FirstOrDefault(q => !q.Claimed);
				if (quest == null) { p.Wait(24); break; }
				for (int i = 0; i < 3000 && !quest.IsDone; i++) Do(p, KeyOf(quest));
				Game.Quests.Claim(quest);
				break;
			case "goals" when key == "goals:achievement": Game.Achievements.Claim(Game.Achievements.All.First(a => a.IsDone && !a.Claimed)); break;
			default: throw new Exception($"Nothing does '{key}'");
		}
		p.Tick();
	}

	/// <summary>Fusing isn't always possible at once; a mulligan or the daily gem puts that right sooner or later.</summary>
	static void Give(Pretend p) { while (p.Fusable().Count == 0) p.Grant("ruby", GrantReason.Mulligan); }

	static void Board(Pretend p, IEnumerable<GemInstance> gems)
	{
		List<GemInstance> chosen = gems.Take(p.Slots).ToList();
		foreach (GemInstance gem in p.Gems) gem.OnBoard = chosen.Contains(gem);
	}

	static string KeyOf(Goal quest) => string.Format(QuestTable.Daily.Concat(QuestTable.Weekly).First(q => q.Id == quest.Id).Key, Game.Run.Zone.Id);

	static void Tables()
	{
		Content.Fill();
		t.That("about 40 in each pool", QuestTable.Daily.Length >= 40 && QuestTable.Weekly.Length >= 40, $"{QuestTable.Daily.Length} {QuestTable.Weekly.Length}");
		t.That("about 40 steps, about 150 achievements", JourneyTable.Steps.Length >= 40 && AchievementTable.All.Count is >= 115 and <= 165, $"{JourneyTable.Steps.Length} {AchievementTable.All.Count}");
		List<string> ids = QuestTable.Daily.Concat(QuestTable.Weekly).Select(q => q.Id).Concat(JourneyTable.Steps.Select(s => s.Id)).Concat(AchievementTable.All.Select(a => a.Id)).ToList();
		t.That("every id is its own", ids.Distinct().Count() == ids.Count);
		List<string> titles = AchievementTable.All.Select(a => a.Title).ToList();
		t.That("so is every achievement's name", titles.Distinct().Count() == titles.Count, string.Join(", ", titles.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key)));
		t.That("nothing is a wall of text", JourneyTable.Steps.All(s => s.Text.Length <= 100) && AchievementTable.All.All(a => a.Text.Length <= 90 && a.Title.Length <= 32), string.Join(", ", AchievementTable.All.Where(a => a.Title.Length > 32).Select(a => a.Title)));
		t.That("every achievement pays", AchievementTable.All.All(a => a.Prisms > 0));
		foreach (IGrouping<string, AchievementDef> family in AchievementTable.All.GroupBy(a => a.Id.Split('.')[0]).Where(f => f.Select(a => a.Key).Distinct().Count() == 1))
		{
			List<double> targets = family.Select(a => a.Target).ToList();
			if (!targets.SequenceEqual(targets.OrderBy(x => x)) || targets.Distinct().Count() != targets.Count) t.That($"{family.Key} climbs", false);
		}
		t.That("each birthstone and named enemy exists", DailyTable.Birthstones.SelectMany(s => s).All(id => GemLibrary.TryGet(id, out _)) && AchievementTable.All.Where(a => a.Key.StartsWith("kill:")).All(a => EnemyLibrary.All.Any(e => e.Id == a.Key.Substring(5))));
		t.That("each zone in the table exists, and each has its achievement", ZoneLibrary.All.All(z => AchievementTable.All.Count(a => a.Key == $"kills:zone:{z.Id}") == 1 && AchievementTable.All.Any(a => a.Text.EndsWith("in " + z.Name))));
	}

	static void Journey()
	{
		Pretend p = new Pretend("journey").Boot();
		List<string> order = new();
		string stuck = null;
		while (Game.Quests.Journey is Goal step && stuck == null)
		{
			order.Add(step.Id);
			JourneyStep row = JourneyTable.Steps.First(s => s.Id == step.Id);
			if (Game.Quests.Claim(step) != step.Claimed) stuck = step.Id;
			for (int i = 0; i < 400 && !step.IsDone && Game.Quests.Journey == step; i++) Do(p, row.Key);
			// A forge that opens on the way comes first; the step it pushed aside is still there after it.
			if (!step.IsDone && Game.Quests.Journey != step) { order.Remove(step.Id); continue; }
			if (!step.IsDone || step.Rewards.Count == 0) { stuck = $"{step.Id} {step.Progress}/{step.Target}"; break; }
			if (!step.Claimed && !Game.Quests.Claim(step)) stuck = step.Id;
			if (Game.Quests.Claim(step)) stuck = step.Id + " paid twice";
			if (order.Count % 7 == 0) p.Boot();
		}
		t.That("the whole Journey can be walked, each step once, to the end", stuck == null && order.Distinct().Count() == order.Count && JourneyTable.Steps.All(s => order.Contains(s.Id) || !s.Possible()) && order.Take(10).SequenceEqual(JourneyTable.Steps.Take(10).Select(s => s.Id)), stuck ?? string.Join(" ", JourneyTable.Steps.Select(s => s.Id).Except(order)));
		p.Boot();
		t.That("and stays finished", Game.Quests.Journey == null);

		p = new Pretend("expert").Boot();
		for (int i = 0; i < 35; i++) p.Play(i);
		p.Place(p.Gems[0]);
		int done = 0;
		while (Game.Quests.Journey.IsDone && Game.Quests.Claim(Game.Quests.Journey)) done++;
		t.That("whoever ran ahead has those steps done already", done == 2 && Game.Quests.Journey.Id == "journey_three", $"{done} {Game.Quests.Journey.Id}");

		p = new Pretend("slow") { MaxSpeed = 1 }.Boot();
		HashSet<string> seen = new();
		for (int n = 0; n < JourneyTable.Steps.Length && Game.Quests.Journey is Goal step; n++)
		{
			if (seen.Add(step.Id) && step.Id == "journey_round_50") p.MaxSpeed = 2;
			JourneyStep row = JourneyTable.Steps.First(s => s.Id == step.Id);
			for (int i = 0; i < 400 && !step.IsDone; i++) Do(p, row.Key);
			Game.Quests.Claim(step);
		}
		List<string> walked = seen.ToList();
		t.That("a step that isn't possible yet waits its turn and comes back", walked.IndexOf("journey_speed") > walked.IndexOf("journey_round_50") && Game.Quests.Journey == null, string.Join(" ", walked.TakeLast(4)));
	}

	const int Stage = Balance.RoundsPerStage;

	static void EveryQuest()
	{
		// Every row of both pools, at several points in the game: whenever it's on offer, it can be done.
		HashSet<string> offered = new();
		List<string> impossible = new();
		foreach (int best in new[] { 0, 5, 25, 60, 150, 420, 780, 1150 })
		{
			foreach (QuestDef[] pool in new[] { QuestTable.Daily, QuestTable.Weekly })
			{
				Pretend p = new Pretend("every") { Now = new DateTime(2026, 12, 28, 9, 0, 0, DateTimeKind.Utc), Best = best, Round = Math.Max(0, best - 1), MaxSpeed = best < 10 ? 1 : 3, Slots = 4 + best / 60, GoldRate = 100 }.Boot(); // A Monday
				p.Granted.Clear();
				for (int i = 0; i < Math.Min(40, best / 2); i++) p.Grant(GemLibrary.All[(i * 7) % Math.Min(80, 5 + best / 4)].Id, GrantReason.Mulligan);
				if (best > 0) { p.Play(p.Round); p.Wait(1); Game.Offline.Collect(); }
				bool Fits(QuestDef def)
				{
					QuestTable.Tally = MetaSystems.Tally;
					QuestTable.DaysLeft = pool == QuestTable.Daily ? 1 : 7;
					return def.Can();
				}
				foreach (QuestDef def in pool.Where(Fits).ToList())
				{
					offered.Add(def.Id);
					if (!Fits(def)) continue; // Doing the ones before has changed what fits.
					Tally tally = MetaSystems.Tally;
					double from = 0, target = 0, limit = def.Id.Contains("_days") || def.Id.Contains("_daily_gems") ? 6 : 6000;
					string key = string.Format(def.Key, Game.Run.Zone.Id);
					from = tally[key];
					target = def.Count > 0 ? def.Count : def.GoldMinutes > 0 ? (double)Rewards.GoldPerMinute * def.GoldMinutes : tally.PerRound(def.PaceKey, def.Typical) * def.Rounds;
					for (int i = 0; i < limit && tally[key] - from < target; i++) Do(p, key);
					if (tally[key] - from < target) impossible.Add($"{def.Id}@{best} {tally[key] - from}/{target}");
				}
			}
		}
		t.That("no quest on offer is ever impossible", impossible.Count == 0, string.Join(", ", impossible));
		List<string> never = QuestTable.Daily.Concat(QuestTable.Weekly).Select(q => q.Id).Where(id => !offered.Contains(id)).ToList();
		t.That("and every one gets its turn somewhere", never.Count == 0, string.Join(", ", never));
	}

	static void QuestDays()
	{
		Pretend p = new Pretend("days") { GoldRate = 500 }.Boot();
		int bad = 0, repeats = 0, finished = 0, autopaid = 0;
		HashSet<string> variety = new();
		string[] yesterday = { };
		for (int day = 0; day < 120; day++)
		{
			IReadOnlyList<Goal> quests = Game.Quests.Daily;
			if (quests.Count != 3 || Game.Quests.Weekly.Count != 3 || quests.Select(q => q.Id).Distinct().Count() != 3) bad++;
			repeats += quests.Count(q => yesterday.Contains(q.Id));
			yesterday = quests.Select(q => q.Id).ToArray();
			variety.UnionWith(yesterday);
			if (quests.Any(q => q.IsDone || q.Claimed || q.Rewards.Count == 0 || q.Description.Contains("{"))) { bad++; Console.WriteLine($"  day {day} starts wrong: {string.Join(", ", quests.Select(q => $"{q.Id} {q.Progress}/{q.Target} {q.Description}"))}"); }

			p.Best = Math.Max(p.Best, (int)Balance.TargetRound(day));
			p.Round = Math.Max(0, p.Best - 1);
			p.Slots = 4 + day / 15;
			Game.Daily.Claim();
			for (int i = 0; i < 4; i++) p.Play(p.Round);
			Goal chosen = quests[day % 3];
			for (int i = 0; i < 4000 && !chosen.IsDone; i++) Do(p, KeyOf(chosen));
			if (!chosen.IsDone) { bad++; Console.WriteLine($"  stuck on {chosen.Id} {chosen.Progress}/{chosen.Target}"); }
			else finished++;
			if (day % 17 == 5) p.Boot();
			chosen = Game.Quests.Daily.FirstOrDefault(q => q.Id == chosen.Id) ?? chosen;
			if (day % 2 == 0)
			{
				if (!chosen.Claimed && (!Game.Quests.Claim(chosen) || Game.Quests.Claim(chosen))) bad++;
			}
			else
			{
				double claims = MetaSystems.Tally["goals:day"];
				p.Now = p.Now.Date.AddDays(1).AddHours(9);
				p.Tick();
				if (!chosen.Claimed || MetaSystems.Tally["goals:day"] <= claims) bad++; else autopaid++;
				continue;
			}
			p.Now = p.Now.Date.AddDays(1).AddHours(9);
			p.Tick();
		}
		t.That("120 days: three daily and three weekly quests every day, finishable", bad == 0, bad);
		t.That("no quest two days running, and plenty of different ones", repeats <= 3 && variety.Count >= 25, $"{repeats} {variety.Count}");
		t.That("one finished but forgotten at midnight pays anyway", autopaid > 50, autopaid);

		p = new Pretend("cheat") { GoldRate = 500 }.Boot();
		Goal easy = Game.Quests.Daily[0];
		t.That("an unfinished quest pays nothing", !Game.Quests.Claim(easy) && !Game.Quests.Claim(null) && !Game.Quests.Claim(new Goal { Id = easy.Id, Target = 0 }));
		DateTime reset = Game.Quests.DailyResetUtc;
		p.Now = reset.AddSeconds(-1); p.Tick();
		bool same = Game.Quests.Daily[0] == easy;
		p.Now = reset; p.Tick();
		t.That("new quests at the reset, not before", same && Game.Quests.Daily[0] != easy);
	}

	static void HalfWeeks()
	{
		bool ok = true;
		for (int start = 0; start < 7; start++)
		{
			Pretend p = new Pretend("week" + start) { Now = new DateTime(2026, 12, 28 + (start < 4 ? start : 0), 20, 0, 0, DateTimeKind.Utc).AddDays(start < 4 ? 0 : start), GoldRate = 100, Best = 60, Round = 59 }.Boot();
			int left = (int)Math.Ceiling((Game.Quests.WeeklyResetUtc - p.Now).TotalDays);
			ok &= left == 7 - start && Game.Quests.WeeklyResetUtc.DayOfWeek == DayOfWeek.Monday;
			foreach (Goal quest in Game.Quests.Weekly.ToList())
			{
				QuestDef def = QuestTable.Weekly.First(q => q.Id == quest.Id);
				if (def.Count > 0) ok &= quest.Target <= def.Count && quest.Target >= 1 && (start < 3 || quest.Target < def.Count || def.Count <= 2);
				if (left < 6) ok &= !new[] { "week_days", "week_daily_gems", "week_errands", "week_offline", "week_research" }.Contains(quest.Id);
			}
		}
		t.That("a week joined late asks for less, and for nothing that needs more days than are left", ok);
	}

	static void Achieving()
	{
		// Live through everything the tables mention, then check each number moved because something happened.
		Pretend p = new Pretend("achieve") { GoldRate = 100, Slots = 6 }.Boot();
		int told = 0;
		GameEvents.GoalDone += goal => { if (Game.Achievements.All.Contains(goal)) told++; };
		for (int r = 0; r < Balance.RoundsPerLap; r++) p.Play(r, 9, r % 30 == 3 ? 1 : 0);
		foreach (string key in new[] { "farm_rounds", "fast_rounds", "levels", "top_level", "scrapped", "rocks", "mono_rounds", "stored", "offline", "days", "most_socketed", "forges_used", "discovered", "most_placed", "teams" }) Do(p, key);
		while (MetaSystems.Tally["top_fused"] < 7) Do(p, "top_fused");
		Do(p, "frozen_fused");
		for (int i = 0; i < 5; i++) p.Grant(GemLibrary.All.First(d => d.Tier == 1 && d.Element == GemLibrary.All[i].Element).Id, GrantReason.Other);
		Do(p, "rainbow_rounds");
		p.Craft(4);
		p.Core = 1; p.Play(Balance.RoundsPerLap - 1); p.Core = 20;
		p.Round = Balance.RoundsPerLap - 1; p.Lose(); p.Play(Balance.RoundsPerLap - 1);
		Board(p, p.Gems.Take(1)); p.Play(30);
		Board(p, p.Gems.Where(g => g.Def.Tier == 1)); p.Play(70);
		for (int i = 0; i < 4; i++) p.Grant("ruby", GrantReason.Other);
		Board(p, p.Gems.Where(g => g.DefId == "ruby")); p.Play(3);
		GameEvents.RaiseRoundStarted(3); for (int i = 0; i < 10; i++) { p.Freeze(true); p.Freeze(false); }
		Do(p, "goals:day");
		Goal week = Game.Quests.Weekly[0];
		for (int i = 0; i < 6000 && !week.IsDone; i++) Do(p, KeyOf(week));
		Game.Quests.Claim(week);
		Board(p, new List<GemInstance>());
		Errand errand = Game.Errands.Offers[0]; Game.Errands.Send(errand, Game.Errands.Best(errand)); p.Wait(errand.Def.Hours + 1); Game.Errands.Collect(errand);
		p.Tick();

		Tally tally = MetaSystems.Tally;
		List<string> dead = AchievementTable.All.Where(a => tally[a.Key] <= 0).Select(a => a.Id).ToList();
		t.That("every achievement counts something that really happens", dead.Count == 0, string.Join(", ", dead));
		Dictionary<string, double> most = new()
		{
			["discovered"] = GemLibrary.All.Count, ["seen"] = EnemyLibrary.All.Count, ["compendium_levels"] = EnemyLibrary.All.Count * Balance.CompendiumMaxLevel, ["best_zone"] = Balance.ZoneCount,
			["top_fused"] = Balance.MaxTier, ["rune_rarity"] = 5, ["best_round"] = Balance.RoundsPerLap, ["streak"] = 365, ["board_slots"] = 20,
		};
		t.That("and none asks for more than there is", AchievementTable.All.All(a => !most.TryGetValue(a.Key, out double top) || a.Target <= top));

		// The rest is only more of the same, so hurry it along.
		foreach (AchievementDef def in AchievementTable.All) tally.Best(def.Key, def.Target);
		p.Tick();
		IReadOnlyList<Goal> all = Game.Achievements.All;
		t.That("all of them can be reached, each announced once", all.All(a => a.IsDone) && told == all.Count && Game.Achievements.Unclaimed == all.Count, $"{all.Count(a => a.IsDone)} {told} {Game.Achievements.Unclaimed}");
		double prisms = Money(CurrencyKind.Prism);
		int gems = p.Granted.GetValueOrDefault(GrantReason.Achievement), again = 0;
		foreach (Goal goal in all.Take(60)) if (!Game.Achievements.Claim(goal) || Game.Achievements.Claim(goal)) again++;
		p.Boot();
		all = Game.Achievements.All;
		t.That("collected ones stay collected after a restart", all.Take(60).All(a => a.Claimed && !Game.Achievements.Claim(a)) && Game.Achievements.Unclaimed == all.Count - 60);
		foreach (Goal goal in all.Skip(60)) if (!Game.Achievements.Claim(goal) || Game.Achievements.Claim(goal)) again++;
		t.That("each pays exactly what it says, once", again == 0 && Money(CurrencyKind.Prism) - prisms == AchievementTable.All.Sum(a => a.Prisms) && p.Granted[GrantReason.Achievement] - gems == AchievementTable.All.Count(a => a.GemTier > 0));
		t.That("a stranger's goal is refused", !Game.Achievements.Claim(new Goal { Id = "rounds.1", Target = 0 }));
		Console.WriteLine($"  {all.Count} achievements, {AchievementTable.All.Sum(a => a.Prisms)} Prisms and {AchievementTable.All.Count(a => a.GemTier > 0)} gems in all");
	}

	/// <summary>The things no event says outright.</summary>
	static void Counting()
	{
		Pretend p = new Pretend("counting").Boot();
		Tally tally = MetaSystems.Tally;
		ForgeNode node = p.Nodes[ForgeId.Foundry][0], hidden = new() { Id = "ruby", ValueAt = _ => 0 };
		node.Level = 10;
		GameEvents.RaiseForgeBought(Game.Forges[ForgeId.Foundry], node);
		node.Level = 13;
		GameEvents.RaiseForgeBought(Game.Forges[ForgeId.Foundry], node);
		hidden.Level = 4;
		GameEvents.RaiseForgeBought(Game.Forges[ForgeId.GemCutter], hidden);
		t.That("ten levels at once count as ten, and a line the forge doesn't list counts too", tally["forge:Foundry"] == 13 && tally["forge:GemCutter"] == 4 && tally["forge"] == 17 && tally["forges_used"] == 2);

		ResearchProject Project() => new() { Node = p.Nodes[ForgeId.Research][0] };
		p.Projects.Add(Project()); p.Projects.Add(Project());
		p.Tick(); p.Tick();
		bool two = tally["research_started"] == 2;
		p.Projects.RemoveAt(0); GameEvents.RaiseForgeBought(Game.Forges[ForgeId.Research], p.Nodes[ForgeId.Research][0]);
		p.Projects.Add(Project());
		p.Boot();
		t.That("research counts when it's started, not when it's done, and not again after a restart", two && MetaSystems.Tally["research_started"] == 3, MetaSystems.Tally["research_started"]);
	}

	static void Bestiary()
	{
		Pretend p = new Pretend("bestiary").Boot();
		EnemyDef slimey = EnemyLibrary.Get("slimey"), treant = EnemyLibrary.Get("elder_treant");
		int changed = 0;
		Game.Compendium.Changed += () => changed++;
		t.That("nobody has been met yet", EnemyLibrary.All.All(e => !Game.Compendium.IsSeen(e.Id) && Game.Compendium.Level(e.Id) == 0 && Game.Compendium.DamageBonus(e.Id) == 0));
		GameEvents.RaiseHitLanded(null, slimey, 1, false, default);
		GameEvents.RaiseEnemyLeaked(treant, default);
		t.That("meeting one is enough to see it", Game.Compendium.IsSeen("slimey") && Game.Compendium.IsSeen("elder_treant") && Game.Compendium.Kills("slimey") == 0);
		changed = 0;
		for (int i = 0; i < 9; i++) GameEvents.RaiseEnemyKilled(slimey, default);
		p.Tick(); p.Tick();
		t.That("kills are counted, and told once a tick", Game.Compendium.Kills("slimey") == 9 && Game.Compendium.Level("slimey") == 0 && changed == 1, changed);
		GameEvents.RaiseEnemyKilled(slimey, default);
		t.That("the tenth teaches something, to the whole zone a little", Game.Compendium.Level("slimey") == 1 && Game.Compendium.DamageBonus("slimey") > Balance.CompendiumOwnBonus && Game.Compendium.DamageBonus("elder_treant") == Balance.CompendiumZoneBonus && Game.Compendium.DamageBonus("imp") == 0);
		GameEvents.RaiseEnemyKilled(treant, default);
		t.That("one boss is worth a level", Game.Compendium.Level("elder_treant") == 1);
		for (int i = 0; i < 40000; i++) GameEvents.RaiseEnemyKilled(slimey, default);
		t.That("ten levels and no more", Game.Compendium.Level("slimey") == Balance.CompendiumMaxLevel);
		double bonus = Game.Compendium.DamageBonus("slimey");
		p.Boot();
		t.That("remembered", Game.Compendium.DamageBonus("slimey") == bonus && Game.Compendium.IsSeen("elder_treant") && Game.Compendium.DamageBonus("no_such_enemy") == 0 && Game.Compendium.DamageBonus(null) == 0);
	}
}
