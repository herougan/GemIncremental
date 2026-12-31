using System;
using System.Collections.Generic;

namespace GemTD
{
	public class JourneyStep
	{
		public string Id, Title, Text, Icon;
		/// <summary>See Tally. Counted from the very start of the game, so whoever has run ahead has the step done already.</summary>
		public string Key;
		public double Target = 1;
		public Func<List<Reward>> Rewards;
		/// <summary>A step that can't be done yet waits its turn, and the one after it goes first.</summary>
		public Func<bool> Possible = () => true;
		/// <summary>Nothing to do for it but play on, so a step before it that has become possible goes first.</summary>
		public bool Waits => Key is "best_round" or "best_stage" or "best_zone" or "streak";
	}

	/// <summary>
	/// The guided chain: one small thing to do at a time, in the order a new player meets it. Each step is
	/// paid with what the next one needs. A line or two of text each, never a page.
	/// </summary>
	public static class JourneyTable
	{
		static JourneyStep Step(string id, string title, string text, string icon, string key, double target, params Func<Reward>[] rewards) => new()
		{
			Id = "journey_" + id, Title = title, Text = text, Icon = icon, Key = key, Target = target,
			Rewards = () => { List<Reward> list = new(); foreach (Func<Reward> reward in rewards) list.Add(reward()); return list; },
		};

		static JourneyStep When(this JourneyStep step, Func<bool> possible) { step.Possible = possible; return step; }

		static bool Open(ForgeId id) => !Game.Forges.TryGetValue(id, out IForge forge) || forge.IsOpen;

		static Func<Reward> Gold(double minutes) => () => GemTD.Rewards.GoldMinutes(minutes);
		static Func<Reward> Dust(double rounds) => () => GemTD.Rewards.DustRounds(rounds);
		static Func<Reward> Prisms(int count) => () => GemTD.Rewards.Prisms(count);
		static Func<Reward> Gem(int tier) => () => GemTD.Rewards.RandomGem(tier);

