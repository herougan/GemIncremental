using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>All eleven teams on one page. Nothing is kept a secret: knowing them by heart is the fun of it.</summary>
	public class TeamsSheet : Sheet
	{
		protected override string Title => "Gem teams";
		public override string Tab => "menu";
		protected override string Note => Game.Lab == null ? Sum() : null;
		protected override Func<Sheet> Back => () => new MenuSheet();
		protected override Dirty Rebuilds => Dirty.Board;

		public static string Sum() => Game.Teams == null ? "" : $"{TeamTable.All.Count(t => Game.Teams.Best(t) > 0)} of {TeamTable.All.Length} made";

		public static string Rule => $"{Balance.TeamSize} gems that touch, corners too, and share an element make a team. {Balance.TeamDouble} double what it does.";

		/// <summary>How it stands: "3 of 6", or "6" once it can't get better.</summary>
		public static string Count(Team team) => team.Next == 0 ? $"{team.Gems.Count}, doubled" : $"{team.Gems.Count} of {team.Next}";

		public static string About(Team team) => team.Step switch
		{
			0 => $"One more and: {team.Def.Says(1)}",
			1 => $"{team.Def.Says(1)}\nWith {Balance.TeamDouble}: {team.Def.Says(2)}",
			_ => team.Def.Says(2),
		};

		protected override void Fill()
		{
			ITeams teams = Game.Teams;
			if (teams == null) { Add(Ui.Empty("element", "Gems don't team up here.")); return; }
			Add(Ui.Text(Rule, "wrap mb8"));
			Team Best(TeamDef def) => teams.Live.FirstOrDefault(t => t.Def == def);
			foreach (TeamDef def in TeamTable.All.OrderByDescending(d => Best(d)?.Gems.Count ?? 0))
			{
				Team team = Best(def);
				int step = team?.Step ?? 0, had = Game.Lab == null ? teams.Best(def) : 0;
				string state = team != null ? Count(team) : had > 0 ? (had == 2 ? "Doubled before" : "Made before") : Game.Lab == null ? "Not yet" : "Not on the field";
				VisualElement right = Ui.Box("task__right", Ui.Text(state, step > 0 ? "strong" : "small soft"));
				if (had < 2 && Game.Lab == null) right.Add(Ui.Text($"First time: {Ui.RewardText(new[] { Teams.FirstTime(had + 1) })}", "small soft"));
				Add(Ui.Row(Ui.Block(def.Icon), def.Name, def.Says(Math.Max(1, step)), right, null, step > 0 ? null : "row--asleep"));
			}
		}
	}
}
