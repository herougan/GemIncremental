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

	/// <summary>What a run sets out with.</summary>
	public class Satchel
	{
		public string Id, Name, Text, Relic;
		public string[] Gems;
	}

	/// <summary>
	/// What stays from one expedition to the next: echoes, the upgrades bought with them, the heat reached
	/// and the relics seen. Kept small on purpose. Everything here together is worth about three heats, so
	/// a run is still won by what's picked on the way.
	/// </summary>
	public class ExpeditionHall : ISaveable
	{
		public static readonly HallRow[] Rows =
		{
			new() { Id = "core", Name = "Thicker Core", Text = "The Core starts with more health.", Icon = "core", Knob = Knob.Core, PerLevel = 2, MaxLevel = 5, Price = 12, PriceStep = 10, Show = v => $"+{v:0} health" },
			new() { Id = "edge", Name = "Honed Facets", Text = "Every gem has more attack.", Icon = "attack", Stat = StatType.Attack, PerLevel = 0.04, MaxLevel = 10, Price = 10, PriceStep = 6, Show = v => $"+{v * 100:0}% attack" },
			new() { Id = "satchels", Name = "More Satchels", Text = "Another satchel to set out with.", Icon = "storage", Knob = Knob.Kits, PerLevel = 1, MaxLevel = 4, Price = 15, PriceStep = 10, Show = v => $"{v + 1:0} satchels" },
			new() { Id = "purse", Name = "Travel Money", Text = "Set out with more gold.", Icon = "gold", Knob = Knob.StartGold, PerLevel = 40, MaxLevel = 4, Price = 10, PriceStep = 8, Show = v => $"+{v:0} gold" },
			new() { Id = "rerolls", Name = "Fussy Eye", Text = "One more reroll with every pick.", Icon = "reroll", Knob = Knob.Rerolls, PerLevel = 1, MaxLevel = 2, Price = 30, PriceStep = 40, Show = v => $"+{v:0} with every pick" },
			new() { Id = "camp", Name = "Warmer Camps", Text = "Resting mends more of the Core.", Icon = "heart", Knob = Knob.CampHeal, PerLevel = 0.05, MaxLevel = 3, Price = 20, PriceStep = 15, Show = v => $"+{v * 100:0}% of the Core" },
			new() { Id = "keepsake", Name = "Keepsake", Text = "Find a common relic on your doorstep.", Icon = "trophy", Knob = Knob.StartRelics, PerLevel = 1, MaxLevel = 1, Price = 80, PriceStep = 0, Show = v => "A relic to start with" },
			new() { Id = "plinth", Name = "Folding Plinth", Text = "Room for one more gem on the field.", Icon = "slot", Knob = Knob.Slots, PerLevel = 1, MaxLevel = 1, Price = 150, PriceStep = 0, Show = v => "+1 gem on the field" },
		};

		/// <summary>The first is there from the start; each level of "satchels" opens the next.</summary>
		public static readonly Satchel[] Satchels =
		{
			new() { Id = "ember", Name = "Ember Satchel", Text = "Burns crowds. Two Rubies are one fusion from a Carnelian.", Gems = new[] { "ruby", "ruby", "topaz" }, Relic = "whetstone" },
			new() { Id = "frost", Name = "Frost Satchel", Text = "Slows everything down and hits it from afar.", Gems = new[] { "sapphire", "sapphire", "amethyst" }, Relic = "spyglass" },
			new() { Id = "grove", Name = "Grove Satchel", Text = "Poison that works best on a long walk. Lay the rocks well.", Gems = new[] { "emerald", "emerald", "ruby" }, Relic = "cobble_sack" },
			new() { Id = "storm", Name = "Storm Satchel", Text = "Fast shots that jump from one to the next.", Gems = new[] { "topaz", "topaz", "sapphire" }, Relic = "metronome" },
			new() { Id = "dusk", Name = "Dusk Satchel", Text = "Heavy single hits for whoever is toughest.", Gems = new[] { "amethyst", "amethyst", "emerald" }, Relic = "loaded_die" },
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
		public IEnumerable<Satchel> OpenSatchels => Satchels.Take(1 + (int)Sum(Knob.Kits));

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

		internal void Finish(int echoes, int rooms, bool won, int heat)
		{
			saved.Runs++;
			saved.Echoes += echoes;
			saved.BestDepth = Math.Max(saved.BestDepth, rooms);
			if (won)
			{
				saved.Wins++;
				saved.OpenHeat = Math.Clamp(heat + 1, saved.OpenHeat, Balance.MostHeat);
			}
			Changed?.Invoke();
		}

		/// <summary>For tests and the balance bot.</summary>
		internal void Give(int echoes) { saved.Echoes += echoes; Changed?.Invoke(); }

		public string SaveKey => "expedition_hall";
		public string Save() => JsonUtility.ToJson(saved);
		public void Load(string json)
		{
			saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			saved.Levels ??= new List<Bought>();
			saved.SeenRelics ??= new List<string>();
			Changed?.Invoke();
		}
	}
}
