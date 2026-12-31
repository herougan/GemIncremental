using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>Names, icons and words of the rogue-lite's things.</summary>
	public static class Trek
	{
		public static Expedition E => Game.Expedition;

		/// <summary>The sheet for wherever the run is. Null after its end, which has a card.</summary>
		public static Sheet Here() => E == null ? null : E.Step switch
		{
			ExpeditionStep.Hall => new HallSheet(),
			ExpeditionStep.Shop => new ShopSheet(),
			ExpeditionStep.Camp => new CampSheet(),
			ExpeditionStep.Curio => new CurioSheet(),
			ExpeditionStep.Fight => new ComingSheet(),
			ExpeditionStep.Route => new RouteSheet(),
			_ => null,
		};

		public static string Icon(RoomKind room) => room switch
		{
			RoomKind.Fight => "attack", RoomKind.Elite => "elite", RoomKind.Boss => "boss", RoomKind.Shop => "thrift", RoomKind.Camp => "heart", RoomKind.Chest => "trophy", _ => "help",
		};

		public static string Name(RoomKind room) => room switch
		{
			RoomKind.Fight => "Fight", RoomKind.Elite => "Elite", RoomKind.Boss => "Boss", RoomKind.Shop => "Shop", RoomKind.Camp => "Camp", RoomKind.Chest => "Chest", _ => "Something odd",
		};

		public static string About(RoomKind room) => room switch
		{
			RoomKind.Fight => "A gem to pick, some dust, and now and then a flask.",
			RoomKind.Elite => "Someone big comes with the last wave. A flask, and a gem and a relic to pick.",
			RoomKind.Boss => "Whoever rules this place. A great relic and a cut to pick, and half the Core mended.",
			RoomKind.Shop => "Gems, relics, flasks and repairs, for dust.",
			RoomKind.Camp => "Rest the Core, train your gems, or cut one.",
			RoomKind.Chest => "A relic to pick. No fight.",
			_ => "Could be anything. There's always a way past.",
		};

		public static string Kind(RelicRarity rarity) => rarity switch { RelicRarity.Rare => "Rare", RelicRarity.Boss => "Great", RelicRarity.Cursed => "Cursed", _ => "Common" };
		public static string Core => $"{Fmt.Num(Math.Ceiling(E.CoreHealth))} of {Fmt.Num(E.CoreMaxHealth)}";
		/// <summary>In the Hall only the Hall's own numbers count, and "I" would be wrong there.</summary>
		public static string Act => E.Step == ExpeditionStep.Hall ? "" : "Act " + Look.Roman(E.Act + 1);

		/// <summary>One line, for a tip or under a name.</summary>
		public static string About(OmenDef omen) => omen.Pays == "" ? omen.Text : $"{omen.Text} Pays: {char.ToLowerInvariant(omen.Pays[0])}{omen.Pays.Substring(1)}.";

		public static VisualElement OmenRow(OmenDef omen) => Ui.Box("row", Ui.Block(omen.Icon), Ui.Box("row__text", Ui.Text(omen.Name, "row__name"), Ui.Text(omen.Text, "row__sub"), omen.Pays == "" ? null : Ui.Text("Pays: " + char.ToLowerInvariant(omen.Pays[0]) + omen.Pays.Substring(1), "row__next")));

		/// <summary>Drinks one, or says why not now.</summary>
		public static void Use(int pocket)
		{
			if (E == null) return;
			string why = E.WhyNotUse(pocket);
			if (why != null) { GameUi.Instance.Refuse(why); return; }
			FlaskDef flask = FlaskLibrary.Get(E.Flasks[pocket]);
			if (E.UseFlask(pocket)) GameUi.Instance.Toast(flask.Icon, flask.Name + ": " + flask.Text, true);
			GameUi.Instance.Mark(Dirty.All);
		}

		/// <summary>The result as a line of text, to send to whoever should try the same word.</summary>
		public static string Result(Expedition run) =>
			$"Gem Incremental, Expedition {run.Word}: {(run.Won ? "won" : $"{run.RoomsCleared} rooms")}{(run.Heat > 0 ? $" at heat {run.Heat}" : "")} with {run.Satchel.Traveller}, {Fmt.Num(run.Score)} points. Can you beat it?";

		public static VisualElement RelicRow(RelicDef relic, VisualElement right = null) => Ui.Row(Ui.Block(relic.Icon), relic.Name, relic.Text, right ?? Ui.Text(Kind(relic.Rarity), "small soft"));
	}

	#region The route

	/// <summary>One act from its first room, at the bottom, to its boss, with lines for the paths.</summary>
	public class RouteMap : VisualElement
	{
		const float RowHeight = 62;
		static float X(int row, int lane) => row == ExpeditionRoute.BossRow ? 0.5f : 0.2f + 0.3f * lane;
		static float Y(int row) => (Balance.ExpeditionRows - 1 - row) * RowHeight + RowHeight / 2;

		readonly Expedition run;

		public RouteMap(Expedition run, Action<int> enter)
		{
			this.run = run;
			this.With("route");
			style.height = Balance.ExpeditionRows * RowHeight;
			generateVisualContent = Draw;
			HashSet<int> next = run.Step == ExpeditionStep.Route && !run.HasPick ? new(run.Route.Onward(run.Row, run.Lane)) : new();
			HashSet<(int, int)> ahead = Ahead();
			for (int row = 0; row < Balance.ExpeditionRows; row++)
			{
				for (int lane = 0; lane < Balance.ExpeditionLanes; lane++)
				{
					if (!ExpeditionRoute.Exists(row, lane)) continue;
					RoomKind room = run.Route[row, lane];
					int to = lane;
					bool been = row < run.Path.Count && run.Path[row] == lane, open = row == run.Row + 1 && next.Contains(lane);
					string look = open ? "room--open" : been ? row == run.Row ? "room--here" : "room--done" : ahead.Contains((row, lane)) ? "" : "room--lost";
					VisualElement icon = Ui.Icon(been && row < run.Row ? "check" : Trek.Icon(room), "icon--lg");
					VisualElement node = open ? Ui.Tap("room " + look, () => enter(to), icon) : Ui.Box("room " + look, icon);
					if (room == RoomKind.Boss) node.AddToClassList("room--boss");
					OmenDef omen = run.Route.OmenAt(row, lane);
					if (omen != null && !been) node.Add(Ui.Box("room__omen", Ui.Icon(omen.Icon, "icon--sm")));
					if (!open) node.pickingMode = PickingMode.Position;
					node.Tip(() => (Trek.Name(room), Trek.About(room) + (omen == null ? "" : $"\n{omen.Name}: {Trek.About(omen)}")));
					node.style.left = Length.Percent(X(row, lane) * 100);
					node.style.top = Y(row);
					Add(node);
				}
			}
		}

		/// <summary>Every room that can still be reached.</summary>
		HashSet<(int, int)> Ahead()
		{
			HashSet<(int, int)> ahead = new();
			HashSet<int> lanes = new() { run.Lane };
			for (int row = run.Row; row < ExpeditionRoute.BossRow; row++)
			{
				lanes = new(lanes.SelectMany(l => run.Route.Onward(row, l)));
				foreach (int lane in lanes) ahead.Add((row + 1, lane));
			}
			return ahead;
		}

		void Draw(MeshGenerationContext context)
		{
			float width = contentRect.width;
			if (!(width > 2)) return;
			Painter2D painter = context.painter2D;
			HashSet<(int, int)> ahead = Ahead();
			ahead.Add((run.Row, run.Lane));
			for (int row = 0; row < ExpeditionRoute.BossRow; row++)
			{
				for (int lane = 0; lane < Balance.ExpeditionLanes; lane++)
				{
					foreach (int to in run.Route.Onward(row, lane))
					{
						bool walked = row + 1 < run.Path.Count && run.Path[row] == lane && run.Path[row + 1] == to;
						bool can = ahead.Contains((row, lane)) && row >= run.Row;
						painter.strokeColor = walked ? Look.Go : Look.Fade(Look.Ink, can ? 0.55f : 0.16f);
						painter.lineWidth = walked ? 6 : can ? 4 : 3;
						painter.BeginPath();
						painter.MoveTo(new Vector2(X(row, lane) * width, Y(row)));
						painter.LineTo(new Vector2(X(row + 1, to) * width, Y(row + 1)));
						painter.Stroke();
					}
				}
			}
		}
	}

	public class RouteSheet : Sheet
	{
		int chosen = -1;

		protected override string Title => Trek.E.Zone.Name;
		public override string Tab => "route";
		protected override string Note => $"{Trek.Act}, Core {Trek.Core}";
		protected override Dirty Rebuilds => Dirty.Run | Dirty.Picks;

		protected override void Fill()
		{
			Expedition run = Trek.E;
			if (run.Step != ExpeditionStep.Route) { Add(Ui.Empty("travel", "There's something to finish here first.", "Show me", () => Owner.Open(Trek.Here()))); return; }
			List<int> lanes = run.Route.Onward(run.Row, run.Lane).ToList();
			int row = run.Row + 1;
			if (!lanes.Contains(chosen)) chosen = lanes.Count == 1 ? lanes[0] : -1;

			// Tapping a room picks it, and the button at the foot goes there: a slip on a small map would cost a room.
			RouteMap map = Add(new RouteMap(run, lane => { chosen = lane; Rebuild(); }));
			if (chosen >= 0) map.Query<Button>().ToList().ElementAtOrDefault(lanes.OrderBy(l => l).ToList().IndexOf(chosen))?.AddToClassList("room--sel");
			// The way on is what matters, and it climbs as the run does.
			Body.schedule.Execute(() => Body.scrollOffset = new Vector2(0, Math.Max(0, (Balance.ExpeditionRows - 1 - row) * 62 - 150))).StartingIn(30);

			if (run.HasPick)
			{
				Foot.Add(Ui.Btn("Take your pick first", "btn--go btn--wide grow", () => Owner.Cards.Rewards()));
				return;
			}
			if (chosen < 0) { Foot.Add(Ui.Text("Choose one of the lit rooms.", "wrap center grow")); return; }
			RoomKind room = run.Route[row, chosen];
			OmenDef omen = run.Route.OmenAt(row, chosen);
			Foot.Add(Ui.Box("grow", Ui.Text(omen == null ? Trek.Name(room) : $"{Trek.Name(room)}, {omen.Name}", "h3"), Ui.Text(omen == null ? Trek.About(room) : Trek.About(omen), "small soft wrap")));
			Foot.Add(Ui.Btn("Go", "btn--go ml8", () =>
			{
				int lane = chosen;
				chosen = -1;
				if (!run.Enter(lane)) Owner.Refuse(run.WhyNotEnter(lane) ?? "You can't go there now");
			}));
		}
	}

	/// <summary>Who's at the gate, wave by wave, so there's something to prepare for.</summary>
	public class ComingSheet : Sheet
	{
		protected override string Title => Trek.Name(Trek.E.Room);
		public override string Tab => "route";
		protected override string Note => $"Core {Trek.Core}";
		protected override Dirty Rebuilds => Dirty.None;

		protected override void Fill()
		{
			Expedition run = Trek.E;
			if (run.Step != ExpeditionStep.Fight) { Add(Ui.Empty("check", "That fight is over.", "The route", () => Owner.Open(Trek.Here()))); return; }
			if (run.Omen != null) Add(Trek.OmenRow(run.Omen));
			if (run.Dare != null) Add(Ui.Box("row", Ui.Block("goals"), Ui.Box("row__text", Ui.Text("Dare: " + run.Dare.Name, "row__name"), Ui.Text(run.Dare.Text, "row__sub"), Ui.Text($"Pays {run.DarePays:0} dust. Failing it costs nothing", "row__next"))));
			for (int i = 0; i < run.Coming.Count; i++)
			{
				Add(Ui.Section($"Wave {i + 1}", i < run.WavesSent ? "On its way" : null));
				foreach (WaveSpawn group in run.Coming[i])
				{
					EnemyDef def = group.Enemy;
					Texture2D picture = UiAssets.Enemy(def.Id);
					VisualElement left = Ui.Block(def.Role == EnemyRole.Boss ? "boss" : def.Role == EnemyRole.Elite ? "elite" : def.Flying ? "wing" : "kill");
					if (picture != null)
					{
						left = Ui.Box("block block--picture");
						left.style.backgroundImage = picture;
					}
					VisualElement text = Ui.Box("row__text", Ui.Text(group.Count > 1 ? $"{group.Count} x {def.Name}" : def.Name, "row__name"), Ui.Text(def.Blurb, "row__sub"));
					List<ElementType> weak = def.Weakness.Where(w => w.Value > 1).Select(w => w.Key).ToList(), strong = def.Weakness.Where(w => w.Value < 1).Select(w => w.Key).ToList();
					if (weak.Count > 0) text.Add(Ui.Text("Weak to " + string.Join(", ", weak).ToLowerInvariant(), "row__next"));
					if (strong.Count > 0) text.Add(Ui.Text("Resists " + string.Join(", ", strong).ToLowerInvariant(), "row__sub"));
					Add(Ui.Box("row", left, text));
				}
			}
			if (run.Phase == RunPhase.Idle) Foot.Add(Ui.Btn("Get ready", "btn--wide grow", () => Owner.Close()));
		}
	}

	#endregion The route

	#region Rooms

	public class ShopSheet : Sheet
	{
		protected override string Title => "Shop";
		public override string Tab => "route";
		protected override string Note => $"Core {Trek.Core}";
		protected override Dirty Rebuilds => Dirty.Money | Dirty.Run;

		protected override void Fill()
		{
			Expedition run = Trek.E;
			if (run.Step != ExpeditionStep.Shop) return;
			Add(Ui.Section("Relics"));
			foreach (ShopItem item in run.Shop.Where(i => i.Relic != ""))
			{
				RelicDef relic = RelicLibrary.Get(item.Relic);
				Add(Trek.RelicRow(relic, Price(item, relic.Name)));
			}
			Add(Ui.Section("Gems", "They come as they are"));
			foreach (ShopItem item in run.Shop.Where(i => i.Gem != ""))
			{
				GemDef def = GemLibrary.Get(item.Gem);
				GemDef makes = Recipes.CompletedBy(def.Id);
				VisualElement text = Ui.Box("row__text", Ui.Text(def.Name, "row__name"), Ui.Text($"{Look.Elements(def)}, tier {def.Tier}, level {item.Level}", "row__sub"), Ui.Text(def.Blurb, "row__sub"), makes == null ? null : Ui.Text("Makes " + makes.Name, "row__next"));
				Add(Ui.Box("row", new GemWell("well--sm").Show(def), text, Price(item, def.Name)));
			}
			Add(Ui.Section("Flasks", $"{run.Flasks.Count} of {run.FlaskSlots} pockets full"));
			foreach (ShopItem item in run.Shop.Where(i => i.Flask != ""))
			{
				FlaskDef flask = FlaskLibrary.Get(item.Flask);
				Add(Ui.Row(Ui.Block(flask.Icon), flask.Name, flask.Text, Price(item, flask.Name)));
			}
			Add(Ui.Section("Repairs"));
			CostButton heal = new CostButton(() => { if (run.BuyHealing()) Owner.Toast("heart", "The Core is mended a little"); });
			heal.Show("Mend", CurrencyKind.Dust, run.HealPrice, run.CoreHealth >= run.CoreMaxHealth ? "The Core is whole already" : null);
			Add(Ui.Row(Ui.Block("core"), $"Mend {Balance.HealBought:0} of the Core", "As often as you can pay for it", heal));
			Foot.Add(Ui.Btn("Leave the shop", "btn--go btn--wide grow", () => run.Leave()));
		}

		static VisualElement Price(ShopItem item, string name)
		{
			CostButton buy = new CostButton(() => { if (Trek.E.Buy(item)) Owner.Toast(item.Relic != "" ? "trophy" : item.Flask != "" ? "flask" : "gem", $"{name} is yours"); });
			return item.Sold ? buy.ShowDone("Sold", "You have it already") : buy.Show("Buy", CurrencyKind.Dust, Trek.E.PriceOf(item), item.Flask != "" && Trek.E.Flasks.Count >= Trek.E.FlaskSlots ? "Your flask pockets are full. Use one first" : null);
		}
	}

	public class CampSheet : Sheet
	{
		protected override string Title => "Camp";
		public override string Tab => "route";
		public override SheetSize Size => SheetSize.Fit;
		protected override string Note => $"Core {Trek.Core}";
		protected override Dirty Rebuilds => Dirty.Run | Dirty.Gems;

		protected override void Fill()
		{
			Expedition run = Trek.E;
			if (run.Step != ExpeditionStep.Camp) return;
			Add(Ui.Text("A fire, and time for one thing.", "wrap mb8"));
			Add(Ui.Row(Ui.Block("heart"), "Rest", run.CampMends < 0.5 ? "The Core is whole already" : $"Mends {Fmt.Num(Math.Ceiling(run.CampMends))} of the Core", Ui.Icon("arrow_right"), () => run.Rest()));
			int gems = Game.Inventory.OnBoard.Count();
			Add(Ui.Row(Ui.Block("level"), "Train", $"{run.CampLevels} levels for {(gems == 1 ? "the gem" : $"each of the {gems} gems")} on the field", Ui.Icon("arrow_right"), () => run.Train()));
			Add(Ui.Row(Ui.Block("fine_tools"), "Cut a gem", "A lasting change to one gem, out of a few. What it's fused into keeps it.", Ui.Icon("arrow_right"), () => run.Cut()));
			Add(Ui.Text("Only gems on the field are trained, so put your best ones out first.", "small soft wrap"));
		}
	}

	public class CurioSheet : Sheet
	{
		protected override string Title => Trek.E.Curio.Name;
		public override string Tab => "route";
		public override SheetSize Size => SheetSize.Fit;
		protected override string Note => $"Core {Trek.Core}";
		protected override Dirty Rebuilds => Dirty.Run | Dirty.Money;

		protected override void Fill()
		{
			Expedition run = Trek.E;
			if (run.Step != ExpeditionStep.Curio) return;
			CurioDef curio = run.Curio;
			if (run.Outcome != "")
			{
				Add(Ui.Empty(curio.Icon, run.Outcome));
				Foot.Add(Ui.Btn("Walk on", "btn--go btn--wide grow", () => run.Leave()));
				return;
			}
			Add(Ui.Box("line mb8", Ui.Block(curio.Icon, true), Ui.Text(curio.Text, "wrap grow ml8")));
			for (int i = 0; i < curio.Choices.Length; i++)
			{
				int index = i;
				string why = curio.Choices[i].WhyNot(run);
				Add(Ui.Row(Ui.Block(why == null ? "push" : "lock"), curio.Choices[i].Label, why ?? curio.Choices[i].Sub, why == null ? Ui.Icon("arrow_right") : null, () => { if (!run.Choose(index)) Owner.Refuse(why ?? "Not now"); }, why == null ? "" : "row--asleep"));
			}
		}
	}

	#endregion Rooms

	/// <summary>Everything that's working for this run, in one place.</summary>
	public class RelicsSheet : Sheet
	{
		protected override string Title => "Relics";
		public override string Tab => "relics";
		protected override string Note => Fmt.Count(Trek.E.Relics.Count, "relic", "relics");
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			Expedition run = Trek.E;
			if (!run.Running) { Add(Ui.Empty("trophy", "Relics last for one run. Elites, chests and shops have them.")); return; }
			if (run.Flasks.Count > 0)
			{
				Add(Ui.Section("Flasks", $"{run.Flasks.Count} of {run.FlaskSlots} pockets full"));
				for (int i = 0; i < run.Flasks.Count; i++)
				{
					int pocket = i;
					FlaskDef flask = FlaskLibrary.Get(run.Flasks[i]);
					Add(Ui.Row(Ui.Block(flask.Icon), flask.Name, flask.Text, Ui.Btn("Use", "", () => Trek.Use(pocket))));
				}
			}
			Add(Ui.Section("Relics", $"A rare one within {Fmt.Count(run.RareWithin, "offer", "offers")}"));
			if (run.Relics.Count == 0) Add(Ui.Text("None yet. Elites, chests and shops have them.", "small soft wrap"));
			foreach (string id in run.Relics.Reverse()) Add(Trek.RelicRow(RelicLibrary.Get(id)));
			List<GemInstance> cut = Game.Inventory.All.Where(g => run.CutOf(g) != null).ToList();
			if (cut.Count > 0) Add(Ui.Section("Cut gems"));
			foreach (GemInstance gem in cut) Add(Ui.Box("row", new GemWell("well--sm").Show(gem), Ui.Box("row__text", Ui.Text($"{gem.Def.Name}, {run.CutOf(gem).Name}", "row__name"), Ui.Text(run.CutOf(gem).Text, "row__sub"))));
			Add(Ui.Section("Along from the start"));
			Add(Ui.Row(Ui.Block("travel"), run.Satchel.Traveller, run.Satchel.Trait));
			foreach (string word in run.Words.Worn.Take(run.Words.Places)) Add(Ui.Row(Ui.Block("book"), word, WordBook.Gift(word, run.Words.GradeOf(word))));
		}
	}
}
