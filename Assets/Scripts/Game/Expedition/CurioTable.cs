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
			new()
			{
				Id = "scales", Name = "The Honest Scales", Icon = "thrift", Text = "They weigh what a thing is worth, and give back a little more.",
				Choices = new[]
				{
					Choice("Lay a relic on them", "A random common relic becomes a rare one", e =>
					{
						List<string> fit = Common(e);
						RelicDef old = RelicLibrary.Get(fit[e.Dice().Next(fit.Count)]);
						e.LoseRelic(old.Id);
						return $"{old.Name} goes up, and something else comes down. " + Relic(e, RelicRarity.Rare);
					}, e => Common(e).Count == 0 ? "You have no common relic" : null),
					Choice("Lay nothing on them", "7 dust, for your honesty", e => { Game.Wallet.Add(CurrencyKind.Dust, 7); return "The scales agree with you."; }),
				},
			},
			new()
			{
				Id = "cellar", Name = "A Cellar Full of Bottles", Icon = "special", Text = "Most of the labels say \"probably fine\".",
				Choices = new[]
				{
					Choice("Taste a few", "Costs 3 Core. Fills your flask pockets", e =>
					{
						int found = 0;
						e.Hurt(3);
						while (e.Flasks.Count < e.FlaskSlots) { e.GiveFlask(Flask(e)); found++; }
						return $"{Fmt(found, "flask")} came along. So did the taste.";
					}, e => e.Flasks.Count >= e.FlaskSlots ? "Your flask pockets are full" : Blood(3)(e)),
					Choice("Sip the water", "Mends 2", e => { e.Heal(2); return "It was the only bottle without a label."; }),
				},
			},
			new()
			{
				Id = "grindstone", Name = "The Singing Grindstone", Icon = "fine_tools", Text = "It turns by itself, and holds a note while it does.",
				Choices = new[]
				{
					Choice("Hold a gem to it", "Costs 3 Core. A cut for one gem", e => { e.Hurt(3); e.OfferCuts(); return "The note went up by a third."; }, Blood(3)),
					Choice("Hum along", "Every gem on the field gains a level", e => { e.Temper(1); return "You'll be humming it for days."; }),
				},
			},
			new()
			{
				Id = "orchard", Name = "The Glass Orchard", Icon = "element_nature", Text = "Apples of coloured glass, and one that isn't.",
				Choices = new[]
				{
					Choice("Pick a glass one", "A gem to pick", e => { e.Picks.Add(1); return "It rings when you put it away."; }),
					Choice("Eat the other one", "Mends 4", e => { e.Heal(4); return "Tart, but the Core seems pleased."; }),
				},
			},
			new()
			{
				Id = "map", Name = "The Unfinished Map", Icon = "cartography", Text = "\"I only need someone to walk the last bit,\" says whoever is drawing it.",
				Choices = new[]
				{
					Choice("Walk the last bit", "Costs 4 Core, brings 8 echoes", e => { e.Hurt(4); e.AddEchoes(8); return "There was a bog. It's on the map now."; }, Blood(4)),
					Choice("Sell them a pencil", "8 dust", e => { Game.Wallet.Add(CurrencyKind.Dust, 8); return "\"With a rubber on the end! What will they think of next.\""; }),
				},
			},
			new()
			{
				Id = "giant", Name = "The Sleeping Giant", Icon = "vigil", Text = "He snores in his sleep, and turns over about once a century.",
				Choices = new[]
				{
					Choice("Go through his pockets", "Costs 6 Core. A rare relic and 8 dust", e => { e.Hurt(6); Game.Wallet.Add(CurrencyKind.Dust, 8); return "It was about once a century. " + Relic(e, RelicRarity.Rare); }, Blood(6)),
					Choice("Tuck him in", "5 dust falls out of the blanket", e => { Game.Wallet.Add(CurrencyKind.Dust, 5); return "He smiles in his sleep."; }),
				},
			},
			new()
			{
				Id = "swap", Name = "The Magpie's Market", Icon = "curator", Text = "One stall, one bird, no refunds.",
				Choices = new[]
				{
					Choice("Swap a gem", "Your lowest-levelled gem becomes another of its tier, 6 levels up", e =>
					{
						GemInstance old = Swappable();
						List<GemDef> others = GemLibrary.All.Where(g => g.Tier == old.Def.Tier && g.Source == old.Def.Source && g != old.Def).ToList();
						GemInstance made = e.Recast(old, others[e.Dice().Next(others.Count)]);
						e.Raise(made, 6);
						return $"Your {old.Def.Name} for this {made.Def.Name}. The bird looks far too pleased.";
					}, _ => Swappable() == null ? "The bird wants none of your gems" : null),
					Choice("Only look", "Walk on", _ => "\"Looking is free,\" says the bird, \"today.\""),
				},
			},
			new()
			{
				Id = "fountain", Name = "The Fountain of Loose Change", Icon = "gold", Text = "Everyone who threw something in here got what they asked for, more or less.",
				Choices = new[]
				{
					Choice("Throw in half your gold", "Every gem on the field gains 3 levels", e =>
					{
						Game.Wallet.TrySpend(CurrencyKind.Gold, Game.Wallet.Get(CurrencyKind.Gold) * 0.5);
						e.Temper(3);
						return "More, this time.";
					}, _ => Game.Inventory.OnBoard.Any() ? Game.Wallet.CanAfford(CurrencyKind.Gold, 20) ? null : "You haven't enough gold to impress it" : "There's no gem on the field"),
					Choice("Fish some out", "10 dust, and wet sleeves", e => { Game.Wallet.Add(CurrencyKind.Dust, 10); return "Someone's wish is a little less true now."; }),
				},
			},
			new()
			{
				Id = "library", Name = "The Night Library", Icon = "book", Text = "The sign says to be quiet. The books are not.",
				Choices = new[]
				{
					Choice("Borrow the chained book", "A relic with a price, and a cut for one gem", e => { string found = Relic(e, RelicRarity.Cursed); e.OfferCuts(); return found; }),
					Choice("Pay somebody's fine", "Costs 6 dust, brings 5 echoes", e => { Game.Wallet.TrySpend(CurrencyKind.Dust, 6); e.AddEchoes(5); return "It was overdue by ninety years."; }, Dust(6)),
					Choice("Be quiet", "Mends 1", e => { e.Heal(1); return "The books say shh."; }),
				},
			},
			new()
			{
				Id = "snail", Name = "Snail Mail", Icon = "mile", Text = "\"Parcel for you. Posted last spring, so do be quick about it.\"",
				Choices = new[]
				{
					Choice("Sign for it", "A flask", e => e.GiveFlask(Flask(e)) ? $"{FlaskLibrary.Get(e.Flasks[^1]).Name}, still cold." : "A flask, and no pocket for it. The snail pays 3 dust for the empty bottle."),
					Choice("Carry his bag for a while", "Costs 2 Core, pays 12 dust", e => { e.Hurt(2); Game.Wallet.Add(CurrencyKind.Dust, 12); return "You covered nearly four metres."; }, Blood(2)),
				},
			},
			new()
			{
				Id = "smith", Name = "The Blind Smith", Icon = "forge_foundry", Text = "\"Hand me your best. I'll know if it isn't.\"",
				Choices = new[]
				{
					Choice("Hand it over", "Costs 10 dust. Your highest-levelled gem gains 6 levels", e =>
					{
						GemInstance best = Game.Inventory.All.OrderByDescending(g => g.Level).ThenByDescending(g => g.Def.Tier).First();
						Game.Wallet.TrySpend(CurrencyKind.Dust, 10);
						e.Raise(best, 6);
						return $"\"There. Now it's a proper {best.Def.Name}.\"";
					}, e => Game.Inventory.All.Any() ? Dust(10)(e) : "You have no gem to hand over"),
					Choice("Work the bellows", "Your gems on the field gain a level", e => { e.Temper(1); return "\"Good arms,\" says the smith."; }),
				},
			},
			new()
			{
				Id = "door", Name = "A Door With No House", Icon = "duality", Text = "It's ajar. There's music, and somebody is laughing.",
				Choices = new[]
				{
					Choice("Go to the party", "Costs a third of the Core. Two gems to pick, and a common relic", e => { e.Hurt(Math.Floor(e.CoreHealth / 3)); e.Picks.Add(2); return "You don't remember much. " + Relic(e, RelicRarity.Common); }, Blood(5)),
					Choice("Knock, and run away", "4 dust, thrown after you", e => { Game.Wallet.Add(CurrencyKind.Dust, 4); return "Somebody is laughing louder."; }),
				},
			},
		};

		static string Fmt(int n, string what) => n == 1 ? $"One {what}" : $"{n} {what}s";
		static string Flask(Expedition e) => FlaskLibrary.All[e.Dice().Next(FlaskLibrary.All.Count)].Id;
		static List<string> Common(Expedition e) => e.Relics.Where(id => RelicLibrary.Get(id).Rarity == RelicRarity.Common).ToList();
		static GemInstance Swappable() => Game.Inventory.All.Where(g => !g.Locked && g.Def.Tier <= 4 && GemLibrary.All.Count(d => d.Tier == g.Def.Tier && d.Source == g.Def.Source) > 1).OrderBy(g => g.Level).ThenBy(g => g.Def.Tier).FirstOrDefault();

		static GemInstance Copyable() => Game.Inventory.All.Where(g => g.Def.Tier <= 3).OrderByDescending(g => g.Level).ThenByDescending(g => g.Def.Tier).FirstOrDefault();
		static List<GemInstance> Fireable() => Game.Inventory.OnBoard.Where(g => g.Def.Tier <= 4 && !g.Locked).ToList();

		public static IReadOnlyList<CurioDef> All => all;
		public static CurioDef Get(string id) => all.FirstOrDefault(c => c.Id == id) ?? all[0];
	}
}
