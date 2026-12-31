using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GemTD;
using MetaTests;
using Util.Maths;

/// <summary>
/// Three players live through a year: what the meta side hands them, from where, and whether there's always
/// something just ahead. "--write" puts the result in Docs/balance/reward-budget.md.
/// The fighting is assumed, not simulated: rounds come at the pace the GDD asks for. Whether the board can
/// keep that pace is the balance simulator's question; this answers what the player earns if it does.
/// </summary>
static class MetaYearTest
{
	static readonly Checks t = new();

	class Player
	{
		public string Name;
		/// <summary>Days of the average player's road covered per real day, minutes played, share of days played, share of quests they go out of their way for.</summary>
		public double Pace = 1, Minutes = 40, Attendance = 1, Effort = 0.55;
	}

	class Year
	{
		public readonly Dictionary<string, double> Prisms = new(), Gems = new();
		/// <summary>Dust in rounds' worth at the time, since the amounts themselves grow.</summary>
		public readonly Dictionary<string, double> Dust = new();
		public readonly double[] PrismsByDay = new double[366], DustByDay = new double[366], GemsByDay = new double[366];
		public readonly List<int> AchievementDays = new(), JourneyDays = new();
		public readonly List<string> When = new();
		public int Rounds, DailyDone, WeeklyDone, Reached, Types;
		public List<string> Left;
		public ddouble TotalDust;
		/// <summary>Gold given as a reward, in minutes of the player's own farming.</summary>
		public double GoldMinutes;
	}

	static int Main(string[] args)
	{
		Player average = new() { Name = "Average" }, light = new() { Name = "Light", Pace = 0.69, Minutes = 10, Attendance = 0.85, Effort = 0.3 }, dedicated = new() { Name = "Dedicated", Pace = 1.5, Minutes = 180, Effort = 1 };
		Year a = Live(average);
		Year l = Live(light), d = Live(dedicated);
		if (args.Contains("--when")) foreach ((string name, Year year) in new[] { ("Average", a), ("Light", l), ("Dedicated", d) }) Console.WriteLine($"{name}\n" + string.Join("\n", year.When));

		double total = a.Prisms.Values.Sum();
		t.That("Prisms for the average player: 500 to 700 a year, as the Architect is priced", total >= 500 && total <= 700, total);
		t.That("they trickle: no month below 25 or above a quarter of the year", Months(a.PrismsByDay).All(m => m >= 25 && m <= total / 4), string.Join(" ", Months(a.PrismsByDay)));
		t.That("a first session's worth to spend", a.PrismsByDay[0] >= 8 && a.PrismsByDay[0] <= 25, a.PrismsByDay[0]);
		int gap = Gap(a.AchievementDays), late = Gap(l.AchievementDays);
		// Aimed at two weeks. The slack is for the gem table and the forges, which move these days about.
		t.That("never three weeks without an achievement", gap <= 21, gap);
		t.That("nor six for a light player", late < 42, late);
		t.That("some are still open after a year", a.Left.Count >= 4 && a.Left.Count <= 25, string.Join(", ", a.Left));
		// Nobody here has a Machine Hall, so the step about its parts is passed over.
		t.That("the Journey leads through the first biome", a.JourneyDays.Count == JourneyTable.Steps.Count(s => s.Id != "journey_machine") && a.JourneyDays.Last() <= 30 && a.JourneyDays[13] == 0, string.Join(" ", a.JourneyDays));
		t.That("three times the play is less than twice the Prisms", d.Prisms.Values.Sum() < 2 * total, d.Prisms.Values.Sum());
		t.That("ten minutes a day still earns over half", l.Prisms.Values.Sum() > 0.5 * total, l.Prisms.Values.Sum());
		double gems = (a.Gems.Values.Sum() - a.Gems["Mulligan (the board's)"]) / 365;
		t.That("between one and a half and two gems a day, before the Mulligan's", gems is >= 1.5 and <= 2, gems);

		string page = Page(new[] { (average, a), (light, l), (dedicated, d) });
		if (args.Contains("--write"))
		{
			string root = AppContext.BaseDirectory;
			while (!Directory.Exists(Path.Combine(root, "Docs", "content"))) root = Path.GetDirectoryName(root);
			Directory.CreateDirectory(Path.Combine(root, "Docs", "balance"));
			File.WriteAllText(Path.Combine(root, "Docs", "balance", "reward-budget.md"), page);
		}
		else if (args.Contains("--show")) Console.WriteLine(page);
		return t.Failed;
	}

