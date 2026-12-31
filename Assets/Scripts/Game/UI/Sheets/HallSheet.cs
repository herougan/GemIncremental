using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	#region The Hall

	/// <summary>Between runs: a word, a traveller and a heat to set out with, and everything that lasts.</summary>
	public class HallSheet : Sheet
	{
		public const int Out = 0, WordsTab = 1, UpgradesTab = 2, RelicsTab = 3, FeatsTab = 4, LogTab = 5;
		static readonly string[] tabs = { "Set out", "Words", "Upgrades", "Relics", "Feats", "Log" };

		int tab, heat;
		string satchel, word = "";

		static ExpeditionHall Hall => Trek.E.Hall;
		static WordBook Words => Trek.E.Words;
		static bool Resting => Trek.E.Step == ExpeditionStep.Hall;

		public HallSheet(int tab = Out, string word = "")
		{
			this.tab = tab;
			this.word = word;
		}

		protected override string Title => "Hall of Echoes";
		public override string Tab => "route";
		protected override string Note => Fmt.Count(Hall.Echoes, "echo", "echoes");
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			Tools.Add(Ui.Seg(tabs, tab, Turn).With("seg--tight"));
			if (tab == Out) SetOut();
			else if (tab == WordsTab) MyWords();
			else if (tab == UpgradesTab) Upgrades();
			else if (tab == RelicsTab) Relics();
			else if (tab == FeatsTab) Feats();
			else Log();
		}

		void Turn(int to)
		{
			tab = to;
			Rebuild();
			Body.scrollOffset = default;
		}

		#region Setting out

		void SetOut()
		{
			if (!Resting) { Add(Ui.Empty("map", "You're out on a run already.", "Go to it", () => Owner.Open(Trek.Here()))); return; }
			List<Satchel> open = Hall.OpenSatchels.ToList();
			if (satchel == null) (satchel, heat) = (open.Any(s => s.Id == Hall.Satchel) ? Hall.Satchel : open[0].Id, Hall.Heat);
			if (Hall.Runs == 0) Add(Ui.Box("box", Ui.Text("One Core, three acts, no second tries", "h3"), Ui.Text("Pick a path, win fights, and build a set of gems and relics on the way. The Core hardly mends, and when it breaks the run is over. Every run leaves echoes behind, and those make the next one easier. Your main game carries on without you.", "small soft wrap")));
			else Add(Ui.Text($"{Fmt.Count(Hall.Runs, "run", "runs")}, {Fmt.Count(Hall.Wins, "win", "wins")}. Best: {Fmt.Count(Hall.BestDepth, "room", "rooms")}.", "small soft wrap mb8"));

			WordBox();

			Add(Ui.Section("Traveller", "Who goes, and with what"));
			foreach (Satchel each in ExpeditionHall.Satchels)
			{
				if (!open.Contains(each)) { Add(Ui.Row(Ui.Block("lock"), each.Traveller, ExpeditionHall.WaitsFor(each), null, null, "row--asleep")); continue; }
				VisualElement gems = Ui.Box("line mt4");
				foreach (string id in each.Gems) gems.Add(new GemWell("well--sm").Show(GemLibrary.Get(id)));
				RelicDef relic = RelicLibrary.Get(each.Relic);
				VisualElement text = Ui.Box("row__text", Ui.Text(each.Traveller, "row__name"), Ui.Text(each.Text, "row__sub"), Ui.Text(each.Trait, "row__next"), Ui.Text($"{relic.Name}: {relic.Text}", "row__sub"), gems);
				Add(Ui.Tap(each.Id == satchel ? "row row--sel" : "row", () => { satchel = each.Id; Rebuild(); }, Ui.Block(each.Id == satchel ? "check" : "storage"), text));
			}

			if (Hall.OpenHeat > 0)
			{
				Add(Ui.Section("Heat", $"Up to {Hall.OpenHeat} open"));
				Add(Ui.Box("box", Ui.Box("line", Ui.IconBtn("back", "", () => Hotter(-1)), Ui.Text(heat == 0 ? "No heat" : "Heat " + heat, "h2 center grow"), Ui.IconBtn("arrow_right", "", () => Hotter(1))), Ui.Text(HeatText(heat), "small soft wrap center mt4")));
			}
			Foot.Add(Ui.Btn("Set out", "btn--go btn--wide grow", () =>
			{
				string clean = WordBook.Clean(word);
				if (clean.Length > 0 && !WordBook.IsWord(clean)) { Owner.Refuse($"A word has at least {WordBook.Shortest} letters. Or leave it empty for a surprise"); return; }
				if (!Trek.E.SetOut(satchel, heat, clean)) { Owner.Refuse("You can't set out now"); return; }
				Owner.Close();
				Owner.Splash.Zone(Trek.E.Zone, 0);
			}));
		}

		/// <summary>Typing must not rebuild the sheet: the field would lose the keyboard after every letter.</summary>
		void WordBox()
		{
			Label gift = Ui.Text("", "small wrap mt4"), record = Ui.Text("", "small soft wrap");
			TextField typed = new TextField().With("field-text grow");
			typed.maxLength = WordBook.Longest + 4; // spaces are dropped, so a few may be typed
			typed.SetValueWithoutNotify(word);
			void Tell()
			{
				string clean = WordBook.Clean(word);
				bool good = WordBook.IsWord(clean);
				WordRecord known = good ? Words.Find(clean) : null;
				gift.Say(good ? $"Win to earn {clean}: {WordBook.Gift(clean, Grade(clean))}." : clean.Length == 0 ? "Leave it empty, and a word is found for you." : $"At least {WordBook.Shortest} letters.");
				record.Show(known != null);
				if (known != null) record.Say(Record(known));
			}
			void Take(string to)
			{
				word = to;
				typed.SetValueWithoutNotify(to);
				Tell();
			}
			typed.RegisterValueChangedCallback(e => { word = e.newValue ?? ""; Tell(); });
			Tell();

			DateTime now = Expedition.Now();
			string today = WordBook.Daily(now);
			Add(Ui.Section("Word", "The same word is the same run, for everyone"));
			Add(Ui.Box("box", Ui.Box("line", typed, Ui.Btn("Idea", "ml8", () => Take(Words.Idea(new System.Random(UnityEngine.Random.Range(0, int.MaxValue))))), Ui.IconBtn("close", "btn--quiet", () => Take(""))), gift, record));
			string pays = Words.DailyDone(now) ? $"Played today. {Fmt.Count(Words.Streak(now), "day", "days")} in a row" : $"{WordBook.DailyPay(Words.Streak(now) + 1)} echoes for playing it, win or lose" + (Words.Streak(now) > 0 ? $". {Fmt.Count(Words.Streak(now), "day", "days")} in a row so far" : "");
			Add(Ui.Row(Ui.Block("daily"), "Today's word: " + today, pays, Ui.Btn("Use it", "", () => Take(today))));
		}

		/// <summary>What winning at the chosen heat would make of it, or what it is already if that's better.</summary>
		WordGrade Grade(string clean) => (WordGrade)Math.Max((int)WordBook.GradeAt(heat), (int)Words.GradeOf(clean));

		static string Record(WordRecord record) => $"{(record.BestHeat < 0 ? "Not won yet" : record.BestHeat == 0 ? "Won" : $"Won at heat {record.BestHeat}")}. {Fmt.Count(record.Tries, "try", "tries")}, best {Fmt.Count(record.BestRooms, "room", "rooms")}, {Fmt.Num(record.BestScore)} points";

		void Hotter(int by)
		{
			int to = Math.Clamp(heat + by, 0, Hall.OpenHeat);
			if (to == heat) { Owner.Refuse(by < 0 ? "It doesn't get any cooler" : heat == Balance.MostHeat ? "It doesn't get any hotter" : $"Win at heat {heat} to open the next"); return; }
			heat = to;
			Rebuild();
		}

		static readonly (int From, string What)[] heats =
		{
			(Balance.HeatElites, "elites carry a modifier"), (Balance.HeatPrices, "shops charge more"), (Balance.HeatCamps, "camps mend less"), (Balance.HeatWaves, "some waves carry a modifier too"),
			(Balance.HeatBosses, "so do bosses"), (Balance.HeatRerolls, "picks have a reroll less"), (Balance.HeatCore, $"the Core has {Balance.HeatCoreLost:0} less health"),
			(Balance.HeatOmens, "most fights have an omen"), (Balance.HeatDust, "fights leave less dust"), (Balance.HeatWaveMore, "every fight has a wave more"),
		};

		static string HeatText(int heat)
		{
			if (heat == 0) return "The way it's meant to be met first.";
			List<string> parts = new() { $"Enemies have {Fmt.Percent(Balance.HeatHealth(heat) - 1)} more health" };
			parts.AddRange(heats.Where(h => heat >= h.From).Select(h => h.What));
			string silver = heat >= Balance.WordGoldHeat ? " Words won here are gold." : heat >= Balance.WordSilverHeat ? " Words won here are silver." : "";
			return string.Join(", ", parts) + $". Echoes: {Fmt.Percent(Balance.HeatEchoes(heat) - 1)} more.{silver}";
		}

		#endregion Setting out

		void MyWords()
		{
			Add(Ui.Box("box", Ui.Text("Win a run to earn its word. A word you wear helps on every expedition.", "small wrap"), Ui.Text(WordBook.ElementRule, "small soft wrap mt4"), Ui.Text(WordBook.StatRule, "small soft wrap mt4"), Ui.Text($"Winning at heat {Balance.WordSilverHeat} makes it silver, at heat {Balance.WordGoldHeat} gold. Both give more.", "small soft wrap mt4")));
			int more = Balance.WordsPerPlace - Words.EarnedCount % Balance.WordsPerPlace;
			Add(Ui.Section("Earned", $"Wearing {Words.Worn.Count} of {Words.Places}"));
			if (Words.EarnedCount == 0) Add(Ui.Empty("book", "None yet. Type a word, win its run, and it's yours.", Resting ? "Set out" : null, () => Turn(Out)));
			else if (Words.Places < Balance.WordPlacesMost) Add(Ui.Text($"{Fmt.Count(more, "more word", "more words")} until you can wear another.", "small soft wrap mb8"));
			foreach (WordRecord record in Words.Earned.OrderByDescending(w => Words.IsWorn(w.Word)).ThenByDescending(w => w.BestHeat).ThenBy(w => w.Word, StringComparer.Ordinal))
			{
				string name = record.Word;
				bool worn = Words.IsWorn(name);
				string why = !Resting ? "Finish this run first" : worn ? null : Words.WhyNotWear(name);
				Button wear = Ui.Btn(worn ? "Take off" : "Wear", why != null ? "btn--off" : worn ? "" : "btn--go", () =>
				{
					if (why != null) { Owner.Refuse(why); return; }
					if (worn) Words.TakeOff(name); else Words.Wear(name);
					Owner.Mark(Dirty.All);
				});
				Add(Line(record, worn ? "row row--sel" : "row", Ui.Text(WordBook.Gift(name, Words.GradeOf(name)), "row__next"), wear));
			}
			List<WordRecord> tried = Words.All.Where(w => w.BestHeat < 0).Reverse().Take(20).ToList();
			if (tried.Count == 0) return;
			Add(Ui.Section("Not won yet"));
			foreach (WordRecord record in tried) Add(Line(record, "row", null, null));
		}

		VisualElement Line(WordRecord record, string classes, VisualElement gift, VisualElement button)
		{
			string name = record.Word;
			WordGrade grade = Words.GradeOf(name);
			VisualElement mark = Ui.Box("block", Ui.Icon(Look.Icon(WordBook.ElementOf(name)), "icon--lg"));
			if (grade != WordGrade.None) mark.With("block--" + grade.ToString().ToLowerInvariant());
			VisualElement text = Ui.Box("row__text", Ui.Box("line", Ui.Text(name, "row__name"), grade == WordGrade.None ? null : Ui.Text(grade.ToString(), "level")), gift, Ui.Text(Record(record), "row__sub"));
			Button again = Resting ? Ui.IconBtn("retry", "btn--quiet", () => { word = name; Turn(Out); }).Tip(() => ("Set out on " + name, "The same rooms and fights as before.")) : null;
			return Ui.Box(classes, mark, text, again, button);
		}

		void Upgrades()
		{
			Add(Ui.Text(Resting ? "These stay, whatever happens to a run." : "These stay. You can buy more once this run is over.", "small soft wrap mb8"));
			foreach (HallRow row in ExpeditionHall.Rows)
			{
				int level = Hall.LevelOf(row);
				bool full = Hall.IsFull(row);
				VisualElement text = Ui.Box("row__text", Ui.Box("line", Ui.Text(row.Name, "row__name"), Ui.Text($"{level} of {row.MaxLevel}", "level")));
				text.Add(Ui.Text(level == 0 ? row.Text : "Now " + row.Show(row.PerLevel * level), "row__sub"));
				if (!full) text.Add(Ui.Text("Next " + row.Show(row.PerLevel * (level + 1)), "row__next"));
				string why = full ? $"{row.Name} can't go any higher" : !Resting ? "Finish this run first" : Hall.Echoes < Hall.PriceOf(row) ? $"Needs {Hall.PriceOf(row) - Hall.Echoes} more {(Hall.PriceOf(row) - Hall.Echoes == 1 ? "echo" : "echoes")}" : null;
				Button buy = Ui.Tap("btn btn--cost " + (why == null ? "btn--go" : "btn--off"), () =>
				{
					if (why != null) Owner.Refuse(why);
					else if (Hall.Buy(row)) Owner.Mark(Dirty.All);
				}, Ui.Text(full ? "Full" : "Buy"), full ? null : Ui.Text(Fmt.Count(Hall.PriceOf(row), "echo", "echoes"), "btn__sub"));
				Add(Ui.Box("row", Ui.Block(row.Icon), text, buy));
			}
		}

		void Relics()
		{
			Add(Ui.Text($"{Hall.SeenCount} of {RelicLibrary.All.Count} found so far.", "small soft wrap mb8"));
			foreach (IGrouping<RelicRarity, RelicDef> kind in RelicLibrary.All.GroupBy(r => r.Rarity).OrderBy(g => g.Key))
			{
				Add(Ui.Section(Trek.Kind(kind.Key), kind.Key switch { RelicRarity.Boss => "From bosses", RelicRarity.Cursed => "From curious places", _ => $"{kind.Count(r => Hall.HasSeen(r.Id))} of {kind.Count()}" }));
				foreach (RelicDef relic in kind)
				{
					if (Hall.HasSeen(relic.Id)) Add(Ui.Row(Ui.Block(relic.Icon), relic.Name, relic.Text));
					else if (!Hall.IsOpen(relic)) Add(Ui.Row(Ui.Block("lock"), "Comes with a feat", FeatLibrary.Get(relic.Feat).Text, null, null, "row--asleep"));
					else Add(Ui.Row(Ui.Block("help"), "Not found yet", null, null, null, "row--asleep"));
				}
			}
		}

		void Feats()
		{
			Add(Ui.Text($"{Hall.FeatCount} of {FeatLibrary.All.Count} done. Each pays echoes once, and some bring new relics or travellers.", "small soft wrap mb8"));
			// Whatever is nearest first; what's done sinks to the end.
			foreach (FeatDef feat in FeatLibrary.All.OrderBy(f => Hall.HasFeat(f.Id)).ThenByDescending(f => (double)Hall.Tally(f.Tally) / f.Target))
			{
				bool done = Hall.HasFeat(feat.Id);
				int have = Math.Min(feat.Target, Hall.Tally(feat.Tally));
				VisualElement text = Ui.Box("row__text", Ui.Text(feat.Name, "row__name"), Ui.Text(feat.Text, "row__sub"));
				if (FeatLibrary.Opens(feat) is string opens) text.Add(Ui.Text((done ? "Brought " : "Brings ") + opens, "row__next"));
				if (!done && feat.Target > 1) text.Add(Ui.Meter((double)have / feat.Target).With("mt4"));
				Add(Ui.Box(done ? "row row--asleep" : "row", Ui.Block(done ? "check" : feat.Icon), text, Ui.Box("", Ui.Text(done ? "Done" : Fmt.Count(feat.Echoes, "echo", "echoes"), "small strong right"), done || feat.Target == 1 ? null : Ui.Text($"{Fmt.Num(have)} of {Fmt.Num(feat.Target)}", "small soft right"))));
			}
		}

		void Log()
		{
			if (Hall.Log.Count == 0) { Add(Ui.Empty("book", "Your runs will be written down here.")); return; }
			foreach (RunNote run in Hall.Log)
			{
				Satchel who = ExpeditionHall.Satchels.FirstOrDefault(s => s.Id == run.Satchel);
				string when = run.When <= 0 ? "" : new DateTime(run.When).ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture);
				Add(Ui.Row(Ui.Block(run.Won ? "trophy" : "skull"), string.IsNullOrEmpty(run.Word) ? "A run without a word" : run.Word, $"{who?.Traveller}, {(run.Heat == 0 ? "no heat" : "heat " + run.Heat)}, {Fmt.Count(run.Rooms, "room", "rooms")}{(run.Won ? ", won" : "")}", Ui.Box("", Ui.Text(Fmt.Num(run.Score), "strong right"), Ui.Text(when, "small soft right"))));
			}
		}
	}

	#endregion The Hall
}
