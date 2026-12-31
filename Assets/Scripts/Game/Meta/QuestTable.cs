using System;
using System.Collections.Generic;
using System.Linq;
using Util.Maths;

namespace GemTD
{
	/// <summary>One of each is picked, so a day is never three times the same errand.</summary>
	public enum QuestKind { Fight, Build, Wild }

	/// <summary>One row of the daily or weekly pool.</summary>
	public class QuestDef
	{
		public string Id, Title, Icon;
		public QuestKind Kind;
		/// <summary>{0} is the number, {1} the zone.</summary>
		public string Text;
		/// <summary>What is counted, see Tally. {0} is the zone id.</summary>
		public string Key;

		/// <summary>A plain number...</summary>
		public double Count;
		/// <summary>...or this many rounds' worth of whatever it is, at the player's own pace: Typical per round until they have one.</summary>
		public double Rounds, Typical;
		/// <summary>What sets that pace, when it isn't Key itself.</summary>
		public string PaceKey;
		/// <summary>...or this many minutes' worth of gold.</summary>
		public double GoldMinutes;

		/// <summary>Whether it fits this player today. It has to stay doable once picked, whatever they do next.</summary>
		public Func<bool> Can = () => true;
	}

	/// <summary>
	/// The daily and weekly pools. What makes a quest impossible is always something missing (nothing to
	/// fuse, a full research queue, a forge with nothing left to sell), so each row that depends on such a
	/// thing asks for it in Can. Fighting quests need no such care: any stage already reached can be replayed.
	/// </summary>
	public static class QuestTable
	{
		public static readonly QuestDef[] Daily = Pool(false).ToArray();
		public static readonly QuestDef[] Weekly = Pool(true).ToArray();

		#region Rewards

		// Prisms are counted out by the week: the Architect's prices (Game/Forges) assume some 550 to 600 a year from everywhere.

		/// <summary>By kind: fighting pays gold, building pays dust, and the odd one out pays a gem every other day.</summary>
		public static List<Reward> DailyRewards(QuestKind kind, int day) => kind switch
		{
			QuestKind.Fight => new() { Rewards.GoldMinutes(20) },
			QuestKind.Build => new() { Rewards.DustRounds(10) },
			_ => new() { day % 2 == 0 ? Rewards.FittingGem(-1) : Rewards.DustRounds(12) },
		};

		public static List<Reward> WeeklyRewards(QuestKind kind) => kind switch
		{
			QuestKind.Fight => new() { Rewards.Prisms(1), Rewards.GoldMinutes(90) },
			QuestKind.Build => new() { Rewards.Prisms(1), Rewards.DustRounds(45) },
			_ => new() { Rewards.Prisms(1), Rewards.FittingGem() },
		};

		#endregion Rewards

