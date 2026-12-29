using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using static BoardFakes;

/// <summary>The pick after a stage clear: how many, how good, and no way to milk it.</summary>
static class BoardMulliganTest
{
	static DateTime now = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
	static Mulligan mulligan;

	static void Fresh(params string[] gems)
	{
		mulligan?.Detach();
		NewGame(gems);
		List<GemDef> rows = new();
		// Seven tiers of twelve, each made of three from the tier below.
		for (int tier = 1; tier <= 7; tier++)
		{
			for (int i = 0; i < (tier == 1 ? 5 : 12); i++)
			{
				int below = tier == 2 ? 5 : 12;
				rows.Add(tier == 1 ? Gem($"t1_{i}") : Gem($"t{tier}_{i}", tier, 3, $"t{tier - 1}_{i % below}", $"t{tier - 1}_{(i + 1) % below}", $"t{tier - 1}_{(i + 2) % below}"));
			}
		}
		rows.Add(new GemDef { Id = "trophy", Tier = 3, Source = GemSource.Trophy });
		InstallGems(rows.ToArray());
		Bag.Gems.Clear();
		foreach (string gem in gems) Bag.Grant(gem, GrantReason.Starter);
		Game.Mulligan = mulligan = new Mulligan();
		mulligan.Attach();
	}

