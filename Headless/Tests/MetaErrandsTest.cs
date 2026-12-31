using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using MetaTests;
using TowerDefence.Stats;
using Util.Maths;

/// <summary>Gems out on errands: who can go, when they're back, what they bring, and that odd clocks and odd parties lose nothing.</summary>
static class MetaErrandsTest
{
	static int failed;
	static void T(string what, bool ok, object got = null) { if (!ok) failed++; Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {what}{(ok || got == null ? "" : ": " + got)}"); }

	static Pretend p;
	static Errands errands;
	static List<GemInstance> Bag => p.Gems;

	static int Main()
	{
		p = new Pretend("errands").Boot(); errands = (Errands)Game.Errands;
		foreach (GemInstance gem in Bag.ToList()) Bag.Remove(gem);

		T("nobody asks before round 300", !errands.IsOpen && errands.Offers.Count == 0 && errands.Slots == 0);
		p.Best = 300;
		foreach (string id in new[] { "sapphire", "emerald", "topaz", "amethyst", "ruby" }) p.Grant(id, GrantReason.Other, 10);
		T("then three do, no two alike", errands.IsOpen && errands.Offers.Count == 3 && errands.Offers.Select(o => o.Def).Distinct().Count() == 3);
		T("and only for elements there are", errands.Offers.All(o => Bag.Any(g => g.Def.Element == o.Wants)));
		T("nothing asks before its round", errands.Offers.All(o => o.Def.FromRound <= 300));

		Errand first = errands.Offers.OrderBy(o => o.Def.BringsGem).First();
		List<GemInstance> party = errands.Best(first);
		T("the best three: the right element first", party.Count == 3 && errands.Share(first, party[0]) == party.Max(g => errands.Share(first, g)) && (party[0].Def.Element == first.Wants || party[0].Def.Secondary == first.Wants));
		T("the right element counts double", Math.Abs(errands.Share(first, party[0]) - party[0].Def.Tier * 0.2) < 1e-9);
		T("not four, not twice the same, not nobody", !errands.Send(first, Game.Inventory.Stored.Take(4).ToList()) && !errands.Send(first, new[] { party[0], party[0] }) && !errands.Send(first, new List<GemInstance>()));
		Bag[0].OnBoard = true; T("not one that stands on the board", !errands.Send(first, new[] { Bag[0] })); Bag[0].OnBoard = false;

		T("off they go", errands.Send(first, party) && errands.Away.Count == 1 && errands.Offers.Count == 3 && party.All(errands.IsAway) && errands.Free.Count() == Game.Inventory.Stored.Count() - 3);
		T("one at a time to begin with", !errands.Send(errands.Offers[0], errands.Best(errands.Offers[0])));
		T("not back yet", !errands.IsBack(first) && errands.Collect(first) == null && Math.Abs((errands.TimeLeft(first) - TimeSpan.FromHours(first.Def.Hours)).TotalSeconds) < 1);

		MetaSystems.SaveNow();
		string kept = errands.Save();
		p.Boot(); errands = (Errands)Game.Errands; first = null;
		T("a save keeps them", errands.Save() == kept && errands.Away.Count == 1 && errands.PartyOf(errands.Away[0]).Count == 3, errands.Save());

		int told = 0; errands.CameBack += _ => told++;
		Errand home = errands.Away[0];
		p.Now = p.Now.AddHours(home.Def.Hours + 0.01);
		errands.Tick(); errands.Tick();
		T("back on time, and said once", errands.IsBack(home) && told == 1);
		ddouble dust = Game.Wallet.Get(CurrencyKind.Dust), gold = Game.Wallet.Get(CurrencyKind.Gold);
		Reward due = errands.Pay(home, errands.PartyOf(home)), got = errands.Collect(home);
		T("they bring what was promised", got != null && got.Amount == due.Amount && Game.Wallet.Get(got.Currency.Value) > (got.Currency == CurrencyKind.Dust ? dust : gold) && errands.Away.Count == 0 && errands.Done == 1);
		T("only once", errands.Collect(home) == null);

		Errand second = errands.Offers[0]; errands.Send(second, errands.Best(second));
		foreach (GemInstance gem in errands.PartyOf(second).Skip(1).ToList()) gem.OnBoard = true;
		p.Now = p.Now.AddHours(200);
		T("whoever was placed has come home early", errands.PartyOf(second).Count == 1 && errands.Collect(second) != null);
		foreach (GemInstance gem in Bag) gem.OnBoard = false;
		Errand third = errands.Offers[0]; errands.Send(third, errands.Best(third));
		foreach (GemInstance gem in Bag) gem.OnBoard = true;
		p.Now = p.Now.AddHours(200);
		int done = errands.Done; T("nobody left to go brings nothing, and doesn't stay in the way", errands.IsBack(third) && errands.Collect(third) == null && errands.Away.Count == 0 && errands.Done == done);
		foreach (GemInstance gem in Bag) gem.OnBoard = false;

		List<int> before = errands.Offers.Select(o => o.Serial).ToList();
		p.Now = p.Now.AddDays(1); T("new ones every day, but the rare ones wait", errands.Offers.All(o => o.Def.EveryDays > 0 || !before.Contains(o.Serial)));

		// A clock that leaps to 2099 and back.
		p.Now = p.Now.AddYears(70); MetaSystems.Calendar.Observe();
		Errand lost = errands.Offers[0]; errands.Send(lost, errands.Best(lost));
		p.Now = p.Now.AddYears(-70).AddHours(1); MetaSystems.Calendar.Observe();
		T("a wrong clock put right doesn't keep them for seventy years", errands.TimeLeft(lost).TotalHours <= lost.Def.Hours + 0.01, errands.TimeLeft(lost));
		T("called back", errands.Recall(lost) && errands.Free.Count() == Game.Inventory.Stored.Count());

		p.Best = 4000;
		for (int day = 0; day < 40 && errands.Offers.All(o => o.Def.EveryDays == 0); day++) p.Now = p.Now.AddDays(1);
		Errand rare = errands.Offers.First(o => o.Def.EveryDays > 0); errands.Send(rare, errands.Best(rare));
		T("a rare one doesn't come straight back", errands.Offers.All(o => o.Def != rare.Def)); errands.Recall(rare);
		bool came = false; for (int day = 0; day < 12 && !came; day++) { p.Now = p.Now.AddDays(1); came = errands.Offers.Any(o => o.Def == rare.Def || o.Def.EveryDays > 0); }
		T("called back, it may", came);
		T("four at once, late", errands.Slots == 4);
		foreach (ErrandDef def in Errands.All)
		{
			Reward one = def.Pay(1), ten = def.Pay(10);
			T($"{def.Title} pays something", !string.IsNullOrEmpty(one.Text) && (def.BringsGem ? one.RandomGemTier > 0 : one.Amount > 0 && ten.Amount > one.Amount), one.Text);
		}
		HashSet<string> met = new(); for (int day = 0; day < 40; day++) { p.Now = p.Now.AddDays(1); 
			foreach (Errand e in errands.Away.Where(errands.IsBack).ToList()) errands.Collect(e);
			foreach (Errand e in errands.Offers.ToList()) { met.Add(e.Def.Id); if (e.Def.EveryDays > 0) errands.Send(e, errands.Best(e)); }
			if (errands.Offers.Count(o => o.Def.EveryDays > 0) > 1) met.Add("two rare ones at once");
		}
		T("every kind comes round", met.Count == Errands.All.Count, met.Count);
		errands.Load("{\"away\":[{\"id\":\"gone\"},5],\"offers\":3}"); T("a broken save is a fresh start", errands.Away.Count == 0 && errands.Offers.Count == 3, $"{errands.Away.Count} {errands.Offers.Count} {errands.Save()}");

		// The real bag and the real fusing.
		Inventory bag = new(); Game.Inventory = bag; Fusion fusion = new(bag);
		foreach (string id in new[] { "ruby", "ruby", "ruby", "sapphire" }) bag.Grant(id, GrantReason.Other, 5);
		p.Best = 300; int could = fusion.Available().Count; Errand calls = errands.Offers[0]; List<GemInstance> gone = bag.All.Take(3).ToList();
		T("whoever is out isn't fused", could > 0 && errands.Send(calls, gone) && fusion.Available().SelectMany(o => o.Slots).SelectMany(x => x).All(g => !gone.Contains(g)) && fusion.Available().Count < could, could);
		return failed;
	}
}
