using System; using System.Collections.Generic; using System.Linq;
using ForgesTests; using GemTD; using TowerDefence.Stats; using Util.Maths; using static ForgesTests.Check;

/// <summary>
/// The power budget behind Docs/balance/power-budget.md: the average player of the GDD, day by day, buying from the
/// real forge tables. A paper model, not the balance simulator: fights are one comparison of power against enemy
/// health, and everything another area owns (kills, tiers, Prisms, Dust drops) is an assumption listed at the top.
/// Arguments: "days" prints every tenth day, "news" what opens when, "path" holds the player on the target curve and prints power less
/// need, which is the quickest way to see where a table over- or undershoots. Then minutes per session (20) and days (365).
/// </summary>
static class ForgesYearTest
{
	#region Assumptions about the rest of the game

	const double RoundSeconds = 70, Awake = 13; // two sessions a day, 13 h and 11 h apart
	static double SessionMinutes = 20;
	/// <summary>2x opens at round 10 and 3x at 30; a session isn't all fighting.</summary>
	static double Speed(int g) => g < 10 ? 1 : 0.8 * (g < 30 ? 2 : 3);
	/// <summary>Part of the money that goes on Core health, storage and plain misjudgement.</summary>
	const double Wasted = 0.25;
	/// <summary>Board power needed at round g, in starting boards (four tier-1 gems at level 1).</summary>
	static double Need(double g) => Math.Log2((double)Balance.HealthScale(g)) + 0.5;
	/// <summary>Average tier on the board by day: gems arrive with time, not with Gold.</summary>
	static double Tier(double day) => Between(day, (0, 1), (1, 1.5), (3, 1.9), (7, 2.4), (14, 2.9), (30, 3.6), (60, 4.3), (90, 4.8), (180, 5.6), (270, 6.1), (365, 6.5));
	static double Found(double day) => Between(day, (0, 4), (1, 8), (7, 20), (30, 42), (90, 68), (180, 88), (365, 108));
	/// <summary>All the Prisms earned by then: first clears, quests, streaks, achievements.</summary>
	static double Prisms(double day, int best) => 4 + best / 10 + best / 100 * 5 + 0.8 * day + 5 * Math.Sqrt(day);
	/// <summary>Elites' worth of Dust per round fought, and what share of that the offline trickle pays.</summary>
	const double DustPerRound = 1.6, OfflineDust = 0.05;

	static double Between(double at, params (double x, double y)[] points)
	{
		for (int i = 1; i < points.Length; i++) if (at <= points[i].x) return points[i - 1].y + (points[i].y - points[i - 1].y) * (at - points[i - 1].x) / (points[i].x - points[i - 1].x);
		return points.Last().y;
	}

	#endregion Assumptions about the rest of the game

	static readonly (int day, int g)[] target = { (1, 40), (3, 75), (7, 120), (14, 175), (30, 270), (60, 390), (90, 490), (180, 730), (270, 920), (365, 1100) };
	static double TargetAt(double day) => Between(day, new[] { (0.0, 0.0) }.Concat(target.Select(t => ((double)t.day, (double)t.g))).ToArray());
	static readonly string[] sources = { "Gem level", "Gem tier", "Board slots", "Foundry", "Attunement", "Architect (rest)", "Gem Cutter", "Runes", "Research", "Sanctum" };

	class Average
	{
		public readonly Bench B = new Bench(false, 0); ForgeSet F => B.Set;
		public double Day; public int G; public double Level = 1, PrismsSeen; readonly double[] mastery = new double[8]; readonly DateTime start;
		readonly Dictionary<ForgeNode, Func<double>> worth = new(); double runeScore; public double GoldDoublings;
		double T => Tier(Day); int Slots => Balance.StartingBoardSlots + (int)F.Architect.Value("slots"); double Types => Math.Max(1, 0.6 * Slots);

		public Average()
		{
			start = B.Now; B.Wallet.Set(CurrencyKind.Gold, Balance.StartingGold); F.Runeforge.Random = new System.Random(4); F.Research.Random = new System.Random(4);
			foreach (GemDef gem in GemLibrary.All) B.Inventory.Found.Add(gem.Id);
		}

