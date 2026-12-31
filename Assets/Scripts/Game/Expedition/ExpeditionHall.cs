using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>One lasting upgrade, bought with echoes between expeditions.</summary>
	public class HallRow
	{
		public string Id, Name, Text, Icon;
		public Knob Knob;
		/// <summary>Set instead of Knob for the one that strengthens every gem.</summary>
		public StatType? Stat;
		public double PerLevel;
		public int MaxLevel;
		public int Price, PriceStep;
		/// <summary>The total at a level, in player words.</summary>
		public Func<double, string> Show;
	}

	/// <summary>Who sets out, and with what. The Id is the satchel's, from before they had an owner; saves use it.</summary>
	public class Satchel
	{
		/// <summary>The traveller, and the satchel they carry.</summary>
		public string Id, Traveller, Name, Text, Relic;
		public string[] Gems;
		/// <summary>What's true of every run with this traveller.</summary>
		public string Trait;
		public RelicEffect[] Effects = Array.Empty<RelicEffect>();
		public string[] Flasks = Array.Empty<string>();
		/// <summary>Finds a cursed relic in the lining.</summary>
		public bool Cursed;
		/// <summary>The feat that brings them, for those who don't come with More Satchels.</summary>
		public string Feat;
	}

	/// <summary>A finished run, for looking back on.</summary>
	[Serializable]
	public class RunNote
	{
		public string Word, Satchel;
		public int Heat, Rooms, Score, Act;
		public bool Won;
		public long When;
	}

	/// <summary>
	/// What stays from one expedition to the next: echoes, the upgrades bought with them, the heat reached
	/// and the relics seen. Kept small on purpose. Everything here together is worth about four heats, so
	/// a run is still won by what's picked on the way.
	/// </summary>
	public class ExpeditionHall : ISaveable
	{
		public static readonly HallRow[] Rows =
		{
			new() { Id = "core", Name = "Thicker Core", Text = "The Core starts with more health.", Icon = "core", Knob = Knob.Core, PerLevel = 2, MaxLevel = 5, Price = 12, PriceStep = 10, Show = v => $"+{v:0} health" },
			new() { Id = "edge", Name = "Honed Facets", Text = "Every gem has more attack.", Icon = "attack", Stat = StatType.Attack, PerLevel = 0.04, MaxLevel = 10, Price = 10, PriceStep = 6, Show = v => $"+{v * 100:0}% attack" },
			new() { Id = "satchels", Name = "More Satchels", Text = "Another traveller to set out with.", Icon = "storage", Knob = Knob.Kits, PerLevel = 1, MaxLevel = 4, Price = 15, PriceStep = 10, Show = v => $"{v + 1:0} travellers" },
			new() { Id = "purse", Name = "Travel Money", Text = "Set out with more gold.", Icon = "gold", Knob = Knob.StartGold, PerLevel = 40, MaxLevel = 4, Price = 10, PriceStep = 8, Show = v => $"+{v:0} gold" },
			new() { Id = "rerolls", Name = "Fussy Eye", Text = "One more reroll with every pick.", Icon = "reroll", Knob = Knob.Rerolls, PerLevel = 1, MaxLevel = 2, Price = 30, PriceStep = 40, Show = v => $"+{v:0} with every pick" },
			new() { Id = "camp", Name = "Warmer Camps", Text = "Resting mends more of the Core.", Icon = "heart", Knob = Knob.CampHeal, PerLevel = 0.05, MaxLevel = 3, Price = 20, PriceStep = 15, Show = v => $"+{v * 100:0}% of the Core" },
			new() { Id = "keepsake", Name = "Keepsake", Text = "Find a common relic on your doorstep.", Icon = "trophy", Knob = Knob.StartRelics, PerLevel = 1, MaxLevel = 1, Price = 80, PriceStep = 0, Show = v => "A relic to start with" },
			new() { Id = "plinth", Name = "Folding Plinth", Text = "Room for one more gem on the field.", Icon = "slot", Knob = Knob.Slots, PerLevel = 1, MaxLevel = 1, Price = 150, PriceStep = 0, Show = v => "+1 gem on the field" },
			new() { Id = "pockets", Name = "Deep Pockets", Text = "Room for one more flask.", Icon = "special", Knob = Knob.FlaskSlots, PerLevel = 1, MaxLevel = 1, Price = 60, PriceStep = 0, Show = v => "+1 flask" },
			new() { Id = "chisel", Name = "Better Chisel", Text = "One more cut to choose from.", Icon = "fine_tools", Knob = Knob.CutChoices, PerLevel = 1, MaxLevel = 1, Price = 70, PriceStep = 0, Show = v => "+1 cut to choose from" },
			new() { Id = "lexicon", Name = "Lexicon", Text = "Wear one more word.", Icon = "book", Knob = Knob.Lexicon, PerLevel = 1, MaxLevel = 2, Price = 90, PriceStep = 60, Show = v => $"+{v:0} worn" },
			new() { Id = "scout", Name = "Night Lessons", Text = "Gems you find come with more levels.", Icon = "level", Knob = Knob.FoundLevels, PerLevel = 1, MaxLevel = 2, Price = 60, PriceStep = 60, Show = v => $"+{v:0} on every gem found" },
		};

		static RelicEffect Gems(StatType stat, double value, ElementType element = ElementType.None) =>
			new() { Stat = stat, Value = value, Per = element == ElementType.None ? null : gem => Share.IsOf(gem.Def, element) ? 1 : 0 };
		static RelicEffect Run(Knob knob, double value) => new() { Knob = knob, Value = value };

		/// <summary>The first is there from the start; each level of "satchels" brings the next of those without a feat.</summary>
		public static readonly Satchel[] Satchels =
		{
			new() { Id = "ember", Traveller = "The Baker", Name = "Ember Satchel", Text = "Burns crowds. Two Rubies are one fusion from a Carnelian.", Gems = new[] { "ruby", "ruby", "topaz" }, Relic = "whetstone",
				Trait = "Fire gems attack 10% faster.", Effects = new[] { Gems(StatType.AttackSpeed, 0.10, ElementType.Fire) } },
			new() { Id = "frost", Traveller = "The Skater", Name = "Frost Satchel", Text = "Slows everything down and hits it from afar.", Gems = new[] { "sapphire", "sapphire", "amethyst" }, Relic = "spyglass",
				Trait = "Enemies are 5% slower.", Effects = new[] { Run(Knob.Slowdown, 0.05) } },
			new() { Id = "grove", Traveller = "The Gardener", Name = "Grove Satchel", Text = "Poison that works best on a long walk. Lay the rocks well.", Gems = new[] { "emerald", "emerald", "ruby" }, Relic = "cobble_sack",
				Trait = "Nature gems reach 10% further.", Effects = new[] { Gems(StatType.Range, 0.10, ElementType.Nature) } },
			new() { Id = "storm", Traveller = "The Drummer", Name = "Storm Satchel", Text = "Fast shots that jump from one to the next.", Gems = new[] { "topaz", "topaz", "sapphire" }, Relic = "metronome",
				Trait = "Gems attack 25% faster for the first ten seconds of a fight.", Effects = new[] { Run(Knob.OpeningSpeed, 0.25) } },
			new() { Id = "dusk", Traveller = "The Night Watch", Name = "Dusk Satchel", Text = "Heavy single hits for whoever is toughest.", Gems = new[] { "amethyst", "amethyst", "emerald" }, Relic = "loaded_die",
				Trait = "Elites and bosses take 12% more damage.", Effects = new[] { Run(Knob.BigHurt, 0.12) } },
			new() { Id = "still", Traveller = "The Alchemist", Name = "Clinking Satchel", Text = "A bottle for every occasion.", Gems = new[] { "ruby", "sapphire", "topaz" }, Relic = "flask_belt", Feat = "chemist",
				Trait = "Sets out with two flasks, and every elite leaves one more.", Effects = new[] { Run(Knob.FlaskAfterElite, 1) }, Flasks = new[] { "frost", "rush" } },
			new() { Id = "chisel", Traveller = "The Stonecutter", Name = "Dusty Satchel", Text = "Fewer gems, better cut.", Gems = new[] { "emerald", "amethyst", "sapphire" }, Relic = "corner_stone", Feat = "cutter",
				Trait = "The first gem can be cut before setting out, with one more cut to choose from.", Effects = new[] { Run(Knob.CutChoices, 1) } },
			new() { Id = "moth", Traveller = "The Gambler", Name = "Rattling Satchel", Text = "Something in the lining shouldn't be there.", Gems = new[] { "topaz", "amethyst", "ruby" }, Relic = "second_look", Feat = "curios", Cursed = true,
				Trait = "Sets out with a cursed relic. Dares pay half as much again.", Effects = new[] { Run(Knob.DareDust, 0.5) } },
		};

		[Serializable]
		class Bought { public string Id; public int Level; }

		[Serializable]
		class Saved
		{
			public int Echoes, OpenHeat, Runs, Wins, BestDepth;
			public List<Bought> Levels = new();
			public List<string> SeenRelics = new();
			public string Satchel = "ember";
			public int Heat;
			public List<Bought> Tallies = new();
			public List<string> Feats = new(), WonWith = new();
			public List<RunNote> Log = new();
		}

		Saved saved = new();

		public event Action Changed;

		public int Echoes => saved.Echoes;
		/// <summary>The highest heat that may be chosen: one more than the best won.</summary>
		public int OpenHeat => saved.OpenHeat;
		public int Runs => saved.Runs;
		public int Wins => saved.Wins;
		/// <summary>Rooms cleared in the best run.</summary>
		public int BestDepth => saved.BestDepth;
		public bool HasSeen(string relic) => saved.SeenRelics.Contains(relic);
		public int SeenCount => saved.SeenRelics.Count;

		/// <summary>What was chosen last time, for the next.</summary>
		public string Satchel => saved.Satchel;
		public int Heat => Math.Clamp(saved.Heat, 0, OpenHeat);

		public int LevelOf(HallRow row) => saved.Levels.Find(l => l.Id == row.Id)?.Level ?? 0;
		public int PriceOf(HallRow row) => row.Price + row.PriceStep * LevelOf(row);
		public bool IsFull(HallRow row) => LevelOf(row) >= row.MaxLevel;
		public double Sum(Knob knob) => Rows.Where(r => r.Stat == null && r.Knob == knob).Sum(r => r.PerLevel * LevelOf(r));
		public IEnumerable<Satchel> OpenSatchels => Satchels.Where(s => s.Feat == null).Take(1 + (int)Sum(Knob.Kits)).Concat(Satchels.Where(s => s.Feat != null && HasFeat(s.Feat)));
		/// <summary>What a traveller who hasn't come yet is waiting for.</summary>
		public static string WaitsFor(Satchel satchel) => satchel.Feat == null ? "Comes with More Satchels, under Upgrades" : $"Comes with a feat. {FeatLibrary.Get(satchel.Feat).Text}";

		public bool Buy(HallRow row)
		{
			if (IsFull(row) || saved.Echoes < PriceOf(row)) return false;
			saved.Echoes -= PriceOf(row);
			Bought level = saved.Levels.Find(l => l.Id == row.Id);
			if (level == null) saved.Levels.Add(level = new Bought { Id = row.Id });
			level.Level++;
			Changed?.Invoke();
			return true;
		}

		internal void Remember(string satchel, int heat) { saved.Satchel = satchel; saved.Heat = heat; }

		internal void See(string relic)
		{
			if (!saved.SeenRelics.Contains(relic)) saved.SeenRelics.Add(relic);
		}

		#region Runs

		/// <summary>Finished runs, the latest first.</summary>
		public IReadOnlyList<RunNote> Log => saved.Log;
		const int LogLength = 30;

		/// <summary>A run is over. If it went on after its win it ends twice: `again` is the second time, with only what was earned since.</summary>
		internal void Finish(int echoes, RunNote run, bool again)
		{
			saved.Echoes += echoes;
			saved.BestDepth = Math.Max(saved.BestDepth, run.Rooms);
			if (again && saved.Log.Count > 0) saved.Log[0] = run;
			else
			{
				saved.Log.Insert(0, run);
				if (saved.Log.Count > LogLength) saved.Log.RemoveRange(LogLength, saved.Log.Count - LogLength);
				saved.Runs++;
				if (run.Won)
				{
					saved.Wins++;
					saved.OpenHeat = Math.Clamp(run.Heat + 1, saved.OpenHeat, Balance.MostHeat);
					if (!saved.WonWith.Contains(run.Satchel)) saved.WonWith.Add(run.Satchel);
					Reached("best_heat", run.Heat);
					Reached("travellers", saved.WonWith.Count);
				}
				Reached("wins", saved.Wins);
				Reached("runs", saved.Runs);
			}
			Changed?.Invoke();
		}

		#endregion Runs

		#region Feats

		/// <summary>One has just been done, and paid.</summary>
		public event Action<FeatDef> FeatDone;
		public bool HasFeat(string id) => saved.Feats.Contains(id);
		public int FeatCount => saved.Feats.Count;
		public int Tally(string tally) => saved.Tallies.Find(t => t.Id == tally)?.Level ?? 0;

		/// <summary>One or more of something, on top of all before.</summary>
		internal void Count(string tally, int more = 1) => Reached(tally, Tally(tally) + more);

		/// <summary>At least this many.</summary>
		internal void Reached(string tally, int value)
		{
			Bought kept = saved.Tallies.Find(t => t.Id == tally);
			if (kept == null) saved.Tallies.Add(kept = new Bought { Id = tally });
			if (value <= kept.Level) return;
			kept.Level = value;
			foreach (FeatDef feat in FeatLibrary.All)
			{
				if (feat.Tally != tally || feat.Target > value || HasFeat(feat.Id)) continue;
				saved.Feats.Add(feat.Id);
				saved.Echoes += feat.Echoes;
				FeatDone?.Invoke(feat);
			}
		}

		/// <summary>Whether a relic can turn up yet.</summary>
		public bool IsOpen(RelicDef relic) => relic.Feat == null || HasFeat(relic.Feat);

		#endregion Feats

		/// <summary>For tests and the balance bot.</summary>
		public void Give(int echoes) { saved.Echoes += echoes; Changed?.Invoke(); }

		public string SaveKey => "expedition_hall";
		public string Save() => JsonUtility.ToJson(saved);
		public void Load(string json)
		{
			saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			saved.Levels ??= new List<Bought>();
			saved.SeenRelics ??= new List<string>();
			saved.Tallies ??= new List<Bought>();
			saved.Feats ??= new List<string>();
			saved.WonWith ??= new List<string>();
			saved.Log ??= new List<RunNote>();
			Changed?.Invoke();
		}
	}
}
