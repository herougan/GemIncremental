using System;
using TowerDefence.Stats;
using UnityEngine.UIElements;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>A gem in its felt well: picture, element, level, and marks for new, placed and locked.</summary>
	public class GemWell : VisualElement
	{
		readonly GemGlyph glyph = new GemGlyph().With("well__gem");
		readonly Icon mark = new Icon();
		readonly Label level = Ui.Text("", "well__level"), fresh = Ui.Text("New", "well__new");
		readonly VisualElement placed = Ui.Box("well__placed"), locked = Ui.Icon("lock", "icon--sm well__lock");

		public GemInstance Gem { get; private set; }

		public GemWell(string classes = "")
		{
			pickingMode = PickingMode.Ignore;
			this.With("well " + classes).Put(glyph, mark, level, placed, locked, fresh);
			Show((GemDef)null);
		}

		public GemWell Show(GemInstance gem, bool marks = true)
		{
			Show(gem?.Def);
			Gem = gem;
			if (gem == null) return this;
			level.Show(Game.Arena == null); // there all are level 1
			level.Say(gem.Level.ToString());
			bool gone = marks && Game.Errands?.IsAway(gem) == true;
			fresh.Say(gone ? "Out" : "New");
			fresh.Show(gone || (marks && gem.IsNew));
			placed.Show(marks && gem.OnBoard);
			locked.Show(marks && gem.Locked);
			return this;
		}

		public GemWell Show(GemDef def, bool silhouette = false)
		{
			Gem = null;
			glyph.Show(def, silhouette);
			mark.Show(def != null && !silhouette);
			if (def != null)
			{
				mark.Of(Look.Icon(def.Element), "well__mark");
				mark.Tint(Look.Tint(def.Element));
			}
			level.Show(false);
			fresh.Show(false);
			placed.Show(false);
			locked.Show(false);
			return this;
		}

		public GemWell Missing(bool missing = true) { EnableInClassList("well--missing", missing); return this; }
	}

	/// <summary>The abacus: done beads at the left, coming ones at the right, the current one part of the way across.</summary>
	public class BeadRail : VisualElement
	{
		readonly VisualElement before = Ui.Box("beads__gap"), after = Ui.Box("beads__gap");
		readonly VisualElement[] beads;
		int now = -1;

		public BeadRail(int total, bool boss = false)
		{
			pickingMode = PickingMode.Ignore;
			this.With(total > 18 ? "beads beads--many" : "beads").Put(Ui.Box("beads__rod"));
			beads = new VisualElement[total];
			for (int i = 0; i < total; i++)
			{
				beads[i] = Ui.Box("bead");
				if (boss && i == total - 1) beads[i].With("bead--boss").Put(Ui.Icon("boss"));
				Add(beads[i]);
			}
			Set(0, 0);
		}

		/// <summary>part is how far the current bead has come, 0 to 1.</summary>
		public void Set(int done, float part)
		{
			done = Math.Clamp(done, 0, beads.Length);
			part = Math.Clamp(part, 0, 1);
			before.style.flexGrow = Math.Max(0.001f, 1 - part);
			after.style.flexGrow = Math.Max(0.001f, part);
			if (done == now) return;
			now = done;
			before.RemoveFromHierarchy();
			after.RemoveFromHierarchy();
			for (int i = 0; i < beads.Length; i++)
			{
				beads[i].EnableInClassList("bead--done", i < done);
				beads[i].EnableInClassList("bead--now", i == done);
			}
			Insert(done + 1, before); // the rod is child 0
			Insert(Math.Min(done + 3, childCount), after);
		}
	}

	/// <summary>A button with its price on it. When it can't be paid it stays readable, and a tap says what's missing.</summary>
	public class CostButton : Button
	{
		readonly Label title = Ui.Text(""), price = Ui.Text("", "btn__sub money");
		readonly Icon icon = new Icon();
		readonly string ready;
		string whyNot;

		/// <summary>second: not the main thing to do here, so it isn't painted as if it were.</summary>
		public CostButton(Action buy, string classes = "", bool second = false)
		{
			ready = second ? "btn--second" : "btn--go";
			Ui.Dress(this, "btn btn--cost " + classes, () =>
			{
				if (whyNot == null) buy();
				else GameUi.Instance?.Refuse(whyNot);
			});
			this.Put(title, Ui.Box("line", icon, price));
		}

		public CostButton Show(string text, CurrencyKind kind, ddouble cost, string otherReason = null)
		{
			whyNot = otherReason ?? Ui.Short(kind, cost);
			title.Say(text);
			icon.Show(true);
			icon.Of(Look.Icon(kind), "icon--sm");
			price.Say(Fmt.Num(cost));
			Paint();
			return this;
		}

		/// <summary>Nothing left to buy.</summary>
		public CostButton ShowDone(string text, string why)
		{
			whyNot = why;
			title.Say(text);
			icon.Show(false);
			price.Say("");
			Paint();
			return this;
		}

		public bool CanBuy => whyNot == null;

		void Paint()
		{
			EnableInClassList(ready, whyNot == null);
			EnableInClassList("btn--off", whyNot != null);
		}
	}

	/// <summary>One upgrade line: now, next, price. Updates in place, so the button under the player's finger stays the same button.</summary>
	public class NodeRow : VisualElement
	{
		readonly IForge forge;
		readonly ForgeNode node;
		readonly Label level = Ui.Text("", "level"), about, now = Ui.Text("", "row__sub"), next = Ui.Text("", "row__next");
		readonly CostButton buy;
		readonly Func<int> step;

		public NodeRow(IForge forge, ForgeNode node, Func<int> step)
		{
			this.forge = forge;
			this.node = node;
			this.step = step;
			buy = new CostButton(Buy);
			about = Ui.Text(node.Description, "row__sub");
			this.With("row").Put(Ui.Block(UiNodes.Icon(node, forge.Id)), Ui.Box("row__text", Ui.Box("line", Ui.Text(node.Name, "row__name"), level), about, now, next), buy);
			Update();
		}

		/// <summary>How many levels the button buys: what was asked for, or as many as can be paid, but at least one so the price of the next is always shown.</summary>
		int Levels()
		{
			int wanted = step();
			int room = node.MaxLevel > 0 ? node.MaxLevel - node.Level : int.MaxValue;
			return Math.Max(1, Math.Min(room, wanted > 0 ? wanted : forge.Affordable(node)));
		}

		void Buy()
		{
			int levels = Levels();
			if (!forge.Buy(node, levels)) GameUi.Instance?.Refuse("That didn't go through. Nothing was spent.");
			Update();
		}

		public void Update()
		{
			level.Say(node.MaxLevel > 0 ? $"{node.Level} of {node.MaxLevel}" : node.Level.ToString());
			// Once bought, what it does is plain from what it gives.
			about.Show(node.Level == 0);
			now.Show(node.Level > 0);
			if (node.Level > 0) now.Say("Now " + node.EffectAt(node.Level));
			next.Show(!node.IsMaxed);
			if (node.IsMaxed)
			{
				buy.ShowDone("Full", $"{node.Name} can't go any higher.");
				return;
			}
			int levels = Levels();
			next.Say("Next " + node.EffectAt(node.Level + levels));
			buy.Show(levels == 1 ? "Buy" : $"Buy {levels}", node.Currency, forge.Cost(node, levels));
		}
	}

	public static class UiNodes
	{
		/// <summary>The node's own icon if there's a picture for it, else the closest by what its id says, else its forge's.</summary>
		public static string Icon(ForgeNode node, ForgeId forge)
		{
			if (UiAssets.Icon(node.Icon) != null) return node.Icon;
			string id = node.Id.ToLowerInvariant();
			string[] words = id.Split('_');
			foreach (ElementType element in Enum.GetValues(typeof(ElementType))) // whole words: "choices" has ice in it
				if (element != ElementType.None && element != ElementType.Gold && Array.IndexOf(words, element.ToString().ToLowerInvariant()) >= 0) return Look.Icon(element);
			foreach ((string part, string icon) in Hints) if (id.Contains(part)) return icon;
			return string.IsNullOrEmpty(node.Icon) ? Look.Icon(forge) : node.Icon;
		}

		static readonly (string, string)[] Hints =
		{
			("crush_", "machine_crushinator"), ("press_", "machine_press"), ("wheel_", "machine_wheel"), ("bench_", "machine_bench"), ("dial_", "machine_dial"), ("orrery_", "machine_orrery"), ("star_", "machine_orrery"), ("bell_", "machine_bell"), ("box_", "machine_box"), ("loom_", "machine_loom"),
			("speed", "attack_speed"), ("crit_d", "crit_damage"), ("crit", "crit"), ("range", "range"), ("attack", "attack"), ("slot", "slot"), ("storage", "storage"), ("rock", "rock"), ("stone", "rock"),
			("core", "core"), ("rune", "rune"), ("gold", "gold"), ("dust", "dust"), ("offline", "offline"), ("mulligan", "gem"), ("fus", "fuse"), ("socket", "rune"),
		};
	}
}