	static int Main()
	{
		Clock.Source = () => now;

		Fresh("t1_0");
		for (int g = 0; g < 4; g++) GameEvents.RaiseRoundCleared(g);
		T("four rounds in, no pick yet", mulligan.PendingPicks == 0);
		for (int g = 4; g < 19; g++) GameEvents.RaiseRoundCleared(g);
		for (int g = 0; g < 19; g++) GameEvents.RaiseRoundCleared(g);
		T("three on the way through the first stage, once each", mulligan.PendingPicks == 3);
		Mulligan early = new Mulligan();
		early.Load(mulligan.Save()); mulligan.Detach(); early.Attach();
		GameEvents.RaiseRoundCleared(9);
		T("also after a restart", early.PendingPicks == 3);
		early.Detach();
		early = new Mulligan(); early.Load("{\"StagesPaid\":7}"); early.Attach();
		GameEvents.RaiseRoundCleared(4); GameEvents.RaiseRoundCleared(29);
		T("and never for someone who was past them before there were any", early.PendingPicks == 0);
		early.Detach();

		Fresh("t1_0");
		T("nothing to pick before a stage is cleared", mulligan.PendingPicks == 0 && mulligan.Choices.Count == 0 && mulligan.Pick(0) == null && !mulligan.Reroll());
		int told = 0;
		mulligan.Changed += () => told++;
		GameEvents.RaiseStageCleared(0);
		T("a clear offers three different gems", mulligan.PendingPicks == 1 && mulligan.Choices.Distinct().Count() == 3 && told == 1);
		T("and a new player gets only basics", mulligan.Choices.All(c => c.Tier == 1));
		List<string> offered = mulligan.Choices.Select(c => c.Id).ToList();
		T("one reroll", mulligan.RerollsLeft == 1 && mulligan.Reroll() && mulligan.RerollsLeft == 0 && !mulligan.Reroll() && mulligan.Choices.Count == 3);
		string want = mulligan.Choices[1].Id;
		GemInstance got = mulligan.Pick(1);
		T("the picked gem arrives and the offer is gone", got.DefId == want && Bag.Gems.Contains(got) && mulligan.PendingPicks == 0 && mulligan.Choices.Count == 0);

		for (int stage = 1; stage < 5; stage++) GameEvents.RaiseStageCleared(stage);
		T("picks wait while the player is away", mulligan.PendingPicks == 4 && mulligan.RerollsLeft == 1);
		string save = mulligan.Save();
		offered = mulligan.Choices.Select(c => c.Id).ToList();
		Mulligan loaded = new Mulligan();
		loaded.Load(save);
		T("closing the game keeps the picks and rerolls nothing", loaded.PendingPicks == 4 && loaded.Choices.Select(c => c.Id).SequenceEqual(offered));
		loaded.Reroll();
		string after = loaded.Save();
		Mulligan again = new Mulligan();
		again.Load(save);
		again.Reroll();
		T("even the reroll was already decided", again.Choices.Select(c => c.Id).SequenceEqual(loaded.Choices.Select(c => c.Id)) && loaded.RerollsLeft == 0 && after != save);
		while (mulligan.PendingPicks > 0) mulligan.Pick(0);

		// Farming: a whole night of the same stages.
		int before = Bag.Gems.Count;
		for (int i = 0; i < 500; i++) GameEvents.RaiseStageCleared(4);
		T("a night of repeats earns one pick, not five hundred", mulligan.PendingPicks == 1 && !mulligan.IsFirstClear);
		now += TimeSpan.FromDays(30);
		for (int i = 0; i < 500; i++) GameEvents.RaiseStageCleared(4);
		T("a month away saves up two at most", mulligan.PendingPicks == 3);
		for (int i = 0; i < 500; i++) { now += TimeSpan.FromHours(1); GameEvents.RaiseStageCleared(1); }
		T("easy stages earn nothing, however long", mulligan.PendingPicks == 3);
		now -= TimeSpan.FromDays(400);
		GameEvents.RaiseStageCleared(4);
		now += TimeSpan.FromHours(Balance.RepeatPickHours + 1);
		GameEvents.RaiseStageCleared(4);
		T("a clock put right doesn't lock repeats out for a year", mulligan.PendingPicks == 4);
		GameEvents.RaiseStageCleared(5);
		T("a first clear always pays", mulligan.PendingPicks == 5);

		// What turns up for someone whose best gem is tier 5.
		Dictionary<bool, Dictionary<int, int>> seen = new() { [true] = new(), [false] = new() };
		foreach (bool first in new[] { true, false })
		{
			for (int i = 0; i < 400; i++)
			{
				Fresh("t5_0", "t4_3", "t4_4");
				Game.Run = null; // nobody's progress to hold the picks back
				GameEvents.RaiseStageCleared(0);
				if (!first) { mulligan.Pick(0); Bag.Gems.RemoveRange(3, Bag.Gems.Count - 3); GameEvents.RaiseStageCleared(0); }
				foreach (GemDef def in mulligan.Choices) seen[first][def.Tier] = seen[first].GetValueOrDefault(def.Tier) + 1;
				if (mulligan.Choices.Any(c => c.Source == GemSource.Trophy)) T("no trophies in the hand", false);
			}
		}
		string Show(bool first) => string.Join(" ", seen[first].OrderBy(s => s.Key).Select(s => $"T{s.Key}:{s.Value / 12.0:0}%"));
		double Mean(bool first) => seen[first].Sum(s => s.Key * s.Value) / (double)seen[first].Values.Sum();
		T("first clears offer gems near the player's best, never beyond it", !seen[true].ContainsKey(6) && seen[true][4] > seen[true][5] && Mean(true) is > 3 and < 4.5, Show(true));
		T("repeats sit well below", !seen[false].ContainsKey(4) && Mean(false) < Mean(true) - 1, Show(false));

		// t5_3 wants t4_3, t4_4 and t4_5, and only the last is missing.
		int fits = 0, others = 0;
		for (int i = 0; i < 600; i++)
		{
			Fresh("t5_0", "t4_3", "t4_4");
			Game.Run = null;
			GameEvents.RaiseStageCleared(0);
			fits += mulligan.Choices.Count(c => c.Id == "t4_5");
			others += mulligan.Choices.Count(c => c.Id == "t4_9");
		}
		T("a gem that completes a recipe turns up more often", fits > others * 1.7, $"{fits} against {others}");

		Fresh("t1_0");
		Game.Forges[ForgeId.Architect] = new Forge(ForgeId.Architect, ("mulligan_choices", 1));
		GameEvents.RaiseStageCleared(0);
		T("the Architect's Table adds a fourth", mulligan.Choices.Distinct().Count() == 4);
		return Bad;
	}
}
