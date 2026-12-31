using System.Collections.Generic;
using System.Linq;

namespace GemTD
{
	/// <summary>Something to manage over many runs, once. Pays echoes, and some of them put a relic or a traveller into the game.</summary>
	public class FeatDef
	{
		public string Id, Name, Text, Icon;
		/// <summary>What is counted: a tally kept by ExpeditionHall. Those named best_... hold the highest rather than a sum.</summary>
		public string Tally;
		public int Target, Echoes;
	}

	public static class FeatLibrary
	{
		static FeatDef Row(string id, string name, string icon, string text, string tally, int target, int echoes) => new() { Id = id, Name = name, Icon = icon, Text = text, Tally = tally, Target = target, Echoes = echoes };

		static readonly FeatDef[] all =
		{
			Row("first_act", "Out of the Woods", "map", "Beat the boss of a first act.", "bosses", 1, 10),
			Row("first_win", "There and Back", "trophy", "Win a run.", "wins", 1, 25),
			Row("elites", "Big Game", "elite", "Beat 15 elites.", "elites", 15, 20),
			Row("elites_2", "Bigger Game", "elite", "Beat 100 elites.", "elites", 100, 60),
			Row("flawless", "Spotless", "flawless", "Win 25 fights with nobody getting through.", "flawless", 25, 20),
			Row("flawless_2", "Not a Scratch", "perfection", "Win 200 fights with nobody getting through.", "flawless", 200, 60),
			Row("dares", "Go On Then", "goals", "Keep 10 dares.", "dares", 10, 20),
			Row("dares_2", "Double Dare", "goals", "Keep 75 dares.", "dares", 75, 60),
			Row("chemist", "Bottoms Up", "special", "Use 15 flasks.", "flasks", 15, 20),
			Row("cutter", "Steady Hands", "fine_tools", "Cut 8 gems.", "cuts", 8, 20),
			Row("fuser", "Matchmaker", "fuse", "Fuse 40 gems on expeditions.", "fused", 40, 20),
			Row("omens", "Weatherproof", "alert", "Win 20 fights that had an omen.", "omens", 20, 25),
			Row("curios", "Seen It All", "help", "Settle 25 odd encounters.", "curios", 25, 25),
			Row("shopper", "Regular Customer", "thrift", "Buy 30 things in shops.", "bought", 30, 20),
			Row("magpie", "Magpie", "curator", "Carry 12 relics at once.", "best_relics", 12, 20),
			Row("cursed", "Read the Label", "skull", "Win a run carrying two cursed relics.", "cursed_wins", 1, 30),
			Row("light", "Travelling Light", "wing", "Win a run with six relics or fewer.", "light_wins", 1, 40),
			Row("words", "A Way with Words", "book", "Earn 5 words.", "words", 5, 30),
			Row("words_2", "Dictionary", "book", "Earn 25 words.", "words", 25, 80),
			Row("daily", "Creature of Habit", "daily", "Play the word of the day 7 days in a row.", "best_streak", 7, 40),
			Row("travellers", "All Walks of Life", "travel", "Win with five different travellers.", "travellers", 5, 50),
			Row("heat", "Warm", "status_burn", "Win at heat 3.", "best_heat", 3, 30),
			Row("heat_2", "Hot", "status_burn", "Win at heat 8.", "best_heat", 8, 70),
			Row("heat_3", "Boiling", "status_burn", "Win at heat 15.", "best_heat", 15, 150),
			Row("beyond", "Further On", "travel", "Beat the boss of a fourth act.", "best_act", 4, 40),
			Row("beyond_2", "Off the Map", "expedition", "Beat the boss of a sixth act.", "best_act", 6, 100),
			Row("veteran", "Old Hand", "vigil", "Finish 25 runs.", "runs", 25, 40),
			Row("kills", "Ten Thousand", "kill", "Beat 10,000 enemies on expeditions.", "kills", 10000, 50),
		};

		public static IReadOnlyList<FeatDef> All => all;
		public static FeatDef Get(string id) => all.FirstOrDefault(f => f.Id == id);

		/// <summary>What a feat puts into the game besides its echoes, in player words. Null for nothing.</summary>
		public static string Opens(FeatDef feat)
		{
			List<string> opens = RelicLibrary.All.Where(r => r.Feat == feat.Id).Select(r => r.Name).Concat(ExpeditionHall.Satchels.Where(s => s.Feat == feat.Id).Select(s => s.Traveller)).ToList();
			return opens.Count == 0 ? null : string.Join(" and ", opens);
		}
	}
}