		static IEnumerable<QuestDef> Pool(bool weekly)
		{
			// Same errands, two sizes: a day's worth, and a week's worth of about four and a half such days.
			QuestDef Fight(string id, string title, string icon, string text, string key, double count = 0, double rounds = 0, double typical = 0, double goldMinutes = 0, Func<bool> can = null) =>
				Row(QuestKind.Fight, id, title, icon, text, key, count, rounds, typical, goldMinutes, can);
			QuestDef Build(string id, string title, string icon, string text, string key, double count, Func<bool> can = null) =>
				Row(QuestKind.Build, id, title, icon, text, key, count, 0, 0, 0, can);
			QuestDef Wild(string id, string title, string icon, string text, string key, double count, Func<bool> can = null) =>
				Row(QuestKind.Wild, id, title, icon, text, key, count, 0, 0, 0, can);
			QuestDef Row(QuestKind kind, string id, string title, string icon, string text, string key, double count, double rounds, double typical, double goldMinutes, Func<bool> can) => new()
			{
				Id = (weekly ? "week_" : "day_") + id, Kind = kind, Title = title, Icon = icon, Text = text, Key = key,
				PaceKey = key == "kills:zone:{0}" ? "kills" : key, Count = count, Rounds = rounds, Typical = typical, GoldMinutes = goldMinutes, Can = can ?? (() => true),
			};
			double By(double day, double week) => weekly ? week : day;

			#region Fight

			yield return Fight("kills", "Rush Hour", "kill", "Defeat {0} enemies", "kills", rounds: By(10, 60), typical: 40);
			yield return Fight("kills_many", "Standing Room Only", "kill", "Defeat {0} enemies", "kills", rounds: By(18, 100), typical: 40);
			yield return Fight("rounds", "One More Round", "round", "Clear {0} rounds", "rounds", By(10, 60));
			yield return Fight("rounds_many", "The Long Shift", "round", "Clear {0} rounds", "rounds", By(18, 100));
			yield return Fight("elites", "Picking on Someone Bigger", "elite", "Defeat {0} elites", "kills:Elite", rounds: By(9, 50), typical: 1, can: () => ElitesAbout);
			yield return Fight("specials", "Odd Ones Out", "special", "Defeat {0} special enemies", "kills:Special", rounds: By(9, 50), typical: 2, can: () => CanMeet(d => d.Role == EnemyRole.Special));
			yield return Fight("flyers", "No-Fly Zone", "wing", "Defeat {0} flying enemies", "kills:flying", rounds: By(6, 35), typical: 3, can: () => HereAre(d => d.Flying));
			yield return Fight("zone", "Local Trouble", "zone", "Defeat {0} enemies in {1}", "kills:zone:{0}", rounds: By(10, 55), typical: 40, can: () => Game.Run?.Zone != null);
			yield return Fight("clean", "Spotless", "shield", "Clear {0} rounds without a leak", "clean_rounds", By(5, 30));
			yield return Fight("clean_many", "Not One Past", "shield", "Clear {0} rounds without a leak", "clean_rounds", By(9, 50));
			yield return Fight("stage", "Stage Presence", "stage", weekly ? "Clear {0} stages" : "Clear a whole stage", "stages", By(1, 6));
			yield return Fight("crits", "Sharp Edges", "crit", "Land {0} critical hits", "crits", rounds: By(9, 50), typical: 15, can: () => Did("crits"));
			yield return Fight("hits", "Trigger Happy", "hit", "Land {0} hits", "hits", rounds: By(10, 60), typical: 200, can: () => Did("hits"));
			yield return Fight("fast", "In a Hurry", "speed", "Clear {0} rounds at double speed or faster", "fast_rounds", By(6, 35), can: () => Game.Run != null && Game.Run.MaxSpeed >= 2);
			yield return Fight("farm", "Honest Work", "farm", "Clear {0} rounds while farming", "farm_rounds", By(6, 30), can: () => Best >= Balance.RoundsPerStage);
			yield return Fight("boss", "Regicide", "boss", weekly ? "Defeat {0} zone bosses" : "Defeat a zone boss", "kills:Boss", By(1, 3), can: () => Best >= Balance.RoundsPerZone);
			yield return Fight("gold", "Payday", "gold", "Earn {0} gold", "gold_earned", goldMinutes: By(15, 120));

			#endregion Fight

			#region Build

			yield return Build("levels", "A Little Polish", "level", "Raise gems by {0} levels", "levels", By(8, 40), () => RoomToLevel(By(8, 40)));
			yield return Build("levels_many", "Mirror Finish", "level", "Raise gems by {0} levels", "levels", By(16, 80), () => RoomToLevel(By(16, 80)));
			yield return Build("fuse", "Two Become One", "fuse", weekly ? "Fuse {0} times" : "Fuse gems once", "fused", By(1, 4), () => CanFuse(By(1, 4)));
			yield return Build("fuse_many", "Melting Pot", "fuse", "Fuse {0} times", "fused", By(2, 7), () => CanFuse(By(2, 7)));
			yield return Build("foundry", "Hammer Time", "forge_foundry", "Buy {0} upgrades at the Foundry", "forge:Foundry", By(3, 12), () => Sells(ForgeId.Foundry, By(3, 12)));
			yield return Build("attunement", "In Tune", "forge_attunement", "Buy {0} upgrades at the Attunement Altar", "forge:Attunement", By(2, 8), () => Sells(ForgeId.Attunement, By(2, 8)));
			yield return Build("treasury", "Money Makes Money", "forge_treasury", weekly ? "Buy {0} upgrades at the Treasury" : "Buy an upgrade at the Treasury", "forge:Treasury", By(1, 4), () => Sells(ForgeId.Treasury, By(1, 4)));
			yield return Build("sanctum", "Take Heart", "forge_sanctum", weekly ? "Buy {0} upgrades at the Core Sanctum" : "Buy an upgrade at the Core Sanctum", "forge:Sanctum", By(1, 4), () => Sells(ForgeId.Sanctum, By(1, 4)));
			yield return Build("works", "Grease Monkey", "forge_works", weekly ? "Buy {0} upgrades at the Machine Hall" : "Buy an upgrade at the Machine Hall", "forge:Works", By(1, 4), () => Sells(ForgeId.Works, By(1, 4)));
			yield return Build("cutter", "A Steady Hand", "forge_gemcutter", weekly ? "Buy {0} upgrades from the Gem Cutter" : "Buy an upgrade from the Gem Cutter", "forge:GemCutter", By(1, 4), () => Sells(ForgeId.GemCutter, By(1, 4)));
			yield return Build("any_forge", "Regular Customer", "forge", "Buy {0} upgrades at any forge", "forge", By(4, 20), () => Sells(ForgeId.Foundry, By(4, 20)) || Sells(ForgeId.Attunement, By(4, 20)));
			yield return Build("runes", "The Small Print", "rune", weekly ? "Craft {0} runes" : "Craft a rune", "runes", By(1, 4), () => CanCraft(By(1, 4)));
			yield return Build("scrap", "Spring Cleaning", "scrap", weekly ? "Scrap {0} spare gems" : "Scrap a spare gem", "scrapped", By(1, 4), () => Spares >= By(4, 8));

			#endregion Build

			#region Wild

			yield return Wild("freeze", "Cold Snap", "freeze", "Freeze the game {0} times", "freezes", By(2, 10));
			yield return Wild("frozen_place", "Still Life", "freeze", "Place {0} gems while the game is frozen", "frozen_placed", By(2, 10));
			yield return Wild("place", "Interior Design", "place", "Place or move gems {0} times", "placed", By(4, 20));
			yield return Wild("rocks", "Landscaping", "rock", "Lay {0} rocks", "rocks", By(2, 9), () => Game.Board != null && Game.Board.RockLimit > 0);
			yield return Wild("mono", "Monochrome", "element", "Clear {0} rounds with gems of a single element", "mono_rounds", By(3, 12));
			yield return Wild("spare", "Less Is More", "slot", "Clear {0} rounds with a board slot left empty", "spare_rounds", By(3, 12), () => Game.Inventory != null && Game.Inventory.BoardSlots > 1);
			yield return Wild("full", "Full House", "slot", "Clear {0} rounds with every board slot filled", "full_rounds", By(5, 25), () => Game.Inventory != null && Game.Inventory.All.Count >= Game.Inventory.BoardSlots);
			yield return Wild("rainbow", "All the Colours", "element", "Clear {0} rounds with five elements on the board", "rainbow_rounds", By(3, 12), CanRainbow);
			yield return Wild("frozen_fuse", "Cold Fusion", "fuse", weekly ? "Fuse {0} times while the game is frozen" : "Fuse gems while the game is frozen", "frozen_fused", By(1, 3), () => CanFuse(By(1, 3)));
			yield return Wild("discover", "Never Seen That One", "gem", "Discover a new kind of gem", "new_types", 1, CanDiscover);
			yield return Wild("bestiary", "Field Notes", "book", weekly ? "Raise {0} levels in the Compendium" : "Raise a level in the Compendium", "compendium_levels", By(1, 4), () => CompendiumRoom >= By(6, 24));

			if (!weekly) yield break;
			// Things a single day has no room for. These need days, so only a week with days enough offers them.
			yield return Wild("days", "Good Company", "calendar", "Play on {0} different days", "days", 4, () => DaysLeft >= 6);
			yield return Wild("daily_gems", "Gem of the Day", "daily", "Claim {0} daily gems", "daily", 4, () => DaysLeft >= 6);
			yield return Wild("errands", "Errand Runner", "quest", "Finish {0} daily quests", "goals:day", 8, () => DaysLeft >= 6);
			yield return Wild("offline", "While You Were Out", "offline", "Collect offline earnings {0} times", "offline", 4, () => DaysLeft >= 6 && Did("offline"));
			yield return Build("research", "Do Your Homework", "forge_research", "Start {0} research projects", "research_started", 2, () => DaysLeft >= 6 && CanResearch(2));

			#endregion Wild
		}