	const int Stage = Balance.RoundsPerStage;

	static Year Live(Player who)
	{
		Year year = new();
		Pretend p = new Pretend("year-" + who.Name) { Now = new DateTime(2026, 12, 28, 18, 0, 0, DateTimeKind.Utc) }.Boot();
		Random dice = new(11);
		int day = 0;
		GameEvents.GoalDone += goal =>
		{
			if (goal.Id.StartsWith("journey_")) year.JourneyDays.Add(day);
			if (AchievementTable.All.All(x => x.Id != goal.Id)) return;
			year.AchievementDays.Add(day);
			year.When.Add($"day {day + 1}: {goal.Id} {goal.Title}");
		};

		double Prisms() => (double)Game.Wallet.Get(CurrencyKind.Prism);
		void From(string source, Action act)
		{
			double prisms = Prisms(), gems = p.Granted.Where(g => g.Key != GrantReason.Fusion).Sum(g => g.Value);
			ddouble dust = Game.Wallet.Get(CurrencyKind.Dust), gold = Game.Wallet.Get(CurrencyKind.Gold);
			act();
			if (source != "Offline" && !source.StartsWith("Kills")) year.GoldMinutes += (double)((Game.Wallet.Get(CurrencyKind.Gold) - gold) / Rewards.GoldPerMinute);
			double more = Prisms() - prisms, dusty = (double)((Game.Wallet.Get(CurrencyKind.Dust) - dust) / Balance.DustPerRound(Math.Max(1, p.Best))), gifts = p.Granted.Where(g => g.Key != GrantReason.Fusion).Sum(g => g.Value) - gems;
			year.Prisms[source] = year.Prisms.GetValueOrDefault(source) + more;
			year.Dust[source] = year.Dust.GetValueOrDefault(source) + dusty;
			year.Gems[source] = year.Gems.GetValueOrDefault(source) + gifts;
			year.TotalDust += Game.Wallet.Get(CurrencyKind.Dust) - dust;
			year.PrismsByDay[day] += more; year.DustByDay[day] += dusty; year.GemsByDay[day] += gifts;
		}

		DateTime start = p.Now, nextRepeatPick = start;
		for (day = 0; day < 365; day++)
		{
			p.Now = start.AddDays(day);
			if (dice.NextDouble() >= who.Attendance) continue;
			p.GoldRate = Balance.GoldPerMinuteGuess(p.Best);
			p.Tick();
			From("Offline", Game.Offline.Collect);
			From("Daily gem", () => Game.Daily.Claim());
			// Mornings and evenings: whoever is back is seen off again, on the longest errand there is.
			void SeeOff()
			{
				foreach (Errand errand in Game.Errands.Away.Where(Game.Errands.IsBack).ToList()) From("Errands", () => Game.Errands.Collect(errand));
				while (Game.Errands.Away.Count < Game.Errands.Slots && Game.Errands.Free.Any() && Game.Errands.Offers.OrderByDescending(o => o.Def.Hours).First() is Errand next) if (!Game.Errands.Send(next, Game.Errands.Best(next))) break;
			}
			SeeOff();
			p.Now = p.Now.AddHours(10); SeeOff(); p.Now = start.AddDays(day);

			int goal = (int)Balance.TargetRound((day + 1) * who.Pace);
			double speed = p.Best < 10 ? 1 : p.Best < 30 ? 1.6 : 2.3; // Nobody keeps 3x on all the time.
			int rounds = Math.Max(goal - p.Best, (int)(who.Minutes * 0.8 / Balance.RoundMinutes * speed));
			year.Rounds += rounds;
			p.Slots = Math.Min(24, 4 + (int)(Math.Sqrt(year.Prisms.Values.Sum()) / 2.2));
			int from = p.Best;
			for (int r = 0; r < rounds; r++)
			{
				bool push = p.Best < goal && r >= rounds - (goal - from) || p.Best < 10;
				int round = push ? p.Best : Math.Max(0, p.Best / Stage * Stage - Stage) + r % Stage;
				p.Farming = !push;
				p.Speed = speed >= 2 ? 2 : 1;
				From("Kills and first clears", () => p.Play(round, 90, dice.Next(6) == 0 ? 1 : 0, false));
				MetaSystems.Tally.Add("hits", 250);
				MetaSystems.Tally.Add("crits", 15 + 20.0 * day / 365);
				bool first = push && round % Stage == Stage - 1;
				if (first || (!push && round % Stage == Stage - 1 && p.Now >= nextRepeatPick))
				{
					From("Mulligan (the board's)", () => p.Grant(GemPicker.OfTier(Math.Max(1, Balance.GiftTier(p.Best) - (first ? 0 : 1)), dice).Id, GrantReason.Mulligan));
					if (!first) nextRepeatPick = p.Now.AddHours(20);
				}
				if (r == 5 || r == rounds - 1) Housekeeping(p, day, dice);
				if (r < 60 || r % 20 == 0) Collect(From, p);
			}
			if (p.Best % 13 < 3) { p.Round = p.Best; p.Lose(); }
			foreach (Goal quest in Game.Quests.Daily.Concat(Game.Quests.Weekly.Where((_, i) => (day + 3) % 7 / 2 >= i)).ToList())
			{
				// A little out of the way for a quest that's nearly there or takes a minute.
				if (quest.IsDone || dice.NextDouble() >= who.Effort) continue;
				MetaSystems.Tally.Add(KeyOf(quest), quest.Target - quest.Progress);
			}
			p.Tick();
			year.DailyDone += Game.Quests.Daily.Count(q => q.IsDone);
			Collect(From, p);
			if (day % 7 == 6) year.WeeklyDone += Game.Quests.Weekly.Count(q => q.IsDone);
		}
		year.Reached = p.Best;
		year.Types = p.Found.Count;
		year.Left = Game.Achievements.All.Where(x => !x.IsDone).Select(x => x.Title).ToList();
		return year;
	}

