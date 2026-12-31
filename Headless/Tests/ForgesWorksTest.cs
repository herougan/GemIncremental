using System; using System.Linq;
using ForgesTests; using GemTD; using Util.Maths; using static ForgesTests.Check;

/// <summary>The Machine Hall: what each machine counts, what a loop brings, and how they drive each other.</summary>
static class ForgesWorksTest
{
	static int Main()
	{
		Bench bench = new Bench(true, 0);
		Works hall = bench.Set.Works;
		Machine At(MachineId id) => hall[id];
		double Have(CurrencyKind kind) => (double)Game.Wallet.Get(kind);
		void Best(int round) => bench.Run.Best = round;
		EnemyDef plain = EnemyLibrary.All.First(e => e.Role == EnemyRole.Common), elite = EnemyLibrary.All.First(e => e.Role == EnemyRole.Elite), boss = EnemyLibrary.All.First(e => e.Role == EnemyRole.Boss);

		foreach (CurrencyKind kind in new[] { CurrencyKind.Crystal, CurrencyKind.Mile, CurrencyKind.Spark, CurrencyKind.Star }) bench.Wallet.Set(kind, 0);
		Best(0);
		hall.Feed(MachineId.Crushinator, 50000);
		T("a machine that hasn't arrived counts nothing", !At(MachineId.Crushinator).IsOpen && At(MachineId.Crushinator).Loops == 0 && At(MachineId.Crushinator).Progress == 0);

		Best(Balance.CrushRound);
		GameEvents.RaiseEnemyKilled(plain, default); GameEvents.RaiseEnemyKilled(elite, default); GameEvents.RaiseEnemyKilled(boss, default);
		T("kills fill the vat, elites and bosses by more", At(MachineId.Crushinator).Progress == 1 + Balance.EliteCrush + Balance.BossCrush, At(MachineId.Crushinator).Progress.ToString());
		hall.Feed(MachineId.Crushinator, 10000);
		T("it goes round at 10,000 and keeps the rest", At(MachineId.Crushinator).Loops == 1 && At(MachineId.Crushinator).Progress == 1 + Balance.EliteCrush + Balance.BossCrush);

		Best(Balance.PressRound);
		hall.Feed(MachineId.Crushinator, 10000 * Balance.PressLoop);
		T("the Press runs on the Crushinator's loops", At(MachineId.Press).Loops == 1 && Have(CurrencyKind.Crystal) > 0);
		T("nothing else moved", At(MachineId.Wheel).Loops == 0 && At(MachineId.Bench).Loops == 0 && Have(CurrencyKind.Mile) == 0 && Have(CurrencyKind.Spark) == 0);

		double size = At(MachineId.Crushinator).Size();
		Node("crush_size").Level = 20;
		T("a smaller vat goes round on fewer kills", At(MachineId.Crushinator).Size() < size / 3, At(MachineId.Crushinator).Size().ToString());
		Node("crush_size").Level = 0;
		ddouble before = At(MachineId.Press).Yield();
		Best(Balance.PressRound + (int)(Balance.YieldRounds * 1.2));
		T("a loop further on brings more", At(MachineId.Press).Yield() > before * (ddouble)2);

		// The bench: a level is a level, however many are bought at a time.
		GemInstance gem = bench.Gem("ruby", 5, 5);
		double taught = At(MachineId.Bench).Progress;
		gem.Level = 6; GameEvents.RaiseGemLevelled(gem);
		double one = At(MachineId.Bench).Progress - taught;
		gem.Level = 26; GameEvents.RaiseGemLevelled(gem);
		T("the Bench learns from every level, one at a time or twenty", one == 1 && At(MachineId.Bench).Progress - taught == 21, $"{one} then {At(MachineId.Bench).Progress - taught}");
		bench.Wallet.Set(CurrencyKind.Gold, new ddouble(1, 30));
		TowerDefence.Manager.TickManager.Step(0.02f);
		taught = At(MachineId.Bench).Progress;
		ForgeNode attack = bench.Set.Foundry.Nodes.First(n => n.Id == "attack");
		bench.Set.Foundry.Buy(attack, 3); bench.Set.Foundry.Buy(attack, 4);
		T("and from what is bought at a forge", At(MachineId.Bench).Progress - taught == 7, (At(MachineId.Bench).Progress - taught).ToString());

		// The dial turns the others over.
		Best(Balance.DialRound);
		double crush = At(MachineId.Crushinator).Loops, wheel = At(MachineId.Wheel).Loops, lessons = At(MachineId.Bench).Loops;
		hall.Away(0, Balance.DialLoop);
		T("the Dial's hour turns every machine before it once", At(MachineId.Crushinator).Loops == crush + 1 && At(MachineId.Wheel).Loops == wheel + 1 && At(MachineId.Bench).Loops == lessons + 1);

		ddouble once = hall.MoonPower; double gift = hall.MoonGift;
		T("and makes every gem stronger", once > 1);
		Best(Balance.RoundsPerZone * 4);
		T("a later loop gives more, and nothing already given changes", hall.MoonGift > gift && hall.MoonPower == once);
		Best(Balance.OrreryRound);
		hall.Feed(MachineId.Wheel, Balance.WheelLoop * Balance.OrreryLoop);
		T("the Orrery counts the others' loops", At(MachineId.Orrery).Loops == 1 && Have(CurrencyKind.Star) > 0, At(MachineId.Orrery).Loops.ToString());

		// Away and back, and across a save.
		double dial = At(MachineId.Dial).Loops * Balance.DialLoop + At(MachineId.Dial).Progress;
		At(MachineId.Crushinator).PerMinute = 500; crush = At(MachineId.Crushinator).Loops * 10000 + At(MachineId.Crushinator).Progress;
		hall.Away(0, 30);
		T("the Dial counts real minutes away, the rest only what's paid", At(MachineId.Dial).Loops * Balance.DialLoop + At(MachineId.Dial).Progress == dial + 30 && At(MachineId.Crushinator).Loops * 10000 + At(MachineId.Crushinator).Progress >= crush);
		double Dialled() => At(MachineId.Dial).Loops * Balance.DialLoop + At(MachineId.Dial).Progress;
		dial = Dialled(); hall.Minutes(10);
		T("a minute of play counts on it for more", Math.Abs(Dialled() - dial - 10 * (1 + Balance.DialPlaying)) < 1e-6, (Dialled() - dial).ToString());
		for (int minute = 0; minute < 1440; minute++) hall.Minutes(1);
		dial = Dialled(); for (int minute = 0; minute < 1440; minute++) hall.Minutes(1);
		T("but never being away isn't worth twice the time", Dialled() - dial < 1440 * 1.9, (Dialled() - dial).ToString());
		hall.Away(0, 1440);
		T("a day off brings all of it back", hall.Moonlight == Balance.DialPlayDay);
		At(MachineId.Crushinator).Progress = 0; crush = At(MachineId.Crushinator).Loops;
		hall.Away(10, 10);
		T("time away goes on at the pace there was", At(MachineId.Crushinator).Progress == 5000 && At(MachineId.Crushinator).Loops == crush, At(MachineId.Crushinator).Progress.ToString());
		Node("press_power").Level = 7;
		string saved = hall.Save();
		Works other = new Works(); other.Load(saved);
		T("a save keeps levels, loops and the part count", other.Save() == saved && other.MoonPower == hall.MoonPower && other[MachineId.Crushinator].Progress == 5000 && other.Nodes.First(n => n.Id == "press_power").Level == 7);
		other.Load("{\"Machines\":[{\"Id\":\"Crushinator\",\"Progress\":-5,\"Loops\":1e999},{\"Id\":\"Gone\",\"Loops\":3}]}");
		T("a damaged one is made sane", other.Machines.All(m => double.IsFinite(m.Progress) && m.Progress >= 0 && double.IsFinite(m.Loops)));
		other.Load(null);
		T("an old save, from before the hall, starts empty", other.Machines.All(m => m.Loops == 0 && m.Progress == 0));

		// Parts: one at a time, worth more the more it's played to.
		Best(Balance.OrreryRound);
		double Worth(string id) => hall.Worth(Fittings.All.First(f => f.Id == id));
		bool Fit(string id) => hall.Fit(Fittings.All.First(f => f.Id == id));
		foreach (Machine machine in hall.Machines) T($"{machine.Name} takes three parts", Fittings.For(machine.Id).Count() == 3);
		hall.Load(null); Node("crush_big").Level = 0;
		T("nothing is known of a part before there's something to count", double.IsNaN(Worth("crush_big")));
		GameEvents.RaiseEnemyKilled(elite, new UnityEngine.Vector3(500, 0, 500));
		T("then it's known without being fitted", Worth("crush_big") == Balance.FitBig && Worth("crush_gate") == 1, Worth("crush_big").ToString());
		T("a first part keeps the count", Fit("crush_big") && At(MachineId.Crushinator).Progress == Balance.EliteCrush && !Fit("crush_big"));
		GameEvents.RaiseEnemyKilled(elite, new UnityEngine.Vector3(500, 0, 500));
		T("and counts its own way from then on", At(MachineId.Crushinator).Progress == Balance.EliteCrush * (1 + Balance.FitBig), At(MachineId.Crushinator).Progress.ToString());
		string fitted = hall.Save(); Works again = new Works(); again.Load(fitted);
		T("a save keeps the part", again[MachineId.Crushinator].Fitted?.Id == "crush_big" && Math.Abs(again.Worth(Fittings.All.First(f => f.Id == "crush_big")) - Balance.FitBig) < 1e-9 && again.Save() == fitted);
		T("another part empties the machine", Fit("crush_gate") && At(MachineId.Crushinator).Progress == 0);
		ddouble plainly = At(MachineId.Press).Yield(); Fit("press_mixed");
		T("a plate pays by what's on the board", ddouble.Ratio(At(MachineId.Press).Yield(), plainly) is var more && Math.Abs(more - Worth("press_mixed")) < 1e-9, more.ToString());
		Fit("bench_forge"); taught = At(MachineId.Bench).Progress; gem.Level += 4; GameEvents.RaiseGemLevelled(gem);
		T("the notebook thinks little of gem levels", At(MachineId.Bench).Progress - taught <= 2, (At(MachineId.Bench).Progress - taught).ToString());
		Fit("bench_fuse"); GameEvents.RaiseGemFused(gem);
		T("a fusion is part of a loop", Math.Abs(At(MachineId.Bench).Progress / At(MachineId.Bench).Size() - Balance.FitFusion) < 1e-9);
		Fit("dial_drive"); wheel = At(MachineId.Wheel).Loops; hall.Away(0, At(MachineId.Dial).Size());
		T("a second belt turns the others twice", At(MachineId.Wheel).Loops == wheel + 2);
		hall.Load(null);

		// The late ones.
		Best(Balance.LoomRound);
		hall.Feed(MachineId.Wheel, At(MachineId.Wheel).Size() * 10000); wheel = At(MachineId.Wheel).Loops; crush = At(MachineId.Crushinator).Loops;
		Fit("bell_wheel"); At(MachineId.Wheel).PerMinute = At(MachineId.Wheel).Size() * 400; double due = hall.RingTurns;
		void Hit(GemInstance by, bool crit) => GameEvents.RaiseHitLanded(by, plain, 1, crit, default);
		Hit(gem, false); T("the Bell hears critical hits only", At(MachineId.Bell).Progress == 0); Hit(gem, true); T("one each", At(MachineId.Bell).Progress == 1);
		hall.Feed(MachineId.Bell, At(MachineId.Bell).Size() - 1);
		T("it rings for the machine it's tied to, by its pace", due == 200 && At(MachineId.Wheel).Loops == wheel + due && At(MachineId.Crushinator).Loops == crush, $"{due}, {At(MachineId.Wheel).Loops - wheel}");
		double onebyone = At(MachineId.Wheel).Loops, start = onebyone; for (int i = 0; i < 50; i++) hall.Feed(MachineId.Bell, At(MachineId.Bell).Size()); onebyone = At(MachineId.Wheel).Loops;
		At(MachineId.Wheel).Loops = start; hall.Feed(MachineId.Bell, At(MachineId.Bell).Size() * 50);
		T("fifty rings at once are worth fifty", Math.Abs(At(MachineId.Wheel).Loops / onebyone - 1) < 0.01, $"{At(MachineId.Wheel).Loops} {onebyone}");
		int wave = 100;
		void Round(params string[] what) { GameEvents.RaiseRoundStarted(++wave); foreach (string w in what) if (w == "leak") GameEvents.RaiseEnemyLeaked(plain, default); else Hit(gem, false); GameEvents.RaiseRoundCleared(wave); }
		hall.Load(null); Round(); Round(); Round();
		T("clean rounds play one, two, three notes", At(MachineId.Box).Progress == 6 && hall.CleanRun == 3, At(MachineId.Box).Progress.ToString());
		Round("leak", "leak"); T("somebody getting through ends the run", At(MachineId.Box).Progress == 6 && hall.CleanRun == 0);
		for (int i = 0; i < 8; i++) Round(); Fit("box_soft"); Round("leak", "leak"); T("the pedal halves it, once a round", hall.CleanRun == 4);
		ddouble quiet = At(MachineId.Press).Yield(); At(MachineId.Box).Loops = 7;
		T("three doublings, and every machine makes more", Math.Abs(ddouble.Ratio(At(MachineId.Press).Yield(), quiet) - 1 - 3 * Balance.BoxGift) < 1e-9 && hall.BoxNext > hall.BoxGift);
		double threads = At(MachineId.Loom).Progress; Round("hit", "hit"); T("a kind of gem spins one thread a round", At(MachineId.Loom).Progress == threads + 1, (At(MachineId.Loom).Progress - threads).ToString());
		Fit("loom_colour"); threads = At(MachineId.Loom).Progress; Round("hit"); T("and one for its colour with dyed yarn", At(MachineId.Loom).Progress == threads + 2, At(MachineId.Loom).Progress.ToString());
		int gems = bench.Inventory.Gems.Count;
		hall.Feed(MachineId.Loom, At(MachineId.Loom).Size()); T("a full Loom weaves a gem", At(MachineId.Loom).Loops == 1 && bench.Inventory.Gems.Count == gems + 1);
		bench.Wallet.Set(CurrencyKind.Dust, 0); Fit("loom_dust"); hall.Feed(MachineId.Loom, At(MachineId.Loom).Size()); T("or Dust", Have(CurrencyKind.Dust) > 0 && bench.Inventory.Gems.Count == gems + 1);
		string late = hall.Save(); Works later = new Works(); later.Load(late); T("a save keeps the run of clean rounds", later.CleanRun == hall.CleanRun && later.CleanRun > 0 && later.Save() == late);
		GameEvents.RaiseRoundCleared(wave); T("a round nobody saw the start of plays nothing", later.CleanRun == hall.CleanRun);
		hall.Load(null);

		// Two machines may never feed each other for ever, whatever the sizes come to.
		foreach (ForgeNode node in hall.Nodes) node.Level = node.MaxLevel > 0 ? node.MaxLevel : 500;
		hall.Feed(MachineId.Crushinator, 1e12); hall.Away(1e6, 1e6);
		T("everything at its fullest stays finite", hall.Machines.All(m => double.IsFinite(m.Loops)) && Big.Log(Game.Wallet.Get(CurrencyKind.Crystal)) < 1e6);
		return Bad;

		ForgeNode Node(string id) => hall.Nodes.First(n => n.Id == id);
	}
}