		#region Fit

		static int Best => Rewards.BestRound;
		/// <summary>Set by Quests while it picks, today included.</summary>
		public static int DaysLeft = 7;
		/// <summary>Set by Quests: what the player has done.</summary>
		public static Tally Tally;

		static bool Did(string key) => Tally != null && Tally[key] > 0;

		/// <summary>In the zone the player is in, as far as they've got in it: the later stages bring kinds the first ones don't have.</summary>
		static bool HereAre(Func<EnemyDef, bool> kind)
		{
			IRunLoop run = Game.Run;
			if (run?.Zone == null) return false;
			int stage = run.Lap > 0 ? Balance.StagesPerZone : Best / Balance.RoundsPerStage - run.GlobalRound / Balance.RoundsPerZone * Balance.StagesPerZone;
			return EnemyLibrary.All.Any(d => d.Zone == run.Zone.Id && WaveComposer.FirstStageOf(d) <= stage && kind(d));
		}

		/// <summary>The very first stage of the game has no elite yet: the biggest of the pack leads its fifth waves. Every later one has.</summary>
		public static bool ElitesAbout => Best >= Balance.RoundsPerZone || HereAre(d => d.Role == EnemyRole.Elite);

		/// <summary>In a zone, past its first stages, where the unusual ones start turning up.</summary>
		static bool CanMeet(Func<EnemyDef, bool> kind) => Best >= 20 && HereAre(kind);

