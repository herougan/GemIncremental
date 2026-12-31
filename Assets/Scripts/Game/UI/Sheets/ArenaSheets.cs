using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>Small parts the Arena's screens share.</summary>
	public static class Duel
	{
		public static Arena Arena => Game.Arena;
		public static ArenaBook Book => Game.Arena.Book;
		/// <summary>At home, where things can be changed.</summary>
		public static bool AtHome => Game.Arena?.Step == ArenaStep.Camp;

		/// <summary>Damage as it's compared: to one decimal, so two that look the same are.</summary>
		public static string Score(double damage) => damage.ToString("0.#", CultureInfo.InvariantCulture);
		public static string League(int league) => Balance.LeagueNames[Math.Clamp(league, 0, Balance.LeagueNames.Length - 1)];
		public static string Signed(int change) => change > 0 ? "+" + change : change.ToString();

		public static EnemyAffix CharmOf(ArenaWave wave) => EnemyAffixes.All.FirstOrDefault(a => a.Id == wave.Charm);
		public static string Name(ArenaWave wave) => wave.Def == null ? "Nobody" : CharmOf(wave) is EnemyAffix charm ? $"{charm.Name} {wave.Def.Name}" : wave.Def.Name;

		public static string RoleIcon(EnemyDef def) => def.Role == EnemyRole.Boss ? "boss" : def.Role == EnemyRole.Elite ? "elite" : def.Flying ? "wing" : "kill";

		public static VisualElement Block(EnemyDef def)
		{
			Texture2D picture = def == null ? null : UiAssets.Enemy(def.Id);
			if (picture == null) return Ui.Block(def == null ? "help" : RoleIcon(def));
			VisualElement block = Ui.Box("block block--picture");
			block.style.backgroundImage = picture;
			return block;
		}

		/// <summary>A round-cornered portrait with a line under it, as in "Coming up".</summary>
		public static VisualElement Face(ArenaWave wave, string under, string classes = "")
		{
			VisualElement face = Ui.Box("foe__face");
			Texture2D picture = wave.Def == null ? null : UiAssets.Enemy(wave.Def.Id);
			if (picture != null) face.style.backgroundImage = picture;
			else face.Add(Ui.Icon(wave.Def == null ? "help" : RoleIcon(wave.Def)));
			return Ui.Box("foe " + classes, face, Ui.Text(under, "foe__when")).Tip(() => (Name(wave), Look(wave)));
		}

		static string Look(ArenaWave wave) => wave.Def == null ? "" : string.Join("\n", new[] { wave.Def.Blurb, CharmOf(wave)?.Blurb, Tastes(wave.Def) }.Where(s => !string.IsNullOrEmpty(s)));

		public static string Tastes(EnemyDef def)
		{
			string Those(string what, Func<double, bool> which)
			{
				List<ElementType> list = def.Weakness.Where(w => which(w.Value)).Select(w => w.Key).ToList();
				return list.Count == 0 ? null : $"{what} {string.Join(", ", list).ToLowerInvariant()}";
			}
			return string.Join(". ", new[] { Those("Weak to", v => v > 1), Those("Resists", v => v < 1) }.Where(s => s != null));
		}

		public static string Record(ArenaRival rival) => rival.Met == 0 ? "Not fought yet" : $"{rival.Won} won, {rival.Lost} lost" + (rival.Drawn > 0 ? $", {rival.Drawn} drawn" : "");

		public static string KindOf(RivalKind kind) => kind switch
		{
			RivalKind.House => "Made by the game",
			RivalKind.Daily => "Rival of the day",
			RivalKind.Word => "Made from a word",
			_ => "From a friend's code",
		};

		public static string IconOf(RivalKind kind) => kind switch { RivalKind.Daily => "calendar", RivalKind.Word => "book", RivalKind.Friend => "heart", _ => "shield" };

		/// <summary>Goes to battle, or says why not.</summary>
		public static void Fight(ArenaRival rival)
		{
			if (Arena.WhyNotFight is string why) { GameUi.Instance.Refuse(why); return; }
			if (!Arena.Fight(rival)) GameUi.Instance.Refuse("That setup can't be played in this version");
		}
	}

	/// <summary>A setup's field from above: the path, the rocks on it and the gems beside it.</summary>
	public class DuelMap : VisualElement
	{
		readonly ArenaSetup setup;
		readonly ArenaGround ground;

		public DuelMap(ArenaSetup setup, string classes = "")
		{
			this.setup = setup;
			ground = new ArenaGround(setup.Ground);
			foreach (int rock in setup.Rocks) ground.PlaceRock(rock);
			pickingMode = PickingMode.Ignore;
			this.With("duelmap " + classes);
			generateVisualContent = Draw;
		}

		static readonly Color Path = Look.Mix(Look.Felt, Look.Cream, 0.72f), Plot = Look.Mix(Look.Felt, Look.Cream, 0.16f), Rock = new Color(0.36f, 0.33f, 0.34f);

		void Draw(MeshGenerationContext context)
		{
			Map map = ground.Marks.Map;
			Rect box = contentRect;
			float size = Math.Min(box.width / map.Width, box.height / map.Height);
			if (!(size > 0.5f)) return; // also false for NaN, before the first layout
			float left = (box.width - size * map.Width) / 2, top = (box.height - size * map.Height) / 2;
			Painter2D painter = context.painter2D;

			// The board's rows count upwards.
			Vector2 At(Vector2Int tile) => new Vector2(left + (tile.x + 0.5f) * size, top + (map.Height - tile.y - 0.5f) * size);
			void Square(Vector2 at, float half, Color color)
			{
				painter.fillColor = color;
				painter.BeginPath();
				painter.MoveTo(new Vector2(at.x - half, at.y - half));
				painter.LineTo(new Vector2(at.x + half, at.y - half));
				painter.LineTo(new Vector2(at.x + half, at.y + half));
				painter.LineTo(new Vector2(at.x - half, at.y + half));
				painter.ClosePath();
				painter.Fill();
			}
			void Diamond(Vector2 at, float half, Color color)
			{
				painter.fillColor = color;
				painter.BeginPath();
				painter.MoveTo(new Vector2(at.x, at.y - half));
				painter.LineTo(new Vector2(at.x + half, at.y));
				painter.LineTo(new Vector2(at.x, at.y + half));
				painter.LineTo(new Vector2(at.x - half, at.y));
				painter.ClosePath();
				painter.Fill();
			}

			foreach (TileData tile in map.AllTiles())
			{
				if (tile.Type == TileType.Wall) continue;
				Vector2 at = At(tile.Position);
				if (tile.Type == TileType.Buildable) { Square(at, size * 0.42f, Plot); continue; }
				Square(at, size * 0.51f, Path);
				if (tile.Type == TileType.Source) Square(at, size * 0.34f, Look.Stop);
				else if (tile.Type == TileType.Destination) Square(at, size * 0.34f, Look.Flag);
				else if (tile.Type == TileType.Rock) Square(at, size * 0.36f, Rock);
			}
			foreach ((string gem, int plot) in setup.Gems)
			{
				if (!GemLibrary.TryGet(gem, out GemDef def) || !ground.Marks.TryFind(plot, out Vector2Int tile)) continue;
				Diamond(At(tile), size * 0.72f, Look.Cream);
				Diamond(At(tile), size * 0.56f, Look.Body(def.Element));
			}
		}
	}

	/// <summary>Who there is to fight, and how it went before.</summary>
	public class RivalsSheet : Sheet
	{
		static int view;
		Label daily;

		protected override string Title => "Rivals";
		protected override string Note => $"{Duel.League(Duel.Book.League)}, {Duel.Book.Rating}";
		public override string Tab => "rivals";
		public override bool Stays => true;
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			Tools.Add(Ui.Seg(new[] { "To fight", "Results" }, view, i => { view = i; Rebuild(); }));
			daily = null;
			if (view == 0) ToFight();
			else Results();
		}

		void ToFight()
		{
			ArenaBook book = Duel.Book;
			Add(Ui.Row(Ui.Block("trophy"), $"{Duel.League(book.League)} league", book.League + 1 < Balance.LeagueFrom.Length ? $"Rating {book.Rating}. {Duel.League(book.League + 1)} begins at {Balance.LeagueFrom[book.League + 1]}" : $"Rating {book.Rating}. There's no league above this one",
				Ui.Text(book.PaidLeft > 0 ? $"{Fmt.Count(book.PaidLeft, "win", "wins")}\n{(book.PaidLeft == 1 ? "still pays" : "still pay")} today" : "Come back\ntomorrow for pay", "small soft right")));

			ArenaRival today = book.Daily;
			daily = Ui.Text(Left(), "small soft");
			Add(Ui.Box("section", Ui.Text("Rival of the day", "h3"), Ui.Box("push"), daily));
			Add(Line(today));

			Add(Ui.Box("section", Ui.Text("Around your rating", "h3"), Ui.Box("push"), Ui.Btn("Four others", "btn--quiet section__btn", () => { if (Duel.AtHome) { book.Deal(); Rebuild(); } })));
			foreach (ArenaRival rival in book.House) Add(Line(rival));
			Add(Ui.Text("These four are made by the game. To fight people you know, swap codes under Friends.", "small soft wrap"));
		}

		static string Left()
		{
			DateTime now = Clock.UtcNow;
			return "Next in " + Fmt.Time(now.Date.AddDays(1) - now);
		}

		public override void Second() => daily?.Say(Left());

		public static VisualElement Line(ArenaRival rival)
		{
			string ground = ArenaGrounds.Get(rival.Setup.Ground).Name;
			string about = rival.Rated ? $"Rating {rival.Setup.Rating}, {ground}" : $"{ground}. {Duel.Record(rival)}";
			return Ui.Row(new DuelMap(rival.Setup, "duelmap--sm"), rival.Name, about, Ui.Btn("Fight", "btn--go", () => Duel.Fight(rival)), () => Owner.Open(new RivalSheet(rival, Owner.Visible?.Tab == "friends" ? () => new FriendsSheet() : () => new RivalsSheet())));
		}

		void Results()
		{
			ArenaBook book = Duel.Book;
			if (book.History.Count == 0) { Add(Ui.Empty("trophy", "No battles yet. Pick a rival: nothing is lost by losing but a few points.", "To fight", () => { view = 0; Rebuild(); })); return; }
			Add(Ui.Section($"{book.Won} won, {book.Lost} lost" + (book.Drawn > 0 ? $", {book.Drawn} drawn" : ""), book.Streak > 1 ? $"{book.Streak} in a row" : null));
			foreach (ArenaResult result in book.History)
			{
				string how = result.GaveUp ? "Given up" : $"{Duel.Score(result.Mine)} to {Duel.Score(result.Theirs)}";
				if (result.Kind == RivalKind.House) how += $", {Duel.Signed(result.Change)} rating";
				Add(Ui.Row(Ui.Block(result.Outcome > 0 ? "check" : result.Outcome < 0 ? "close" : "shield"), result.Name, how, Ui.Btn("Again", "", () =>
				{
					if (Duel.Book.Again(result) is ArenaRival rival) Owner.Open(new RivalSheet(rival, () => new RivalsSheet()));
					else Owner.Refuse("That setup is from another version");
				})));
			}
			Add(Ui.Text("A battle with the same two setups always ends the same way. Change something before you try again.", "small soft wrap"));
		}
	}

	/// <summary>One rival, looked over before the battle: nothing about them is hidden, so the planning is the game.</summary>
	public class RivalSheet : Sheet
	{
		readonly ArenaRival rival;
		readonly Func<Sheet> from;

		public RivalSheet(ArenaRival rival, Func<Sheet> from)
		{
			this.rival = rival;
			this.from = from;
		}

		protected override string Title => rival.Name;
		protected override string Note => rival.Rated ? "Rating " + rival.Setup.Rating : null;
		public override string Tab => rival.Kind is RivalKind.House or RivalKind.Daily ? "rivals" : "friends";
		protected override Func<Sheet> Back => from;
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			ArenaSetup setup = rival.Setup;
			Add(Ui.Box("line mb8", Ui.Icon(Duel.IconOf(rival.Kind), "icon--sm mr8"), Ui.Text($"{Duel.KindOf(rival.Kind)}. {Duel.Record(rival)}" + (double.IsNaN(rival.Best) ? "" : $". Best: {(rival.Best >= 0 ? "ahead" : "behind")} by {Duel.Score(Math.Abs(rival.Best))}"), "small soft wrap grow")));
			Add(new DuelMap(setup));

			Add(Ui.Section("You attack this field", ArenaGrounds.Get(setup.Ground).Name));
			VisualElement gems = Add(Ui.Box("flow"));
			foreach ((string id, int _) in setup.Gems.OrderByDescending(g => GemLibrary.Get(g.gem).Tier))
			{
				GemDef def = GemLibrary.Get(id);
				gems.Add(Ui.Box("cell cell--4", new GemWell().Show(def), Ui.Pips(def.Tier), Ui.Text(def.Name, "cell__name")).Tip(() => (def.Name, $"Tier {def.Tier}, {Look.Elements(def).ToLowerInvariant()}\n{def.Blurb}")));
			}

			foreach (Team team in setup.Teams().Where(t => t.Step > 0)) Add(Ui.Row(Ui.Block(team.Def.Icon), $"{team.Def.Name}, {Fmt.Count(team.Gems.Count, "gem", "gems")} together", team.Def.Says(team.Step), null, null, "row--slim"));

			Add(Ui.Section("This warband attacks yours"));
			foreach (ArenaWave wave in setup.Band) Add(WarbandSheet.Short(wave));

			if (rival.Rated)
			{
				int up = Balance.RatingChange(Duel.Book.Rating, setup.Rating, 1), down = Balance.RatingChange(Duel.Book.Rating, setup.Rating, 0);
				Foot.Add(Ui.Text($"Win {Duel.Signed(up)}\nLose {Duel.Signed(down)}", "small soft mr8"));
			}
			else if (Duel.Book.Friends.Contains(rival)) Foot.Add(Ui.Btn("Forget", "btn--quiet mr8", () =>
			{
				Duel.Book.Forget(rival);
				Duel.Arena.SaveNow();
				Owner.Open(new FriendsSheet());
			}));
			Foot.Add(Ui.Btn("Fight", "btn--go grow", () => Duel.Fight(rival)));
		}
	}

	/// <summary>The six waves I send.</summary>
	public class WarbandSheet : Sheet
	{
		protected override string Title => "Warband";
		protected override string Note => $"{Balance.ArenaWaves} waves";
		public override string Tab => "warband";
		public override bool Stays => true;
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			Add(Ui.Text("These attack your rivals, in this order. Every enemy is as strong as any other: what counts is whom you send against which gems.", "small soft wrap mb8"));
			ArenaSetup mine = Duel.Arena.Mine;
			for (int i = 0; i < mine.Band.Length; i++)
			{
				int at = i;
				ArenaWave wave = mine.Band[i];
				string about = wave.Def?.Blurb ?? "";
				if (Duel.CharmOf(wave) is EnemyAffix charm) about = charm.Blurb + " " + about;
				Add(Ui.Row(Duel.Block(wave.Def), $"{i + 1}. {Duel.Name(wave)}", about, Ui.Icon("arrow_right"), () => Owner.Open(new WaveSheet(at))));
			}
			int charms = mine.Band.Count(w => w.Charm != "");
			Add(Ui.Row(Ui.Block("special"), $"{charms} of {Fmt.Count(Duel.Book.Charms.Count(), "charm", "charms")} in use", "Each charm can be on one wave. Tap a wave to give it one."));
		}

		/// <summary>For looking, not changing.</summary>
		public static VisualElement Short(ArenaWave wave) => Ui.Row(Duel.Block(wave.Def), Duel.Name(wave), wave.Def == null ? "" : Duel.Tastes(wave.Def), null, null, "row--slim").Tip(() => (Duel.Name(wave), wave.Def?.Blurb));
	}

	/// <summary>Who leads one wave, and with which charm.</summary>
	public class WaveSheet : Sheet
	{
		static int role;
		readonly int wave;

		public WaveSheet(int wave) { this.wave = wave; }

		ArenaWave Now => Duel.Arena.Mine.Band[wave];
		protected override string Title => $"Wave {wave + 1}";
		public override string Tab => "warband";
		protected override Func<Sheet> Back => () => new WarbandSheet();
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			EnemyDef lead = Now.Def;
			if (lead != null) Tools.Add(Ui.Row(Duel.Block(lead), Duel.Name(Now), string.Join(" ", new[] { lead.Blurb, Duel.Tastes(lead) }.Where(s => !string.IsNullOrEmpty(s)))));

			Add(Ui.Section("Charm", "one of each"));
			VisualElement charms = Add(Ui.Box("flow"));
			foreach (EnemyAffix charm in Duel.Book.Charms)
			{
				bool on = Now.Charm == charm.Id, fits = lead == null || charm.Fits(lead);
				int other = Array.FindIndex(Duel.Arena.Mine.Band, w => w.Charm == charm.Id);
				string sub = !fits ? "Doesn't fit" : other >= 0 && !on ? $"On wave {other + 1}" : charm.Blurb;
				charms.Add(Ui.Tap("row half" + (on ? " row--sel" : fits ? "" : " row--asleep"), () =>
				{
					if (!Duel.Arena.Charm(wave, on ? "" : charm.Id)) Owner.Refuse(Duel.AtHome ? $"{charm.Name} doesn't fit {lead?.Name}" : "The warband is out. Wait for the battle to end");
				}, Ui.Box("row__text", Ui.Text(charm.Name, "row__name"), Ui.Text(sub, "row__sub"))));
			}
			int more = Enumerable.Range(Duel.Book.League + 1, Balance.LeagueCharms.Length - Duel.Book.League - 1).FirstOrDefault(l => Balance.LeagueCharms[l] > Balance.LeagueCharms[Duel.Book.League]);
			if (more > 0) Add(Ui.Text($"More charms open in the {Duel.League(more)} league.", "small soft wrap"));

			Add(Ui.Section("Led by", $"{Duel.Book.Enemies.Count()} of {EnemyLibrary.All.Count} met"));
			Add(Ui.Seg(new[] { "Common", "Elite", "Boss" }, role, i => { role = i; Rebuild(); }).With("mb8"));
			static bool Wanted(EnemyDef def) => role == (def.Role == EnemyRole.Boss ? 2 : def.Role == EnemyRole.Elite ? 1 : 0);
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (EnemyDef def in Duel.Book.Enemies.Where(Wanted))
			{
				int at = Array.FindIndex(Duel.Arena.Mine.Band, w => w.Enemy == def.Id);
				grid.Add(Ui.Tap("cell" + (at == wave ? " cell--on" : ""), () =>
				{
					if (Duel.Arena.WhyNotSend(wave, def.Id) is string why) Owner.Refuse(why);
					else Duel.Arena.Send(wave, def.Id);
				}, Duel.Block(def), Ui.Text(at >= 0 && at != wave ? $"{def.Name} ({at + 1})" : def.Name, "cell__name")).Tip(() => (def.Name, $"{def.Blurb}\n{Duel.Tastes(def)}".Trim())));
			}
			if (grid.childCount == 0) Add(Ui.Empty("bestiary", $"You haven't met {(role == 2 ? "a boss" : "one")} yet. Every enemy you meet in the main game can be sent here."));
			else Add(Ui.Text("One already in another wave swaps places. Enemies you meet in the main game join this list.", "small soft wrap"));
		}
	}

	/// <summary>Where I defend.</summary>
	public class GroundsSheet : Sheet
	{
		protected override string Title => "Your ground";
		public override string Tab => "gems";
		protected override Func<Sheet> Back => () => new GemsSheet();
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			Add(Ui.Text("Rivals attack you here. Each ground keeps its own gems and rocks, so you can go back to one.", "small soft wrap mb8"));
			HashSet<string> open = new(Duel.Book.Grounds.Select(z => z.Id));
			for (int i = 0; i < ArenaGrounds.All.Count; i++)
			{
				ZoneDef zone = ArenaGrounds.All[i];
				if (!open.Contains(zone.Id))
				{
					int league = Array.FindIndex(Balance.LeagueGrounds, n => n > i);
					Add(Ui.Row(Ui.Block("lock"), zone.Name, $"Opens in the {Duel.League(league)} league", null, null, "row--asleep"));
					continue;
				}
				bool here = Duel.Arena.Mine.Ground == zone.Id;
				Add(Ui.Row(new DuelMap(here ? Duel.Arena.Mine : new ArenaSetup { Ground = zone.Id }, "duelmap--sm"), zone.Name, here ? "You defend here" : zone.Blurb, here ? null : Ui.Icon("arrow_right"), here ? null : () =>
				{
					if (!Duel.Arena.GoTo(zone.Id)) Owner.Refuse("Wait for the battle to end");
					else Owner.Mark(Dirty.All);
				}, here ? "row--sel" : ""));
			}
		}
	}

	/// <summary>Codes out, codes in: how setups travel without a server.</summary>
	public class FriendsSheet : Sheet
	{
		/// <summary>What's been typed so far, which a redraw must not lose.</summary>
		static string typed = "";

		protected override string Title => "Friends";
		public override string Tab => "friends";
		public override bool Stays => true;
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			Add(Ui.Box("box", Ui.Text("Your code", "h3"), Ui.Text("Your ground, gems, rocks and warband as they are now, in one line. Whoever pastes it can fight you while you're away.", "small soft wrap"),
				Ui.Box("line mt8", Ui.Btn("Copy my code", "btn--go grow", CopyMine), Ui.Btn(Duel.Book.Name == "" ? "Choose a name" : "Name", "ml8", () => Owner.Cards.Duellist()))));

			TextField paste = new TextField().With("field-text grow");
			paste.multiline = false;
			paste.SetValueWithoutNotify(typed);
			paste.RegisterValueChangedCallback(e => typed = e.newValue);
			Add(Ui.Box("box", Ui.Text("Add a rival", "h3"), Ui.Text("Paste a friend's code. Or type any word and a rival comes out of it: the same word makes the same rival for everyone.", "small soft wrap"),
				Ui.Box("line mt8", paste, Ui.Btn("Add", "btn--go ml8", () =>
				{
					ArenaRival rival = Duel.Book.Invite(paste.value, out string why);
					if (rival == null) { Owner.Refuse(why ?? "That isn't a code or a word"); return; }
					typed = "";
					Duel.Arena.SaveNow();
					Owner.Open(new RivalSheet(rival, () => new FriendsSheet()));
				}))));

			List<ArenaRival> friends = Duel.Book.Friends;
			if (friends.Count == 0) { Add(Ui.Empty("heart", "Nobody here yet. Send your code to someone and ask for theirs.")); return; }
			Add(Ui.Section("Met", $"{friends.Count} of {ArenaBook.MostFriends}"));
			foreach (ArenaRival rival in friends) Add(RivalsSheet.Line(rival));
			Add(Ui.Text("These battles are for fun and bragging. They don't move your rating.", "small soft wrap"));
		}

		static void CopyMine()
		{
			if (Duel.Arena.WhyNotFight is string why && Duel.AtHome) { Owner.Refuse(why); return; }
			if (Duel.Book.Name == "") { Owner.Cards.Duellist(CopyMine); return; }
			if (!Duel.AtHome) { Owner.Refuse("Wait for the battle to end"); return; }
			GUIUtility.systemCopyBuffer = Duel.Arena.Mine.Code();
			Owner.Toast("check", "Code copied. Send it to a friend", true);
		}
	}

	/// <summary>The battle as it stands: what each wave did, both ways.</summary>
	public class BattleSheet : Sheet
	{
		protected override string Title => Duel.Arena.Rival?.Name ?? "Battle";
		protected override string Note => Duel.Arena.Step switch { ArenaStep.Attack => "First half", ArenaStep.Defend => "Second half", _ => "Over" };
		public override string Tab => "rivals";
		public override bool Stays => true;

		protected override void Fill()
		{
			Arena arena = Duel.Arena;
			if (arena.Rival == null) { Add(Ui.Empty("trophy", "The battle is over.", "Rivals", () => Owner.Open(new RivalsSheet()))); return; }
			ArenaSetup mine = arena.Mine, theirs = arena.Rival.Setup;
			Half("Your attack", mine, () => arena.Out, ArenaStep.Attack);
			Half("Their attack", theirs, () => arena.Home, ArenaStep.Defend);
			Add(Ui.Text("Each wave can take up to a sixth of the Core. More damage wins; if it's level, whoever got further.", "small soft wrap"));
			Foot.Add(Ui.Btn("Give up", "btn--quiet", () => Owner.Cards.GiveUp()));
			Foot.Add(Ui.Btn("Show me the result", "grow ml8", () => arena.Skipping = true));
		}

		void Half(string title, ArenaSetup from, Func<ArenaHalf> half, ArenaStep step)
		{
			Label total = Ui.Text("", "card__big");
			VisualElement meter = Ui.Meter(0, step == ArenaStep.Attack), line = Ui.Box("line mt8");
			VisualElement box = Add(Ui.Box("box", Ui.Box("line", Ui.Text(title, "h3"), Ui.Box("push"), total), meter, line));
			for (int i = 0; i < from.Band.Length; i++)
			{
				int at = i;
				VisualElement face = Duel.Face(from.Band[i], "");
				line.Add(face);
				Label under = (Label)face[1];
				Keep(() =>
				{
					bool now = Duel.Arena.Step == step, sent = now ? Duel.Arena.WavesSent > at : step == ArenaStep.Attack || Duel.Arena.Step == ArenaStep.Over;
					under.Say(sent ? Duel.Score(half().Waves[at]) : (at + 1).ToString());
					face.EnableInClassList("foe--now", now && Duel.Arena.WavesSent == at + 1);
				});
			}
			Keep(() =>
			{
				total.Say(Duel.Score(half().Damage));
				Ui.SetMeter(meter[0], half().Damage / Balance.ArenaCore);
				box.EnableInClassList("box--done", Duel.Arena.Step != step);
			});
		}
	}
}
