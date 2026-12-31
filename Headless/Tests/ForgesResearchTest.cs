using System; using System.Collections.Generic; using System.Linq;
using ForgesTests; using GemTD; using TowerDefence.Stats; using Util.Maths; using static ForgesTests.Check;

/// <summary>Research in real time, above all with the game closed.</summary>
static class ForgesResearchTest
{
	static int Main()
	{
		Queue(); Closed(); Desk(); Payoffs();
		return Bad;
	}

	static void Queue()
	{
		Bench b = new Bench(best: 45); ResearchLab lab = b.Set.Research; ForgeNode node = lab.Node("executioner"), other = lab.Node("curator");
		int bought = 0; GameEvents.ForgeBought += (f, n) => bought++;
		T("the first projects take minutes", lab.Nodes.Where(n => n.UnlockRound == 0).All(n => lab.Duration(n).TotalMinutes <= 10));
		TimeSpan first = lab.Duration(node); double price = (double)lab.Cost(node); b.Wallet.Set(CurrencyKind.Dust, 1000);
		T("starting one pays now and gives nothing yet", lab.Start(node) && Near((double)b.Wallet.Get(CurrencyKind.Dust), 1000 - price) && node.Level == 0 && bought == 0 && lab.Running.Count == 1);
		T("the next level of the same node is dearer and slower", (double)lab.Cost(node) > price && lab.Duration(node) > first);
		T("a second one waits its turn behind the only desk", lab.Start(node) && lab.Running[1].StartedUtc == lab.Running[0].DoneUtc && lab.QueueSlots == 2 && lab.Desks == 1);
		double left = (double)b.Wallet.Get(CurrencyKind.Dust);
		T("a full queue takes no more and no Dust", !lab.Start(other) && lab.Affordable(other) == 0 && (double)b.Wallet.Get(CurrencyKind.Dust) == left);
		b.Now += first - TimeSpan.FromSeconds(1); Bench.Tick();
		T("not a second early", node.Level == 0 && Math.Abs(lab.TimeLeft(lab.Running[0]).TotalSeconds - 1) < 0.01);
		b.Now += TimeSpan.FromSeconds(1); Bench.Tick();
		T("done on the dot, by the game's own tick", node.Level == 1 && bought == 1 && lab.Running.Count == 1);
		b.Now += TimeSpan.FromDays(1);
		T("looking at the queue is enough to finish it", lab.Running.Count == 0 && node.Level == 2 && bought == 2);

		b.Run.Best = 5000; b.Wallet.Fill();
		foreach (ForgeNode n in lab.Nodes) n.Level = n.MaxLevel > 0 ? n.MaxLevel - 1 : 300;
		T("none ever takes longer than the limit", lab.Nodes.All(n => lab.Duration(n).TotalMinutes <= ResearchLab.MostMinutes));
		T("a capped node can't be queued past its cap", lab.Start(lab.Node("swift_study")) && !lab.Start(lab.Node("swift_study")));
	}

	static void Closed()
	{
		Bench b = new Bench(best: 60); ResearchLab lab = b.Set.Research;
		lab.Node("shelf").Level = 3;
		string[] line = { "executioner", "curator", "executioner", "open_wounds", "swift_study" };
		T("five lined up", line.All(id => lab.Start(lab.Node(id))) && lab.Running.Count == 5);
		DateTime[] due = lab.Running.Select(p => p.DoneUtc).ToArray(); string saved = lab.Save();

		Bench part = new Bench(best: 60) { Now = due[2].AddSeconds(5) }; part.Set.Research.Load(saved);
		T("loading alone finishes nothing: the wallet may not be loaded yet", part.Set.Research.Node("executioner").Level == 0);
		Bench.Tick();
		T("away for three of five: three done, two still on their own schedule", part.Set.Research.Node("executioner").Level == 2 && part.Set.Research.Node("curator").Level == 1 && part.Set.Research.Running.Select(p => p.DoneUtc).SequenceEqual(due.Skip(3)));

		Bench all = new Bench(best: 60) { Now = due[4].AddDays(30) }; all.Set.Research.Load(saved); Bench.Tick(); Bench.Tick();
		T("away for a month: all five, once each", all.Set.Research.Running.Count == 0 && all.Set.Research.Nodes.Sum(n => n.Level) == 3 + 5);
		T("and the lab is free again", all.Set.Research.Affordable(all.Set.Research.Node("curator")) > 0 && all.Set.Research.Start(all.Set.Research.Node("curator")) && all.Set.Research.Running[0].StartedUtc == all.Now);

		Bench back = new Bench(best: 60) { Now = b.Now.AddDays(-2) }; back.Set.Research.Load(saved); Bench.Tick();
		T("a clock set back finishes nothing and loses nothing", back.Set.Research.Running.Count == 5 && back.Set.Research.Nodes.Sum(n => n.Level) == 3);
		T("and the plan keeps its order and its lengths, but starts now rather than in two days", back.Set.Research.Running.Select(p => p.DoneUtc.AddDays(2)).SequenceEqual(due) && back.Set.Research.Running[0].StartedUtc == back.Now);
	}

