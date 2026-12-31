using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>What the four late forges share: their own money in sight, and how many levels at a time.</summary>
	public abstract class LateForgeSheet : ForgeSheet
	{
		protected LateForgeSheet(ForgeId id) : base(id) { }

		protected void Purse(CurrencyKind kind, string from)
		{
			Tools.Add(Ui.Seg(new[] { "x1", "x10", "Max" }, step, i => { step = i; Refresh(Dirty.Money); }));
			Label have = Ui.Text("", "strong ml8");
			Add(Ui.Box("line mb8", Ui.Icon(Look.Icon(kind)), have, Ui.Text(from, "small soft ml8 grow wrap")));
			Keep(() => { var much = Game.Wallet?.Get(kind) ?? 0; have.Say($"{Fmt.Num(much)} {Look.Name(kind, much == 1)}"); });
		}
	}

	/// <summary>The champion, how far it has come, and what its Valor is spent on.</summary>
	public class ChampionSheet : LateForgeSheet
	{
		bool choosing;
		public ChampionSheet(bool choosing = false) : base(ForgeId.Champion) { this.choosing = choosing; }

		static IChampion Hall => Game.Champion;
		protected override Dirty Rebuilds => Dirty.Gems;
		readonly List<Action> clocks = new();

		protected override void Fill()
		{
			clocks.Clear();
			if (Forge == null || Hall == null || !Hall.IsOpen) { Missing(); return; }
			GemInstance gem = Hall.Gem;
			if (gem == null || choosing) { Choose(); return; }
			Label level = Ui.Text("", "level"), learned = Ui.Text("", "row__sub");
			VisualElement meter = Ui.Meter(0, true);
			void Tell()
			{
				level.Say($"Champion level {Hall.Level}");
				learned.Say(gem.OnBoard ? $"Learned {Fmt.Num(Math.Floor(Hall.Learned))} of {Fmt.Num(Hall.NextAt)} from those who fall in its reach" : "It learns nothing in storage. Place it on the board");
				Ui.SetMeter(meter[0], Hall.Learned / Hall.NextAt);
			}
			Tell();
			clocks.Add(Tell);
			Add(Ui.Box("box", Ui.Box("line", new GemWell("well--lg").Show(gem), Ui.Box("row__text", Ui.Box("line", Ui.Text(gem.Def.Name, "row__name"), level), learned,
				Hall.Level > 0 ? Ui.Text($"+{Fmt.Percent(Hall.Level * Balance.ChampionPerLevel)} attack from its level", "row__next") : null)), Ui.Box("mt8", meter),
				Ui.Box("line mt8", Ui.Text("An elite counts for ten, a boss for a hundred.", "small soft grow wrap"), Ui.Btn("Name another", "btn--quiet", () => { choosing = true; Rebuild(); }))));
			Purse(CurrencyKind.Valor, "One with every level");
			Nodes(Hall.Nodes);
			if (Hall.Nodes.Any(n => n.Level > 0)) Add(Ui.Box("line mt8", Ui.Box("push"), Ui.Btn("Take all Valor back", "btn--quiet", () => { Hall.Forget(); Owner.Toast("valor", "All your Valor is back"); Rebuild(); })));
		}

		void Choose()
		{
			Add(Ui.Text("Name a gem your champion. It learns from every enemy that falls in its reach. The levels go with the title: name another whenever you like, or fuse it, and nothing is lost.", "wrap mb8"));
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (GemInstance gem in (Game.Inventory?.All ?? Array.Empty<GemInstance>()).OrderByDescending(g => g.OnBoard).ThenByDescending(g => g.Def.Tier).ThenByDescending(g => g.Level).Take(40))
				grid.Add(GemsSheet.Cell(gem, () =>
				{
					choosing = false;
					if (Hall.Name(gem)) Owner.Toast("forge_champion", $"{gem.Def.Name} is your champion");
					Rebuild();
				}));
			if (Hall.Gem != null) Add(Ui.Box("line mt8", Ui.Box("push"), Ui.Btn("Keep " + Hall.Gem.Def.Name, "", () => { choosing = false; Rebuild(); })));
		}

		public override void Second() { base.Second(); foreach (Action clock in clocks) clock(); }
	}

	/// <summary>The sky: one constellation drawn large, the others in a list, and the chart's own upgrades.</summary>
	public class StarChartSheet : LateForgeSheet
	{
		static ElementType shown = ElementType.None;
		public StarChartSheet() : base(ForgeId.StarChart) { }

		static IStarChart Chart => Game.StarChart;
		protected override Dirty Rebuilds => Dirty.Gems;

		protected override void Fill()
		{
			if (Forge == null || Chart == null || !Chart.IsOpen) { Missing(); return; }
			Constellation big = Chart.Sky.FirstOrDefault(c => c.Element == shown) ?? Chart.Sky.OrderByDescending(c => c.Lit.Count).First();
			Add(Sky(big));
			Add(Ui.Section("Constellations", Chart.Signs == 1 ? "Follow one: it counts double" : $"Follow {Chart.Signs}: they count double"));
			foreach (Constellation it in Chart.Sky)
			{
				bool followed = Chart.Followed.Contains(it.Element);
				Label worth = Ui.Text("", "row__next");
				Keep(() => worth.Say($"+{Fmt.Percent(Chart.Worth(it.Element))} {it.Element.ToString().ToLowerInvariant()} attack"));
				VisualElement text = Ui.Box("row__text", Ui.Text(it.Name, "row__name"), Ui.Text($"{it.Lit.Count} of {it.Gems.Count} stars", "row__sub"), worth);
				Add(Ui.Box(it == big ? "row row--sel" : "row", Ui.Tap("line grow", () => { shown = it.Element; Rebuild(); Body.scrollOffset = default; }, Ui.Block(Look.Icon(it.Element)), text),
					followed ? Ui.Text("Followed", "strong") : Ui.Btn("Follow", "", () => { if (Chart.Follow(it.Element)) { Owner.Toast("forge_starchart", $"You follow {it.Name}"); Rebuild(); } })));
			}
			Add(Ui.Section("The observatory"));
			Tools.Add(Ui.Seg(new[] { "x1", "x10", "Max" }, step, i => { step = i; Refresh(Dirty.Money); }));
			Nodes(Chart.Nodes);
		}

		/// <summary>Every gem of the element in its fixed place, the found ones lit and bigger the higher their tier.</summary>
		static VisualElement Sky(Constellation it)
		{
			VisualElement sky = Ui.Box("sky");
			for (int i = 0; i < it.Gems.Count; i++)
			{
				GemDef gem = it.Gems[i];
				bool lit = it.Lit.Contains(gem.Id);
				// A sunflower's seeds, low tiers in the middle: evenly spread, whatever the number.
				double turn = i * 2.39996, out_ = Math.Sqrt((i + 0.5) / it.Gems.Count) * 44;
				float size = lit ? 5 + gem.Tier * 1.6f : 4;
				VisualElement star = Ui.Box("sky__star");
				star.style.left = Length.Percent((float)(50 + Math.Cos(turn) * out_));
				star.style.top = Length.Percent((float)(50 + Math.Sin(turn) * out_ * 0.86));
				star.style.width = star.style.height = size;
				star.style.marginLeft = star.style.marginTop = -size / 2;
				star.style.backgroundColor = lit ? Look.Tint(it.Element) : Look.Fade(Look.Cream, 0.22f);
				star.Tip(() => (lit ? gem.Name : "Not found yet", $"Tier {gem.Tier}"));
				sky.Add(star);
			}
			sky.Add(Ui.Text(it.Name, "sky__name"));
			return sky;
		}
	}

	/// <summary>What's worth melting, and what the Essence buys.</summary>
	public class CrucibleSheet : LateForgeSheet
	{
		string chosen;
		public CrucibleSheet() : base(ForgeId.Crucible) { }

		static ICrucible Pot => Game.Crucible;
		protected override Dirty Rebuilds => Dirty.Gems;

		protected override void Fill()
		{
			if (Forge == null || Pot == null || !Pot.IsOpen) { Missing(); return; }
			Purse(CurrencyKind.Essence, "From melted gems");
			List<GemInstance> all = (Game.Inventory?.All ?? Array.Empty<GemInstance>()).Where(g => Pot.WhyNotMelt(g) == null).OrderBy(g => g.Def.Tier).ThenBy(g => g.Level).ToList();
			GemInstance gem = all.FirstOrDefault(g => g.Uid == chosen);
			if (gem != null)
			{
				double leaves = Pot.Leaves(gem);
				Add(Ui.Box("box row--sel", Ui.Box("line", new GemWell("well--lg").Show(gem), Ui.Box("row__text", Ui.Text($"{gem.Def.Name}, level {gem.Level}", "row__name"), Ui.Text($"Leaves {Fmt.Num(leaves)} essence. The gem is gone for good.", "row__sub")),
					Ui.Btn("Melt", "btn--stop ml8", () =>
					{
						if (!Pot.Melt(gem)) { Owner.Refuse(Pot.WhyNotMelt(gem) ?? "It can't be melted now"); return; }
						chosen = null;
						Owner.Toast("essence", $"{Fmt.Num(leaves)} essence");
						Rebuild();
					}))));
			}
			Add(Ui.Section("Stored gems", $"Tier {Balance.MeltTier} and up"));
			if (all.Count == 0) Add(Ui.Text($"Nothing to melt. Stored gems of tier {Balance.MeltTier} and up show up here unless they're locked.", "row__sub wrap mb8"));
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (GemInstance one in all.Take(24)) grid.Add(GemsSheet.Cell(one, () => { chosen = one.Uid; Rebuild(); }));
			Add(Ui.Section("What it's for"));
			Nodes(Pot.Nodes);
		}
	}

	/// <summary>The one big decision, put plainly, and what its Light buys.</summary>
	public class DawnSheet : LateForgeSheet
	{
		bool sure;
		public DawnSheet() : base(ForgeId.Dawn) { }

		static IDawn Sky => Game.Dawn;
		protected override Dirty Rebuilds => Dirty.Run;

		protected override void Fill()
		{
			if (Forge == null || Sky == null || !Sky.IsOpen) { Missing(); return; }
			Purse(CurrencyKind.Light, "From every dawn");
			VisualElement box = Ui.Box("box", Ui.Box("line", Ui.Block("forge_dawn", true), Ui.Box("row__text", Ui.Text("Begin again", "row__name"),
				Ui.Text("Back to the very first round. Gold, gem levels and upgrades bought with Gold are left behind. Your gems and everything else come along.", "row__sub wrap"),
				Ui.Text("Rounds you've already won go by in a second each.", "row__sub wrap"))));
			if (!Sky.CanRise) box.Add(Ui.Text($"The next dawn comes at {Stage(Sky.NextAt)}.", "strong mt8"));
			else if (!sure) box.Add(Ui.Box("line mt8", Ui.Text($"Brings {Fmt.Num(Math.Floor(Sky.Brings))} light", "strong grow"), Ui.Btn("Begin again", "btn--go", () => { sure = true; Rebuild(); })));
			else box.Add(Ui.Box("line mt8", Ui.Text("There's no way back from this.", "strong grow wrap"), Ui.Btn("Not yet", "", () => { sure = false; Rebuild(); }), Ui.Btn("Yes, begin again", "btn--stop ml8", () =>
			{
				sure = false;
				if (Sky.Rise()) Owner.Toast("forge_dawn", "A new dawn"); else Owner.Refuse("Not yet");
				Rebuild();
			})));
			Add(box);
			Nodes(Sky.Nodes);
		}
	}
}
