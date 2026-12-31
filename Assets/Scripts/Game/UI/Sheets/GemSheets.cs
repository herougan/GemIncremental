using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine.UIElements;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>Everything owned: placed, stored, waiting for room.</summary>
	public class GemsSheet : Sheet
	{
		static int filter;

		protected override string Title => "Gems";
		protected override string Note => Game.Inventory == null ? null : Game.Arena != null ? Game.Arena.Step == ArenaStep.Attack ? $"{Game.Arena.Rival.Name}'s" : $"{Game.Inventory.OnBoard.Count()} of {Game.Inventory.BoardSlots} placed" : $"{Game.Inventory.Stored.Count()} of {Game.Inventory.StorageSlots} stored";
		public override string Tab => "gems";
		public override bool Stays => true;
		protected override Dirty Rebuilds => Dirty.Gems | Dirty.Board;

		protected override void Fill()
		{
			IInventory inventory = Game.Inventory;
			if (inventory == null || inventory.All.Count == 0)
			{
				Add(Ui.Empty("gem", "No gems yet. The daily gem and every cleared stage bring new ones.", "Goals", () => Owner.Open(new GoalsSheet())));
				return;
			}
			if (Duel.AtHome) Add(Ui.Row(Ui.Block("map"), $"You defend in {Game.Arena.Zone.Name}", "Choose another ground", Ui.Icon("arrow_right"), () => Owner.Open(new GroundsSheet())));
			Tools.Add(Ui.Seg(new[] { "All", "Placed", "Stored" }, filter, i => { filter = i; Rebuild(); }));
			if (inventory.Overflow.Count > 0) Add(Ui.Row(Ui.Block("alert"), $"{Fmt.Count(inventory.Overflow.Count, "gem is", "gems are")} waiting for room", "Place, fuse or scrap one and they move in. None are lost."));

			IEnumerable<GemInstance> gems = inventory.All.Where(g => filter == 0 || g.OnBoard == (filter == 1));
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (GemInstance gem in gems.OrderByDescending(g => g.IsNew).ThenByDescending(g => g.Def.Tier).ThenByDescending(g => g.Level).ThenBy(g => g.Def.Name))
				grid.Add(Cell(gem, () => Owner.Open(new GemSheet(gem, () => new GemsSheet()))));
			if (grid.childCount == 0) Add(Ui.Empty("gem", filter == 1 ? "Nothing is on the field. Drag a gem up from the tray." : "Nothing in storage. Every gem is on the field."));
			if (Game.Arena != null) Add(Ui.Text("Every gem is level 1 here, and a higher tier is only a little stronger. Gems you find in the main game join this list.", "small soft wrap"));
			else if (Game.Forges.TryGetValue(ForgeId.Architect, out IForge table) && table.IsOpen) Add(Ui.Row(Ui.Block("storage"), "Room for more", "The Architect's Table adds storage and board slots.", Ui.Btn("Go", "", () => Owner.Open(ForgesSheet.For(ForgeId.Architect))), null, "mt8"));
		}

		public static VisualElement Cell(GemInstance gem, Action act) => Ui.Tap("cell", act, new GemWell().Show(gem), Ui.Pips(gem.Def.Tier), Ui.Text(gem.Def.Name, "cell__name"));

		public override void Closed()
		{
			if (Game.Inventory == null) return;
			foreach (GemInstance gem in Game.Inventory.All) gem.IsNew = false;
			Owner?.Mark(Dirty.Gems);
		}
	}

	/// <summary>One gem: what it does, how strong it is, and everything that can be done to it.</summary>
	public class GemSheet : Sheet
	{
		static int step;
		static readonly int[] Steps = { 1, 10, 0 };
		readonly GemInstance gem;
		readonly Func<Sheet> from;
		bool scrapping;

		public GemSheet(GemInstance gem, Func<Sheet> from = null)
		{
			this.gem = gem;
			this.from = from;
		}

		protected override string Title => gem.Def.Name;
		public override string Tab => "gems";
		public override SheetSize Size => SheetSize.Half;
		public override GemInstance About => gem;
		protected override Func<Sheet> Back => from;
		protected override Dirty Rebuilds => Dirty.Board | Dirty.Prefs;

		static bool Owned(GemInstance gem) => Game.Inventory == null || Game.Inventory.All.Contains(gem);

		protected override void Fill()
		{
			GemDef def = gem.Def;
			if (!Owned(gem)) { Add(Ui.Empty("gem", $"This {def.Name} is gone: fused or scrapped.", "Your gems", () => Owner.Open(new GemsSheet()))); return; }
			if (gem.IsNew) { gem.IsNew = false; Owner.Mark(Dirty.Gems); }

			VisualElement tags = Ui.Box("line", Ui.ElementTag(def.Element), def.Secondary != ElementType.None && def.Secondary != def.Element ? Ui.ElementTag(def.Secondary) : null, Ui.Box("tag tag--pale", Ui.Text("Tier " + def.Tier)), Ui.Box("push"), Game.Arena == null ? LockButton() : null);
			Add(Ui.Box("line", new GemWell("well--lg").Show(def), Ui.Box("grow ml8", tags, Ui.Text(def.Blurb, "wrap mt4"))));
			Stats();
			if (Look.Aim(def) is string aim) Add(Ui.Box("line mt4", Ui.Icon("crit", "icon--sm"), Ui.Text(aim, "stat__name wrap")));
			Runes();
			if (Game.Arena == null) Levels();
			else if (ArenaForm.IsIdle(def)) Add(Ui.Row(Ui.Block("alert"), "Its gold is worth nothing here", "It only shoots."));
			Together();
			Uses(def);
			if (Game.Errands?.Away.FirstOrDefault(e => Game.Errands.IsAway(gem) && e.Party.Contains(gem.Uid)) is Errand errand) Add(Ui.Row(Ui.Block(errand.Def.Icon), "Out on an errand", $"{errand.Def.Title}. Placing it brings it home early.", Ui.Btn("See", "", () => Owner.Open(new GoalsSheet(3)))));
			Actions();
		}

		Button LockButton()
		{
			Button button = null;
			button = Ui.IconBtn(gem.Locked ? "lock" : "unlock", gem.Locked ? "btn--flag" : "", () =>
			{
				gem.Locked = !gem.Locked;
				Owner.Toast(gem.Locked ? "lock" : "unlock", gem.Locked ? "Locked: never fused or scrapped" : "Unlocked");
				Owner.Mark(Dirty.Gems | Dirty.Board);
			});
			return button;
		}

		void Stats()
		{
			if (Game.Levels == null) return;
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
		}

		void Levels()
		{
			IGemLevels levels = Game.Levels;
			if (levels == null) return;
			CostButton raise = null;
			int Wanted()
			{
				int room = levels.MaxLevel(gem) - gem.Level;
				int n = Steps[step] == 0 ? levels.Affordable(gem) : Steps[step];
				return Math.Max(1, Math.Min(n, room));
			}
			raise = new CostButton(() =>
			{
				if (!levels.LevelUp(gem, Wanted())) Owner.Refuse("That didn't go through. Nothing was spent.");
				Owner.Mark(Dirty.Gems);
			}, "grow ml8");
			Foot.Put(Ui.Seg(new[] { "x1", "x10", "Max" }, step, i => { step = i; Refresh(Dirty.Money); }), raise);
			Keep(() =>
			{
				if (gem.Level >= levels.MaxLevel(gem)) raise.ShowDone($"Level {gem.Level}, the most for now", "This is as high as it goes. A stronger gem can go higher.");
				else raise.Show($"Raise to level {gem.Level + Wanted()}", CurrencyKind.Gold, levels.Cost(gem, Wanted()));
			});
		}

		void Runes()
		{
			IRuneforge forge = Game.Runeforge;
			if (forge == null || !forge.IsOpen) return;
			int sockets = forge.SocketsOf(gem);
			if (sockets <= 0) return;
			List<Rune> worn = gem.Runes.Select(uid => forge.Runes.FirstOrDefault(r => r.Uid == uid)).Where(r => r != null).ToList();
			Add(Ui.Section("Runes", $"{worn.Count} of {Fmt.Count(sockets, "socket", "sockets")} filled"));
			VisualElement row = Add(Ui.Box("flow"));
			foreach (Rune rune in worn) row.Add(Ui.Tap("row half", () => Owner.Open(new RuneforgeSheet(gem, rune)), RuneforgeSheet.Face(rune)));
			for (int i = worn.Count; i < sockets; i++) row.Add(Ui.Tap("row half row--asleep", () => Owner.Open(new RuneforgeSheet(gem)), Ui.Block("rune"), Ui.Box("row__text", Ui.Text("Empty", "row__name"), Ui.Text("Add a rune", "row__sub"))));
		}

		/// <summary>What gems of its element do together, and how far this one is.</summary>
		void Together()
		{
			if (Game.Teams == null) return;
			List<Team> mine = Game.Teams.Of(gem).ToList();
			Add(Ui.Section("In a team"));
			foreach (ElementType element in new[] { gem.Def.Element, gem.Def.Secondary }.Distinct())
			{
				if (TeamTable.For(element) is not TeamDef team) continue;
				Team now = mine.FirstOrDefault(t => t.Def == team);
				Add(Ui.Row(Ui.Block(team.Icon), team.Name, team.Says(Math.Max(1, now?.Step ?? 0)), Ui.Text(now == null ? $"{Balance.TeamSize} together" : TeamsSheet.Count(now), "small strong"), () => Owner.Open(new TeamsSheet())));
			}
		}

		void Uses(GemDef def)
		{
			List<GemDef> uses = Recipes.UsesOf(def.Id);
			if (Game.Fusion == null || uses.Count == 0) return;
			HashSet<string> ready = new(Game.Fusion.Available().Select(o => o.Result.Id));
			Add(Ui.Section("Used in", $"{uses.Count(u => ready.Contains(u.Id))} ready"));
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (GemDef use in uses.OrderByDescending(u => ready.Contains(u.Id)).ThenBy(u => u.Tier))
				grid.Add(Ui.Tap("cell", () => Owner.Open(new FuseSheet(use)), new GemWell().Show(use).Missing(!ready.Contains(use.Id)), Ui.Text(use.Name, "cell__name")));
		}

		void Actions()
		{
			if (Game.Arena != null && !Duel.AtHome) return;
			VisualElement row = Add(Ui.Box("line mt12"));
			if (Game.Board != null) row.Add(gem.OnBoard
				? Ui.Btn("Store", "", () => { if (Owner.Field.Store(gem)) Owner.Toast("storage", $"{gem.Def.Name} stored"); })
				: Ui.Btn("Place", "", () => Owner.Field.Hold(gem)));
			row.Add(Ui.Box("push"));
			if (Game.Inventory == null || Game.Arena != null) return;
			if (!scrapping)
			{
				row.Add(Ui.Btn("Scrap", "btn--quiet", () =>
				{
					if (gem.Locked) { Owner.Refuse("It's locked. Unlock it first"); return; }
					if (gem.OnBoard) { Owner.Refuse("Store it first. Only stored gems can be scrapped"); return; }
					scrapping = true;
					Rebuild();
					Body.schedule.Execute(() => { if (row.panel == null && Body.childCount > 0) Body.ScrollTo(Body[Body.childCount - 1]); }).StartingIn(30);
				}));
				return;
			}
			row.Add(Ui.Text($"{Fmt.Num(Game.Inventory.ScrapValue(gem))} dust. Gone for good.", "small wrap"));
			row.Add(Ui.Btn("Keep", "ml8", () => { scrapping = false; Rebuild(); }));
			row.Add(Ui.Btn("Scrap", "btn--stop ml8", () =>
			{
				string value = Fmt.Num(Game.Inventory.ScrapValue(gem));
				if (!Game.Inventory.Scrap(gem)) { Owner.Refuse("It can't be scrapped now"); return; }
				Owner.Toast("scrap", $"{gem.Def.Name} scrapped for {value} dust");
				Owner.Close();
			}));
		}
	}

	/// <summary>Fusing: what can be made now, what's one gem short, and every recipe as a tree.</summary>
	public class FuseSheet : Sheet
	{
		static readonly string[] Views = { "Ready", "One away", "All recipes" };
		int view;
		GemDef subject;
		int tier;
		/// <summary>The tree shows the second recipe, the one with a trophy in it.</summary>
		bool otherWay;
		/// <summary>By recipe, the gem the player chose to build on. A result with two recipes can be ready both ways.</summary>
		readonly Dictionary<string, GemInstance> anchors = new();

		public FuseSheet() { view = Game.Fusion != null && Game.Fusion.Available().Count == 0 && Recipes.OneAway().Count > 0 ? 1 : 0; }

		/// <summary>Opens on one gem's recipe.</summary>
		public FuseSheet(GemDef subject)
		{
			this.subject = subject;
			view = 2;
		}

		protected override string Title => "Fuse";
		public override string Tab => "fuse";
		public override bool Stays => true;
		protected override Dirty Rebuilds => Dirty.Gems | Dirty.Board;

		protected override void Fill()
		{
			Tools.Add(Ui.Seg(Views, view, i => { view = i; Rebuild(); }));
			if (view == 0) Ready();
			else if (view == 1) OneAway();
			else Tree();
		}

		#region Ready

		void Ready()
		{
			IReadOnlyList<FusionOption> options = Game.Fusion?.Available();
			int next = Balance.NextFusionTier(Rewards.BestRound);
			if (next > 0) Add(Ui.Text($"Tier {next} fusions open at round {Balance.FusionRounds[next - 1]}", "small soft"));
			if (options == null || options.Count == 0)
			{
				Add(Ui.Empty("fuse", "Nothing to fuse yet. See what one more gem would make.", "One away", () => { view = 1; Rebuild(); }));
				return;
			}
			// Kinds never made come first: that's what a collector is here for.
			foreach (FusionOption option in options.OrderBy(o => Game.Inventory != null && Game.Inventory.HasDiscovered(o.Result.Id)).ThenByDescending(o => o.Result.Tier).ThenBy(o => o.Result.Name)) Add(Option(option));
		}

		static string Key(FusionOption option) => option.Result.Id + ":" + string.Join("+", option.Slots.Select(s => s.Count > 0 ? s[0].DefId : ""));

		VisualElement Option(FusionOption option)
		{
			IFusion fusion = Game.Fusion;
			string key = Key(option);
			List<GemInstance> placed = option.Slots.SelectMany(s => s).Where(g => g.OnBoard).Distinct().ToList();
			if (!anchors.TryGetValue(key, out GemInstance anchor) || (anchor != null && !placed.Contains(anchor))) anchor = null;
			List<GemInstance> spent = fusion.Preview(option, anchor);
			// If a placed gem would be spent anyway, the result takes its place rather than leaving a hole.
			if (anchor == null && spent != null && !anchors.ContainsKey(key)) anchor = spent.FirstOrDefault(g => g.OnBoard);
			if (anchor != null) spent = fusion.Preview(option, anchor) ?? spent;

			bool isNew = Game.Inventory != null && !Game.Inventory.HasDiscovered(option.Result.Id);
			string where = anchor == null ? "Lands in storage" : $"Takes the {anchor.Def.Name}'s place on the field";
			VisualElement ingredients = Ui.Box("line mt4");
			foreach (GemInstance gem in spent ?? new List<GemInstance>())
			{
				if (ingredients.childCount > 0) ingredients.Add(Ui.Text("+", "small soft plus"));
				ingredients.Add(new GemWell("well--sm").Show(gem));
			}
			if (placed.Count > 0)
			{
				ingredients.Add(Ui.Box("push"));
				ingredients.Add(Ui.Btn("Change spot", "btn--quiet", () =>
				{
					// Round the choices: storage, then each placed gem that could be built on.
					int next = anchor == null ? 0 : placed.IndexOf(anchor) + 1;
					anchors[key] = next < placed.Count ? placed[next] : null;
					Rebuild();
				}));
			}
			GemInstance on = anchor;
			return Ui.Box("box", Ui.Box("line", new GemWell().Show(option.Result), Ui.Box("row__text", Ui.Box("line", Ui.Text(option.Result.Name, "row__name"), isNew ? Ui.Text("New", "level level--new") : null), Ui.Text($"{where}, level {fusion.ResultLevel(option, on)}", "row__sub")), Ui.Btn("Fuse", "btn--go", () => Fuse(option, on))), ingredients);
		}

		void Fuse(FusionOption option, GemInstance anchor)
		{
			GemInstance made = Game.Fusion.Fuse(option, anchor);
			anchors.Remove(Key(option));
			if (made == null) { Owner.Refuse("One of the gems is no longer there"); return; }
			Owner.Toast("fuse", $"{made.Def.Name}, level {made.Level}");
			Owner.Mark(Dirty.Gems | Dirty.Board);
		}

		#endregion Ready

		void OneAway()
		{
			List<Recipes.NearMiss> misses = Recipes.OneAway();
			if (misses.Count == 0) { Add(Ui.Empty("fuse", "Nothing is a single gem away. Collect a few more, or browse every recipe.", "All recipes", () => { view = 2; Rebuild(); })); return; }
			foreach (Recipes.NearMiss miss in misses.Take(30))
				Add(Ui.Row(new GemWell().Show(miss.Result).Missing(), miss.Result.Name, $"Needs one more {miss.Missing.Name}", Ui.Box("line", new GemWell("well--sm").Show(miss.Missing).Missing(), Ui.Btn("How", "ml8", () => { subject = miss.Missing; otherWay = false; view = 2; Rebuild(); Body.scrollOffset = default; }))));
		}

		#region Tree

		void Tree()
		{
			if (GemLibrary.All.Count == 0) { Add(Ui.Empty("fuse", "No recipes to show.")); return; }
			subject ??= Recipes.OneAway().FirstOrDefault()?.Result ?? GemLibrary.All.FirstOrDefault(g => Recipes.Ways(g).Any()) ?? GemLibrary.All[0];
			if (tier == 0) tier = subject.Tier;
			Dictionary<string, int> spare = new();
			if (Game.Inventory != null) foreach (GemInstance gem in Game.Inventory.All) spare[gem.DefId] = spare.TryGetValue(gem.DefId, out int n) ? n + 1 : 1;
			VisualElement tree = Add(Ui.Box("box"));
			bool twoWays = subject.Recipe.Length > 0 && subject.AltRecipe.Length > 0;
			if (twoWays) tree.Add(Ui.Seg(new[] { "The usual way", "With a trophy" }, otherWay ? 1 : 0, i => { otherWay = i == 1; Rebuild(); }).With("mb8"));
			Branch(tree, subject, 0, spare, twoWays ? (otherWay ? subject.AltRecipe : subject.Recipe) : Easiest(subject, spare));
			if (!Recipes.Ways(subject).Any()) tree.Add(Ui.Text(Recipes.WhereFrom(subject) + ".", "row__sub mt4"));

			List<GemDef> uses = Recipes.UsesOf(subject.Id);
			if (uses.Count > 0)
			{
				Add(Ui.Section("Used in"));
				Add(Grid(uses));
			}
			Add(Ui.Section("Every recipe"));
			int most = GemLibrary.All.Max(g => g.Tier);
			Add(Ui.Seg(Enumerable.Range(1, most).Select(t => t.ToString()).ToArray(), tier - 1, i => { tier = i + 1; Rebuild(); })).With("mb8");
			Add(Grid(GemLibrary.All.Where(g => g.Tier == tier)));
		}

		VisualElement Grid(IEnumerable<GemDef> gems)
		{
			VisualElement grid = Ui.Box("flow");
			foreach (GemDef def in gems)
			{
				bool known = Game.Inventory == null || Game.Inventory.HasDiscovered(def.Id);
				VisualElement cell = Ui.Tap("cell", () => { subject = def; otherWay = false; tier = 0; Rebuild(); Body.scrollOffset = default; }, new GemWell(def == subject ? "well--sel" : "").Show(def).Missing(!known), Ui.Text(def.Name, "cell__name"));
				grid.Add(cell);
			}
			return grid;
		}

		/// <summary>Stops at gems the player has: what's under those is already paid for. Each owned gem is only counted once.</summary>
		static void Branch(VisualElement tree, GemDef def, int depth, Dictionary<string, int> spare, string[] way)
		{
			bool top = depth == 0;
			bool have = !top && spare.TryGetValue(def.Id, out int n) && n > 0;
			if (have) spare[def.Id]--;
			VisualElement row = Ui.Box("tree__row");
			for (int i = 0; i < depth; i++) row.Add(Ui.Box("tree__arm"));
			string say = have ? "You have one" : top && spare.TryGetValue(def.Id, out int own) && own > 0 ? $"You have {own}" : way.Length > 0 ? $"Fuse {way.Length} gems" : def.Source == GemSource.Trophy ? "A zone trophy" : "From the daily gem or a pick";
			row.Put(new GemWell("well--sm").Show(def).Missing(!have && !top), Ui.Box("row__text", Ui.Text(def.Name, "row__name"), Ui.Text(say, "row__sub")), have ? Ui.Icon("check") : null);
			tree.Add(row);
			if (have || depth >= 6) return;
			foreach (string id in way) if (GemLibrary.TryGet(id, out GemDef part)) Branch(tree, part, depth + 1, spare, Easiest(part, spare));
		}

		/// <summary>The recipe the player is nearest to having; the usual one if there's nothing in it.</summary>
		static string[] Easiest(GemDef def, Dictionary<string, int> spare) => Recipes.Ways(def).OrderBy(way => Recipes.Lacking(way, spare).Count).FirstOrDefault() ?? Array.Empty<string>();

		#endregion Tree
	}
}
