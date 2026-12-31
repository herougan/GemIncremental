using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>
	/// A computer screen has room for what a phone keeps behind a tap: the left column says how it's all going. Who comes
	/// next, how far today's goals are, where the machines stand and which gem does the work. The purse is on top and the
	/// buttons of the fight at the foot, both lent by the HUD.
	/// </summary>
	public class Side
	{
		readonly GameUi ui;
		public readonly VisualElement Root, Purse = Ui.Box("side__purse"), Command = Ui.Box("side__command");
		readonly VisualElement coming, next, teams, goals, machines, work;

		const int Coming = 5, Goals = 3, Workers = 5, Named = 3, Teamed = 4;

		public Side(GameUi ui)
		{
			this.ui = ui;
			coming = Part("Coming up", "bestiary", () => ui.Open(new BestiarySheet()));
			next = Part("Next door", "map", () => ui.Open(new PlacesSheet()));
			teams = Part("Teams", "element", () => ui.Open(new TeamsSheet()));
			goals = Part("Today", "goals", () => ui.Open(new GoalsSheet()));
			machines = Part("Machine Hall", "forge_works", () => ui.Open(ForgesSheet.For(ForgeId.Works)));
			work = Part(Game.Arena != null ? "Damage this half" : "Damage this stage", "dps", () => ui.Open(new GemsSheet()));
			ScrollView body = new ScrollView(ScrollViewMode.Vertical).With("side__body");
			body.horizontalScrollerVisibility = body.verticalScrollerVisibility = ScrollerVisibility.Hidden;
			if (Game.Arena != null) ui.Duels.Fill(body);
			else body.Put(coming.parent, next.parent);
			body.Put(teams.parent);
			if (Game.Arena == null) body.Put(goals.parent, machines.parent);
			body.Put(work.parent);
			next.parent.Show(false);
			teams.parent.Show(false);
			machines.parent.Show(false);
			work.parent.Show(false);
			Root = Ui.Box("side", Purse, body, Command);
		}

		internal static VisualElement Part(string title, string icon, Action open)
		{
			VisualElement lines = Ui.Box("part__lines");
			Ui.Box("part", Ui.Tap("part__head", open, Ui.Icon(icon, "icon--sm"), Ui.Text(title, "part__title"), Ui.Box("push"), Ui.Icon("arrow_right", "icon--sm")), lines);
			return lines;
		}

		/// <summary>Ten times a second at most, like the rest of the HUD.</summary>
		public void Refresh(Dirty what)
		{
			if (!ui.Desk) return;
			if (Game.Arena != null)
			{
				if ((what & (Dirty.Run | Dirty.Prefs)) != 0) ui.Duels.Refresh();
				if ((what & (Dirty.Board | Dirty.Gems | Dirty.Prefs)) != 0) Together();
				return;
			}
			if ((what & (Dirty.Run | Dirty.Prefs)) != 0) Next();
			if ((what & (Dirty.Places | Dirty.Board | Dirty.Prefs)) != 0) Door();
			if ((what & (Dirty.Board | Dirty.Gems | Dirty.Prefs)) != 0) Together();
			if ((what & (Dirty.Quests | Dirty.Prefs)) != 0) Today();
		}

		/// <summary>Machines and damage change with every step; once a second is often enough to read.</summary>
		public void Second()
		{
			if (!ui.Desk) return;
			if (Duel.AtHome) work.parent.Show(false);
			else Work();
			if (Game.Arena != null) return;
			Next();
			Hall();
		}

		#region Who comes

		int shownWave = -1;
		bool warned;

		void Next()
		{
			IRunLoop run = Game.Run;
			coming.parent.Show(run != null && EnemyLibrary.All.Count > 0);
			if (run == null || EnemyLibrary.All.Count == 0) return;
			int now = run.GlobalRound * Balance.WavesPerRound + Math.Clamp(run.WaveInRound, 0, Balance.WavesPerRound - 1);
			bool unwatched = (Game.Board?.SkyGap ?? 0) > 0 && Enumerable.Range(now, Coming).Any(wave => WaveComposer.LeadOf(wave / Balance.WavesPerRound, wave % Balance.WavesPerRound).Flying);
			if (now == shownWave && unwatched == warned) return;
			shownWave = now;
			warned = unwatched;
			coming.Clear();
			VisualElement line = Ui.Box("line");
			for (int i = 0; i < Coming; i++)
			{
				int wave = now + i, round = wave / Balance.WavesPerRound, turn = wave % Balance.WavesPerRound;
				EnemyDef foe = WaveComposer.LeadOf(round, turn);
				bool last = turn == Balance.WavesPerRound - 1;
				VisualElement face = Ui.Box("foe__face");
				Texture2D picture = UiAssets.Enemy(foe.Id);
				if (picture != null) face.style.backgroundImage = picture;
				else face.Add(Ui.Icon(foe.Flying ? "wing" : "kill"));
				string when = i == 0 ? "Now" : (turn + 1).ToString();
				line.Add(Ui.Box(i == 0 ? "foe foe--now" : last ? "foe foe--last" : "foe", face, Ui.Text(when, "foe__when")).Tip(() => (foe.Name, About(foe, round, turn))));
			}
			coming.Add(line);
			// Losing ten stages is a hard way to find out that nobody can shoot at them.
			if (unwatched) coming.Add(Ui.Tap("part__line part__line--ready", () => { ui.CoverSky(); Next(); }, Ui.Box("line", Ui.Text("Few gems reach the flyers", "part__name"), Ui.Text("Move some", "part__value")))
				.Tip(() => ("Flyers", "They go straight through the air, not along the path. This moves a few gems under their road.")));
		}

		static string About(EnemyDef foe, int round, int turn)
		{
			List<ElementType> weak = foe.Weakness.Where(w => w.Value > 1).Select(w => w.Key).ToList();
			return $"Wave {turn + 1} of round {round % Balance.RoundsPerStage + 1}. {foe.Blurb}" + (weak.Count > 0 ? "\nWeak to " + string.Join(", ", weak).ToLowerInvariant() : "");
		}

		#endregion Who comes

		PlaceDef beside;
		bool unminded;
		readonly List<Action> tellDoor = new();

		/// <summary>The place beside the map: how far its level is, and the goal there that's nearest.</summary>
		void Door()
		{
			PlaceDef here = Game.Places?.Here;
			next.parent.Show(here != null);
			bool empty = here != null && Game.Board != null && Game.Board.NextDoorEmpty;
			if (here != beside || empty != unminded)
			{
				beside = here;
				unminded = empty;
				next.Clear();
				tellDoor.Clear();
				if (here != null)
				{
					Label level = Ui.Text("", "part__value"), goal = Ui.Text("", "part__name soft"), far = Ui.Text("", "part__value");
					VisualElement meter = Ui.Meter(0, true);
					next.Add(Ui.Tap("part__line", () => ui.Open(new PlacesSheet()), Ui.Box("line", Ui.Icon(here.Icon, "icon--sm mr8"), Ui.Text(here.Name, "part__name"), level), meter, Ui.Box("line", goal, far))
						.Tip(() => (here.Name, $"{here.Rule}\n{Fmt.Num(Game.Places.Fallen(here))} of {Fmt.Num(Game.Places.NextAt(here))} fallen here for the next level.\n{PlacesSheet.Gift(here, Game.Places.Level(here))}")));
					tellDoor.Add(() =>
					{
						IPlaces places = Game.Places;
						if (places == null) return;
						level.Say($"Level {places.Level(here)}");
						Ui.SetMeter(meter[0], places.Fallen(here) / places.NextAt(here));
						PlaceGoal near = here.Goals.Where(g => !places.IsDone(here, g)).OrderByDescending(g => places.Progress(here, g) / g.Target).FirstOrDefault();
						goal.Say(near?.Title ?? "All goals done");
						far.Say(near == null ? "" : $"{Fmt.Num(places.Progress(here, near))} of {Fmt.Num(near.Target)}");
					});
					if (empty) next.Add(Ui.Tap("part__line part__line--ready", ui.MindNextDoor, Ui.Box("line", Ui.Text("No gem stands there", "part__name"), Ui.Text("Send one", "part__value")))
						.Tip(() => ("Next door", "Nobody falls there unless a gem stands there. This moves one of your better ones; you can move it back any time.")));
				}
			}
			foreach (Action tell in tellDoor) tell();
		}

		/// <summary>Which gems stand together: the teams that work, then the pairs that lack one.</summary>
		void Together()
		{
			List<Team> live = Game.Teams == null ? new() : Game.Teams.Live.Take(Teamed).ToList();
			teams.parent.Show(live.Count > 0);
			teams.Clear();
			foreach (Team team in live)
			{
				teams.Add(Ui.Tap("part__line", () => ui.Open(new TeamsSheet()), Ui.Box("line", Ui.Icon(team.Def.Icon, "icon--sm mr8"), Ui.Text(team.Def.Name, team.Step > 0 ? "part__name" : "part__name soft"), Ui.Text(TeamsSheet.Count(team), "part__value")))
					.Tip(() => (team.Def.Name, TeamsSheet.About(team))));
			}
		}

		void Today()
		{
			List<Goal> list = Game.Quests == null ? new() : Game.Quests.Daily.Where(g => !g.Claimed).OrderByDescending(g => g.IsDone).ThenByDescending(Done).Take(Goals).ToList();
			goals.parent.Show(Game.Quests != null && Game.Quests.Daily.Count > 0 && ui.Hud.IsAwake("goals"));
			// Only the numbers move from one hit to the next, so the buttons stay what they are under the mouse.
			List<Errand> gone = Game.Errands == null ? new() : Game.Errands.Away.OrderBy(e => e.BackUtc).Take(Workers - 1).ToList();
			string key = string.Join(",", list.Select(g => g.Id + g.IsDone)) + string.Join(",", gone.Select(e => $"{e.Serial}{Game.Errands.IsBack(e)}"));
			if (key != shownGoals)
			{
				shownGoals = key;
				goals.Clear();
				tellGoals.Clear();
				foreach (Goal goal in list) goals.Add(Line(goal));
				foreach (Errand errand in gone) goals.Add(Line(errand));
				if (list.Count == 0) goals.Add(Ui.Text("All done. New ones tomorrow", "part__note"));
			}
			foreach (Action tell in tellGoals) tell();
		}

		/// <summary>Someone out on an errand: how long still.</summary>
		VisualElement Line(Errand errand)
		{
			bool back = Game.Errands.IsBack(errand);
			Label when = Ui.Text("", "part__value");
			tellGoals.Add(() => when.Say(back ? "Back" : Fmt.Time(Game.Errands.TimeLeft(errand))));
			return Ui.Tap(back ? "part__line part__line--ready" : "part__line", () => ui.Open(new GoalsSheet(3)), Ui.Box("line", Ui.Icon(errand.Def.Icon, "icon--sm mr8"), Ui.Text(errand.Def.Title, "part__name"), when));
		}

		string shownGoals;
		readonly List<Action> tellGoals = new();
		static double Done(Goal goal) => goal.Target > 0 ? goal.Progress / goal.Target : 0;

		VisualElement Line(Goal goal)
		{
			Label count = Ui.Text("", "part__value");
			VisualElement meter = Ui.Meter(0, goal.IsDone);
			tellGoals.Add(() =>
			{
				count.Say(goal.IsDone ? "Take" : $"{Fmt.Num(goal.Progress)} of {Fmt.Num(goal.Target)}");
				Ui.SetMeter(meter[0], Done(goal));
			});
			return Ui.Tap(goal.IsDone ? "part__line part__line--ready" : "part__line", () =>
			{
				if (!goal.IsDone) { ui.Open(new GoalsSheet()); return; }
				if (Game.Quests.Claim(goal)) ui.Toast("check", Ui.Took(Ui.RewardText(goal.Rewards)));
				ui.Mark(Dirty.Quests);
			}, Ui.Box("line", Ui.Text(goal.Title, "part__name"), count), meter).Tip(() => (goal.Title, $"{goal.Description}\nReward: {Ui.RewardText(goal.Rewards)}"));
		}

		int standing = -1;
		readonly List<Action> tellMachines = new();

		void Hall()
		{
			List<Machine> open = Game.Works == null ? new() : Game.Works.Machines.Where(m => m.IsOpen).ToList();
			machines.parent.Show(open.Count > 0);
			if (open.Count != standing)
			{
				standing = open.Count;
				machines.Clear();
				machines.EnableInClassList("part__lines--grid", open.Count > Named);
				tellMachines.Clear();
				foreach (Machine machine in open)
				{
					Label loops = Ui.Text("", "part__value");
					VisualElement meter = Ui.Meter(0, true);
					tellMachines.Add(() =>
					{
						// One that goes round many times a second would only flicker.
						Ui.SetMeter(meter[0], machine.PerMinute > machine.Size() * 60 ? 1 : machine.Fraction);
						loops.Say(machine.Loops > 0 ? "x" + Fmt.Num(machine.Loops) : "New");
					});
					// By name while there's room; the more there are, the better they're known.
					VisualElement line = open.Count <= Named ? Ui.Tap("part__line", () => ui.Open(WorksSheet.At(machine.Id)), Ui.Box("line", Ui.Icon(machine.Icon, "icon--sm mr8"), Ui.Text(machine.Name, "part__name"), loops), meter)
						: Ui.Tap("part__line part__line--third", () => ui.Open(WorksSheet.At(machine.Id)), Ui.Box("line", Ui.Icon(machine.Icon, "icon--sm"), loops.With("part__value--fill")), meter);
					machines.Add(line
						.Tip(() => (machine.Name, $"{Fmt.Num(Math.Floor(machine.Progress))} of {Fmt.Num(Math.Ceiling(machine.Size()))} {machine.Counts}.\n{(machine.Fitted == null ? "It has room for a part: choose one at the Machine Hall." : $"{machine.Fitted.Name}: {machine.Fitted.Description}")}")));
				}
			}
			foreach (Action tell in tellMachines) tell();
		}

		#region Who does the work

		/// <summary>Every gem's damage since the stage began. Replaceable, for a test without a fight.</summary>
		public static Func<IEnumerable<(GemInstance Gem, ddouble Damage)>> Dealt = () => Util.Game.BattleTracker.GetReport().Select(r => ((r.attacker as Tower)?.Gem, r.entry.TotalDamage));

		readonly List<(VisualElement Root, GemWell Well, Label Name, Label Share, VisualElement Meter)> workers = new();

		void Work()
		{
			Dictionary<GemInstance, ddouble> by = new();
			ddouble all = 0;
			foreach ((GemInstance gem, ddouble damage) in Dealt())
			{
				if (gem == null) continue;
				by[gem] = by.TryGetValue(gem, out ddouble had) ? had + damage : damage;
				all += damage;
			}
			work.parent.Show(by.Count > 0);
			List<(GemInstance Gem, double Share)> best = by.Select(p => (p.Key, ddouble.Ratio(p.Value, all))).OrderByDescending(p => p.Item2).Take(Workers).ToList();
			while (workers.Count < best.Count)
			{
				int at = workers.Count;
				GemWell well = new GemWell("well--xs");
				Label name = Ui.Text("", "part__name"), share = Ui.Text("", "part__value");
				VisualElement meter = Ui.Meter(0), root = null;
				root = Ui.Tap("part__line part__line--gem", () => { if (workers[at].Well.Gem != null) ui.Open(new GemSheet(workers[at].Well.Gem)); }, well, Ui.Box("grow", Ui.Box("line", name, share), meter));
				workers.Add((root, well, name, share, meter[0]));
				work.Add(root);
			}
			for (int i = 0; i < workers.Count; i++)
			{
				workers[i].Root.Show(i < best.Count);
				if (i >= best.Count) continue;
				workers[i].Well.Show(best[i].Gem, false);
				workers[i].Name.Say(best[i].Gem.Def.Name);
				workers[i].Share.Say(Fmt.Percent(Math.Round(best[i].Share, 2)));
				Ui.SetMeter(workers[i].Meter, best[i].Share / Math.Max(1e-9, best[0].Share));
			}
		}

		#endregion Who does the work
	}

	/// <summary>What the mouse rests on, in a few words. A finger has nothing to rest, so nothing may be said here only.</summary>
	public class Tips
	{
		readonly GameUi ui;
		readonly Label title = Ui.Text("", "tip__title"), text = Ui.Text("", "tip__text");
		public readonly VisualElement Box;
		VisualElement over;
		int turn;

		public Tips(GameUi ui)
		{
			this.ui = ui;
			Box = Ui.Box("tip gone", title, text);
			Box.pickingMode = PickingMode.Ignore;
			ui.App.RegisterCallback<PointerDownEvent>(e => Hide(), TrickleDown.TrickleDown);
		}

		public bool Showing => !Box.ClassListContains("gone");

		public void Rest(VisualElement on, Func<(string, string)> say)
		{
			if (!ui.Desk || ui.Field.Dragging) return;
			over = on;
			int mine = ++turn;
			ui.App.schedule.Execute(() => { if (mine == turn && over == on && on.panel != null) Say(on.worldBound, say()); }).StartingIn(220);
		}

		public void Leave(VisualElement from) { if (over == from) Hide(); }

		public void Hide()
		{
			over = null;
			turn++;
			Box.Show(false);
		}

		/// <summary>Whatever it was about may have been rebuilt away.</summary>
		public void Watch() { if (over != null && over.panel == null) Hide(); }

		/// <summary>Beside the thing, on the side with more room, so it never lies under the mouse.</summary>
		public void Say(Rect at, (string Title, string Text) what)
		{
			title.Say(what.Title);
			text.Say(what.Text ?? "");
			text.Show(!string.IsNullOrEmpty(what.Text));
			const float width = 250, gap = 10;
			float middle = at.x + at.width / 2;
			IStyle style = Box.style;
			style.left = style.right = style.top = style.bottom = StyleKeyword.Null;
			bool edge = middle < ui.Units.x * 0.2f || middle > ui.Units.x * 0.72f;
			if (edge)
			{
				if (middle < ui.Units.x / 2) style.left = at.x + at.width + gap;
				else style.right = ui.Units.x - at.x + gap;
			}
			else style.left = Math.Clamp(middle - width / 2, 8, Math.Max(8, ui.Units.x - width - 8));
			// Hung from whichever end of the screen is nearer, since its height isn't known yet.
			if (at.y < ui.Units.y / 2) style.top = edge ? Math.Max(8, at.y) : at.y + at.height + gap;
			else style.bottom = edge ? Math.Max(8, ui.Units.y - at.y - at.height) : ui.Units.y - at.y + gap;
			Box.Show(true);
		}
	}
}