		static double Log(double fraction) => Math.Log2(1 + fraction);
		double V(Player.Forge forge, string id) => forge.Value(id);

		/// <summary>Doublings of board power from each source, in the order of sources.</summary>
		public double[] Power()
		{
			Player.Foundry f = F.Foundry; ResearchLab r = F.Research; Sanctum s = F.Sanctum; Architect a = F.Architect;
			double raw = 1 + V(f, "attack_speed"), speed = (double)StatCaps.Limit(StatType.AttackSpeed, 1, raw);
			double Crit(double chance, double extra) => 1 + Math.Min(1, 0.05 + chance) * (0.5 + extra);
			// Half the board is the favourite element, the rest split between two more.
			double attuned = 0.5 * (1 + V(F.Attunement, "fire")) + 0.3 * (1 + V(F.Attunement, "ice")) + 0.2 * (1 + V(F.Attunement, "nature"));
			int tier = (int)Math.Round(T); double lineage = V(F.GemCutter, "lineage"), cut = MasteryAt(tier, mastery[tier]) + lineage * (tier > 1 ? MasteryAt(tier - 1, mastery[tier - 1]) : 0);
			return new[]
			{
				(Level - 1) * Math.Log2(Balance.GemAttackPerLevel),
				(T - 1) * Math.Log2(Balance.PowerPerTier),
				Math.Log2(Slots / (double)Balance.StartingBoardSlots),
				Log(V(f, "attack")) + Math.Log2(speed) + Math.Log2(Crit(V(f, "crit_chance"), V(f, "crit_damage") + V(f, "momentum") * (G / 100)) / Crit(0, 0)) + Log(V(f, "range")) + Log(0.4 * V(f, "giant_slayer"))
					+ Log(V(f, "tempering") * Math.Floor(Level / 10)) + Log(V(f, "medley") * Types) + Log(0.08 * V(f, "opening_blow")) + Log(V(f, "masterwork")) + Log(V(f, "perfection")),
				Math.Log2(attuned) + Log(V(F.Attunement, "harmony")) + Log(0.8 * V(F.Attunement, "duality")) + Log(0.35 * V(F.Attunement, "weakness")),
				Log(0.02 * V(a, "rocks")) + Log(0.4 * V(a, "cornerstone")) + Log(V(a, "grand_design")),
				Log(cut) + Log(0.7 * V(F.GemCutter, "twin_cut")) + Log(0.3 * V(F.GemCutter, "grand_cut")) + Log(0.9 * V(F.GemCutter, "signature")),
				Log(runeScore * (1 + V(F.Runeforge, "rune_power"))) + Log(V(F.Runeforge, "chorus") * 3),
				Log(0.3 * V(r, "executioner")) + Log(V(r, "curator") * Found(Day)) + Log(0.5 * V(r, "open_wounds")) + Log(0.6 * V(r, "kinship")) + Log(V(r, "cartography") * (G / 100)) + Log(0.12 * V(r, "skyward"))
					+ Log(V(r, "theory")) + Log(0.25 * V(r, "solitude")) + Log(0.4 * V(r, "last_fire")),
				Log(0.3 * V(s, "hallowed_ground")) + Log(0.8 * V(s, "vigil")) + Log(0.1 * V(s, "last_stand")) + Log(0.3 * V(s, "beacon")),
			};
		}

		static double MasteryAt(int tier, double level) => level < 1 ? 0 : Row(tier).ValueAt((int)level) + (level >= 10 ? 0.2 : 0) + (level >= 25 ? 0.25 : 0) + (level >= 50 ? 0.5 : 0);
		static ForgeNode Row(int tier) => Game.GemCutter.MasteryOf(new[] { "", "ruby", "carnelian", "opal", "high4", "high5", "high6", "high7" }[tier]);

		double Total => Power().Sum();

		/// <summary>What one more level is worth, in doublings, by simply trying it.</summary>
		double Gain(ForgeNode node) { double before = Total; node.Level++; double after = Total; node.Level--; return after - before; }

