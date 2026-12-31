using System;
using System.Collections.Generic;

namespace GemTD
{
	public class AchievementDef
	{
		/// <summary>"family.number": the part before the dot groups them on screen.</summary>
		public string Id, Title, Text, Icon;
		/// <summary>See Tally.</summary>
		public string Key;
		public double Target;
		public int Prisms;
		/// <summary>A random gem of this tier, on top.</summary>
		public int GemTier;
	}

	/// <summary>
	/// Every achievement. Families climb in steps far enough apart to last: with an average year behind them
	/// (Balance.TargetRound), there's one about every other week at the least. A dozen lie beyond the year on purpose, for whoever stays.
	/// </summary>
	public static class AchievementTable
	{
		static List<AchievementDef> all;
		public static IReadOnlyList<AchievementDef> All => all ??= new List<AchievementDef>(Rows());

		static IEnumerable<AchievementDef> Family(string family, string key, string text, string icon, params (double Target, string Title, int Prisms, int Gem)[] steps)
		{
			for (int i = 0; i < steps.Length; i++)
			{
				yield return new AchievementDef
				{
					Id = $"{family}.{i + 1}", Key = key, Icon = icon, Title = steps[i].Title, Target = steps[i].Target, Prisms = steps[i].Prisms, GemTier = steps[i].Gem,
					Text = string.Format(text, ((Util.Maths.ddouble)steps[i].Target).PrettyPrint()),
				};
			}
		}

		static AchievementDef One(string id, string key, double target, string title, string text, string icon, int prisms, int gem = 0) =>
			new() { Id = id, Key = key, Target = target, Title = title, Text = text, Icon = icon, Prisms = prisms, GemTier = gem };

