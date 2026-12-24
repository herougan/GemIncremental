using System;
using System.Collections.Generic;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>
	/// The year of daily gems. Four rhythms laid over each other, so no two weeks are quite alike:
	///  - every day a gem, new to the player whenever there's one left to show;
	///  - a seven-step week that ends in a fine gem and Prisms;
	///  - a moon every fourth week, with a gem a whole tier ahead, and a name of its own;
	///  - once a calendar month, that month's birthstone, in the finest cut the player can use.
	/// And each calendar week leans towards one element.
	/// </summary>
	public static class DailyTable
	{
		public class Step
		{
			public double GoldMinutes, DustRounds;
			public int Prisms;
			/// <summary>Always of the best tier in use, and at a higher level.</summary>
			public bool Big;
			/// <summary>On top of that, this many tiers better than anything in use.</summary>
			public int Above;
			public string Name;
		}

		public static readonly Step[] Week =
		{
			new() { GoldMinutes = 10 },
			new() { DustRounds = 4 },
			new() { GoldMinutes = 15 },
			new() { DustRounds = 6 },
			new() { GoldMinutes = 20 },
			new() { Prisms = 1 },
			new() { Prisms = 5, Big = true, Name = "Seventh day" },
		};

		/// <summary>Instead of every fourth seventh day. After the thirteenth they start again.</summary>
		public static readonly Step[] Moons =
		{
			new() { Prisms = 12, Big = true, Above = 1, Name = "Kindling Moon" },
			new() { Prisms = 12, Big = true, Above = 1, Name = "Pebble Moon" },
			new() { Prisms = 14, Big = true, Above = 1, Name = "Sprout Moon" },
			new() { Prisms = 14, Big = true, Above = 1, Name = "Lantern Moon" },
			new() { Prisms = 16, Big = true, Above = 1, Name = "Honey Moon" },
			new() { Prisms = 16, Big = true, Above = 1, Name = "Tide Moon" },
			new() { Prisms = 18, Big = true, Above = 1, Name = "Gilded Moon" },
			new() { Prisms = 18, Big = true, Above = 1, Name = "Frost Moon" },
			new() { Prisms = 20, Big = true, Above = 1, Name = "Attic Moon" },
			new() { Prisms = 20, Big = true, Above = 1, Name = "Copper Moon" },
			new() { Prisms = 22, Big = true, Above = 1, Name = "Mirror Moon" },
			new() { Prisms = 22, Big = true, Above = 1, Name = "Ember Moon" },
			new() { Prisms = 30, Big = true, Above = 1, Name = "Whole-Year Moon" },
		};

		public const int DaysPerMoon = 28;

		/// <summary>What the streak-th day (from 1) pays beside its gem.</summary>
		public static Step ForStreak(int streak)
		{
			int day = Math.Max(1, streak) - 1;
			if (day % DaysPerMoon == DaysPerMoon - 1) return Moons[day / DaysPerMoon % Moons.Length];
			return Week[day % Week.Length];
		}

		/// <summary>January first, each month's stones from plain to splendid.</summary>
		public static readonly string[][] Birthstones =
		{
			new[] { "garnet", "star_garnet" },
			new[] { "amethyst", "siberian_amethyst", "reaper_amethyst" },
			new[] { "aquamarine", "bloodstone" },
			new[] { "diamond", "permafrost_diamond", "void_diamond" },
			new[] { "emerald", "muzo_emerald", "gaia_emerald" },
			new[] { "alexandrite", "moonstone", "eclipse_pearl" },
			new[] { "ruby", "pigeon_ruby", "phoenix_ruby" },
			new[] { "peridot", "onyx", "abyssal_onyx" },
			new[] { "sapphire", "lapis", "star_sapphire", "leviathan_sapphire" },
			new[] { "opal", "black_opal", "nightshade_opal", "aurora_opal" },
			new[] { "topaz", "citrine", "imperial_topaz", "stormlord_topaz" },
			new[] { "turquoise", "tanzanite", "zircon" },
		};

		public const int BirthstonePrisms = 5;

		static readonly ElementType[] elements =
		{
			ElementType.Fire, ElementType.Ice, ElementType.Nature, ElementType.Electric, ElementType.Dark, ElementType.Light,
			ElementType.Water, ElementType.Earth, ElementType.Metal, ElementType.Poison, ElementType.Gold,
		};

		public static ElementType ElementOf(int week) => elements[(week % elements.Length + elements.Length) % elements.Length];
	}
}
