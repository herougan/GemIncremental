using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine.UIElements;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>The forges that are open, with what each has for the player right now, and the one that opens next.</summary>
	public class ForgesSheet : Sheet
	{
		protected override string Title => "Forges";
		public override string Tab => "forges";
		public override SheetSize Size => SheetSize.Fit;

		public static Sheet For(ForgeId id) => id switch
		{
			ForgeId.Runeforge when Game.Runeforge != null => new RuneforgeSheet(),
			ForgeId.Research when Game.Research != null => new ResearchSheet(),
			ForgeId.GemCutter when Game.GemCutter != null => new CutterSheet(),
			ForgeId.Works when Game.Works != null => new WorksSheet(),
			ForgeId.Champion when Game.Champion != null => new ChampionSheet(),
			ForgeId.StarChart when Game.StarChart != null => new StarChartSheet(),
			ForgeId.Crucible when Game.Crucible != null => new CrucibleSheet(),
			ForgeId.Dawn when Game.Dawn != null => new DawnSheet(),
			_ => new ForgeSheet(id),
		};

		public static bool AreLit => (Game.Run?.BestRound ?? 0) >= 1 && Game.Forges.Values.Any(f => f.IsOpen);
		static IEnumerable<IForge> Open => Game.Forges.Values.Where(f => f.IsOpen).OrderBy(f => f.OpensAt).ThenBy(f => f.Id);
		/// <summary>The one to look forward to; null once all are open.</summary>
		public static IForge Next => Game.Forges.Values.Where(f => !f.IsOpen).OrderBy(f => f.OpensAt).FirstOrDefault();

		static ForgeId last = ForgeId.Foundry;
		/// <summary>Where the forges begin: on a computer all of them are a click apart, so it's the one seen last.</summary>
		public static Sheet Start() => Owner != null && Owner.Desk && Game.Forges.TryGetValue(last, out IForge forge) && forge.IsOpen ? For(last) : new ForgesSheet();

		/// <summary>All open ones in a row, the open one lit, a dot on each that's worth a visit.</summary>
		public static VisualElement Row(ForgeId open, List<Action> dots)
		{
			last = open;
			dots.Clear();
			VisualElement row = Ui.Box("strip");
			foreach (IForge forge in Open)
			{
				VisualElement dot = Ui.Box("strip__dot");
				row.Add(Ui.Tap(forge.Id == open ? "strip__item strip__item--on" : "strip__item", () => { if (forge.Id != open) Owner.Open(For(forge.Id)); }, Ui.Icon(Look.Icon(forge.Id), "icon--lg"), dot)
					.Tip(() => (forge.Name, Line(forge, InReach(forge)))));
				void Tell() => dot.Show(HasWork(forge));
				Tell();
				dots.Add(Tell);
			}
			if (Next is IForge next) row.Add(Ui.Tap("strip__item strip__item--later", () => Owner.Toast("lock", $"{next.Name} opens at {ForgeSheet.Stage(next.OpensAt)}", true), Ui.Icon("lock"))
				.Tip(() => (next.Name, $"{next.Tagline}. Opens at {ForgeSheet.Stage(next.OpensAt)}.")));
			return row;
		}

		// One level is all that's asked, so no working out how many would go. The lab is the exception: it also has to have a place left.
		static bool Buyable(IForge forge, ForgeNode node) => !node.IsMaxed && forge.IsUnlocked(node)
			&& (forge is IResearchLab ? forge.Affordable(node) > 0 : Game.Wallet != null && Game.Wallet.CanAfford(node.Currency, forge.Cost(node)));
		static int InReach(IForge forge) => forge.Nodes.Count(n => Buyable(forge, n));

		/// <summary>Worth a visit: something can be bought, and for research, there's a free place to put it.</summary>
		public static bool HasWork(IForge forge) => forge.IsOpen && (forge is IResearchLab lab ? lab.Running.Count < lab.QueueSlots && InReach(forge) > 0 : InReach(forge) > 0 || Unfitted(forge) != null || Waits(forge) != null);

		/// <summary>What a late forge asks for before anything can be bought in it.</summary>
		static string Waits(IForge forge) => forge switch
		{
			IChampion { Gem: null } => "Name your champion",
			IStarChart chart when chart.Followed.Count < chart.Signs => "Follow a constellation",
			IDawn { CanRise: true } dawn => $"A dawn would bring {Fmt.Num(Math.Floor(dawn.Brings))} light",
			_ => null,
		};

		/// <summary>A machine still waiting for its first part.</summary>
		static Machine Unfitted(IForge forge) => (forge as IWorks)?.Machines.FirstOrDefault(m => m.IsOpen && m.Fitted == null);

		protected override void Fill()
		{
			if (!Game.Forges.Values.Any(f => f.IsOpen)) { Add(Ui.Empty("forge", "The forges are cold. Clear a round to light them.")); return; }
			tiles.Clear();
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (IForge forge in Open)
			{
				Label sub = Ui.Text("", "tile__sub"), badge = Ui.Text("", "badge");
				grid.Add(Ui.Tap("tile", () => Owner.Open(For(forge.Id)), Ui.Block(Look.Icon(forge.Id)), Ui.Text(forge.Name, "tile__name"), sub, badge));
				void Tell()
				{
					int n = InReach(forge);
					sub.Say(Line(forge, n));
					badge.Show(HasWork(forge));
					badge.Say(n > 99 ? "99" : Math.Max(1, n).ToString());
				}
				Tell();
				tiles.Add(Tell);
			}
			if (Next is IForge next) Add(Ui.Row(Ui.Block(Look.Icon(next.Id)), next.Name, $"{next.Tagline}. Opens at {ForgeSheet.Stage(next.OpensAt)}.", Ui.Icon("lock"), null, "row--asleep"));
		}

		// Every price of every forge, so once a second and not with every coin. The lab's line has a clock in it too.
		readonly List<Action> tiles = new();
		public override void Second() { foreach (Action tell in tiles) tell(); }

		static string Line(IForge forge, int inReach)
		{
			if (forge is IResearchLab lab)
			{
				if (lab.Running.Count == 0) return "Nothing under way";
				if (lab.Running.Count < lab.QueueSlots) return "Room for another project";
				return "Next one done in " + Fmt.Time(lab.TimeLeft(lab.Running[0]));
			}
			if (Unfitted(forge) is Machine bare) return $"{bare.Name} needs a part";
			if (Waits(forge) is string asks) return asks;
			if (inReach > 0) return $"{Fmt.Count(inReach, "upgrade", "upgrades")} in reach";
			// Nothing affordable: name the price to save for, so the visit still tells something.
			ForgeNode next = forge.Nodes.Where(n => !n.IsMaxed && forge.IsUnlocked(n)).OrderBy(n => (double)MathsLib.Log10(forge.Cost(n))).FirstOrDefault();
			return next == null ? forge.Tagline : $"{next.Name}: {Fmt.Num(forge.Cost(next))} {Look.Name(next.Currency, forge.Cost(next) == 1)}";
		}
	}

	/// <summary>Any forge: its nodes, how many levels at a time, and what opens later.</summary>
	public class ForgeSheet : Sheet
	{
		protected static int step;
		static readonly int[] Steps = { 1, 10, 0 };
		readonly ForgeId id;

		public ForgeSheet(ForgeId id) { this.id = id; }

		protected IForge Forge => Game.Forges.TryGetValue(id, out IForge forge) ? forge : null;
		protected override string Title => Forge?.Name ?? "Forge";
		public override string Tab => "forges";
		// On a computer the others are in the row above.
		protected override Func<Sheet> Back => Owner.Desk ? null : () => new ForgesSheet();
		public override bool Stays => Back == null;
		protected override VisualElement Strip() => Game.Forges.Values.Count(f => f.IsOpen) > 0 ? ForgesSheet.Row(id, dots) : null;
		readonly List<Action> dots = new();
		public override void Second() { if (Owner.Desk) foreach (Action dot in dots) dot(); }

		int shown;
		/// <summary>Rows update in place; only when another node opens does the list change.</summary>
		protected bool Grew() => Forge != null && shown != Forge.Nodes.Count(Forge.IsUnlocked);

		protected override void Fill()
		{
			if (Forge == null || !Forge.IsOpen) { Missing(); return; }
			if (id == ForgeId.Architect) Slots();
			Tools.Add(Ui.Seg(new[] { "x1", "x10", "Max" }, step, i => { step = i; Refresh(Dirty.Money); }));
			if (!string.IsNullOrEmpty(Forge.Tagline)) Add(Ui.Text(Forge.Tagline + ".", "row__sub mb8"));
			Nodes(Forge.Nodes);
		}

		protected void Missing() => Add(Ui.Empty("forge", Forge == null || Forge.OpensAt == 0 ? "This forge isn't open yet." : $"{Forge.Name} opens at {Stage(Forge.OpensAt)}.", "Forges", () => Owner.Open(new ForgesSheet())));

		protected void Nodes(IEnumerable<ForgeNode> nodes)
		{
			IForge forge = Forge;
			shown = forge.Nodes.Count(forge.IsUnlocked);
			List<ForgeNode> later = new();
			foreach (ForgeNode node in nodes)
			{
				if (!forge.IsUnlocked(node)) { later.Add(node); continue; }
				NodeRow row = Add(new NodeRow(forge, node, () => Steps[step]));
				Keep(row.Update);
			}
			if (later.Count > 0)
			{
				ForgeNode next = later.OrderBy(n => n.UnlockRound).First();
				string more = later.Count > 1 ? $"{later.Count - 1} more open after that" : "";
				Add(Ui.Row(Ui.Icon("lock"), $"{next.Name} opens at {Stage(next.UnlockRound)}", more, null, null, "row--asleep"));
			}
			Keep(() => { if (Grew()) Body.schedule.Execute(() => { if (Root.panel != null && Grew()) Rebuild(); }); });
		}

		/// <summary>A round as the player knows it: zone name and stage-round.</summary>
		public static string Stage(int round)
		{
			string place = $"{round / Balance.RoundsPerStage % Balance.StagesPerZone + 1}-{round % Balance.RoundsPerStage + 1}";
			return ZoneLibrary.All.Count == 0 ? $"round {round + 1}" : $"{ZoneLibrary.ForRound(round).Name} {place}";
		}

		/// <summary>The number the whole game turns on gets a rail of its own.</summary>
		void Slots()
		{
			if (Game.Inventory == null) return;
			Label count = Ui.Text("", "soft");
			ForgeNode node = Forge.Nodes.FirstOrDefault(n => n.Id.Contains("slot"));
			int most = node != null && node.MaxLevel > 0 ? Math.Min(30, Game.Inventory.BoardSlots - node.Level + node.MaxLevel) : 20;
			BeadRail rail = new BeadRail(most);
			Tools.Add(Ui.Box("box", Ui.Box("line", Ui.Icon("slot"), Ui.Text("Board slots", "h3 ml8"), Ui.Box("push"), count), rail));
			Keep(() =>
			{
				rail.Set(Game.Inventory.BoardSlots, 0);
				count.Say($"{Game.Inventory.BoardSlots} of {most}");
			});
		}
	}

	/// <summary>Mastery of one gem type: a bench with the chosen one, the types to choose from, then the general nodes.</summary>
	public class CutterSheet : ForgeSheet
	{
		static readonly ElementType[] Elements = { ElementType.None, ElementType.Fire, ElementType.Ice, ElementType.Nature, ElementType.Electric, ElementType.Dark, ElementType.Light, ElementType.Earth, ElementType.Water, ElementType.Metal, ElementType.Poison, ElementType.Gold };
		string chosen;
		int element;

		public CutterSheet(string gemId = null) : base(ForgeId.GemCutter) { chosen = gemId; }

		protected override Dirty Rebuilds => Dirty.Gems;

		protected override void Fill()
		{
			IGemCutter cutter = Game.GemCutter;
			if (cutter == null || !cutter.IsOpen) { Missing(); return; }
			IReadOnlyList<ForgeNode> types = cutter.Find(null, Elements[element]);
			chosen ??= types.FirstOrDefault()?.Id;
			if (chosen != null && GemLibrary.TryGet(chosen, out GemDef def)) Add(Bench(cutter, def));
			Add(Ui.Section("Gem types you've found"));
			Add(Ui.Box("strip mb8", Elements.Select((e, i) => (VisualElement)Ui.Tap(i == element ? "strip__item strip__item--on" : "strip__item", () => { element = i; Rebuild(); }, Ui.Icon(i == 0 ? "gem" : Look.Icon(e))).Tip(() => (i == 0 ? "All" : e.ToString(), ""))).ToArray()));
			if (types.Count == 0) Add(Ui.Text("None of these yet.", "row__sub mb8"));
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (ForgeNode node in types)
			{
				if (!GemLibrary.TryGet(node.Id, out GemDef type)) continue;
				Label level = Ui.Text("", "small soft");
				grid.Add(Ui.Tap("cell", () => { chosen = type.Id; Rebuild(); Body.scrollOffset = default; }, new GemWell(type.Id == chosen ? "well--sel" : "").Show(type), Ui.Text(type.Name, "cell__name"), level));
				Keep(() => level.Say(node.Level > 0 ? $"Mastery {node.Level}" : "New"));
			}
			List<ForgeNode> general = cutter.Nodes.Where(n => !GemLibrary.TryGet(n.Id, out _)).ToList();
			if (general.Count == 0) return;
			Add(Ui.Section("For every type"));
			Nodes(general);
		}

		VisualElement Bench(IGemCutter cutter, GemDef def)
		{
			ForgeNode node = cutter.MasteryOf(def.Id);
			if (node == null) return Ui.Box("box");
			Label title = Ui.Text("", "row__name"), now = Ui.Text("", "row__sub"), next = Ui.Text("", "row__next");
			CostButton cut = null;
			cut = new CostButton(() => { if (!cutter.Buy(node)) Owner.Refuse("That didn't go through. Nothing was spent."); });
			VisualElement marks = Ui.Box("mt8");
			IReadOnlyList<string> texts = cutter.Marks(def.Id);
			Label[] lines = texts.Select(t => Ui.Text(t, "row__sub")).ToArray();
			VisualElement[] ticks = texts.Select(t => Ui.Box("bead")).ToArray();
			for (int i = 0; i < lines.Length; i++) marks.Add(Ui.Box("line mt4", ticks[i], lines[i].With("ml8")));
			Button pin = null;
			pin = Ui.Btn("", "btn--quiet", () => { cutter.Pin(def.Id, !cutter.IsPinned(def.Id)); pin.text = cutter.IsPinned(def.Id) ? "Unpin" : "Pin"; });
			pin.text = cutter.IsPinned(def.Id) ? "Unpin" : "Pin";
			Keep(() =>
			{
				title.Say($"{def.Name} mastery {node.Level}");
				now.Show(node.Level > 0);
				if (node.Level > 0) now.Say("Now " + node.EffectAt(node.Level));
				next.Show(!node.IsMaxed);
				if (node.IsMaxed) cut.ShowDone("Full", "Nothing left to cut on this one.");
				else
				{
					next.Say("Next " + node.EffectAt(node.Level + 1));
					cut.Show("Cut", node.Currency, cutter.Cost(node));
				}
				int rank = cutter.Rank(def.Id);
				for (int i = 0; i < ticks.Length; i++)
				{
					ticks[i].EnableInClassList("bead--done", i < rank);
					ticks[i].EnableInClassList("bead--now", i == rank);
					lines[i].EnableInClassList("strong", i < rank);
				}
			});
			return Ui.Box("box", Ui.Box("line", new GemWell("well--lg").Show(def), Ui.Box("row__text", title, now, next)), marks, Ui.Box("line mt8", pin, Ui.Box("push"), cut));
		}
	}

	/// <summary>Projects in real time: what's under way, then what can be started.</summary>
	public class ResearchSheet : ForgeSheet
	{
		readonly List<Action> clocks = new();
		int running;

		public ResearchSheet() : base(ForgeId.Research) { }

		static IResearchLab Lab => Game.Research;
		protected override string Note => Lab == null ? null : $"{Lab.Running.Count} of {Lab.QueueSlots} lined up";
		protected override Dirty Rebuilds => Dirty.Forges;

		protected override void Fill()
		{
			clocks.Clear();
			if (Lab == null || !Lab.IsOpen) { Missing(); return; }
			running = Lab.Running.Count;
			foreach (ResearchProject project in Lab.Running) Add(Under(project));
			for (int i = running; i < Lab.QueueSlots; i++) Add(Ui.Row(Ui.Block("forge_research"), i < Lab.Desks ? "A desk is free" : "Room to line one up", "Start a project below", null, null, "row--asleep"));

			Add(Ui.Section("Projects"));
			HashSet<string> busy = new(Lab.Running.Select(p => p.Node.Id));
			List<ForgeNode> later = new();
			foreach (ForgeNode node in Lab.Nodes)
			{
				if (!Lab.IsUnlocked(node)) { later.Add(node); continue; }
				Label about = Ui.Text(node.Description, "row__sub"), level = Ui.Text("", "level"), now = Ui.Text("", "row__sub"), next = Ui.Text("", "row__next");
				CostButton start = null;
				start = new CostButton(() => { if (Lab.Start(node)) Owner.Toast("forge_research", $"{node.Name} started"); else Owner.Refuse("It can't be started now"); });
				Add(Ui.Box("row", Ui.Block(UiNodes.Icon(node, ForgeId.Research)), Ui.Box("row__text", Ui.Box("line", Ui.Text(node.Name, "row__name"), level), about, now, next), start));
				Keep(() =>
				{
					about.Show(node.Level == 0);
					level.Say(Fmt.Time(Lab.Duration(node)));
					now.Show(node.Level > 0);
					if (node.Level > 0) now.Say("Now " + node.EffectAt(node.Level));
					next.Show(!node.IsMaxed);
					if (node.IsMaxed) { start.ShowDone("Done", "There's nothing more to learn here."); return; }
					next.Say("Next " + node.EffectAt(node.Level + 1));
					start.Show("Start", node.Currency, Lab.Cost(node), Lab.Running.Count >= Lab.QueueSlots ? "Every place is taken. One frees up when a project is done" : null);
				});
			}
			if (later.Count > 0) Add(Ui.Row(Ui.Icon("lock"), $"{later.OrderBy(n => n.UnlockRound).First().Name} opens at {Stage(later.Min(n => n.UnlockRound))}", later.Count > 1 ? $"{later.Count - 1} more open after that" : "", null, null, "row--asleep"));
		}

		VisualElement Under(ResearchProject project)
		{
			Label left = Ui.Text("", "row__sub");
			VisualElement meter = Ui.Meter(0, true);
			void Tell()
			{
				bool waiting = project.StartedUtc > Clock.UtcNow;
				double all = (project.DoneUtc - project.StartedUtc).TotalSeconds;
				left.Say(waiting ? $"Starts in {Fmt.Time(project.StartedUtc - Clock.UtcNow)}" : $"Ready in {Fmt.Time(Lab.TimeLeft(project))}");
				Ui.SetMeter(meter[0], waiting || all <= 0 ? 0 : (Clock.UtcNow - project.StartedUtc).TotalSeconds / all);
			}
			Tell();
			clocks.Add(Tell);
			return Ui.Box("box", Ui.Box("line", Ui.Block(UiNodes.Icon(project.Node, ForgeId.Research)), Ui.Box("row__text", Ui.Text(project.Node.Name, "row__name"), left)), Ui.Box("mt8", meter));
		}

		public override void Second()
		{
			base.Second();
			if (Lab != null && Lab.Running.Count != running) { Rebuild(); return; }
			foreach (Action clock in clocks) clock();
		}
	}

	/// <summary>The machine hall: every machine with how far round it is, and under it what makes it better.</summary>
	public class WorksSheet : ForgeSheet
	{
		// Which machine is opened up. It stays that way until the game is closed, like the step.
		static MachineId open;
		readonly List<Action> dials = new();
		int standing;

		public WorksSheet() : base(ForgeId.Works) { }

		static IWorks Hall => Game.Works;
		static int Standing => Hall.Machines.Count(m => m.IsOpen);
		/// <summary>With more machines than this they're picked from a grid, or the one that's open would be lost in a long list.</summary>
		const int Listed = 4;

		/// <summary>The hall with this machine opened up.</summary>
		public static Sheet At(MachineId machine) { open = machine; return ForgesSheet.For(ForgeId.Works); }

		protected override void Fill()
		{
			dials.Clear();
			if (Hall == null || !Hall.IsOpen) { Missing(); return; }
			standing = Standing;
			if (standing == 0) { Add(Ui.Empty("forge_works", $"An empty hall, for now. The first machine arrives at {Stage(Hall.Machines[0].UnlockRound)}.")); return; }
			if (!Hall.Machines.First(m => m.Id == open).IsOpen) open = Hall.Machines[0].Id;
			Tools.Add(Ui.Seg(new[] { "x1", "x10", "Max" }, step, i => { step = i; Refresh(Dirty.Money); }));
			Purse();
			if (standing > Listed) Add(Ui.Box("hall", Hall.Machines.Where(m => m.IsOpen).Select(Choice).ToArray()));
			foreach (Machine machine in Hall.Machines)
			{
				if (!machine.IsOpen || (standing > Listed && machine.Id != open)) continue;
				Add(Face(machine));
				if (machine.Id != open) continue;
				Parts(machine);
				Nodes(Hall.Nodes.Where(n => Works.MachineOf(n) == machine.Id));
			}
			Machine next = Hall.Machines.FirstOrDefault(m => !m.IsOpen);
			if (next != null) Add(Ui.Row(Ui.Icon("lock"), $"{next.Name} arrives at {Stage(next.UnlockRound)}", "Counts " + next.Counts, null, null, "row--asleep"));
		}

		/// <summary>What the machines have made. The bar at the top of the screen has no room for it.</summary>
		void Purse()
		{
			VisualElement line = Ui.Box("flow mb8");
			foreach (Machine machine in Hall.Machines)
			{
				if (machine.Product is not CurrencyKind kind || !machine.IsOpen) continue;
				Label have = Ui.Text("", "strong ml8");
				line.Add(Ui.Box("line mt4", Ui.Icon(Look.Icon(kind)), have, Ui.Box("ml8")));
				Keep(() => have.Say(Fmt.Num(Game.Wallet?.Get(kind) ?? 0)));
			}
			if (line.childCount > 0) Add(line);
		}

		/// <summary>A machine in the grid: its picture, how often it has gone round and how far round it is.</summary>
		VisualElement Choice(Machine machine)
		{
			Label loops = Ui.Text("", "part__value part__value--fill");
			VisualElement meter = Ui.Meter(0, true), bare = Ui.Box("strip__dot");
			void Tell()
			{
				loops.Say(machine.Loops > 0 ? "x" + Fmt.Num(machine.Loops) : "New");
				Ui.SetMeter(meter[0], machine.PerMinute > machine.Size() * 60 ? 1 : machine.Fraction);
				bare.Show(machine.Fitted == null);
			}
			Tell();
			dials.Add(Tell);
			Keep(Tell);
			return Ui.Box("hall__slot", Ui.Tap(machine.Id == open ? "hall__machine hall__machine--on" : "hall__machine", () => { if (open == machine.Id) return; open = machine.Id; Rebuild(); },
				Ui.Box("line", Ui.Icon(machine.Icon), loops), Ui.Box("mt4", meter), bare).Tip(() => (machine.Name, "Counts " + machine.Counts + ".")));
		}

		VisualElement Face(Machine machine)
		{
			Label count = Ui.Text("", "row__sub"), brings = Ui.Text("", "row__next"), loops = Ui.Text("", "level");
			VisualElement meter = Ui.Meter(0, true);
			void Tell()
			{
				double size = machine.Size();
				// A machine that goes round many times a second would only flicker: say how fast instead.
				bool racing = machine.PerMinute > size * 60;
				count.Say(racing ? $"{Fmt.Num(machine.PerMinute / size / 60)} times a second" : $"{Fmt.Num(Math.Floor(machine.Progress))} of {Fmt.Num(Math.Ceiling(size))} {machine.Counts}");
				Ui.SetMeter(meter[0], racing ? 1 : machine.Fraction);
				loops.Say(machine.Loops > 0 ? $"{Fmt.Num(machine.Loops)} {(machine.Loops == 1 ? "loop" : "loops")}" : "New");
				if (machine.Id == MachineId.Dial && Hall is Works hall)
					count.Say(count.text + (hall.Moonlight >= 1 ? $", x{1 + Balance.DialPlaying:0} while you play for the next {Fmt.Num(Math.Floor(hall.Moonlight))}" : ", at its own pace until it has rested"));
				if (machine.Id == MachineId.Box && Hall is Works box) count.Say(count.text + $", {Fmt.Count(box.CleanRun, "clean round", "clean rounds")} in a row");
				brings.Say(Brings(machine));
			}
			Tell();
			dials.Add(Tell);
			Keep(Tell);
			VisualElement text = Ui.Box("row__text", Ui.Box("line", Ui.Text(machine.Name, "row__name"), loops), machine.Id == open ? Ui.Text(machine.Description, "row__sub") : null, count, brings);
			return Ui.Tap(machine.Id == open ? "box row--sel" : "box", () => { if (open == machine.Id) return; open = machine.Id; Rebuild(); },
				Ui.Box("line", Ui.Block(machine.Icon, machine.Id == open), text), Ui.Box("mt8", meter));
		}

		/// <summary>The three parts it takes, one at a time, each with what it would do for this player just now.</summary>
		void Parts(Machine machine)
		{
			Add(Ui.Section("Choose a part", machine.Fitted == null ? "Free" : "Swapping empties the machine"));
			foreach (Fitting fitting in Fittings.For(machine.Id))
			{
				Label worth = Ui.Text("", "level");
				void Tell()
				{
					double times = Hall.Worth(fitting);
					worth.Say(machine.Id == MachineId.Bell && Hall is Works hall ? $"{Fmt.Num(hall.TurnsFor(fitting.Rings))} more a ring" : fitting.Does != null ? "" : double.IsNaN(times) ? "Not seen yet" : $"x{times:0.00} now");
				}
				Tell();
				dials.Add(Tell);
				bool on = machine.Fitted == fitting;
				VisualElement text = Ui.Box("row__text", Ui.Box("line", Ui.Text(fitting.Name, "row__name"), worth), Ui.Text(fitting.Description, "row__sub"), fitting.Does == null ? null : Ui.Text(fitting.Does, "row__next"));
				Add(Ui.Tap(on ? "row row--sel" : "row", () =>
				{
					if (on || !Hall.Fit(fitting)) return;
					Owner.Toast(machine.Icon, $"{fitting.Name} fitted");
					Rebuild();
				}, Ui.Icon(on ? "check" : machine.Icon), text));
			}
			Add(Ui.Section("Upgrades"));
		}

		static string Brings(Machine machine)
		{
			if (machine.Product is CurrencyKind kind) { ddouble yield = machine.Yield(); return $"Each loop: {Fmt.Num(yield)} {Look.Name(kind, yield == 1)}"; }
			if (machine.Id == MachineId.Dial && Hall is Works hall) return $"Each loop: +{Fmt.Percent(hall.MoonGift)} attack, for good. Now x{Fmt.Num(hall.MoonPower)}";
			if (Hall is Works late)
			{
				if (machine.Id == MachineId.Bell) return $"Each ring: {late[late.Rung].Name} goes round {Fmt.Num(late.RingTurns)} more";
				if (machine.Id == MachineId.Box) return $"All machines make {Fmt.Percent(late.BoxGift)} more. {Fmt.Percent(late.BoxNext)} at {Fmt.Num(Math.Pow(2, Math.Floor(Math.Log(1 + machine.Loops, 2)) + 1) - 1)} loops";
				if (machine.Id == MachineId.Loom) return machine.Fitted?.Id == "loom_dust" ? $"Each loop: {Rewards.DustRounds(Balance.LoomDust).Text}" : $"Each loop: {Rewards.FittingGem().Text.Replace("A tier", "a tier")}";
			}
			return Hall.Machines[(int)MachineId.Press].IsOpen ? "Each loop drives the Crystal Press" : $"The Crystal Press will run on its loops, from {Stage(Balance.PressRound)}";
		}

		public override void Second()
		{
			base.Second();
			if (Hall == null) return;
			if (Standing != standing) { Rebuild(); return; }
			foreach (Action dial in dials) dial();
		}
	}

	/// <summary>Runes: forge one, look one over, reroll, melt, and set it in a gem. Opened from a gem, it's about that gem.</summary>
	public class RuneforgeSheet : ForgeSheet
	{
		int view;
		string chosen;
		bool melting;
		readonly GemInstance gem;

		public RuneforgeSheet(GemInstance gem = null, Rune rune = null) : base(ForgeId.Runeforge)
		{
			this.gem = gem;
			chosen = rune?.Uid;
		}

		static IRuneforge Smith => Game.Runeforge;
		protected override string Title => gem == null ? base.Title : "Runes for " + gem.Def.Name;
		protected override string Note => Smith == null ? null : $"{Smith.Runes.Count} of {Smith.RuneCapacity} runes";
		protected override Func<Sheet> Back => gem == null ? base.Back : () => new GemSheet(gem);
		protected override Dirty Rebuilds => Dirty.Forges | Dirty.Gems;

		public static VisualElement Face(Rune rune) => Ui.Box("line", Ui.Block("rune"), Ui.Box("ml8", Ui.Text(string.IsNullOrEmpty(rune.Name) ? Look.Rarity(rune.Rarity) + " rune" : rune.Name, "row__name"), Ui.Box("line pips--lg", Ui.Pips(rune.Rarity + 1, 5), Ui.Text(Look.Rarity(rune.Rarity), "small soft ml8"))));

		protected override void Fill()
		{
			if (Smith == null || !Smith.IsOpen) { Missing(); return; }
			if (gem == null) Tools.Add(Ui.Seg(new[] { "Runes", "Upgrades" }, view, i => { view = i; Rebuild(); }));
			if (view == 1) { Nodes(Smith.Nodes); return; }

			CostButton craft = null;
			craft = new CostButton(() =>
			{
				Rune made = Smith.Craft();
				if (made == null) { Owner.Refuse("That didn't go through. Nothing was spent."); return; }
				chosen = made.Uid;
				Rebuild();
			});
			Keep(() => craft.Show("Forge", CurrencyKind.Dust, Smith.CraftCost, Smith.Runes.Count >= Smith.RuneCapacity ? "The rack is full. Melt a rune first" : null));
			Add(Ui.Box("box", Ui.Box("line", Ui.Block("forge_runeforge", true), Ui.Box("row__text", Ui.Text("Forge a rune", "row__name"), Ui.Text("Random bonuses for one gem. Rarer runes carry more.", "row__sub")), craft)));

			if (Smith.Runes.Count == 0) { Add(Ui.Empty("rune", "No runes yet. Forge one, then set it in a gem.")); return; }
			Add(Ui.Section("Your runes", "Best first"));
			foreach (Rune rune in Smith.Runes.OrderByDescending(r => gem != null && Smith.WornBy(r) == gem).ThenByDescending(r => r.Rarity).ThenByDescending(r => r.Power))
			{
				GemInstance wearer = Smith.WornBy(rune);
				if (rune.Uid == chosen) Add(Open(rune, wearer));
				else Add(Ui.Tap("row", () => { chosen = rune.Uid; melting = false; Rebuild(); }, Face(rune), Ui.Text(rune.Affixes.Count > 0 ? rune.Affixes[0].Text : "", "row__sub grow ml8"), wearer == null ? null : new GemWell("well--sm").Show(wearer, false)));
			}
		}

		VisualElement Open(Rune rune, GemInstance wearer)
		{
			VisualElement box = Ui.Box("box row--sel", Face(rune));
			foreach (RuneAffix affix in rune.Affixes) box.Add(Ui.Text(affix.Text, "wrap mt4"));
			box.Add(Ui.Text(wearer == null ? "Not worn" : $"Worn by {wearer.Def.Name}, level {wearer.Level}", "small soft mt8"));

			CostButton reroll = null;
			reroll = new CostButton(() => { if (Smith.Reroll(rune)) Rebuild(); else Owner.Refuse("That didn't go through. Nothing was spent."); }, "ml8", true);
			Keep(() => reroll.Show("Reroll", CurrencyKind.Dust, Smith.RerollCost(rune)));
			VisualElement row = Ui.Box("line mt8");
			if (melting)
			{
				row.Put(Ui.Text($"{Fmt.Num(Smith.MeltValue(rune))} dust. Gone for good.", "small wrap grow"), Ui.Btn("Keep", "ml8", () => { melting = false; Rebuild(); }), Ui.Btn("Melt", "btn--stop ml8", () =>
				{
					melting = false;
					if (Smith.Melt(rune)) { chosen = null; Owner.Toast("dust", "Melted"); Rebuild(); }
					else Owner.Refuse("It can't be melted now");
				}));
				return box.Put(row);
			}
			row.Add(Ui.Btn("Melt", "btn--quiet", () =>
			{
				if (rune.Locked) { Owner.Refuse("It's locked. Unlock it first"); return; }
				melting = true;
				Rebuild();
			}));
			row.Add(Ui.IconBtn(rune.Locked ? "lock" : "unlock", "btn--quiet", () => { rune.Locked = !rune.Locked; Rebuild(); }));
			row.Add(Ui.Box("push"));
			if (wearer != null) row.Add(Ui.Btn("Take out", "", () => { if (Smith.Unsocket(wearer, rune)) Rebuild(); else Owner.Refuse("It can't be taken out now"); }));
			else if (gem != null) row.Add(Ui.Btn("Set", "btn--go", () => { if (Smith.Socket(gem, rune)) Owner.Open(new GemSheet(gem)); else Owner.Refuse("Every socket is filled. Take a rune out first"); }));
			else row.Add(Ui.Btn("Set in a gem", "", () => Owner.Open(new RuneWearerSheet(rune))));
			row.Add(reroll);
			return box.Put(row);
		}
	}

	/// <summary>Which gem gets this rune.</summary>
	public class RuneWearerSheet : Sheet
	{
		readonly Rune rune;
		public RuneWearerSheet(Rune rune) { this.rune = rune; }

		protected override string Title => "Set in which gem?";
		public override string Tab => "forges";
		protected override Func<Sheet> Back => () => new RuneforgeSheet(null, rune);

		protected override void Fill()
		{
			Add(Ui.Box("box", RuneforgeSheet.Face(rune), Ui.Text(string.Join(", ", rune.Affixes.Select(a => a.Text)), "row__sub mt8")));
			List<GemInstance> gems = Game.Inventory == null || Game.Runeforge == null ? new() : Game.Inventory.All.Where(g => g.Runes.Count < Game.Runeforge.SocketsOf(g)).OrderByDescending(g => g.OnBoard).ThenByDescending(g => g.Def.Tier).ThenByDescending(g => g.Level).ToList();
			if (gems.Count == 0) { Add(Ui.Empty("rune", "No gem has an empty socket. Take a rune out of one first.", "Your gems", () => Owner.Open(new GemsSheet()))); return; }
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (GemInstance gem in gems) grid.Add(GemsSheet.Cell(gem, () =>
			{
				if (!Game.Runeforge.Socket(gem, rune)) { Owner.Refuse("It doesn't fit there"); return; }
				Owner.Toast("rune", $"Set in {gem.Def.Name}");
				Owner.Open(new RuneforgeSheet(null, rune));
			}));
		}
	}
}
