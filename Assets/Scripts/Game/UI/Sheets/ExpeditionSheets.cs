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
			RoomKind.Fight => "attack", RoomKind.Elite => "elite", RoomKind.Boss => "boss", RoomKind.Shop => "bounty", RoomKind.Camp => "heart", RoomKind.Chest => "trophy", _ => "help",
		};

		public static string Name(RoomKind room) => room switch
		{
			RoomKind.Fight => "Fight", RoomKind.Elite => "Elite", RoomKind.Boss => "Boss", RoomKind.Shop => "Shop", RoomKind.Camp => "Camp", RoomKind.Chest => "Chest", _ => "Something odd",
		};

		public static string About(RoomKind room) => room switch
		{
			RoomKind.Fight => "Three waves. A gem to pick, and some dust.",
			RoomKind.Elite => "Four waves, the last with someone big. A gem and a relic to pick.",
			RoomKind.Boss => "Five waves, and whoever rules this place. A great relic, and half the Core mended.",
			RoomKind.Shop => "Gems, relics and repairs, for dust.",
			RoomKind.Camp => "Rest the Core, or train your gems.",
			RoomKind.Chest => "A relic to pick. No fight.",
			_ => "Could be anything. There's always a way past.",
		};

		public static string Kind(RelicRarity rarity) => rarity switch { RelicRarity.Rare => "Rare", RelicRarity.Boss => "Great", RelicRarity.Cursed => "Cursed", _ => "Common" };
		public static string Core => $"{Fmt.Num(Math.Ceiling(E.CoreHealth))} of {Fmt.Num(E.CoreMaxHealth)}";
		/// <summary>In the Hall only the Hall's own numbers count, and "I" would be wrong there.</summary>
		public static string Act => E.Step == ExpeditionStep.Hall ? "" : "Act " + Look.Roman(E.Act + 1);

		public static VisualElement RelicRow(RelicDef relic, VisualElement right = null) => Ui.Row(Ui.Block(relic.Icon), relic.Name, relic.Text, right ?? Ui.Text(Kind(relic.Rarity), "small soft"));
	}

	#region The Hall

	/// <summary>Between runs: choose a satchel and a heat, spend echoes, look through what's been found.</summary>
	public class HallSheet : Sheet
	{
		int tab, heat;
		string satchel;

		static ExpeditionHall Hall => Trek.E.Hall;
		static bool Resting => Trek.E.Step == ExpeditionStep.Hall;

		public HallSheet(int tab = 0) => this.tab = tab;

		protected override string Title => "Hall of Echoes";
		public override string Tab => "route";
		protected override string Note => Fmt.Count(Hall.Echoes, "echo", "echoes");
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			Tools.Add(Ui.Seg(new[] { "Set out", "Upgrades", "Relics" }, tab, i => { tab = i; Rebuild(); Body.scrollOffset = default; }));
			if (tab == 0) SetOut();
			else if (tab == 1) Upgrades();
			else Relics();
		}

		void SetOut()
		{
			if (!Resting) { Add(Ui.Empty("map", "You're out on a run already.", "Go to it", () => Owner.Open(Trek.Here()))); return; }
			List<Satchel> open = Hall.OpenSatchels.ToList();
			if (satchel == null) (satchel, heat) = (open.Any(s => s.Id == Hall.Satchel) ? Hall.Satchel : open[0].Id, Hall.Heat);
			if (Hall.Runs == 0) Add(Ui.Box("box", Ui.Text("One Core, three acts, no second tries", "h3"), Ui.Text("Pick a path, win fights, and build a set of gems and relics on the way. The Core doesn't mend by itself, and when it breaks the run is over. Every run leaves echoes behind, and those make the next one easier. Your main game carries on without you.", "small soft wrap")));
			else Add(Ui.Text($"{Fmt.Count(Hall.Runs, "run", "runs")}, {Fmt.Count(Hall.Wins, "win", "wins")}. Best: {Hall.BestDepth} of {Balance.ExpeditionActs * Balance.ExpeditionRows} rooms.", "small soft wrap mb8"));

			Add(Ui.Section("Satchel", "What you set out with"));
			foreach (Satchel each in ExpeditionHall.Satchels)
			{
				if (!open.Contains(each)) { Add(Ui.Row(Ui.Block("lock"), each.Name, "Opens with More Satchels, under Upgrades", null, null, "row--asleep")); continue; }
				VisualElement gems = Ui.Box("line");
				foreach (string id in each.Gems) gems.Add(new GemWell("well--sm").Show(GemLibrary.Get(id)));
				VisualElement text = Ui.Box("row__text", Ui.Text(each.Name, "row__name"), Ui.Text(each.Text, "row__sub"), Ui.Text($"{RelicLibrary.Get(each.Relic).Name}: {RelicLibrary.Get(each.Relic).Text}", "row__next"), gems.With("mt4"));
				Add(Ui.Tap(each.Id == satchel ? "row row--sel" : "row", () => { satchel = each.Id; Rebuild(); }, Ui.Block(each.Id == satchel ? "check" : "storage"), text));
			}

			if (Hall.OpenHeat > 0)
			{
				Add(Ui.Section("Heat", $"Up to {Hall.OpenHeat} open"));
				Add(Ui.Box("box", Ui.Box("line", Ui.IconBtn("back", "", () => Turn(-1)), Ui.Text(heat == 0 ? "No heat" : "Heat " + heat, "h2 center grow"), Ui.IconBtn("arrow_right", "", () => Turn(1))), Ui.Text(HeatText(heat), "small soft wrap center mt4")));
			}
			Foot.Add(Ui.Btn("Set out", "btn--go btn--wide grow", () =>
			{
				if (!Trek.E.SetOut(satchel, heat)) { Owner.Refuse("You can't set out now"); return; }
				Owner.Close();
				Owner.Splash.Zone(Trek.E.Zone, 0);
			}));
		}

		void Turn(int by)
		{
			int to = Math.Clamp(heat + by, 0, Hall.OpenHeat);
			if (to == heat) { Owner.Refuse(by < 0 ? "It doesn't get any cooler" : heat == Balance.MostHeat ? "It doesn't get any hotter" : $"Win at heat {heat} to open the next"); return; }
			heat = to;
			Rebuild();
		}

		static string HeatText(int heat)
		{
			if (heat == 0) return "The way it's meant to be met first.";
			List<string> parts = new() { $"Enemies have {Fmt.Percent(Balance.HeatHealth(heat) - 1)} more health" };
			if (heat >= Balance.HeatElites) parts.Add("elites carry a modifier");
			if (heat >= Balance.HeatPrices) parts.Add("shops charge more");
			if (heat >= Balance.HeatCamps) parts.Add("camps mend less");
			if (heat >= Balance.HeatWaves) parts.Add("so do some waves");
			if (heat >= Balance.HeatBosses) parts.Add("bosses lead their waves");
			return string.Join(", ", parts) + $". Echoes: {Fmt.Percent(Balance.HeatEchoes(heat) - 1)} more.";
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
				Add(Ui.Section(Trek.Kind(kind.Key), kind.Key switch { RelicRarity.Boss => "From bosses", RelicRarity.Cursed => "From curious places", _ => null }));
				foreach (RelicDef relic in kind)
				{
					if (Hall.HasSeen(relic.Id)) Add(Ui.Row(Ui.Block(relic.Icon), relic.Name, relic.Text));
					else Add(Ui.Row(Ui.Block("help"), "Not found yet", null, null, null, "row--asleep"));
				}
			}
		}
	}

	#endregion The Hall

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
			Foot.Add(Ui.Box("grow", Ui.Text(Trek.Name(room), "h3"), Ui.Text(Trek.About(room), "small soft wrap")));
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
		public override SheetSize Size => SheetSize.Fit;
		protected override string Note => $"Core {Trek.Core}";
		protected override Dirty Rebuilds => Dirty.None;

		protected override void Fill()
		{
			Expedition run = Trek.E;
			if (run.Step != ExpeditionStep.Fight) { Add(Ui.Empty("check", "That fight is over.", "The route", () => Owner.Open(Trek.Here()))); return; }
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
			Add(Ui.Section("Repairs"));
			CostButton heal = new CostButton(() => { if (run.BuyHealing()) Owner.Toast("heart", "The Core is mended a little"); });
			heal.Show("Mend", CurrencyKind.Dust, run.HealPrice, run.CoreHealth >= run.CoreMaxHealth ? "The Core is whole already" : null);
			Add(Ui.Row(Ui.Block("core"), $"Mend {Balance.HealBought:0} of the Core", "As often as you can pay for it", heal));
			Foot.Add(Ui.Btn("Leave the shop", "btn--go btn--wide grow", () => run.Leave()));
		}

		static VisualElement Price(ShopItem item, string name)
		{
			CostButton buy = new CostButton(() => { if (Trek.E.Buy(item)) Owner.Toast(item.Relic != "" ? "trophy" : "gem", $"{name} is yours"); });
			return item.Sold ? buy.ShowDone("Sold", "You have it already") : buy.Show("Buy", CurrencyKind.Dust, Trek.E.PriceOf(item));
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
			Add(Ui.Row(Ui.Block("level"), "Train", $"{Balance.CampLevels} levels for {(gems == 1 ? "the gem" : $"each of the {gems} gems")} on the field", Ui.Icon("arrow_right"), () => run.Train()));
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

	public class RelicsSheet : Sheet
	{
		protected override string Title => "Relics";
		public override string Tab => "relics";
		protected override string Note => Fmt.Count(Trek.E.Relics.Count, "relic", "relics");
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			if (Trek.E.Relics.Count == 0) { Add(Ui.Empty("trophy", "Relics last for one run. Elites, chests and shops have them.")); return; }
			foreach (string id in Trek.E.Relics) Add(Trek.RelicRow(RelicLibrary.Get(id)));
		}
	}
}
