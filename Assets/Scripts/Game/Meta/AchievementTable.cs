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
	/// (Balance.TargetRound), most weeks finish one. Four go beyond the year on purpose, for whoever stays.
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
				(10, "Getting Warm", 2, 1), (25, "Into the Woods", 2, 0), (50, "Half a Hundred", 3, 2), (150, "Fruit of Your Labour", 4, 3), (250, "Sand in Everything", 5, 0), (350, "Sticky Situation", 6, 4),
				(550, "Worth Its Weight", 7, 5), (750, "Things That Go Bump", 9, 6), (950, "Peer Reviewed", 11, 6), (1101, "The Last Fire", 15, 7), (1200, "Once Around the World", 25, 7)));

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
				rows.Add(One($"zone_kills.{i + 1}", $"kills:zone:{zones[i, 0]}", many, zones[i, 2], $"Defeat {many:N0} enemies in {zones[i, 1]}", "zone", 4 + i / 3));
			}

			rows.AddRange(Family("zones", "best_zone", "Finish zone {0}", "map",
				(1, "First Stamp in the Passport", 5, 3), (3, "Well Travelled", 8, 4), (6, "Halfway to Trouble", 12, 5), (9, "Frequent Flyer", 15, 6), (11, "One Door Left", 20, 7), (12, "Everywhere, Once", 30, 7)));

			#endregion The road

			#region Fighting

			rows.AddRange(Family("kills", "kills", "Defeat {0} enemies", "kill",
				(100, "Good Riddance", 2, 0), (2500, "Crowd Control", 3, 0), (50000, "A Quiet Neighbourhood", 5, 0), (400000, "Traffic Calming", 9, 5), (1500000, "Is Anyone Left?", 20, 6)));
			rows.AddRange(Family("elites", "kills:Elite", "Defeat {0} elites", "elite",
				(10, "Punching Up", 2, 0), (1000, "The Bigger They Are", 5, 4), (20000, "The Harder They Fall", 14, 0)));
			rows.AddRange(Family("bosses", "kills:Boss", "Defeat {0} zone bosses", "boss",
				(1, "Timber", 4, 3), (10, "Constructive Dismissal", 8, 0), (40, "Hostile Takeover", 15, 5)));
			rows.AddRange(Family("flyers", "kills:flying", "Defeat {0} flying enemies", "wing",
				(250, "What Goes Up", 3, 0), (20000, "Air Traffic Control", 9, 0)));
			rows.AddRange(Family("crits", "crits", "Land {0} critical hits", "crit",
				(1000, "Sharp Remarks", 3, 0), (500000, "Straight to the Point", 9, 0)));
			rows.AddRange(Family("clean", "clean_stages", "Clear {0} whole stages without a leak", "shield",
				(1, "Not on My Watch", 3, 0), (20, "Watertight", 6, 3), (200, "Hermetically Sealed", 14, 6)));
			rows.Add(One("clean_boss.1", "clean_zone_ends", 1, "Uninvited Guests", "Clear the last stage of a zone, boss and all, without a leak", "shield", 8));

			#endregion Fighting

			#region Gems

			rows.AddRange(Family("fuse", "fused", "Fuse {0} times", "fuse",
				(1, "Better Together", 1, 0), (25, "Mixed Feelings", 3, 0), (120, "Crucible Regular", 8, 4), (400, "Nothing Left Unmixed", 15, 6)));
			string[] tiers = { "Second Nature", "Third Degree", "Four Real", "High Five", "Sixth Sense", "Seventh Heaven" };
			int[] tierPrisms = { 2, 4, 6, 10, 15, 25 };
			for (int i = 0; i < tiers.Length; i++) rows.Add(One($"tier.{i + 1}", "top_fused", i + 2, tiers[i], $"Fuse a gem of tier {i + 2}", "fuse", tierPrisms[i]));
			rows.AddRange(Family("types", "discovered", "Discover {0} kinds of gem", "gem",
				(8, "Pocketful of Pebbles", 2, 0), (20, "Shoebox Collection", 4, 2), (40, "Glass Cabinet", 7, 0), (60, "Private Museum", 10, 4), (80, "Insurance Nightmare", 13, 0), (100, "Nearly Priceless", 18, 6), (117, "The Whole Glittering Lot", 40, 0)));
			rows.AddRange(Family("level", "top_level", "Raise a gem to level {0}", "level",
				(10, "Double Digits", 2, 0), (30, "Thirty and Thriving", 2, 0), (75, "Cut Above the Rest", 4, 0), (150, "Overqualified", 6, 0), (275, "Practically a Star", 10, 0), (425, "Brighter Than Strictly Necessary", 14, 0)));
			rows.AddRange(Family("levels", "levels", "Raise gems by {0} levels in all", "level",
				(100, "Elbow Grease", 2, 0), (1500, "Hours at the Wheel", 6, 0), (8000, "Polished Within an Inch", 12, 5)));
			rows.AddRange(Family("scrap", "scrapped", "Scrap {0} gems", "scrap",
				(5, "One Gem's Trash", 2, 0), (100, "Dust to Dust", 8, 0)));

			#endregion Gems

			#region Forges

			(ForgeId Id, string Icon, string Name, int First, string FirstTitle, int Second, string SecondTitle)[] forges =
			{
				(ForgeId.Foundry, "forge_foundry", "the Foundry", 25, "Strike While It's Hot", 150, "Too Many Irons"),
				(ForgeId.Attunement, "forge_attunement", "the Attunement Altar", 20, "Good Vibrations", 120, "Perfect Pitch"),
				(ForgeId.Architect, "forge_architect", "the Architect's Table", 5, "Planning Permission", 20, "Load-Bearing Dreams"),
				(ForgeId.GemCutter, "forge_gemcutter", "the Gem Cutter", 10, "Measure Twice", 75, "Cut Once"),
				(ForgeId.Treasury, "forge_treasury", "the Treasury", 10, "Petty Cash", 50, "Swimming in It"),
				(ForgeId.Runeforge, "forge_runeforge", "the Runeforge, runes included", 10, "Read the Runes", 100, "Fluent in Ancient"),
				(ForgeId.Research, "forge_research", "the Research Lab", 5, "Hypothesis", 40, "Peer Pressure"),
				(ForgeId.Sanctum, "forge_sanctum", "the Core Sanctum", 10, "Hard-Hearted", 60, "Heart of Stone"),
			};
			foreach (var forge in forges)
			{
				string family = "forge_" + forge.Id.ToString().ToLowerInvariant();
				rows.Add(One($"{family}.1", $"forge_level:{forge.Id}", forge.First, forge.FirstTitle, $"Reach {forge.First} levels in all at {forge.Name}", forge.Icon, 3));
				rows.Add(One($"{family}.2", $"forge_level:{forge.Id}", forge.Second, forge.SecondTitle, $"Reach {forge.Second} levels in all at {forge.Name}", forge.Icon, 9));
			}
			rows.Add(One("slots.1", "board_slots", 8, "Elbow Room", "Have 8 slots on the board", "slot", 5));
			rows.Add(One("slots.2", "board_slots", 14, "Open-Plan Living", "Have 14 slots on the board", "slot", 10));
			rows.Add(One("runes.1", "most_socketed", 4, "Fully Accessorised", "Have runes set in 4 gems at once", "rune", 4));
			rows.Add(One("runes.2", "rune_rarity", 5, "One in a Lifetime, Probably", "Craft a legendary rune", "rune", 10));

			#endregion Forges

			#region Days

			rows.AddRange(Family("streak", "streak", "Reach a daily streak of {0}", "streak",
				(3, "Third Time Round", 2, 0), (7, "A Whole Week", 3, 2), (14, "Fortnight's Notice", 4, 0), (30, "Part of the Furniture", 6, 4), (100, "Triple Digits", 12, 5), (200, "Long Haul", 18, 6), (350, "Another Trip Round the Sun", 30, 7)));
			rows.AddRange(Family("errands", "goals:day", "Finish {0} daily quests", "quest",
				(10, "Helpful", 2, 0), (150, "Reliable", 8, 0), (700, "Employee of the Year", 20, 6)));
			rows.AddRange(Family("weeklies", "goals:week", "Finish {0} weekly quests", "quest",
				(5, "Week In, Week Out", 4, 0), (75, "Standing Appointment", 14, 5)));
			rows.Add(One("offline.1", "offline", 50, "Money for Nothing", "Collect offline earnings 50 times", "offline", 5));

			#endregion Days

			#region Wealth and learning

			rows.AddRange(Family("gold", "gold_earned", "Earn {0} gold in all", "gold",
				(1e4, "Small Change", 2, 0), (1e8, "Tax Bracket", 4, 0), (1e14, "Too Heavy to Carry", 6, 0), (1e21, "The Economy Is Concerned", 9, 0), (1e30, "Numbers Stop Meaning Anything", 13, 0)));
			rows.AddRange(Family("bestiary", "seen", "Meet {0} kinds of enemy", "book",
				(9, "Know the Locals", 2, 0), (50, "Field Notes", 7, 0), (99, "Unnatural History", 15, 0)));
			rows.AddRange(Family("compendium", "compendium_levels", "Gain {0} levels in the Compendium", "book",
				(25, "Light Reading", 3, 0), (150, "Footnotes", 6, 0), (500, "The Definitive Edition", 15, 0)));

			#endregion Wealth and learning

			#region Feats

			rows.Add(One("feat.close_call", "close_calls", 1, "Still Standing", "Clear a round with the Core at a tenth of its health or less", "heart", 4));
			rows.Add(One("feat.defeat", "defeats", 1, "Character Building", "Lose. It happens to everyone", "skull", 2));
			rows.Add(One("feat.defeats", "defeats", 50, "Extremely Well-Built Character", "Lose 50 times and keep going", "skull", 8, 4));
			rows.Add(One("feat.comeback", "comebacks", 10, "Where Were We?", "Clear a round that had just beaten you, 10 times", "heart", 6));
			rows.Add(One("feat.solo", "solo_round", 20, "Table for One", "Clear round 20 or later with a single gem on the board", "gem", 6));
			rows.Add(One("feat.basics", "basics_round", 60, "Back to Basics", "Clear round 60 or later with nothing but basic gems", "gem", 6));
			rows.Add(One("feat.mono", "mono_rounds", 100, "One-Track Mind", "Clear 100 rounds with gems of a single element", "element", 6));
			rows.Add(One("feat.rainbow", "rainbow_rounds", 100, "Taste the Spectrum", "Clear 100 rounds with five elements on the board", "element", 6));
			rows.Add(One("feat.twins", "most_twins", 4, "Seeing Quadruple", "Win a round with four of the same gem on the board", "gem", 5));
			rows.Add(One("feat.freeze", "round_freezes", 10, "Indecisive", "Freeze the game 10 times in one round", "freeze", 3));
			rows.Add(One("feat.cold_fusion", "frozen_fused", 25, "Cold Fusion", "Fuse 25 times while the game is frozen", "freeze", 5));
			rows.Add(One("feat.rocks", "rocks", 250, "Rock and a Hard Place", "Lay 250 rocks", "rock", 6));
			rows.Add(One("feat.landlord", "kill:the_landlord", 3, "Rent Strike", "Defeat The Landlord 3 times", "boss", 8));
			rows.Add(One("feat.mimic", "kill:coin_mimic", 500, "Keep the Change", "Defeat 500 Coin Mimics", "gold", 6));

			#endregion Feats

			return rows;
		}
	}
}
