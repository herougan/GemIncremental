using System.Linq;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>What the interface does by itself in the Arena: a battle's sheet when one begins, the result when it's over, home after that. And the Arena's parts of the left column.</summary>
	public class ArenaFlow
	{
		readonly GameUi ui;
		ArenaStep shown;
		bool told;

		public ArenaFlow(GameUi ui) { this.ui = ui; }

		/// <summary>What stands in the panel when nothing was asked for.</summary>
		public static Sheet Rest() => Duel.Arena.Fighting ? new BattleSheet() : new RivalsSheet();

		/// <summary>Once: who are you, and what is this.</summary>
		public void Welcome()
		{
			if (Duel.Book.Name == "" && Duel.AtHome) ui.Cards.Duellist();
		}

		/// <summary>Ten times a second.</summary>
		public void Look()
		{
			Arena arena = Game.Arena;
			ArenaStep step = arena.Step;
			if (step != shown)
			{
				ArenaStep was = shown;
				shown = step;
				ui.Field.StopTools();
				ui.Mark(Dirty.All);
				if (step == ArenaStep.Attack)
				{
					told = false;
					ui.Cards.Dismiss();
					if (ui.Desk) ui.Open(new BattleSheet());
					else ui.Close();
					if (!arena.Skipping) ui.Toast("attack", $"Your warband attacks {arena.Rival.Name}", true);
				}
				else if (step == ArenaStep.Defend)
				{
					if (!arena.Skipping) ui.Toast("shield", $"Now {arena.Rival.Name} attacks you", true);
				}
				else if (step == ArenaStep.Camp && was != ArenaStep.Camp && ui.Sheet is null or BattleSheet)
				{
					if (ui.Desk) ui.Open(new RivalsSheet());
					else ui.Close();
				}
			}
			if (step != ArenaStep.Over) return;
			if (!told)
			{
				told = true;
				ui.Cards.Outcome(arena.Result, arena.Out, arena.Home);
			}
			// However the card was put away, by its button or by a tap beside it.
			else if (!ui.Cards.Showing) arena.GoHome();
		}

		#region The left column

		VisualElement standing, waves;
		int shownKey = -1;

		public void Fill(VisualElement body)
		{
			standing = Side.Part("Your league", "trophy", () => ui.Open(new RivalsSheet()));
			waves = Side.Part("Warband", "skull", () => ui.Open(Duel.Arena.Fighting ? new BattleSheet() : new WarbandSheet()));
			body.Put(standing.parent, waves.parent);
		}

		public void Refresh()
		{
			Arena arena = Game.Arena;
			ArenaBook book = arena.Book;
			bool defending = arena.Step == ArenaStep.Defend;
			int key = book.Rating * 7919 + book.Won * 131 + book.Lost * 17 + book.PaidLeft;
			if (key != shownKey)
			{
				shownKey = key;
				standing.Clear();
				int next = book.League + 1;
				bool top = next >= Balance.LeagueFrom.Length;
				double start = Balance.LeagueFrom[book.League] == 0 ? Balance.ArenaStartRating - 100 : Balance.LeagueFrom[book.League];
				standing.Add(Ui.Box("part__line", Ui.Box("line", Ui.Text(Duel.League(book.League), "part__name"), Ui.Text(book.Rating.ToString(), "part__value")), Ui.Meter(top ? 1 : (book.Rating - start) / (Balance.LeagueFrom[next] - start), true),
					Ui.Box("line", Ui.Text(top ? "The highest league" : $"{Duel.League(next)} at {Balance.LeagueFrom[next]}", "part__name soft"), Ui.Text($"{book.Won} won, {book.Lost} lost", "part__value"))));
				standing.Add(Ui.Box("part__line", Ui.Box("line", Ui.Icon("dust", "icon--sm mr8"), Ui.Text("Wins that pay today", "part__name"), Ui.Text($"{book.PaidLeft} left", "part__value")))
					.Tip(() => ("Pay", "The first three rated or daily wins of a day bring Dust to your main game, and every new league brings Prisms.")));
			}

			ArenaSetup from = defending ? arena.Rival.Setup : arena.Mine;
			((Label)waves.parent[0].Q<Label>(className: "part__title")).Say(defending ? "Attacking you" : "Your warband");
			waves.Clear();
			VisualElement line = Ui.Box("line");
			for (int i = 0; i < from.Band.Length; i++)
				line.Add(Duel.Face(from.Band[i], (i + 1).ToString(), arena.Fighting && arena.WavesSent == i + 1 ? "foe--now" : ""));
			waves.Add(line);
			if (!arena.Fighting) return;
			waves.Add(Ui.Box("part__line", Ui.Box("line", Ui.Text("Your damage", "part__name"), Ui.Text(Duel.Score(arena.Out.Damage), "part__value")), Ui.Meter(arena.Out.Damage / Balance.ArenaCore, true)));
			waves.Add(Ui.Box("part__line", Ui.Box("line", Ui.Text("Their damage", "part__name"), Ui.Text(Duel.Score(arena.Home.Damage), "part__value")), Ui.Meter(arena.Home.Damage / Balance.ArenaCore)));
		}

		#endregion The left column

		/// <summary>One line over the field.</summary>
		public static string Status(Arena arena)
		{
			if (arena.Step == ArenaStep.Over) return "The battle is over";
			if (!arena.Fighting) return arena.WhyNotFight?.TrimEnd('.') ?? "Your defence. Change what you like, then pick a rival";
			if (arena.Skipping) return "Working out the result";
			string who = arena.Step == ArenaStep.Attack ? "You attack" : "You defend";
			if (arena.WavesSent == 0) return who;
			return $"{who}. Wave {arena.WavesSent} of {Balance.ArenaWaves}" + (arena.EnemiesLeft > 0 ? $", {arena.EnemiesLeft} left" : "");
		}
	}
}