		/// <summary>Buys whatever gives most for its price until nothing sensible is affordable. Everything is weighed as a share of what the player earns in a day.</summary>
		void Shop(CurrencyKind kind, double income)
		{
			for (int guard = 0; guard < 400; guard++)
			{
				double have = (double)B.Wallet.Get(kind), best = 0; Action buy = null;
				// Prisms are saved up for the thing wanted most; the other two flow fast enough to spend on what's in reach.
				void Offer(double cost, double gain, Action take) { if ((cost <= have || kind == CurrencyKind.Prism) && gain / cost > best) { best = gain / cost; buy = cost <= have ? take : null; } }

				foreach (Player.Forge forge in F.All)
				{
					if (forge == F.Research || forge == F.Runeforge) continue;
					foreach (ForgeNode node in Listed(forge))
					{
						if (node.Currency != kind || node.IsMaxed || !forge.IsUnlocked(node)) continue;
						double cost = (double)forge.Cost(node), gain = Indirect(node, cost, income) ?? Gain(node);
						if (gain > 0) Offer(cost, gain, () => forge.Buy(node));
					}
				}
				if (kind == CurrencyKind.Gold)
				{
					double cost = Slots * Balance.GemLevelBaseCost * Math.Pow(Balance.GemLevelCostGrowth, Level - 1) * Math.Pow(Balance.PowerPerTier, T - 1);
					Offer(cost, Math.Log2(Balance.GemAttackPerLevel), () => { B.Wallet.TrySpend(kind, cost); Level++; });
				}
				if (kind == CurrencyKind.Dust)
				{
					int tier = (int)Math.Round(T); double cost = Types * (double)Row(tier).CostAt((int)mastery[tier]) * (1 - F.GemCutter.Value("fine_tools")), before = Total; mastery[tier]++; double gain = Total - before; mastery[tier]--;
					Offer(cost, gain, () => { B.Wallet.TrySpend(kind, cost); mastery[tier]++; });
				}
				if (buy == null) return;
				buy();
			}
		}

		static IEnumerable<ForgeNode> Listed(Player.Forge forge) => forge is GemCutter ? forge.Nodes.Where(n => !GemLibrary.TryGet(n.Id, out _)).ToList() : forge.Nodes;

		/// <summary>Nodes that pay in something other than power. Income is worth buying when it earns itself back within about four days.</summary>
		double? Indirect(ForgeNode node, double cost, double income)
		{
			double next = node.ValueAt(node.Level + 1) - node.Value;
			switch (node.Id)
			{
				case "gold_gain": return next / (1 + node.Value) * income * 4 > cost ? 1 : 0;
				case "offline_rate": return cost < 0.3 * income ? 1 : 0;
				case "offline_cap": return node.Level < 5 && cost < 0.3 * income ? 1 : 0;
				case "boss_dust": case "prospecting": case "stage_purse": case "flawless": case "bounty": return cost < 0.03 * income ? 1 : 0;
				case "lucky_kills": case "mint": return cost < 0.1 * income ? 1 : 0;
				case "fine_tools": case "lineage": return cost < 0.2 * income ? 1 : 0;
				case "slots": return 3 * Gain(node); case "sockets": return 0.6; case "rocks": case "storage": case "mulligan_choices": case "mulligan_rerolls": return 0.25;
				case "core_health": case "core_regen": case "second_chance": case "thorn_pulse": return 0;
				default: return null;
			}
		}

		double Rate => 1 + F.Treasury.Value("gold_gain");
		/// <summary>What only play brings in: lucky kills and bounties, stage purses, flawless rounds. Time away earns by the plain rate.</summary>
		double Playing => 1 + F.Treasury.Value("lucky_kills") * (Treasury.LuckyPays - 1 + F.Treasury.Value("mint")) + 0.25 * F.Treasury.Value("bounty") + (F.Treasury.Value("stage_purse") / 10 + 0.7 * F.Sanctum.Value("flawless")) / (RoundSeconds / 60);
		double GoldPerRound => Balance.KillsPerRound * Balance.BaseGold * (double)Balance.GoldScale(Math.Max(0, G - 5)) * Rate;
		double DustNow => (double)Balance.DustScale(G) * (DustPerRound * (1 + F.Treasury.Value("boss_dust")) + F.Treasury.Value("prospecting"));

