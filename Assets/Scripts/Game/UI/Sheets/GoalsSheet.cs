using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>Reasons to come back: today's gem and quests, the week, achievements.</summary>
	public partial class GoalsSheet : Sheet
	{
		int view;
		readonly List<Action> clocks = new();

		public GoalsSheet(int view = 0) { this.view = view; }

		protected override string Title => "Goals";
		public override string Tab => "goals";
		public override bool Stays => true;
		/// <summary>In a fight a goal moves with every hit, so progress is only written into the rows there are. A new list, or something to take, needs new ones.</summary>
		protected override Dirty Rebuilds => Dirty.Daily | (view == 3 || shown == State() ? Dirty.None : Dirty.Quests | Dirty.Achievements);
		int shown;

		IReadOnlyList<Goal> Listed => (view == 2 ? Game.Achievements?.All : view == 0 ? Game.Quests?.Daily : Game.Quests?.Weekly) ?? Array.Empty<Goal>();

		int State()
		{
			int state = 17;
			foreach (Goal goal in Listed) state = unchecked(state * 31 + goal.Id.GetHashCode() * 4 + (goal.IsDone ? 2 : 0) + (goal.Claimed ? 1 : 0));
			return state;
		}

		protected override string Note
		{
			get
			{
				if (view == 3) return Game.Errands == null ? null : $"{Game.Errands.Away.Count} of {Game.Errands.Slots} out";
				if (view == 2) return Game.Achievements == null ? null : $"{Game.Achievements.All.Count(g => g.Claimed)} of {Game.Achievements.All.Count}";
				if (Game.Quests == null) return null;
				return "New ones in " + Fmt.Time((view == 0 ? Game.Quests.DailyResetUtc : Game.Quests.WeeklyResetUtc) - Clock.UtcNow);
			}
		}

		static bool CanTake(Goal goal) => goal.IsDone && !goal.Claimed;
		static IEnumerable<Goal> Quests => Game.Quests == null ? Enumerable.Empty<Goal>() : Game.Quests.Daily.Concat(Game.Quests.Weekly);

		/// <summary>Everything that can be taken now, for the badge.</summary>
		public static int Waiting => Quests.Count(CanTake) + (Game.Achievements?.Unclaimed ?? 0) + (Game.Daily != null && Game.Daily.IsReady ? 1 : 0) + (Game.Errands?.Away.Count(Game.Errands.IsBack) ?? 0);

		protected override void Fill()
		{
			clocks.Clear();
			bool errands = Game.Errands?.IsOpen == true;
			if (view == 3 && !errands) view = 0;
			Tools.Add(Ui.Seg(errands ? new[] { "Today", "Week", "Awards", "Errands" } : new[] { "Today", "Week", "Awards" }, view, i => { view = i; Rebuild(); Body.scrollOffset = default; }));
			if (view == 3) { Errands(); return; }
			IReadOnlyList<Goal> goals = Listed;
			shown = State();
			Func<Goal, bool> claim = view == 2 ? g => Game.Achievements.Claim(g) : g => Game.Quests.Claim(g);
			if (view == 0) Today();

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

		VisualElement Line(Goal goal, Func<Goal, bool> claim)
		{
			bool done = goal.IsDone;
			string reward = Ui.RewardText(goal.Rewards);
			VisualElement right = goal.Claimed ? Ui.Icon("check") : done ? Ui.Btn("Take", "btn--go", () =>
			{
				if (claim(goal)) Owner.Toast("check", string.IsNullOrEmpty(reward) ? goal.Title : Ui.Took(reward));
				else Owner.Refuse("It can't be taken now");
				(Owner.Visible as GoalsSheet)?.Rebuild();
			}) : null;
			VisualElement text = Ui.Box("row__text", Ui.Text(goal.Title, "row__name"), Ui.Text(goal.Description, "row__sub"), goal.Claimed || string.IsNullOrEmpty(reward) ? null : Ui.Text(reward, "row__next"));
			VisualElement box = Ui.Box(goal.Claimed ? "box box--done" : "box", Ui.Box("line", Ui.Block(UiAssets.Icon(goal.Icon) != null ? goal.Icon : "quest"), text, right));
			if (goal.Claimed) return box;
			VisualElement meter = Ui.Meter(0);
			Label count = Ui.Text("", "small strong ml8");
			box.Add(Ui.Box("line mt8", Ui.Box("grow", meter), count));
			Keep(() =>
			{
				Ui.SetMeter(meter[0], goal.Target > 0 ? goal.Progress / goal.Target : 0);
				count.Say(done ? "Done" : $"{Fmt.Num(goal.Progress)} of {Fmt.Num(goal.Target)}");
			});
			return box;
		}

		public override void Second()
		{
			foreach (Action clock in clocks) clock();
			Refresh(Dirty.None); // the heading has a clock too
		}
	}
}
