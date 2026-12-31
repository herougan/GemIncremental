using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>What the test lab's sheets share. They're drawn from Game.Lab alone; see Lab for what any of it does.</summary>
	public static class LabUi
	{
		public static string Round(int round) => $"Round {(round + 1).ToString("#,##0", CultureInfo.InvariantCulture)}";
		/// <summary>"Glimmerwood 3-7": where in the main game that is.</summary>
		public static string Where(int round)
		{
			int lap = round / (Balance.RoundsPerStage * Balance.StagesPerZone * Balance.ZoneCount);
			return $"{ZoneLibrary.ForRound(round).Name}{(lap > 0 ? " " + Look.Roman(lap + 1) : "")} {round / Balance.RoundsPerStage % Balance.StagesPerZone + 1}-{round % Balance.RoundsPerStage + 1}";
		}

		/// <summary>A strength as what it does to Attack: x1.00, x250, x3.1e40.</summary>
		public static string Times(double power)
		{
			double whole = Math.Floor(power), lead = Math.Pow(10, power - whole);
			return power < 3 ? "x" + Math.Pow(10, power).ToString(power < -3 ? "0.0e+0" : power < 0 ? "0.###" : "0.##", CultureInfo.InvariantCulture) : "x" + Fmt.Num(new ddouble(lead, whole));
		}

		/// <summary>A number to step or to type. steps are the buttons left of it, from the inside out; the same ones, added, are at its right.</summary>
		public static VisualElement Stepper(string text, int[] steps, Action<int> by, Action<string> typed)
		{
			TextField field = new TextField().With("field-text stepper__field");
			field.maxLength = 9;
			field.isDelayed = true; // Enter or leaving it counts, not every digit.
			field.SetValueWithoutNotify(text);
			field.RegisterValueChangedCallback(e => { typed(e.newValue.Trim()); GameUi.Instance?.Flush(); });
			VisualElement row = Ui.Box("stepper", field);
			foreach (int step in steps)
			{
				row.Insert(0, Ui.Btn("-" + step, "stepper__btn", () => by(-step)));
				row.Add(Ui.Btn("+" + step, "stepper__btn", () => by(step)));
			}
			return row;
		}

		public static VisualElement Number(int value, int[] steps, Action<int> set) =>
			Stepper(value.ToString(CultureInfo.InvariantCulture), steps, by => set(value + by), text => set(int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : value));

		public static VisualElement Turner(string text, Action<int> turn) => Ui.Box("line", Ui.IconBtn("back", "", () => turn(-1)), Ui.Text(text, "h3 center grow wrap"), Ui.IconBtn("arrow_right", "", () => turn(1)));

		public static VisualElement Face(EnemyDef def)
		{
			Texture2D picture = UiAssets.Enemy(def.Id);
			if (picture == null) return Ui.Block(def.Flying ? "wing" : "kill");
			VisualElement face = Ui.Box("block block--picture");
			face.style.backgroundImage = picture;
			return face;
		}

		/// <summary>The outcome in a few words.</summary>
		public static string Outcome(LabResult r)
		{
			switch (r.Kind)
			{
				case LabKind.Climb: return r.Answer < 0 ? "Doesn't hold round 1" : $"Holds to round {r.Answer + 1:#,##0}{(r.Open ? " and beyond" : "")}";
				case LabKind.Strength: return r.Open ? r.Answer > 0 ? "No strength is enough" : "Almost nothing is enough" : $"Needs {Times(r.Answer)} attack";
				default:
					if (r.Setup.Waves == LabWaves.Dummies) return $"{Fmt.Num(r.PerSecond)} a second";
					if (!r.Held) return $"Fell at wave {(r.Setup.Rounds > 1 ? $"{r.Wave}, round {r.Cleared + 1} of {r.Setup.Rounds}" : r.Wave.ToString())}";
					return r.Core >= 1 ? "Held, Core untouched" : $"Held with {Fmt.Percent(Math.Round(r.Core, 2))} of the Core";
			}
		}

		public static string Against(LabSetup s) => s.Waves switch
		{
			LabWaves.Own => $"{Fmt.Count(s.Rows.Count, "wave", "waves")} of my own at round {s.Round + 1:#,##0}",
			LabWaves.Dummies => $"{Fmt.Count(s.Dummies, "dummy", "dummies")} a wave",
			_ => s.Rounds > 1 ? $"Rounds {s.Round + 1:#,##0} to {s.Round + s.Rounds:#,##0}" : Round(s.Round),
		};

		public static string Icon(LabResult r) => r.Kind == LabKind.Climb ? "travel" : r.Kind == LabKind.Strength ? "attack" : r.Setup.Waves == LabWaves.Dummies ? "dps" : r.Held ? "check" : "core";
	}

	/// <summary>Every gem there is, by tier, to put down as often as one likes.</summary>
	public class LabGemsSheet : Sheet
	{
		static int tier = 1;
		static string find = "";

		protected override string Title => "Gems";
		protected override string Note => $"{Game.Inventory.OnBoard.Count()} on the field";
		public override string Tab => "gems";
		public override bool Stays => true;

		/// <summary>What the tray offers: the tier last looked at.</summary>
		public static IEnumerable<GemDef> Shown() => find == "" ? GemLibrary.All.Where(g => g.Tier == tier)
			: GemLibrary.All.Where(g => g.Name.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0 || Look.Elements(g).IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(g => g.Tier);

		protected override void Fill()
		{
			Lab lab = Game.Lab;
			int most = GemLibrary.All.Max(g => g.Tier);
			tier = Math.Clamp(tier, 1, most);
			VisualElement grid = Ui.Box("flow");
			List<GemWell> wells = new();
			void Shelf()
			{
				grid.Clear();
				wells.Clear();
				foreach (GemDef def in Shown())
				{
					GemWell well = Owner.Field.Draggable(new GemWell().Show(lab.Sample(def)), true);
					well.Tip(() => Look.About(well.Gem));
					wells.Add(well);
					grid.Add(Ui.Box("cell", well, Ui.Text(def.Name, "cell__name")));
				}
				if (wells.Count == 0) grid.Add(Ui.Text($"No gem is called that", "small soft"));
				Owner.Mark(Dirty.Gems);
			}

			TextField search = new TextField().With("field-text grow");
			search.maxLength = 24;
			search.SetValueWithoutNotify(find);
			VisualElement tiers = Ui.Seg(Enumerable.Range(1, most).Select(t => t.ToString()).ToArray(), find == "" ? tier - 1 : -1, i =>
			{
				tier = i + 1;
				find = "";
				search.SetValueWithoutNotify("");
				Shelf();
				Body.scrollOffset = default;
			});
			search.RegisterValueChangedCallback(e =>
			{
				find = e.newValue.Trim();
				for (int i = 0; i < tiers.childCount; i++) tiers[i].EnableInClassList("seg__item--on", find == "" && i == tier - 1);
				Shelf();
				Owner.Flush();
			});
			Tools.Add(Ui.Box("line", Ui.Text("Tier", "strong mr8"), tiers.With("grow")));
			Tools.Add(Ui.Box("line mt8", Ui.Text("Find", "strong mr8"), search));

			VisualElement level = Ui.Box("");
			int shown = 0;
			Keep(() =>
			{
				if (shown == lab.Level) return;
				shown = lab.Level;
				level.Clear();
				level.Add(LabUi.Number(shown, new[] { 1, 10, 100 }, n => lab.Level = n));
			});
			Add(Ui.Box("box", Ui.Text("Level of the next gem", "h3"), level.With("mt8")));
			Add(Ui.Text(Owner.Desk ? "Drag one onto the field, or click it and then a plot for each you want." : "Tap one, then a plot for each you want.", "small soft wrap mb8"));
			Shelf();
			Add(grid);
			Keep(() =>
			{
				foreach (GemWell well in wells)
				{
					well.Show(well.Gem, false);
					well.EnableInClassList("well--sel", Owner.Field.Holding == well.Gem);
				}
			});

			Foot.Put(Ui.Btn("Set all to this level", "grow", () =>
			{
				if (!Game.Inventory.OnBoard.Any()) { Owner.Refuse("There's nothing on the field"); return; }
				lab.SetLevel(Game.Inventory.OnBoard, lab.Level);
				Owner.Toast("level", $"Every gem is level {lab.Level}", true);
			}), Ui.Btn("Clear field", "ml8", () =>
			{
				if (!Game.Inventory.OnBoard.Any() && Game.Board.RocksPlaced == 0) return;
				LabSetup was = lab.Now();
				lab.Stop();
				lab.Clear();
				Owner.Cards.LabCleared(was);
			}));
		}
	}

	/// <summary>One gem on the field.</summary>
	public class LabGemSheet : Sheet
	{
		readonly GemInstance gem;
		public LabGemSheet(GemInstance gem) { this.gem = gem; }

		protected override string Title => gem.Def.Name;
		public override string Tab => "gems";
		public override SheetSize Size => SheetSize.Half;
		public override GemInstance About => gem;
		protected override Func<Sheet> Back => () => new LabGemsSheet();
		protected override Dirty Rebuilds => Dirty.Lab | Dirty.Prefs;

		protected override void Fill()
		{
			Lab lab = Game.Lab;
			GemDef def = gem.Def;
			if (!Game.Inventory.All.Contains(gem)) { Add(Ui.Empty("gem", $"This {def.Name} is off the field.", "All gems", () => Owner.Open(new LabGemsSheet()))); return; }
			Add(Ui.Box("line", new GemWell("well--lg").Show(def), Ui.Box("grow ml8",
				Ui.Box("line", Ui.ElementTag(def.Element), def.Secondary != ElementType.None && def.Secondary != def.Element ? Ui.ElementTag(def.Secondary) : null, Ui.Box("tag tag--pale", Ui.Text("Tier " + def.Tier))),
				Ui.Text(def.Blurb, "wrap mt4"))));
			VisualElement stats = Add(Ui.Box("stats mt8"));
			foreach ((StatType stat, string icon, string name, Func<ddouble, string> show) in Look.Stats)
			{
				Label value = Ui.Text("", "stat__value");
				stats.Add(Ui.Box("stat", Ui.Icon(icon, "icon--sm"), Ui.Text(name, "stat__name"), value));
				Keep(() => value.Say(show(Game.Levels.Stat(gem, stat))));
			}
			Label dps = Ui.Text("", "stat__value");
			stats.Add(Ui.Box("stat", Ui.Icon("dps", "icon--sm"), Ui.Text("Per second", "stat__name"), dps));
			Keep(() => dps.Say(Fmt.Num(Game.Levels.DamagePerSecond(gem))));
			if (Look.Aim(def) is string aim) Add(Ui.Box("line mt4", Ui.Icon("crit", "icon--sm"), Ui.Text(aim, "stat__name wrap")));

			Add(Ui.Box("box mt12", Ui.Text("Level", "h3"), LabUi.Number(gem.Level, new[] { 1, 10, 100 }, n => lab.SetLevel(new[] { gem }, n)).With("mt8")));
			List<GemInstance> same = Game.Inventory.OnBoard.Where(g => g.Def == def).ToList();
			if (same.Count > 1) Add(Ui.Btn($"Level {gem.Level} for all {same.Count} of these", "mb8", () => lab.SetLevel(same, gem.Level)));
			foreach (Team team in Game.Teams?.Of(gem) ?? Enumerable.Empty<Team>())
				Add(Ui.Row(Ui.Block(team.Def.Icon), team.Def.Name, team.Def.Says(Math.Max(1, team.Step)), Ui.Text(TeamsSheet.Count(team), "small strong"), () => Owner.Open(new TeamsSheet())));

			Foot.Put(Ui.Btn("Another", "grow", () =>
			{
				lab.Level = gem.Level;
				Owner.Field.Hold(lab.Sample(def));
			}), Ui.Btn("Move", "grow ml8", () => Owner.Field.Hold(gem)), Ui.Btn("Take off", "grow ml8", () =>
			{
				lab.Remove(gem);
				Owner.Close();
			}));
		}
	}

	/// <summary>Whom the board is up against, where, and with how much behind it.</summary>
	public class LabWavesSheet : Sheet
	{
		protected override string Title => "Waves";
		protected override string Note => LabUi.Against(Game.Lab.Setup);
		public override string Tab => "waves";
		public override bool Stays => true;
		protected override Dirty Rebuilds => Dirty.Lab;

		static Lab Lab => Game.Lab;

		protected override void Fill()
		{
			LabSetup setup = Lab.Setup;
			VisualElement round = Add(Ui.Box("box", Ui.Box("line", Ui.Text("Round", "h3"), Ui.Box("push"), Ui.Text(LabUi.Where(setup.Round), "small soft")),
				LabUi.Number(setup.Round + 1, new[] { 1, Balance.RoundsPerStage, Balance.RoundsPerStage * Balance.StagesPerZone }, n => Lab.SetRound(n - 1)).With("mt8")));
			if (setup.Waves == LabWaves.Game) round.Add(Ui.Box("line mt8", Ui.Text("In a row", "small grow"), Ui.Seg(new[] { "1", "5", "20" }, setup.Rounds <= 1 ? 0 : setup.Rounds <= 5 ? 1 : 2, i => Lab.SetRounds(new[] { 1, 5, 20 }[i]))));

			Add(Ui.Box("box", Ui.Text("Enemies", "h3"), Ui.Seg(new[] { "The round's", "My own", "Dummies" }, (int)setup.Waves, i => Lab.SetWaves((LabWaves)i)).With("mt8"), Ui.Text(setup.Waves switch
			{
				LabWaves.Own => "These come in turn until all 20 waves are out, each as tough as the round makes it.",
				LabWaves.Dummies => "They can't be beaten and can't hurt you. One minute, to see what the board deals.",
				_ => "What the main game sends in this round.",
			}, "small soft wrap mt8")));
			if (setup.Waves == LabWaves.Own) Own(setup);
			if (setup.Waves == LabWaves.Dummies) Dummies(setup);

			Add(Ui.Box("box", Ui.Box("line", Ui.Text("Map", "h3"), Ui.Box("push"), setup.OwnMap ? Ui.Btn("Follow the round", "btn--quiet", Lab.FollowRound) : Ui.Text("Follows the round", "small soft")),
				LabUi.Turner($"{ZoneLibrary.ForRound(setup.Stage * Balance.RoundsPerStage).Name}, map {Lab.MapIndex + 1} of {Lab.Maps.Count}", by => Lab.SetMap(Lab.MapIndex + by))));

			VisualElement strength = Add(Ui.Box("box", Ui.Text("Strength", "h3")));
			if (LabCopy.Latest != null) strength.Add(Ui.Seg(new[] { "No upgrades", "My upgrades" }, setup.Mine ? 1 : 0, i => Lab.SetMine(i == 1)).With("mt8"));
			strength.Add(Ui.Text(setup.Mine ? "Your forges, bestiary and places count, as they stood when you came in." : "Gems as they come, with nothing from any forge.", "small soft wrap mt8"));
			strength.Add(Ui.Box("line mt8", Ui.Text("Extra attack", "strong"), Ui.Box("push"), Ui.Text(LabUi.Times(setup.Power), "strong")));
			// A tenth of a power of ten is about a quarter more; people think in "times", so typing takes that.
			strength.Add(Ui.Box("stepper mt8", Ui.Btn("÷10", "stepper__btn grow", () => Lab.SetPower(setup.Power - 1)), Ui.Btn("÷2", "stepper__btn grow", () => Lab.SetPower(setup.Power - Two)),
				Ui.Btn("x1", "stepper__btn grow", () => Lab.SetPower(0)), Ui.Btn("x2", "stepper__btn grow", () => Lab.SetPower(setup.Power + Two)), Ui.Btn("x10", "stepper__btn grow", () => Lab.SetPower(setup.Power + 1))));
		}

		static readonly double Two = Math.Log10(2);

		void Own(LabSetup setup)
		{
			for (int i = 0; i < setup.Rows.Count; i++)
			{
				LabRow row = setup.Rows[i];
				EnemyDef foe = EnemyLibrary.Get(row.Enemy);
				List<string> affixes = new() { "" };
				affixes.AddRange(EnemyAffixes.All.Select(a => a.Id));
				int now = Math.Max(0, affixes.IndexOf(row.Affix));
				string name = now == 0 ? "Nothing special" : EnemyAffixes.All[now - 1].Name;
				Add(Ui.Box("box",
					Ui.Box("line", LabUi.Face(foe), Ui.Box("row__text", Ui.Text(foe.Name, "row__name"), Ui.Text($"Wave {i + 1}", "row__sub")), Ui.Btn("Change", "", () => Owner.Open(new LabFoeSheet(e => Lab.ChangeRow(row, r => r.Enemy = e.Id)))), Ui.IconBtn("close", "btn--quiet ml8", () => Lab.DropRow(row))),
					Ui.Box("line mt8", Ui.Text("How many", "small grow"), LabUi.Number(row.Count, new[] { 1, 10 }, n => Lab.ChangeRow(row, r => r.Count = n))),
					LabUi.Turner(name, by => Lab.ChangeRow(row, r => r.Affix = affixes[(now + by + affixes.Count) % affixes.Count]))));
			}
			if (setup.Rows.Count < LabSetup.MostRows) Add(Ui.Btn("Add a wave", "mb8", Lab.AddRow));
		}

		void Dummies(LabSetup setup)
		{
			EnemyDef foe = EnemyLibrary.Get(setup.Dummy);
			Add(Ui.Box("box", Ui.Box("line", LabUi.Face(foe), Ui.Box("row__text", Ui.Text(foe.Name, "row__name"), Ui.Text("Its armour and weaknesses count", "row__sub")), Ui.Btn("Change", "", () => Owner.Open(new LabFoeSheet(e => Lab.SetDummy(e.Id), dummy: true)))),
				Ui.Box("line mt8", Ui.Text("In each wave", "small grow"), LabUi.Number(setup.Dummies, new[] { 1, 10 }, Lab.SetDummies))));
		}
	}

	/// <summary>Choosing an enemy, biome by biome.</summary>
	public class LabFoeSheet : Sheet
	{
		readonly Action<EnemyDef> pick;
		readonly bool dummy;
		int zone;

		public LabFoeSheet(Action<EnemyDef> pick, bool dummy = false)
		{
			this.pick = pick;
			this.dummy = dummy;
			zone = Math.Max(0, ZoneLibrary.All.ToList().IndexOf(ZoneLibrary.ForRound(Game.Lab.Setup.Round)));
		}

		protected override string Title => "Choose an enemy";
		public override string Tab => "waves";
		protected override Func<Sheet> Back => () => new LabWavesSheet();

		protected override void Fill()
		{
			IReadOnlyList<ZoneDef> zones = ZoneLibrary.All;
			Tools.Add(LabUi.Turner(zones[zone].Name, by => { zone = (zone + by + zones.Count) % zones.Count; Rebuild(); Body.scrollOffset = default; }));
			// A shield is a share of a dummy's endless health: nothing would ever get to the rest.
			foreach (EnemyDef def in EnemyLibrary.All.Where(e => e.Zone == zones[zone].Id && !(dummy && e.Shield > 0)))
				Add(Ui.Row(LabUi.Face(def), def.Name, $"{def.Role}{(def.Flying ? ", flies" : "")}. {def.Blurb}", Ui.Icon("arrow_right"), () => { pick(def); Owner.Open(new LabWavesSheet()); }));
		}
	}

	/// <summary>Three questions to ask of a board, and what it answered.</summary>
	public class LabResultsSheet : Sheet
	{
		LabResult open;
		public LabResultsSheet(LabResult open = null) { this.open = open; }

		protected override string Title => "Results";
		protected override string Note => Lab.Testing ? "Testing" : null;
		public override string Tab => "results";
		public override bool Stays => true;
		protected override Dirty Rebuilds => Dirty.Lab;

		static Lab Lab => Game.Lab;

		protected override void Fill()
		{
			VisualElement ask = Add(Ui.Box("box"));
			void Ask(LabKind kind, string icon, string name, string sub) => ask.Add(Ui.Row(Ui.Block(icon), name, sub, Ui.Icon("play"), () => Owner.LabTest(kind)));
			string against = LabUi.Against(Lab.Setup);
			Ask(LabKind.Test, "play", "Does it hold?", against);
			Ask(LabKind.Climb, "travel", "How far does it hold?", "Looks for the last round this board wins");
			Ask(LabKind.Strength, "attack", "How strong must it be?", $"Looks for the attack {LabUi.Round(Lab.Setup.Round).ToLowerInvariant()} asks for");

			if (open == null || !Lab.Results.Contains(open)) open = Lab.Results.FirstOrDefault();
			if (open == null) { Add(Ui.Text("Results land here, gem by gem.", "small soft center mt8")); return; }
			One(open);
			if (Lab.Results.Count < 2) return;
			Add(Ui.Section("Earlier", $"The last {Lab.MostResults} are kept"));
			foreach (LabResult result in Lab.Results)
			{
				if (result == open) continue;
				Add(Ui.Row(Ui.Block(LabUi.Icon(result)), LabUi.Outcome(result), $"No. {result.Number}. {LabUi.Against(result.Setup)}, {Fmt.Count(result.Setup.Gems.Count, "gem", "gems")}{(Lab.Against == result ? ". Compared with" : "")}", Ui.Icon("arrow_right"), () => { open = result; Rebuild(); Body.scrollOffset = default; }));
			}
		}

		void One(LabResult r)
		{
			LabResult rival = Lab.Rival(r);
			VisualElement box = Add(Ui.Box("box"));
			string extra = r.Setup.Power != 0 ? $", {LabUi.Times(r.Setup.Power)} attack" : "";
			box.Add(Ui.Box("line", Ui.Block(LabUi.Icon(r)), Ui.Box("row__text", Ui.Text(LabUi.Outcome(r), "h2 wrap"), Ui.Text($"No. {r.Number}. {LabUi.Against(r.Setup)}{(r.Setup.Mine ? ", my upgrades" : "")}{extra}", "row__sub"))));
			if (r.Touched) box.Add(Ui.Text("The field was changed during this test.", "small stop-ink wrap mt4"));
			if (r.Kind != LabKind.Test) box.Add(Ui.Text($"Found in {Fmt.Count(r.Tries, "try", "tries")}. Below is the last of them.", "small soft wrap mt4"));

			VisualElement stats = Ui.Box("stats mt8");
			void Stat(string icon, string name, string value) => stats.Add(Ui.Box("stat", Ui.Icon(icon, "icon--sm"), Ui.Text(name, "stat__name"), Ui.Text(value, "stat__value")));
			Stat("dps", "Per second", Fmt.Num(r.PerSecond));
			Stat("clock", "Fought for", Fmt.Time(TimeSpan.FromSeconds(r.Seconds)));
			if (r.Setup.Waves != LabWaves.Dummies)
			{
				Stat("kill", "Beaten", r.Killed.ToString("#,##0", CultureInfo.InvariantCulture));
				Stat("core", "Got through", r.Leaked.ToString("#,##0", CultureInfo.InvariantCulture));
			}
			box.Add(stats);
			if (rival != null) box.Add(Ui.Text(Compare(r, rival), "strong wrap mt8"));
			box.Add(Ui.Box("line mt8", Ui.Btn("Bring this board back", "grow", () =>
			{
				Lab.Restore(r.Setup);
				Owner.Toast("retry", $"The board of test {r.Number} is back", true);
			}), Ui.Btn(Lab.Against == r ? "Stop comparing" : "Compare next to it", "grow ml8", () => Lab.HoldAgainst(r))));

			if (r.Gems.Count > 0 && r.Damage > 0)
			{
				Add(Ui.Section("Who did the work", Fmt.Num(r.Damage) + " damage"));
				double most = Math.Max(1e-9, ddouble.Ratio(r.Gems[0].Damage, r.Damage));
				foreach (LabShare share in r.Gems)
				{
					double part = ddouble.Ratio(share.Damage, r.Damage);
					GemDef def = GemLibrary.Get(share.Id);
					string none = def.Shape == AttackShape.Support ? "Helps the others" : "Never hit";
					Add(Ui.Box("line mb8", new GemWell("well--sm").Show(def), Ui.Box("grow ml8", Ui.Box("line", Ui.Text($"{def.Name}, level {share.Level}", "row__name"), Ui.Box("push"), Ui.Text(share.Hits == 0 ? none : Fmt.Percent(Math.Round(part, 3)), "strong")), Ui.Meter(part / most))));
				}
			}
			if (r.Leaks.Count > 0)
			{
				Add(Ui.Section("Who got through"));
				foreach (LabLeak leak in r.Leaks)
				{
					EnemyDef foe = EnemyLibrary.Get(leak.Enemy);
					Add(Ui.Row(LabUi.Face(foe), foe.Name, foe.Blurb, Ui.Text("x" + leak.Count, "strong")));
				}
			}
		}

		static string Compare(LabResult r, LabResult rival)
		{
			string with = $"No. {rival.Number}";
			if (r.Kind == rival.Kind && r.Kind == LabKind.Climb)
			{
				int by = (int)(r.Answer - rival.Answer);
				return by == 0 ? $"As far as {with}" : $"{Fmt.Count(Math.Abs(by), "round", "rounds")} {(by > 0 ? "further" : "less")} than {with}";
			}
			if (r.Kind == rival.Kind && r.Kind == LabKind.Strength)
			{
				double by = rival.Answer - r.Answer;
				return Math.Abs(by) < 0.03 ? $"As strong as {with}" : $"{LabUi.Times(Math.Abs(by))} {(by > 0 ? "stronger" : "weaker")} than {with}";
			}
			if (!(rival.PerSecond > 0)) return $"{with} did no damage";
			double ratio = ddouble.Ratio(r.PerSecond, rival.PerSecond) - 1;
			return Math.Abs(ratio) < 0.005 ? $"The same damage a second as {with}" : ratio > 9 ? $"{Fmt.Num(ddouble.Ratio(r.PerSecond, rival.PerSecond))} times the damage a second of {with}" : $"{Fmt.Percent(Math.Round(Math.Abs(ratio), 3))} {(ratio > 0 ? "more" : "less")} damage a second than {with}";
		}
	}

	/// <summary>Boards put aside, and the way to hand one to somebody else.</summary>
	public class LabSetupsSheet : Sheet
	{
		protected override string Title => "Setups";
		protected override string Note => $"{Game.Lab.Kept.Count} of {Lab.MostSetups} kept";
		public override string Tab => "setups";
		public override bool Stays => true;
		protected override Dirty Rebuilds => Dirty.Lab;

		protected override void Fill()
		{
			Lab lab = Game.Lab;
			if (LabCopy.Latest?.Board is { Gems: { Count: > 0 } } mine)
				Add(Ui.Row(Ui.Block("heart"), "My board", $"The main game's field as you left it: {Fmt.Count(mine.Gems.Count, "gem", "gems")}, {LabUi.Round(mine.Round).ToLowerInvariant()}", Ui.Btn("Open", "", () => Load(mine))));
			Add(Ui.Box("line mb8", Ui.Btn("Keep this board", "btn--go grow", () =>
			{
				LabSetup kept = lab.Keep();
				if (kept == null) Owner.Refuse("There's no room. Drop one first");
				else Owner.Toast("check", $"Kept as {kept.Name}", true);
			})));
			Add(Ui.Box("line mb8", Ui.Btn("Copy as text", "grow", () => Copy(lab.Now())), Ui.Btn("Paste one", "grow ml8", () => Owner.Cards.PasteSetup())));
			if (lab.Kept.Count == 0) Add(Ui.Text("Keep a board to come back to it, or copy it as text to send to someone.", "small soft wrap center mt8"));
			foreach (LabSetup setup in lab.Kept.Reverse())
			{
				VisualElement gems = Ui.Box("flow mt8");
				foreach (IGrouping<string, LabGem> kind in setup.Gems.GroupBy(g => g.Id).OrderByDescending(k => GemLibrary.Get(k.Key).Tier).Take(8)) gems.Add(new GemWell("well--sm").Show(GemLibrary.Get(kind.Key)));
				Add(Ui.Box("box", Ui.Box("line", Ui.Box("row__text", Ui.Text(setup.Name, "row__name"), Ui.Text($"{Fmt.Count(setup.Gems.Count, "gem", "gems")}. {LabUi.Against(setup)}", "row__sub")), Ui.Btn("Open", "", () => Load(setup))), gems,
					Ui.Box("line mt8", Ui.Box("push"), Ui.Btn("Copy as text", "btn--quiet", () => Copy(setup)), Ui.Btn("Drop", "btn--quiet", () => lab.Drop(setup)))));
			}
		}

		static void Load(LabSetup setup)
		{
			Game.Lab.Restore(setup);
			Owner.Toast("check", $"{(setup.Name == "" ? "The board" : setup.Name)} is on the field", true);
		}

		static void Copy(LabSetup setup)
		{
			GUIUtility.systemCopyBuffer = setup.ToCode();
			Owner.Toast("check", "Copied. Paste it to anyone who has the game", true);
		}
	}
}