		static IEnumerable<GemInstance> Free => Game.Inventory == null ? Enumerable.Empty<GemInstance>() : Game.Inventory.All.Where(g => !g.Locked);
		static int Spares => Free.Count(g => !g.OnBoard);

		static bool RoomToLevel(double levels)
		{
			if (Game.Levels == null || Game.Inventory == null) return false;
			double room = 0;
			foreach (GemInstance gem in Game.Inventory.All)
			{
				// Only levels that cost next to nothing by now, so this is an errand and not a savings plan.
				if (Game.Levels.Cost(gem) > Rewards.GoldPerMinute * (ddouble)3) continue;
				room += Math.Max(0, Game.Levels.MaxLevel(gem) - gem.Level);
			}
			return room >= levels * 1.5;
		}

		/// <summary>Enough to start with, and enough gems about that the rest will follow: each fusion uses up two or three.</summary>
		static bool CanFuse(double times) => Game.Fusion != null && Game.Fusion.Available().Count >= Math.Min(times, 3) && Free.Count() >= times * 3;

		static bool CanDiscover() => Game.Fusion != null && Game.Fusion.Available().Any(o => !Game.Inventory.HasDiscovered(o.Result.Id));

		static bool CanRainbow() =>
			Game.Inventory != null && Game.Inventory.BoardSlots >= 5 && Game.Inventory.All.Select(g => GemLibrary.TryGet(g.DefId, out GemDef d) ? d.Element : default).Distinct().Count() >= 6;

		/// <summary>Whether a forge has this many upgrades left to sell, at prices a day's income covers.</summary>
		static bool Sells(ForgeId id, double count)
		{
			if (!Game.Forges.TryGetValue(id, out IForge forge)) return false;
			double left = 0;
			foreach (ForgeNode node in forge.Nodes)
			{
				if (!forge.IsUnlocked(node) || node.IsMaxed || forge.Cost(node) > Affordable(node.Currency)) continue;
				left += node.MaxLevel > 0 ? node.MaxLevel - node.Level : count;
			}
			return left >= count;
		}

		static ddouble Affordable(CurrencyKind kind) => kind switch
		{
			CurrencyKind.Gold => Rewards.GoldPerMinute * (ddouble)8,
			CurrencyKind.Dust => Balance.DustPerRound(Best) * (ddouble)5,
			_ => default(ddouble), // Prisms are for planning with, never for an errand.
		};

		static bool CanCraft(double count) =>
			Game.Runeforge != null && Game.Runeforge.IsOpen && Game.Runeforge.CraftCost <= Affordable(CurrencyKind.Dust) && Game.Runeforge.RuneCapacity - Game.Runeforge.Runes.Count >= count;

		static bool CanResearch(double count) =>
			Game.Research != null && Game.Research.QueueSlots - Game.Research.Running.Count >= count
			&& Game.Research.Nodes.Count(n => Game.Research.IsUnlocked(n) && !n.IsMaxed && Game.Research.Duration(n).TotalHours <= 24 && Game.Research.Cost(n) <= Affordable(CurrencyKind.Dust)) >= count;

		/// <summary>Levels still open for enemies already met.</summary>
		static int CompendiumRoom => Game.Compendium == null ? 0 : EnemyLibrary.All.Where(d => Game.Compendium.IsSeen(d.Id) && d.Role == EnemyRole.Common).Sum(d => Math.Max(0, 6 - Game.Compendium.Level(d.Id)));

		#endregion Fit
	}
}