	static readonly Dictionary<string, string> keys = QuestTable.Daily.Concat(QuestTable.Weekly).ToDictionary(q => q.Id, q => q.Key);
	static string KeyOf(Goal quest) => string.Format(keys[quest.Id], Game.Run.Zone.Id);

	static void Collect(Action<string, Action> From, Pretend p)
	{
		while (Game.Quests.Journey is { IsDone: true } step) From("Journey", () => { Game.Quests.Claim(step); p.Tick(); });
		foreach (Goal quest in Game.Quests.Daily.Where(q => q.IsDone && !q.Claimed).ToList()) From("Daily quests", () => Game.Quests.Claim(quest));
		foreach (Goal quest in Game.Quests.Weekly.Where(q => q.IsDone && !q.Claimed).ToList()) From("Weekly quests", () => Game.Quests.Claim(quest));
		if (Game.Achievements.Unclaimed > 0) foreach (Goal goal in Game.Achievements.All.Where(q => q.IsDone && !q.Claimed).ToList()) From("Achievements", () => Game.Achievements.Claim(goal));
	}

	/// <summary>Between fights: place, level, fuse, buy, tidy up. Forge levels follow what a day's income buys at the forges' prices.</summary>
	static void Housekeeping(Pretend p, int day, Random dice)
	{
		if (p.Best >= 4) p.Rock();
		p.Freeze(true);
		foreach (GemInstance gem in p.Gems) gem.OnBoard = false;
		foreach (GemInstance gem in p.Gems.OrderByDescending(g => g.Def.Tier).ThenByDescending(g => g.Level).Take(p.Slots).ToList()) p.Place(gem);
		p.TeamsMade = Math.Min(11, p.Best / 60);
		if (p.Best >= 8) while (p.Gems.Count > p.Slots + 4 && p.Fuse()) { }
		p.Freeze(false);
		while (p.Gems.Count > p.Slots + 16) p.Scrap(p.Gems.Where(g => !g.OnBoard).OrderBy(g => g.Def.Tier).First());
		if (p.Best >= 230) MetaSystems.Tally.Best("top_fused", Balance.GiftTier(Math.Max(0, p.Best - 30)));

		int top = 5 + (int)(0.42 * p.Best);
		foreach (GemInstance gem in p.Gems.Where(g => g.OnBoard && g.Level < top * 0.9).ToList()) p.Level(gem, top - gem.Level);
		void Forge(ForgeId id, double level) { if (p.Best < Balance.ForgeOpens(id)) return; for (int i = 0; i < 400 && p.Nodes[id].Sum(n => n.Level) < level; i++) p.Buy(id); }
		if (p.Best < 8) return;
		double g = p.Best, spent = MetaSystems.Tally["seen"];
		Forge(ForgeId.Foundry, 5 + g * 0.85);
		Forge(ForgeId.Attunement, 2 + g * 1.6);
		Forge(ForgeId.Treasury, 1 + g * 0.24);
		Forge(ForgeId.Sanctum, 1 + g * 0.4);
		Forge(ForgeId.GemCutter, g * 0.35);
		if (g >= Balance.PressRound) Forge(ForgeId.Works, g * 0.6);
		Forge(ForgeId.Research, 1 + day * 0.35);
		Forge(ForgeId.Runeforge, g * 0.12);
		Forge(ForgeId.Champion, (g - 400) * 0.03);
		Forge(ForgeId.StarChart, (g - 900) * 0.02);
		Forge(ForgeId.Crucible, (g - 2400) * 0.05);
		Forge(ForgeId.Architect, Math.Sqrt((double)Game.Wallet.Get(CurrencyKind.Prism)) * 1.5);
		if (g >= Balance.ForgeOpens(ForgeId.Runeforge) && MetaSystems.Tally["runes"] < g * 0.25) { GemTD.Rune rune = p.Craft(dice.Next(60) == 0 && g > 300 ? 4 : dice.Next(4)); p.Gems[0].Runes.Add(rune.Uid); }
		p.Tick();
	}