		void Earn(double rounds, double dustShare, double extra = 1)
		{
			B.Wallet.Add(CurrencyKind.Gold, GoldPerRound * rounds * extra * (1 - Wasted));
			B.Wallet.Add(CurrencyKind.Dust, DustNow * rounds * dustShare * (1 - Wasted));
			double prisms = Prisms(Day, G); B.Wallet.Add(CurrencyKind.Prism, Math.Max(0, prisms - PrismsSeen)); PrismsSeen = Math.Max(prisms, PrismsSeen);
		}

		public void Session(double hoursAway)
		{
			double away = Math.Min(hoursAway, Balance.OfflineCapHours + F.Treasury.Value("offline_cap")) * 3600 / RoundSeconds * (Balance.OfflineEfficiency + F.Treasury.Value("offline_rate"));
			Earn(away, OfflineDust);
			double perDay = 24 * 3600 / RoundSeconds * 0.4;
			for (int minute = 0; minute < SessionMinutes; minute++)
			{
				double rounds = 60 * Speed(G) / RoundSeconds; progress += rounds;
				while (progress >= 1) { progress--; if (Total >= Need(G)) G++; }
				if (OnTarget) G = (int)TargetAt(sessions / 2.0 + (minute + 1) / SessionMinutes / 2);
				B.Run.Best = G; Earn(rounds, 1, Playing);
				if (minute % 5 == 0)
				{
					Craft();
					Study();
				}
				Shop(CurrencyKind.Gold, GoldPerRound * perDay); Shop(CurrencyKind.Dust, DustNow * 80); Shop(CurrencyKind.Prism, 3);
			}
			B.Now += TimeSpan.FromMinutes(SessionMinutes); Day = (B.Now - start).TotalDays;
			GoldDoublings = Math.Log2(Rate); sessions++;
		}
		double progress; int sessions;
		/// <summary>Holds the player on the GDD's curve whatever their power, to read off by how much the tables over- or undershoot it.</summary>
		public bool OnTarget;

		/// <summary>A third of the Dust goes on runes, their nodes included. The best ones are worn, the rest melted.</summary>
		void Craft()
		{
			Runeforge forge = F.Runeforge; double budget = (double)B.Wallet.Get(CurrencyKind.Dust) * 0.33;
			foreach (string id in new[] { "rune_power", "rune_luck", "ancient", "chorus" })
			{
				ForgeNode node = forge.Node(id); if (forge.IsUnlocked(node) && !node.IsMaxed && (double)forge.Cost(node) < budget * 0.4) { budget -= (double)forge.Cost(node); forge.Buy(node); }
			}
			int worn = (int)Math.Round(Slots * (RuneTable.SocketsByTier[(int)Math.Round(T) - 1] + (Level >= RuneTable.SocketLevel ? 1 : 0) + F.Architect.Value("sockets")));
			for (int i = 0; i < 30 && budget > (double)forge.CraftCost; i++)
			{
				budget -= (double)forge.CraftCost;
				if (forge.Craft() == null) break;
			}
			List<Rune> ranked = forge.Runes.OrderByDescending(Score).ToList();
			foreach (Rune rune in ranked.Skip(Math.Min(worn, forge.RuneCapacity - 5))) forge.Melt(rune);
			if (forge.RuneCapacity < worn + 5) forge.Buy(forge.Node("rune_capacity"));
			runeScore = forge.Runes.OrderByDescending(Score).Take(worn).Sum(Score) / Slots;
		}
		static double Score(Rune rune) => rune.Affixes.Sum(a => a.Value * (a.Key switch { "keen" => 1, "swift" => 1, "far" => 0.8, "lucky" => 1.2, "cruel" => 0.25, "attuned" => 0.6, "giant" => 0.4, "jackal" => 0.5, "reaper" => 0.3, "hermit" => 0.4, "kindred" => 0.5, _ => 0.1 }));

