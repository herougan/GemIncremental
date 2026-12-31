using System; using System.Collections.Generic; using System.Linq;
using ForgesTests; using GemTD; using Util.Maths; using static ForgesTests.Check;

/// <summary>The tables themselves: prices, values, text, ids, and what opens when.</summary>
static class ForgesTablesTest
{
	static int Main()
	{
		Bench bench = new Bench();
		foreach (GemDef gem in GemLibrary.All) bench.Inventory.Found.Add(gem.Id);
		List<(Player.Forge forge, ForgeNode node)> all = bench.Set.All.SelectMany(f => f.Nodes.Select(n => ((Player.Forge)f, n))).ToList();
		foreach (GemDef gem in GemLibrary.All) all.Add((bench.Set.GemCutter, bench.Set.GemCutter.MasteryOf(gem.Id)));

		T("every forge is installed", Game.Forges.Count == 13 && Enum.GetValues(typeof(ForgeId)).Cast<ForgeId>().All(id => Game.Forges[id].Id == id));
		foreach (Player.Forge forge in bench.Set.All)
			T($"{forge.Name} has 4 to 14 nodes, or 26 if it shows one machine at a time, not counting gem types", forge.Nodes.Count >= 4 && forge.Nodes.Count <= (forge is Works ? 26 : 14), forge.Nodes.Count.ToString());

		var agreed = new Dictionary<ForgeId, string[]>
		{
			[ForgeId.Architect] = new[] { "slots", "storage", "rocks", "mulligan_choices" }, [ForgeId.Sanctum] = new[] { "core_health", "core_regen", "thorn_pulse", "second_chance" },
			[ForgeId.Treasury] = new[] { "gold_gain", "offline_rate", "offline_cap", "boss_dust" },
		};
		T("the ids other areas read exist", agreed.All(pair => pair.Value.All(id => Game.Forges[pair.Key].Nodes.Any(n => n.Id == id))));

		string Name((Player.Forge forge, ForgeNode node) n) => $"{n.forge.Id}/{n.node.Id}";
		string Failing(Func<Player.Forge, ForgeNode, bool> ok) => string.Join(", ", all.Where(n => !ok(n.forge, n.node)).Select(Name));
		void Every(string what, Func<Player.Forge, ForgeNode, bool> ok) { string bad = Failing(ok); T(what, bad == "", bad); }

		int Top(ForgeNode node) => node.MaxLevel > 0 ? node.MaxLevel : 400;
		Every("every price rises, level by level", (f, n) => Enumerable.Range(0, Top(n) - 1).All(l => Big.Log(n.CostAt(l + 1)) > Big.Log(n.CostAt(l)) && Big.Log(n.CostAt(l)) >= 0));
		Every("every value rises, from nothing at level 0", (f, n) => n.ValueAt(0) == 0 && Enumerable.Range(0, Top(n)).All(l => n.ValueAt(l + 1) > n.ValueAt(l)));
		Every("values stay finite far past the year", (f, n) => double.IsFinite(n.ValueAt(n.MaxLevel > 0 ? n.MaxLevel : 3000)));
		Every("the text shows the value", (f, n) => new[] { 1, 7, 10 }.Where(l => n.MaxLevel == 0 || l <= n.MaxLevel).All(l => n.EffectAt(l).Any(char.IsDigit) && !n.EffectAt(l).Contains("{") && (n.EffectAt(l) != n.EffectAt(l - 1))));
		Every("everything is described", (f, n) => !string.IsNullOrEmpty(n.Name) && !string.IsNullOrEmpty(n.Description) && n.Description.EndsWith(".") && !string.IsNullOrEmpty(n.Icon));
		Every("a milestone is a clearly bigger step than the levels around it", (f, n) => n.MilestoneEvery == 0 || (n.MaxLevel > 0 && n.MilestoneEvery > n.MaxLevel)
			|| n.ValueAt(n.MilestoneEvery) - n.ValueAt(n.MilestoneEvery - 1) > 1.8 * (n.ValueAt(n.MilestoneEvery - 1) - n.ValueAt(n.MilestoneEvery - 2)));

		// Prices summed in one go agree with prices summed one at a time, and Affordable is exactly the most that fits.
		Every("buying 50 at once costs the same as one by one", (f, n) =>
		{
			int count = Math.Min(50, Top(n)); ddouble sum = 0;
			for (int l = 0; l < count; l++) sum += n.CostAt(l);
			return Near(Big.Log(f.Cost(n, count)), Big.Log(sum), 1e-3);
		});
		string wrong = "";
		foreach (var n in all.Where(n => n.forge.Id != ForgeId.Research))
			foreach (double digits in new[] { 0, 0.5, 1, 2, 3.3, 5.9, 6.1, 9, 20, 60, 150, 400 })
			{
				if (n.node.Currency is CurrencyKind.Prism or CurrencyKind.Valor && digits > 6) continue; // counted by hand, never in the millions
				ddouble money = new ddouble(1, digits); bench.Wallet.Set(n.node.Currency, money);
				int count = n.forge.Affordable(n.node);
				bool fits = count == 0 || Big.AtLeast(money, n.forge.Cost(n.node, count)), most = (n.node.MaxLevel > 0 && count == n.node.MaxLevel) || Big.Log(n.forge.Cost(n.node, count + 1)) > digits - 1e-9;
				if (!fits || !most) wrong += $" {Name(n)}@1e{digits}={count}";
			}
		T("Affordable is exactly the most the money buys, at any scale", wrong == "", wrong);

		// First session: 50 Gold to start, a few hundred soon after, about 80 Dust and 4 Prisms in the first half hour.
		Bench start = new Bench(false, 0);
		start.Gem("ruby", 1, 1);
		double Purse(CurrencyKind kind) => kind == CurrencyKind.Gold ? Balance.StartingGold : kind == CurrencyKind.Dust ? 40 : 4;
		T("nothing's lit before the first rounds, and they open one at a time", !start.Set.All.Any(f => f.IsOpen) && start.Set.All.Select(f => f.OpensAt).Distinct().Count() == 13);
		foreach (Player.Forge forge in start.Set.All.Where(f => f.OpensAt < 50)) { start.Run.Best = forge.OpensAt; // the later ones have a player with a full purse
			T($"{forge.Name} has something to buy in the first session", forge.Nodes.Any(n => forge.IsUnlocked(n) && (double)forge.Cost(n) <= Purse(n.Currency))); }

		foreach (Player.Forge forge in start.Set.All) Console.WriteLine($"  {forge.Name}: {string.Join(", ", forge.Nodes.Select(n => $"{n.Id}{(n.UnlockRound > 0 ? "@" + n.UnlockRound : "")}"))}");
		return Bad;
	}
}
