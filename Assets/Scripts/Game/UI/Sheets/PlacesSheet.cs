using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>The small places next door: what's different in each, what its levels give everywhere, and what there is to manage there.</summary>
	public class PlacesSheet : Sheet
	{
		protected override string Title => "Next door";
		public override string Tab => "menu";
		protected override string Note => Sum();
		protected override Func<Sheet> Back => () => new MenuSheet();
		/// <summary>Kills come many times a second, so they only move the numbers.</summary>
		protected override Dirty Rebuilds => shown == State() ? Dirty.None : Dirty.Places | Dirty.Board | Dirty.Run;
		string shown;

		public static bool AreOpen => Game.Places != null && PlaceTable.All.Any(Met);

		static bool Met(PlaceDef place) => Game.Places != null && (Game.Places.Here == place || (Game.Run?.BestRound ?? 0) >= place.FromRound);

		public static string Sum()
		{
			if (Game.Places == null) return "";
			int all = PlaceTable.All.Sum(p => p.Goals.Length), done = PlaceTable.All.Sum(p => p.Goals.Count(g => Game.Places.IsDone(p, g)));
			return $"{done} of {all} goals done";
		}

		/// <summary>What so many levels of it are worth, everywhere.</summary>
		public static string Gift(PlaceDef place, int level) => $"+{Fmt.Percent(level * place.PerLevel)} {place.Gift}";

		static string State() => Game.Places == null ? "" : Game.Board?.NextDoorEmpty + string.Join(",", PlaceTable.All.Select(p => $"{Met(p)}{Game.Places.Here == p}{Game.Places.Level(p)}{p.Goals.Count(g => Game.Places.IsDone(p, g))}"));

		protected override void Fill()
		{
			shown = State();
			if (!AreOpen) { Add(Ui.Empty("map", "There's nobody next door yet.")); return; }
			foreach (PlaceDef place in PlaceTable.All.Where(Met).OrderByDescending(p => p == Game.Places.Here)) Add(One(place));
			// No names: there should be something to look forward to.
			foreach (PlaceDef place in PlaceTable.All.Where(p => !Met(p))) Add(Ui.Row(Ui.Block("lock"), "Somewhere new", "From " + ForgeSheet.Stage(place.FromRound), null, null, "row--asleep"));
		}

		VisualElement One(PlaceDef place)
		{
			IPlaces places = Game.Places;
			bool here = places.Here == place;
			int level = places.Level(place);
			string where = here ? "Beside your map now" : "Beside " + string.Join(", ", ZoneLibrary.All.Where((z, i) => i < PlaceTable.ByZone.Length && PlaceTable.ByZone[i] == place.Id).Select(z => z.Name));
			VisualElement text = Ui.Box("row__text", Ui.Box("line", Ui.Text(place.Name, "row__name"), Ui.Text($"Level {level}", here ? "level level--new" : "level")), Ui.Text(where, "row__sub"), Ui.Text(place.Rule, "small mt8"));
			VisualElement meter = Ui.Meter(0, true);
			Label count = Ui.Text("", "small strong ml8");
			VisualElement box = Ui.Box("box", Ui.Box("line line--top", Ui.Block(place.Icon), text, Plan(place)),
				Ui.Box("line mt8", Ui.Box("grow", meter), count),
				Ui.Box("line", Ui.Text(level > 0 ? Gift(place, level) : "", "row__next grow"), Ui.Text("Next level: " + Gift(place, level + 1).Split(' ')[0], "small soft")),
				Ui.Box("rule"));
			Keep(() =>
			{
				Ui.SetMeter(meter[0], places.Fallen(place) / places.NextAt(place));
				count.Say($"{Fmt.Num(places.Fallen(place))} of {Fmt.Num(places.NextAt(place))} fallen");
			});
			if (here && Game.Board != null && Game.Board.NextDoorEmpty) box.Add(Ui.Box("line mb8", Ui.Text("No gem stands there, so nobody falls there.", "small grow"), Ui.Btn("Send one", "btn--go", Owner.MindNextDoor)));
			foreach (PlaceGoal goal in place.Goals)
			{
				bool done = places.IsDone(place, goal);
				Label far = Ui.Text("", "small strong");
				string reward = Ui.RewardText(goal.Reward());
				box.Add(Ui.Box(done ? "task task--done" : "task", Ui.Icon(done ? "check" : "quest"), Ui.Box("row__text", Ui.Text(goal.Title, "strong"), Ui.Text(goal.Text, "small soft task__text")), done ? null : Ui.Box("task__right", far, Ui.Text(reward, "task__reward"))));
				if (!done) Keep(() => far.Say($"{Fmt.Num(places.Progress(place, goal))} of {Fmt.Num(goal.Target)}"));
			}
			return box;
		}

		/// <summary>The place from above, a few pixels a tile.</summary>
		static VisualElement Plan(PlaceDef place)
		{
			VisualElement plan = Ui.Box("plan");
			foreach (string row in place.Rows)
			{
				VisualElement line = Ui.Box("plan__row");
				foreach (char tile in row) line.Add(Ui.Box(tile switch { 'B' => "plan__tile plan__tile--plot", '#' => "plan__tile plan__tile--wall", 'S' => "plan__tile plan__tile--in", 'G' => "plan__tile plan__tile--gate", _ => "plan__tile" }));
				plan.Add(line);
			}
			return plan;
		}
	}
}