	static IEnumerable<double> Months(double[] days) => Enumerable.Range(0, 12).Select(m => days.Skip(m * 30).Take(30).Sum());

	static int Gap(List<int> days)
	{
		int longest = 0, last = 0;
		foreach (int day in days.Append(365)) { longest = Math.Max(longest, day - last); last = day; }
		return longest;
	}

	static string Page((Player Who, Year Year)[] all)
	{
		StringBuilder page = new();
		(Player average, Year a) = all[0];
		string[] order = { "Kills and first clears", "Offline", "Daily gem", "Daily quests", "Weekly quests", "Errands", "Journey", "Achievements", "Mulligan (the board's)" };
		page.AppendLine("# Reward budget: a year of it");
		page.AppendLine();
		page.AppendLine("Written by `Headless/run.sh MetaYearTest --write`; run that again after changing a table instead of editing this page.");
		page.AppendLine();
		page.AppendLine("Three pretend players go through 365 days with the real wallet, quests, achievements, daily gem and offline code. **The fighting is assumed**: rounds are cleared at the pace of `Balance.TargetRound` (the GDD's table), 90 kills a round, and forge and gem levels follow a rough guess at what income buys. So this is what the meta side pays *if* the pace holds. It doesn't show that the pace holds.");
		page.AppendLine();
		page.AppendLine("Dust is counted in **rounds' worth**: 1 is what clearing one round at the furthest point brings (`Balance.DustPerRound`), because the amounts themselves grow about 45-fold over the year.");
		page.AppendLine();
		page.AppendLine("## The average player, by source");
		page.AppendLine();
		page.AppendLine("| Source | Prisms / year | per day | Gems / year | per day | Dust, rounds' worth / year | per day |");
		page.AppendLine("|---|---|---|---|---|---|---|");
		foreach (string source in order) page.AppendLine($"| {source} | {a.Prisms.GetValueOrDefault(source):N0} | {a.Prisms.GetValueOrDefault(source) / 365:0.0} | {a.Gems.GetValueOrDefault(source):N0} | {a.Gems.GetValueOrDefault(source) / 365:0.00} | {a.Dust.GetValueOrDefault(source):N0} | {a.Dust.GetValueOrDefault(source) / 365:0.0} |");
		page.AppendLine($"| **Total** | **{a.Prisms.Values.Sum():N0}** | **{a.Prisms.Values.Sum() / 365:0.0}** | **{a.Gems.Values.Sum():N0}** | **{a.Gems.Values.Sum() / 365:0.00}** | **{a.Dust.Values.Sum():N0}** | **{a.Dust.Values.Sum() / 365:0.0}** |");
		page.AppendLine();
		page.AppendLine($"In plain dust that comes to {a.TotalDust.PrettyPrint()}. Not counted: gems from zone trophies (11 in the year), research expeditions and the starter gems; dust from scrapping gems.");
		page.AppendLine();
		page.AppendLine("## By month");
		page.AppendLine();
		page.AppendLine("| Month | " + string.Join(" | ", Enumerable.Range(1, 12)) + " |");
		page.AppendLine("|---|" + string.Concat(Enumerable.Repeat("---|", 12)));
		page.AppendLine("| Prisms | " + string.Join(" | ", Months(a.PrismsByDay).Select(m => m.ToString("N0"))) + " |");
		page.AppendLine("| Prisms so far | " + string.Join(" | ", Enumerable.Range(1, 12).Select(m => a.PrismsByDay.Take(m * 30).Sum().ToString("N0"))) + " |");
		page.AppendLine("| Gems | " + string.Join(" | ", Months(a.GemsByDay).Select(m => m.ToString("N0"))) + " |");
		page.AppendLine("| Dust, rounds' worth | " + string.Join(" | ", Months(a.DustByDay).Select(m => m.ToString("N0"))) + " |");
		page.AppendLine("| Achievements done | " + string.Join(" | ", Enumerable.Range(0, 12).Select(m => a.AchievementDays.Count(d => d / 30 == m))) + " |");
		page.AppendLine();
		page.AppendLine("The forges' own year model (`Headless/Tests/ForgesYearTest.cs`) prices the Architect for about 14 Prisms on day 1, 40 by day 7, 90 by day 30, 235 by day 120 and 560 by day 365.");
		page.AppendLine();
		page.AppendLine($"First day: {a.PrismsByDay[0]:0} Prisms, {a.GemsByDay[0]:0} gems. End of week one: {a.PrismsByDay.Take(7).Sum():0} Prisms, {a.GemsByDay.Take(7).Sum():0} gems.");
		page.AppendLine();
		page.AppendLine("## Three players");
		page.AppendLine();
		page.AppendLine("| | " + string.Join(" | ", all.Select(x => x.Who.Name)) + " |");
		page.AppendLine("|---|" + string.Concat(Enumerable.Repeat("---|", all.Length)));
		void Row(string name, Func<Player, Year, string> cell) => page.AppendLine($"| {name} | " + string.Join(" | ", all.Select(x => cell(x.Who, x.Year))) + " |");
		Row("Minutes a day, days played", (w, _) => $"{w.Minutes:0}, {w.Attendance:P0}");
		Row("Assumed pace against the GDD's table", (w, _) => $"{w.Pace:0.00}x");
		Row("Furthest round after 365 days", (_, y) => y.Reached.ToString("N0"));
		Row("Rounds played", (_, y) => y.Rounds.ToString("N0"));
		Row("Prisms", (_, y) => y.Prisms.Values.Sum().ToString("N0"));
		Row("Gems", (_, y) => y.Gems.Values.Sum().ToString("N0"));
		Row("Dust, rounds' worth", (_, y) => y.Dust.Values.Sum().ToString("N0"));
		Row("Daily quests finished", (_, y) => $"{y.DailyDone:N0} of {365 * 3:N0}");
		Row("Weekly quests finished", (_, y) => $"{y.WeeklyDone:N0} of {52 * 3}");
		Row("Achievements done", (_, y) => $"{y.AchievementDays.Count} of {AchievementTable.All.Count}");
		Row("Longest wait for the next achievement", (_, y) => $"{Gap(y.AchievementDays)} days");
		Row("Journey finished on day", (_, y) => y.JourneyDays.Count < JourneyTable.Steps.Length ? "not yet" : (y.JourneyDays.Last() + 1).ToString());
		page.AppendLine();
		page.AppendLine("## Where the numbers live");
		page.AppendLine();
		page.AppendLine("| Reward | Table |");
		page.AppendLine("|---|---|");
		page.AppendLine("| First clears, offline rules, Compendium steps, gift tiers by round | `Game/Meta/BalanceMeta.cs` |");
		page.AppendLine("| Dust per elite, captain and boss, and how it grows | `Game/Forges/Balance.Forges.cs` |");
		page.AppendLine("| Daily gem: week, moons, birthstones | `Game/Meta/DailyTable.cs` |");
		page.AppendLine("| Daily and weekly quests, and what they pay by kind | `Game/Meta/QuestTable.cs` |");
		page.AppendLine("| The Journey | `Game/Meta/JourneyTable.cs` |");
		page.AppendLine("| Achievements | `Game/Meta/AchievementTable.cs` |");
		page.AppendLine();
		page.AppendLine($"Gold rewards are written in minutes of the player's own farming at 1x (daily quest 20, weekly 90, the week's gold days 10 to 20), so they stay in proportion at any point in the year. For the average player they come to {a.GoldMinutes / 365:0} minutes a day, beside the 240 that a full 8 hours offline pays at 50%.");
		return page.ToString().Replace("\r", "");
	}
}