		static IEnumerable<AchievementDef> Rows()
		{
			List<AchievementDef> rows = new();

			#region The road

			rows.AddRange(Family("rounds", "best_round", "Clear round {0}", "round",
				(10, "Getting Warm", 1, 1), (50, "Half a Hundred", 1, 2), (180, "Fruit of Your Labour", 1, 3), (385, "Sand in Everything", 1, 0), (710, "Sticky Situation", 1, 4), (1100, "Holding Your Breath", 1, 0), (1580, "Worth Its Weight", 2, 5),
				(2090, "Cold Hands", 2, 0), (2625, "Things That Go Bump", 2, 6), (3260, "Access Granted", 2, 0), (3835, "Peer Reviewed", 2, 6), (4280, "Uncanny", 3, 0), (4401, "The Last Fire", 4, 7), (4800, "Once Around the World", 6, 7)));

			string[,] zones =
			{
				{ "forest", "Mystic Forest", "Deforestation" },
				{ "orchard", "Orchard Uprising", "Five a Day" },
				{ "desert", "Sunken Desert", "Tomb Service" },
				{ "hive", "The Hive", "Pest Control" },
				{ "ocean", "Atlantic Deep", "All Washed Up" },
				{ "marble", "Marble and Gold", "Losing Their Marbles" },
				{ "ice", "Frozen Reach", "Snow Joke" },
				{ "haunted", "The Haunted Attic", "Eviction Notice" },
				{ "security", "Security Zone", "Early Retirement" },
				{ "techno", "Mad Laboratory", "Warranty Void" },
				{ "false_beings", "False Beings", "Nobody You Know" },
				{ "hell", "The Last Fire", "Fire Department" },
			};
			for (int i = 0; i < zones.GetLength(0); i++)
			{
				int many = Math.Min(20000, 2500 * (i + 1)); // Later zones take weeks, the first one days.
				rows.Add(One($"zone_kills.{i + 1}", $"kills:zone:{zones[i, 0]}", many, zones[i, 2], $"Defeat {many:N0} enemies in {zones[i, 1]}", "zone", 1 + i / 5));
			}

			rows.AddRange(Family("zones", "best_zone", "Finish zone {0}", "map",
				(1, "First Stamp in the Passport", 1, 3), (3, "Well Travelled", 1, 4), (6, "Halfway to Trouble", 2, 5), (9, "Frequent Flyer", 3, 6), (11, "One Door Left", 4, 7), (12, "Everywhere, Once", 6, 7)));

			#endregion The road

			#region Fighting

			rows.AddRange(Family("kills", "kills", "Defeat {0} enemies", "kill",
				(100, "Good Riddance", 1, 0), (5000, "Crowd Control", 1, 0), (75000, "A Quiet Neighbourhood", 1, 0), (730000, "Traffic Calming", 2, 5), (1250000, "Is Anyone Left?", 4, 6)));
			rows.AddRange(Family("elites", "kills:Elite", "Defeat {0} elites", "elite",
				(10, "Punching Up", 1, 0), (1000, "The Bigger They Are", 1, 4), (20000, "The Harder They Fall", 3, 0)));
			rows.AddRange(Family("bosses", "kills:Boss", "Defeat {0} zone bosses", "boss",
				(1, "Timber", 1, 3), (15, "Constructive Dismissal", 2, 0), (60, "Hostile Takeover", 3, 5)));
			rows.AddRange(Family("flyers", "kills:flying", "Defeat {0} flying enemies", "wing",
				(40000, "Air Traffic Control", 2, 0)));
			rows.AddRange(Family("crits", "crits", "Land {0} critical hits", "crit",
				(500000, "Straight to the Point", 2, 0)));
			rows.AddRange(Family("clean", "clean_stages", "Clear {0} whole stages without a leak", "shield",
				(1, "Not on My Watch", 1, 0), (20, "Watertight", 1, 3), (200, "Hermetically Sealed", 3, 6)));
			rows.Add(One("clean_boss.1", "clean_zone_ends", 1, "Uninvited Guests", "Clear the last stage of a zone, boss and all, without a leak", "shield", 2));

			#endregion Fighting

			#region Gems

			rows.AddRange(Family("fuse", "fused", "Fuse {0} times", "fuse",
				(10, "Good Company", 1, 0), (25, "Mixed Feelings", 1, 0), (120, "Crucible Regular", 2, 4), (400, "Nothing Left Unmixed", 3, 6)));
			string[] tiers = { "Second Nature", "Third Degree", "Four Real", "High Five", "Sixth Sense", "Seventh Heaven" };
			int[] tierPrisms = { 1, 1, 1, 2, 3, 4 };
			for (int i = 0; i < tiers.Length; i++) rows.Add(One($"tier.{i + 1}", "top_fused", i + 2, tiers[i], $"Fuse a gem of tier {i + 2}", "fuse", tierPrisms[i]));
			rows.AddRange(Family("types", "discovered", "Discover {0} kinds of gem", "gem",
				(12, "Pocketful of Pebbles", 1, 0), (20, "Shoebox Collection", 1, 2), (40, "Glass Cabinet", 1, 0), (60, "Private Museum", 2, 4), (80, "Insurance Nightmare", 2, 0), (100, "Nearly Priceless", 4, 6), (140, "Running Out of Shelves", 1, 0), (175, "By Appointment Only", 1, 0), (215, "National Treasure", 3, 0), (256, "The Whole Glittering Lot", 8, 0)));
			rows.AddRange(Family("level", "top_level", "Raise a gem to level {0}", "level",
				(10, "Double Digits", 1, 0), (30, "Thirty and Thriving", 1, 0), (75, "Cut Above the Rest", 1, 0), (150, "Overqualified", 1, 0), (275, "Practically a Star", 2, 0), (425, "Brighter Than Strictly Necessary", 3, 0)));
			rows.AddRange(Family("levels", "levels", "Raise gems by {0} levels in all", "level",
				(1500, "Elbow Grease", 1, 0), (9500, "Polished Within an Inch", 3, 5)));
			rows.AddRange(Family("scrap", "scrapped", "Scrap {0} gems", "scrap",
				(5, "One Gem's Trash", 1, 0), (250, "Dust to Dust", 2, 0)));

			#endregion Gems

			#region Forges

			(ForgeId Id, string Icon, string Name, int First, string FirstTitle, int Second, string SecondTitle)[] forges =
			{
				(ForgeId.Foundry, "forge_foundry", "the Foundry", 60, "Strike While It's Hot", 800, "Too Many Irons"),
				(ForgeId.Attunement, "forge_attunement", "the Attunement Altar", 80, "Good Vibrations", 1200, "Perfect Pitch"),
				(ForgeId.Architect, "forge_architect", "the Architect's Table", 10, "Planning Permission", 40, "Load-Bearing Dreams"),
				(ForgeId.GemCutter, "forge_gemcutter", "the Gem Cutter", 30, "Measure Twice", 200, "Cut Once"),
				(ForgeId.Treasury, "forge_treasury", "the Treasury", 20, "Petty Cash", 200, "Swimming in It"),
				(ForgeId.Runeforge, "forge_runeforge", "the Runeforge, runes included", 30, "Read the Runes", 250, "Fluent in Ancient"),
				(ForgeId.Research, "forge_research", "the Research Lab", 10, "Hypothesis", 100, "Peer Pressure"),
				(ForgeId.Sanctum, "forge_sanctum", "the Core Sanctum", 40, "Hard-Hearted", 400, "Heart of Stone"),
				(ForgeId.Works, "forge_works", "the Machine Hall", 40, "Some Assembly Required", 2500, "Well Oiled"),
				(ForgeId.Champion, "forge_champion", "the Hall of Champions", 10, "Teacher's Pet", 60, "Living Legend"),
				(ForgeId.StarChart, "forge_starchart", "the Star Chart", 10, "Stargazer", 60, "The Sky Is Not the Limit"),
				(ForgeId.Crucible, "forge_crucible", "the Crucible", 10, "Melting Point", 80, "Nothing Left to Lose"),
				(ForgeId.Dawn, "forge_dawn", "the New Dawn", 5, "Rise and Shine", 40, "Early Bird"),
			};
			foreach (var forge in forges)
			{
				string family = "forge_" + forge.Id.ToString().ToLowerInvariant();
				rows.Add(One($"{family}.1", $"forge:{forge.Id}", forge.First, forge.FirstTitle, $"Reach {forge.First} levels in all at {forge.Name}", forge.Icon, 1));
				rows.Add(One($"{family}.2", $"forge:{forge.Id}", forge.Second, forge.SecondTitle, $"Reach {forge.Second:N0} levels in all at {forge.Name}", forge.Icon, 2));
			}
			rows.AddRange(Family("teams", "teams", "Make {0} different gem teams", "medley",
				(1, "Better Together", 1, 0), (5, "Team Building", 1, 0), (11, "Everybody's Friend", 1, 0)));
			rows.Add(One("slots.1", "board_slots", 8, "Elbow Room", "Have 8 slots on the board", "slot", 1));
			rows.Add(One("slots.2", "board_slots", 14, "Open-Plan Living", "Have 14 slots on the board", "slot", 2));
			rows.Add(One("runes.1", "most_socketed", 4, "Fully Accessorised", "Have runes set in 4 gems at once", "rune", 1));
			rows.Add(One("runes.2", "rune_rarity", 5, "One in a Lifetime, Probably", "Craft a legendary rune", "rune", 2));

			#endregion Forges

			#region Days

			rows.AddRange(Family("streak", "streak", "Reach a daily streak of {0}", "streak",
				(3, "Third Time Round", 1, 0), (7, "A Whole Week", 1, 2), (14, "Fortnight's Notice", 1, 0), (30, "Part of the Furniture", 2, 4), (100, "Triple Digits", 3, 5), (200, "Long Haul", 4, 6), (355, "Another Trip Round the Sun", 8, 7)));
			rows.AddRange(Family("errands", "goals:day", "Finish {0} daily quests", "quest",
				(10, "Helpful", 1, 0), (240, "Reliable", 1, 0), (500, "Never Says No", 2, 0), (860, "Employee of the Year", 4, 6)));
			rows.AddRange(Family("outings", "errands", "Bring your gems home from {0} errands", "travel",
				(5, "Home by Supper", 1, 0), (60, "Old Hands at It", 1, 0), (300, "Seen It All", 2, 0)));
			rows.AddRange(Family("weeklies", "goals:week", "Finish {0} weekly quests", "quest",
				(5, "Week In, Week Out", 1, 0), (75, "Standing Appointment", 3, 5)));
			rows.Add(One("offline.1", "offline", 250, "Money for Nothing", "Collect offline earnings 250 times", "offline", 2));

			#endregion Days

			#region Wealth and learning

			rows.AddRange(Family("gold", "gold_earned", "Earn {0} gold in all", "gold",
				(1e4, "Small Change", 1, 0), (1e9, "Tax Bracket", 1, 0), (1e16, "Too Heavy to Carry", 1, 0), (1e23, "The Economy Is Concerned", 2, 0), (1e30, "Numbers Stop Meaning Anything", 3, 0)));
			rows.AddRange(Family("bestiary", "seen", "Meet {0} kinds of enemy", "book",
				(9, "Know the Locals", 1, 0), (50, "Field Notes", 2, 0), (99, "Unnatural History", 4, 0)));
			rows.AddRange(Family("compendium", "compendium_levels", "Gain {0} levels in the Compendium", "book",
				(40, "Light Reading", 1, 0), (250, "Footnotes", 2, 0), (700, "The Definitive Edition", 4, 0)));

			#endregion Wealth and learning

			#region Feats

			rows.Add(One("feat.close_call", "close_calls", 1, "Still Standing", "Clear a round with the Core at a tenth of its health or less", "heart", 1));
			rows.Add(One("feat.defeat", "defeats", 1, "Character Building", "Lose. It happens to everyone", "skull", 1));
			rows.Add(One("feat.defeats", "defeats", 50, "Extremely Well-Built Character", "Lose 50 times and keep going", "skull", 2, 4));
			rows.Add(One("feat.comeback", "comebacks", 10, "Where Were We?", "Clear a round that had just beaten you, 10 times", "heart", 1));
			rows.Add(One("feat.solo", "solo_round", 20, "Table for One", "Clear round 20 or later with a single gem on the board", "gem", 1));
			rows.Add(One("feat.basics", "basics_round", 60, "Back to Basics", "Clear round 60 or later with nothing but basic gems", "gem", 1));
			rows.Add(One("feat.mono", "mono_rounds", 100, "One-Track Mind", "Clear 100 rounds with gems of a single element", "element", 1));
			rows.Add(One("feat.rainbow", "rainbow_rounds", 100, "Taste the Spectrum", "Clear 100 rounds with five elements on the board", "element", 1));
			rows.Add(One("feat.twins", "most_twins", 4, "Seeing Quadruple", "Win a round with four of the same gem on the board", "gem", 1));
			rows.Add(One("feat.freeze", "round_freezes", 10, "Indecisive", "Freeze the game 10 times in one round", "freeze", 1));
			rows.Add(One("feat.cold_fusion", "frozen_fused", 25, "Cold Fusion", "Fuse 25 times while the game is frozen", "freeze", 1));
			rows.Add(One("feat.rocks", "rocks", 250, "Rock and a Hard Place", "Lay 250 rocks", "rock", 1));
			rows.Add(One("feat.landlord", "kill:the_landlord", 3, "Rent Strike", "Defeat The Landlord 3 times", "boss", 2));
			rows.Add(One("feat.mimic", "kill:coin_mimic", 500, "Keep the Change", "Defeat 500 Coin Mimics", "gold", 1));

			#endregion Feats

			return rows;
		}
	}
}
