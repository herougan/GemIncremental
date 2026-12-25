using System;
using System.Collections.Generic;
using System.Linq;

namespace GemTD
{
	public class CurioChoice
	{
		public string Label, Sub;
		/// <summary>Null if it can be chosen now, else why not.</summary>
		public Func<Expedition, string> WhyNot = _ => null;
		/// <summary>Does it, and says what happened.</summary>
		public Func<Expedition, string> Do;
	}

	public class CurioDef
	{
		public string Id, Name, Text, Icon;
		public CurioChoice[] Choices;
	}

	/// <summary>The odd things found between fights. Each is a small bargain, and always has a way past that costs nothing.</summary>
	public static class CurioLibrary
	{
		static CurioChoice Choice(string label, string sub, Func<Expedition, string> act, Func<Expedition, string> whyNot = null) =>
			new() { Label = label, Sub = sub, Do = act, WhyNot = whyNot ?? (_ => null) };

		static Func<Expedition, string> Dust(int amount) => e => Game.Wallet.CanAfford(CurrencyKind.Dust, amount) ? null : "Not enough dust";
		static Func<Expedition, string> Blood(int amount) => e => e.CoreHealth > amount ? null : "The Core wouldn't survive it";

		static string Relic(Expedition e, RelicRarity rarity)
		{
			RelicDef found = e.GiveRandomRelic(rarity);
			if (found != null) return $"{found.Name}. {found.Text}";
			Game.Wallet.Add(CurrencyKind.Dust, 15);
			return "Only dust in here, but 15 of it.";
		}

		static readonly CurioDef[] all =
		{
			new()
			{
				Id = "well", Name = "A Well of Light", Icon = "beacon", Text = "Warm light, a long way down. Something at the bottom is counting.",
				Choices = new[]
				{
					Choice("Let the Core drink", "Mends 6", e => { e.Heal(6); return "The light goes out. The Core hums."; }),
					Choice("Throw in 15 dust", "A common relic", e => { Game.Wallet.TrySpend(CurrencyKind.Dust, 15); return Relic(e, RelicRarity.Common); }, Dust(15)),
				},
			},
			new()
			{
				Id = "mirror", Name = "The Patient Mirror", Icon = "duality", Text = "Your reflection is holding one gem more than you are.",
				Choices = new[]
				{
					Choice("Reach through", "Costs 4 Core. Copies your highest-levelled gem of tier 3 or less", e =>
					{
						GemInstance best = Copyable();
						e.Hurt(4);
						Game.Inventory.Grant(best.DefId, GrantReason.Other, best.Level);
						return $"A second {best.Def.Name}, still cold.";
					}, e => Copyable() == null ? "It shows nothing it can copy" : Blood(4)(e)),
					Choice("Cover it up", "8 dust from the frame", e => { Game.Wallet.Add(CurrencyKind.Dust, 8); return "It sulks."; }),
				},
			},
			new()
			{
				Id = "stump", Name = "The Gambling Stump", Icon = "crit", Text = "Two acorn cups, one relic, and roots that move while you look at them.",
				Choices = new[]
				{
					Choice("Bet 12 dust", "Even odds: a rare relic, or nothing", e =>
					{
						Game.Wallet.TrySpend(CurrencyKind.Dust, 12);
						return e.Dice().Next(2) == 0 ? Relic(e, RelicRarity.Rare) : "The other cup. It's always the other cup.";
					}, Dust(12)),
					Choice("Keep your dust", "Walk on", _ => "The stump looks disappointed."),
				},
			},
			new()
			{
				Id = "box", Name = "A Box That Says No", Icon = "lock", Text = "It is locked from the inside, and it has opinions.",
				Choices = new[]
				{
					Choice("Open it anyway", "A relic with a price", e => Relic(e, RelicRarity.Cursed)),
					Choice("Respect the box", "6 dust, pushed out under the lid", e => { Game.Wallet.Add(CurrencyKind.Dust, 6); return "Thank you, says the box."; }),
				},
			},
			new()
			{
				Id = "kiln", Name = "The Old Kiln", Icon = "forge", Text = "Still hot. Nobody has been here for a hundred years.",
				Choices = new[]
				{
					Choice("Fire one gem", "A random gem on the field becomes one a tier higher", e =>
					{
						List<GemInstance> fit = Fireable();
						GemInstance old = fit[e.Dice().Next(fit.Count)];
						List<GemDef> next = GemLibrary.All.Where(g => g.Tier == old.Def.Tier + 1 && g.Source == GemSource.Fusion).ToList();
						GemInstance made = e.Recast(old, next[e.Dice().Next(next.Count)]);
						return $"The {old.Def.Name} went in. A {made.Def.Name} came out.";
					}, _ => Fireable().Count == 0 ? "Nothing on the field fits in it" : null),
					Choice("Warm them all", "Every gem on the field gains 2 levels", e => { e.Temper(2); return "They glow all the way to the next room."; }, _ => Game.Inventory.OnBoard.Any() ? null : "There's no gem on the field"),
				},
			},
			new()
			{
				Id = "apprentice", Name = "The Lost Apprentice", Icon = "curator", Text = "\"I was sent out for a left-handed chisel. That was in spring.\"",
				Choices = new[]
				{
					Choice("Point the way home", "A gem, better than most you'd find here", e =>
					{
						int tier = Math.Min(e.Act + 2, 5);
						List<GemDef> fit = GemLibrary.All.Where(g => g.Tier == tier && g.Source == GemSource.Fusion).ToList();
						GemInstance gem = e.Find(fit[e.Dice().Next(fit.Count)]);
						return $"\"Take this {gem.Def.Name}. I only drop them.\"";
					}),
					Choice("Go through their bag together", "Two extra picks", e => { e.Picks.Add(2); return "\"Oh! That is where those went.\""; }),
				},
			},
			new()
			{
				Id = "toll", Name = "The Toll Bridge", Icon = "travel", Text = "The troll takes dust, health, or a really good excuse.",
				Choices = new[]
				{
					Choice("Pay with the Core", "Costs 5 Core. A rare relic was left as a deposit", e => { e.Hurt(5); return Relic(e, RelicRarity.Rare); }, Blood(5)),
					Choice("Offer an excuse", "It works, this once", _ => "\"Left-handed chisel, is it? Off you go.\""),
				},
			},
		};

		static GemInstance Copyable() => Game.Inventory.All.Where(g => g.Def.Tier <= 3).OrderByDescending(g => g.Level).ThenByDescending(g => g.Def.Tier).FirstOrDefault();
		static List<GemInstance> Fireable() => Game.Inventory.OnBoard.Where(g => g.Def.Tier <= 4 && !g.Locked).ToList();

		public static IReadOnlyList<CurioDef> All => all;
		public static CurioDef Get(string id) => all.FirstOrDefault(c => c.Id == id) ?? all[0];
	}
}