	static void Desk()
	{
		Bench b = new Bench(); ResearchLab lab = b.Set.Research; lab.Node("shelf").Level = 4; lab.Node("desk").Level = 1; lab.Node("theory").Level = 10;
		T("two desks work at once", lab.Desks == 2 && lab.QueueSlots == 7 && lab.Start(lab.Node("desk")) && lab.Start(lab.Node("theory")) && lab.Running.All(p => p.StartedUtc == b.Now));
		for (int i = 0; i < 5; i++) lab.Start(lab.Node("theory"));
		DateTime desk = lab.Running.First(p => p.Node.Id == "desk").DoneUtc;
		List<ResearchProject> waiting = lab.Running.Where(p => p.StartedUtc > desk).OrderBy(p => p.StartedUtc).ToList(); TimeSpan[] takes = waiting.Select(p => p.DoneUtc - p.StartedUtc).ToArray();
		b.Now = desk; Bench.Tick();
		T("the third desk takes the next in line, the moment it arrives", lab.Desks == 3 && waiting.Count >= 2 && waiting[0].StartedUtc == desk && waiting.Select(p => p.DoneUtc - p.StartedUtc).SequenceEqual(takes), $"{waiting.Count} waiting");
		T("never more at work than there are desks", lab.Running.All(p => lab.Running.Count(q => q.StartedUtc <= p.StartedUtc && q.DoneUtc > p.StartedUtc) <= 3));

		// The same thing with the game closed must come out the same.
		Bench x = new Bench(); var one = x.Set.Research; one.Node("desk").Level = 0; one.Node("shelf").Level = 4; one.Start(one.Node("desk")); foreach (string id in new[] { "kinship", "cartography", "skyward", "kinship" }) one.Start(one.Node(id));
		string saved = one.Save(); DateTime last = one.Running.Max(p => p.DoneUtc);
		var log = new List<string>(); GameEvents.ForgeBought += (f, n) => log.Add($"{n.Id}{n.Level}");
		while (one.Running.Count > 0) { x.Now += TimeSpan.FromSeconds(30); } DateTime open = x.Now;
		Bench y = new Bench { Now = open }; y.Set.Research.Load(saved); var log2 = new List<string>(); GameEvents.ForgeBought += (f, n) => log2.Add($"{n.Id}{n.Level}"); Bench.Tick();
		T("closed or open, the same projects finish in the same order by the same time", y.Set.Research.Running.Count == 0 && log.SequenceEqual(log2) && log.Count == 5 && open < last, string.Join(",", log) + " / " + string.Join(",", log2));
	}

	static void Payoffs()
	{
		Bench b = new Bench(best: 700); ResearchLab lab = b.Set.Research; b.Gem("opal"); b.Gem("ruby"); int had = b.Inventory.Gems.Count;
		lab.Start(lab.Node("expedition")); b.Now += TimeSpan.FromDays(2); Bench.Tick();
		T("an expedition brings back a gem one tier below the best", b.Inventory.Gems.Count == had + 1 && b.Inventory.Gems.Last().Def.Tier == 2 && b.Inventory.Gems.Last().Def.Source != GemSource.Trophy);
		T("and can go again", lab.Affordable(lab.Node("expedition")) >= 1);
		lab.Node("royalties").Level = 1; lab.Start(lab.Node("curator")); b.Wallet.Set(CurrencyKind.Gold, 0); b.Now += TimeSpan.FromDays(9); Bench.Tick();
		Near("Royalties pay when a project is done", (double)b.Wallet.Get(CurrencyKind.Gold), 500);
	}
}