		public static readonly JourneyStep[] Steps =
		{
			// The first ten minutes
			Step("place", "A Gem on the Board", "Put a gem on one of the raised tiles.", "place", "placed", 1, Gem(1)),
			Step("round_1", "Here They Come", "Start the round and let your gem do the work.", "round", "best_round", 1, Gem(1)),
			Step("three", "Strength in Numbers", "Have three gems on the board at once.", "place", "most_placed", 3, Gold(3)),
			Step("level", "Sharper", "Spend gold to raise a gem's level.", "level", "levels", 1, Gold(3)),
			Step("round_3", "Holding the Line", "Clear three rounds.", "round", "best_round", 3, Gold(4)),
			Step("freeze", "Stop the World", "Freeze the game. Do it whenever you like, for as long as you like.", "freeze", "freezes", 1, Gold(2)),
			Step("frozen_place", "While They Wait", "Move a gem while everything stands still.", "freeze", "frozen_placed", 1, Gold(4)),
			Step("rock", "The Long Way Round", "Lay a rock on the path. A longer walk means more shots.", "rock", "rocks", 1, Gem(1)).When(() => Game.Board == null || Game.Board.RockLimit > 0),
			Step("fuse", "Two Become One", "Fuse gems into something new.", "fuse", "fused", 1, Gold(5), Prisms(1)),
			Step("foundry", "Hot Metal", "Buy an upgrade at the Foundry. It strengthens every gem you own.", "forge_foundry", "forge:Foundry", 1, Gold(5)).When(() => Open(ForgeId.Foundry)),
			// Things to do while the rest of the stage goes by
			Step("attunement", "In Your Element", "Strengthen one element at the Attunement Altar.", "forge_attunement", "forge:Attunement", 1, Gold(8)).When(() => Open(ForgeId.Attunement)),
			Step("level_5", "Star Pupil", "Raise one gem to level 5.", "level", "top_level", 5, Gold(8)),
			Step("daily", "See You Tomorrow", "Claim your daily gem. There's a new one every day.", "daily", "daily", 1, Gold(6)),
			Step("mulligan", "Take Your Pick", "Choose one of three gems. Early on you get one every few rounds, later one a stage.", "gem", "gems:Mulligan", 1, Gold(5)).When(() => Game.Mulligan != null && (Game.Run?.BestRound ?? 0) >= Balance.EarlyPicks[0]),
			Step("store", "The Spare Room", "Put a gem back into storage. It keeps its level and its runes.", "storage", "stored", 1, Dust(3)),
			Step("sanctum", "Heart of the Matter", "Make your Core tougher at the Core Sanctum.", "forge_sanctum", "forge:Sanctum", 1, Gold(10)).When(() => Open(ForgeId.Sanctum)),
			Step("machine", "A Part to Play", "A machine has arrived at the Machine Hall. Choose the part that suits how you play.", "forge_works", "fitted", 1, Dust(6)).When(() => Game.Works != null && Game.Works.Machines[0].IsOpen),
			Step("treasury", "Compound Interest", "Invest in the Treasury. Gold makes gold.", "forge_treasury", "forge:Treasury", 1, Prisms(1)).When(() => Open(ForgeId.Treasury)),
			Step("quest", "Odd Jobs", "Finish a daily quest and collect the reward.", "quest", "goals:day", 1, Dust(6)),
			Step("stage_1", "Stage One", "Clear all twenty rounds of the first stage.", "stage", "best_stage", 1, Prisms(1)),
			Step("elite", "The Big One at the End", "The last wave of every round brings an elite. Bring one down.", "elite", "kills:Elite", 1, Gem(1)).When(() => Game.Run == null || QuestTable.ElitesAbout),

			// The first day
			Step("round_20", "Further Along", "Clear twenty-five rounds.", "round", "best_round", 25, Gem(2)),
			Step("fuse_3", "Getting the Hang of It", "Fuse three times in all.", "fuse", "fused", 3, Gem(2)),
			Step("architect", "Room to Grow", "Build something at the Architect's Table. It takes Prisms, so choose well.", "forge_architect", "forge:Architect", 1, Gem(2)).When(() => Open(ForgeId.Architect)),
			Step("speed", "Quick March", "Clear a round at double speed.", "speed", "fast_rounds", 1, Gold(10)).When(() => Game.Run == null || Game.Run.MaxSpeed >= 2),
			Step("round_30", "Past the Easy Part", "Clear thirty rounds.", "round", "best_round", 30, Dust(12)),

			// The deeper forges
			Step("cutter", "Playing Favourites", "Master one kind of gem at the Gem Cutter. Every copy of it benefits.", "forge_gemcutter", "forge:GemCutter", 1, Dust(12)).When(() => Open(ForgeId.GemCutter)),
			Step("rune", "Something Written", "Craft a rune at the Runeforge.", "rune", "runes", 1, Dust(5)).When(() => Open(ForgeId.Runeforge)),
			Step("socket", "Made to Fit", "Set the rune into a gem.", "rune", "most_socketed", 1, Dust(12)).When(() => Open(ForgeId.Runeforge)),
			Step("research", "Slow and Steady", "Start a research project. It carries on while you're away.", "forge_research", "research_started", 1, Dust(8)).When(() => Open(ForgeId.Research)),
			Step("farm", "Honest Work", "Switch on farming and clear a round. The gems will keep at it while you rest.", "farm", "farm_rounds", 1, Gold(15)).When(() => (Game.Run?.BestRound ?? 0) >= 60 || (MetaSystems.Tally != null && MetaSystems.Tally["defeats"] > 0)), // nobody needs it before the first wall
			Step("round_50", "The Hill Gets Steeper", "Clear fifty rounds. Farming repeats a stage, so switch it off first.", "round", "best_round", 50, Prisms(1)),
			Step("offline", "While You Were Out", "Close the game for a while, then collect what your gems earned.", "offline", "offline", 1, Dust(10)),

			// The first week
			Step("types_12", "Budding Collector", "Discover twelve kinds of gem.", "gem", "discovered", 12, Gem(2)),
			Step("scrap", "Nothing Wasted", "Scrap a gem you don't need and keep the dust.", "scrap", "scrapped", 1, Dust(12)),
			Step("clean", "Not One Past", "Clear a whole stage without a single leak. An earlier one will do.", "shield", "clean_stages", 1, Prisms(1)),
			Step("compendium", "Know Your Enemy", "Gain five levels in the Compendium. Each one adds damage against that enemy.", "book", "compendium_levels", 5, Dust(12)),
			Step("achievements", "Take a Bow", "Collect three achievements.", "star", "goals:achievement", 3, Gem(2)),
			Step("tier_3", "Third Time's the Charm", "Fuse a gem of tier 3.", "fuse", "top_fused", 3, Prisms(1)),
			Step("eight", "Six Fires Burning", "Use six different forges.", "forge", "forges_used", 6, Prisms(2)),
			Step("zone_1", "Out of the Woods", "Defeat the Elder Treant and leave the Mystic Forest behind.", "boss", "best_zone", 1, Gem(3), Prisms(1)),
			Step("streak_7", "Creature of Habit", "Reach a daily streak of seven.", "streak", "streak", 7, Gem(3), Prisms(2)),
		};
	}
}
