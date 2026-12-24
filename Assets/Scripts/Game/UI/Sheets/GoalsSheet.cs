using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>Reasons to come back: today's gem and quests, the week, achievements.</summary>
	public class GoalsSheet : Sheet
	{
		int view;
		readonly List<Action> clocks = new();

		public GoalsSheet(int view = 0) { this.view = view; }

		protected override string Title => "Goals";
		public override string Tab => "goals";
		protected override Dirty Rebuilds => Dirty.Quests | Dirty.Achievements | Dirty.Daily;

		protected override string Note
		{
			get
			{
				if (view == 2) return Game.Achievements == null ? null : $"{Game.Achievements.All.Count(g => g.Claimed)} of {Game.Achievements.All.Count}";
				if (Game.Quests == null) return null;
				return "New ones in " + Fmt.Time((view == 0 ? Game.Quests.DailyResetUtc : Game.Quests.WeeklyResetUtc) - Clock.UtcNow);
			}
		}

		static bool CanTake(Goal goal) => goal.IsDone && !goal.Claimed;
		static IEnumerable<Goal> Quests => Game.Quests == null ? Enumerable.Empty<Goal>() : Game.Quests.Daily.Concat(Game.Quests.Weekly);

		/// <summary>Everything that can be taken now, for the badge.</summary>
		public static int Waiting => Quests.Count(CanTake) + (Game.Achievements?.Unclaimed ?? 0) + (Game.Daily != null && Game.Daily.IsReady ? 1 : 0);

		protected override void Fill()
		{
			clocks.Clear();
			Tools.Add(Ui.Seg(new[] { "Today", "Week", "Achievements" }, view, i => { view = i; Rebuild(); Body.scrollOffset = default; }));
			IReadOnlyList<Goal> goals;
			Func<Goal, bool> claim;
			if (view == 2)
			{
				goals = Game.Achievements?.All ?? Array.Empty<Goal>();
				claim = g => Game.Achievements.Claim(g);
			}
			else
			{
				if (view == 0) Today();
				goals = (view == 0 ? Game.Quests?.Daily : Game.Quests?.Weekly) ?? Array.Empty<Goal>();
				claim = g => Game.Quests.Claim(g);
			}

			if (goals.Count == 0) Add(Ui.Empty("quest", view == 2 ? "No achievements to show." : "Nothing here right now. New ones come tomorrow."));
			// Ready to take, then closest to done, and what's taken already at the end.
			foreach (Goal goal in goals.OrderBy(g => g.Claimed).ThenByDescending(CanTake).ThenByDescending(g => g.Target > 0 ? g.Progress / g.Target : 0).Take(60)) Add(Line(goal, claim));

			List<Goal> ready = goals.Where(CanTake).ToList();
			if (ready.Count > 1) Foot.Add(Ui.Btn($"Take all {ready.Count}", "btn--go btn--wide grow", () =>
			{
				int taken = ready.Count(claim);
				Owner.Toast("check", $"Took {Fmt.Count(taken, "reward", "rewards")}");
				Rebuild();
			}));
		}

		void Today()
		{
			IDailyGem daily = Game.Daily;
			if (daily == null) return;
			Label when = Ui.Text("", "row__sub");
			VisualElement streak = Ui.Box("line", Ui.Icon("streak", "icon--sm"), Ui.Text(Fmt.Count(daily.Streak, "day", "days"), "strong ml8"));
			VisualElement right = daily.IsReady ? Ui.Btn("Take", "btn--go", () => Owner.Cards.ShowDaily()) : streak;
			void Tell() => when.Say(daily.IsReady ? "It's here" : "Next one in " + Fmt.Time(daily.TimeLeft));
			Tell();
			clocks.Add(Tell);
			VisualElement box = Ui.Box("box", Ui.Box("line", Ui.Block("daily"), Ui.Box("row__text", Ui.Text("Today's gem", "row__name"), when), right), Cards.Week(daily).With("mt8"));
			if (daily.IsReady) box.Add(streak.With("mt8"));
			Add(box);
		}

		static VisualElement Line(Goal goal, Func<Goal, bool> claim)
		{
			bool done = goal.IsDone;
			string reward = Ui.RewardText(goal.Rewards);
			VisualElement right = goal.Claimed ? Ui.Icon("check") : done ? Ui.Btn("Take", "btn--go", () =>
			{
				if (claim(goal)) Owner.Toast("check", string.IsNullOrEmpty(reward) ? goal.Title : "Took " + reward);
				else Owner.Refuse("It can't be taken now");
				(Owner.Sheet as GoalsSheet)?.Rebuild();
			}) : null;
			VisualElement text = Ui.Box("row__text", Ui.Text(goal.Title, "row__name"), Ui.Text(goal.Description, "row__sub"), goal.Claimed || string.IsNullOrEmpty(reward) ? null : Ui.Text(reward, "row__next"));
			VisualElement box = Ui.Box(goal.Claimed ? "box box--done" : "box", Ui.Box("line", Ui.Block(UiAssets.Icon(goal.Icon) != null ? goal.Icon : "quest"), text, right));
			if (!goal.Claimed) box.Add(Ui.Box("line mt8", Ui.Box("grow", Ui.Meter(goal.Target > 0 ? goal.Progress / goal.Target : 0)), Ui.Text(done ? "Done" : $"{Fmt.Num(goal.Progress)} of {Fmt.Num(goal.Target)}", "small strong ml8")));
			return box;
		}

		public override void Second()
		{
			foreach (Action clock in clocks) clock();
			Refresh(Dirty.None); // the heading has a clock too
		}
	}
}