		/// <summary>Keeps the queue full with whatever gives most per hour, desks and speed first.</summary>
		void Study()
		{
			ResearchLab lab = F.Research; lab.Settle();
			for (int i = 0; i < 8 && lab.Running.Count < lab.QueueSlots; i++)
			{
				double dust = (double)B.Wallet.Get(CurrencyKind.Dust);
				ForgeNode pick = lab.Nodes.Where(n => lab.Affordable(n) > 0 && (double)lab.Cost(n) < 0.5 * dust).OrderByDescending(n =>
				{
					double hours = lab.Duration(n).TotalHours + 0.3;
					return n.Id switch { "desk" => 50 / hours, "shelf" => 10 / hours, "swift_study" => 0.03 / hours, "expedition" => 0.0001, "royalties" => 0.002 / hours, _ => Gain(n) / hours };
				}).FirstOrDefault();
				if (pick == null || !lab.Start(pick)) return;
			}
		}

		public void Stock() { foreach (Player.Forge forge in F.All) Console.WriteLine($"  {forge.Name}: {string.Join(", ", Listed(forge).Select(n => $"{n.Id} {n.Level}{(n.MaxLevel > 0 ? "/" + n.MaxLevel : "")}"))}"); Console.WriteLine($"  gem level {Level}, mastery {string.Join("/", mastery.Skip(1))}, runes {F.Runeforge.Runes.Count}, dust {(double)B.Wallet.Get(CurrencyKind.Dust):0}, prisms {(double)B.Wallet.Get(CurrencyKind.Prism):0}"); }
	}

	/// <summary>Days on which something opened: a forge node, a zone, a board slot, a tier.</summary>
	static readonly SortedDictionary<int, string> news = new() { [0] = "start" };
	static void News(Average p, int day, int slots, int before)
	{
		List<string> what = p.B.Set.All.SelectMany(f => f.Nodes).Where(n => n.UnlockRound > before && n.UnlockRound <= p.G).Select(n => n.Id).ToList();
		if (p.G / 100 > before / 100) what.Add($"zone {p.G / 100 + 1}");
		if (p.B.Set.Architect.Node("slots").Level > slots) what.Add("slot");
		if (Math.Floor(Tier(day)) > Math.Floor(Tier(day - 1))) what.Add($"tier {Math.Floor(Tier(day))}");
		if (what.Count > 0) news[day] = string.Join(", ", what);
	}

	static int Main(string[] args)
	{
		string mode = args.FirstOrDefault() ?? "";
		if (args.Length > 1) SessionMinutes = double.Parse(args[1]);
		Average p = new Average { OnTarget = mode == "path" }; Dictionary<int, (int g, double[] power, double gold)> at = new(); List<int> reached = new() { 0 };
		for (int day = 1; day <= (args.Length > 2 ? int.Parse(args[2]) : 365); day++)
		{
			int before = p.G, slotsBefore = p.B.Set.Architect.Node("slots").Level;
			p.Session(day == 1 ? 0 : 24 - Awake); p.B.Now += TimeSpan.FromHours(Awake);
			p.Session(Awake); p.B.Now += TimeSpan.FromHours(24 - Awake) - TimeSpan.FromMinutes(2 * SessionMinutes);
			News(p, day, slotsBefore, before);
			at[day] = (p.G, p.Power(), p.GoldDoublings); reached.Add(p.G);
			if (mode == "days" && (day <= 10 || day % 10 == 0)) Console.WriteLine($"  day {day}: g {p.G}, power {at[day].power.Sum():0.0} of {Need(p.G):0.0}, " + string.Join(" ", at[day].power.Select(x => x.ToString("0.0"))));
		}
		if (mode != "") p.Stock();
		List<int> openings = news.Keys.ToList(); int gap = openings.Zip(openings.Skip(1), (a, b) => b - a).Max();
		if (mode == "news") foreach (var item in news) Console.WriteLine($"  day {item.Key}: {item.Value}");
		Console.WriteLine($"  longest wait for something new: {gap} days");
		if (mode == "path")
		{
			// What each source adds over every 10 rounds, in the stretch before each day. Together they have to come to one doubling once health has gone exponential.
			(int from, int to)[] spans = { (0, 1), (14, 30), (60, 90), (150, 180), (320, 365) };
			double Added(int source, (int from, int to) span) => (at[span.to].power[source] - (span.from == 0 ? 0 : at[span.from].power[source])) / (at[span.to].g - (span.from == 0 ? 0 : at[span.from].g)) * 10;
			Console.WriteLine($"| Doublings per 10 rounds | {string.Join(" | ", spans.Select(x => $"To day {x.to}"))} |\n|---|{string.Concat(spans.Select(x => "---|"))}");
			for (int i = 0; i < sources.Length; i++) Console.WriteLine($"| {sources[i]} | {string.Join(" | ", spans.Select(x => Added(i, x).ToString("0.00")))} |");
			Console.WriteLine($"| **Together** | {string.Join(" | ", spans.Select(x => $"**{Enumerable.Range(0, sources.Length).Sum(i => Added(i, x)):0.00}**"))} |");
			Console.WriteLine($"| Enemy health | {string.Join(" | ", spans.Select(x => ((Need(at[x.to].g) - (x.from == 0 ? 0 : Need(at[x.from].g))) / (at[x.to].g - (x.from == 0 ? 0 : at[x.from].g)) * 10).ToString("0.00")))} |");
		}
		if (mode == "path") Console.WriteLine("  power less need, on the target curve: " + string.Join("  ", new[] { 1, 2, 3, 5, 7, 10, 14, 21, 30, 45, 60, 90, 120, 150, 180, 225, 270, 320, 365 }.Select(d => $"d{d} {at[d].power.Sum() - Need(at[d].g):+0.0;-0.0}")));

		int[] days = { 1, 7, 30, 90, 180, 365 };
		Console.WriteLine($"| Doublings of power | {string.Join(" | ", days.Select(d => $"Day {d}"))} |\n|---|{string.Concat(days.Select(d => "---|"))}");
		for (int i = 0; i < sources.Length; i++) Console.WriteLine($"| {sources[i]} | {string.Join(" | ", days.Select(d => at[d].power[i].ToString("0.0")))} |");
		Console.WriteLine($"| **Total** | {string.Join(" | ", days.Select(d => $"**{at[d].power.Sum():0.0}**"))} |");
		Console.WriteLine($"| Treasury, in Gold | {string.Join(" | ", days.Select(d => at[d].gold.ToString("0.0")))} |");
		Console.WriteLine($"| Furthest round | {string.Join(" | ", days.Select(d => at[d].g))} |");
		Console.WriteLine("  target: " + string.Join("  ", target.Select(x => $"day {x.day}: {at[x.day].g}/{x.g}")));

		if (mode != "") return 0;
		// Loose on purpose: the balance simulator does the real tuning. These only catch a table edit that breaks the shape of the year.
		foreach (var (day, g) in target.Where(x => x.day >= 30)) T($"day {day} is within a fifth of the target", Math.Abs(at[day].g - g) <= 0.2 * g, $"{at[day].g} for {g}");
		T("the first month doesn't run away", at[7].g < 200 && at[14].g < 260);
		T("it never goes flat", Enumerable.Range(1, 11).All(month => at[month * 30 + 30].g - at[month * 30].g >= 25));
		T("and each quarter is slower than the last", at[90].g > at[180].g - at[90].g && at[180].g - at[90].g > at[270].g - at[180].g && at[270].g - at[180].g > at[360].g - at[270].g);
		T("something new opens at least every three weeks", gap <= 21, $"{gap} days");
		T("every source has grown by the end of the year, and none carries more than half", Enumerable.Range(0, sources.Length).All(i => at[365].power[i] > at[30].power[i] && at[365].power[i] < 0.5 * at[365].power.Sum()));
		return Bad;
	}
}
