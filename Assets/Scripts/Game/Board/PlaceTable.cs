using System;
using System.Collections.Generic;
using System.Linq;

namespace GemTD
{
	/// <summary>Something to manage in a place next door, once. Paid the moment it's done.</summary>
	public class PlaceGoal
	{
		public string Id, Title, Text;
		public double Target = 1;
		public Func<Reward> Reward;
	}

	/// <summary>One of the small places beside a map: about a fifth of its size, with a gate into it.</summary>
	public class PlaceDef
	{
		/// <summary>Also the folder of its models, Art/Env/(id). Saves use it, so it never changes.</summary>
		public string Id;
		public string Name, Icon;
		/// <summary>What's different there, and what each of its levels gives for good.</summary>
		public string Rule, Gift;
		public double PerLevel;
		/// <summary>As in ZoneTable, with 'G' for the gate.</summary>
		public string[] Rows;
		public PlaceGoal[] Goals;

		/// <summary>The first round it can be met at.</summary>
		public int FromRound
		{
			get
			{
				int zone = Array.IndexOf(PlaceTable.ByZone, Id);
				return Math.Max(Balance.MapWholeRound, zone * Balance.RoundsPerZone + Balance.RoundsPerZone / 2);
			}
		}
	}

	/// <summary>
	/// The places next door. Each has its own rule, so each asks for another way to defend it, and its own three goals.
	/// They're met one after another over the year: see ByZone.
	/// </summary>
	public static class PlaceTable
	{
		public const string Garden = "garden", Market = "market", Hothouse = "hothouse", Clockworks = "clockworks", Observatory = "observatory";

		/// <summary>Which one is beside the second map of each biome.</summary>
		public static readonly string[] ByZone =
		{
			Garden, Garden, Market, Hothouse, Clockworks, Garden, Observatory, Market, Clockworks, Hothouse, Observatory, Garden,
		};

		static PlaceGoal Shut(string id) => new() { Id = id + "_shut", Title = "Gate Shut", Text = "Ten rounds in a row with nobody through the gate.", Target = 10, Reward = () => Rewards.Prisms(2) };
		static PlaceGoal Known(string id) => new() { Id = id + "_level", Title = "Old Friends", Text = "Bring it to level 5.", Target = 5, Reward = () => Rewards.Prisms(2) };

		public static readonly PlaceDef[] All =
		{
			new()
			{
				Id = Garden, Name = "The Paper Garden", Icon = "gold",
				Rule = "Whoever falls here pays half as much Gold again.", Gift = "Gold from every kill", PerLevel = Balance.GardenGift,
				Rows = new[]
				{
					".....BS",
					".B#B...",
					"...B.#.",
					"G..B...",
					".B.....",
					"...B.B.",
				},
				Goals = new[] { new PlaceGoal { Id = "garden_rocks", Title = "Rock Garden", Text = "Have four rocks lying here at once.", Target = 4, Reward = () => Rewards.DustRounds(12) }, Shut(Garden), Known(Garden) },
			},
			new()
			{
				Id = Market, Name = "The Night Market", Icon = "dust",
				Rule = "Whoever falls here drops a little Dust.", Gift = "Dust from elites and bosses", PerLevel = Balance.MarketGift,
				Rows = new[]
				{
					"B.....S",
					"..B.B..",
					"#.B.B.#",
					"G......",
					"..B.B..",
					"#.B.B.#",
				},
				Goals = new[] { new PlaceGoal { Id = "market_elites", Title = "Big Spenders", Text = "Bring down ten elites or bosses here.", Target = 10, Reward = () => Rewards.FittingGem() }, Shut(Market), Known(Market) },
			},
			new()
			{
				Id = Hothouse, Name = "The Hothouse", Icon = "attack",
				Rule = "Gems standing here hit half as hard again.", Gift = "attack for every gem", PerLevel = Balance.HothouseGift,
				Rows = new[]
				{
					"......S",
					".BB.BB.",
					".......",
					".BB#BB.",
					"G......",
				},
				Goals = new[] { new PlaceGoal { Id = "hothouse_beds", Title = "Every Bed Taken", Text = "Have five gems standing here at once.", Target = 5, Reward = () => Rewards.FittingGem() }, Shut(Hothouse), Known(Hothouse) },
			},
			new()
			{
				Id = Clockworks, Name = "The Clockworks", Icon = "forge_works",
				Rule = "Whoever falls here counts three times for the Machine Hall.", Gift = "yield from every machine", PerLevel = Balance.ClockworkGift,
				Rows = new[]
				{
					"......S",
					".B#B##B",
					".......",
					"B##B#B.",
					"G......",
				},
				Goals = new[] { new PlaceGoal { Id = "clockworks_shift", Title = "Piece Rate", Text = "Three hundred fallen here in one stage.", Target = 300, Reward = () => Rewards.DustRounds(20) }, Shut(Clockworks), Known(Clockworks) },
			},
			new()
			{
				Id = Observatory, Name = "The Observatory", Icon = "range",
				Rule = "Gems standing here reach three tenths further, over the wall too.", Gift = "critical damage", PerLevel = Balance.ObservatoryGift,
				Rows = new[]
				{
					"#....S",
					"..BB..",
					".B##B.",
					".B##B.",
					"..BB..",
					"G....#",
				},
				Goals = new[] { new PlaceGoal { Id = "observatory_flyers", Title = "Shooting Stars", Text = "Bring down thirty flyers here.", Target = 30, Reward = () => Rewards.FittingGem(1) }, Shut(Observatory), Known(Observatory) },
			},
		};

		public static PlaceDef Get(string id) => All.FirstOrDefault(p => p.Id == id);
		public static PlaceDef ForZone(ZoneDef zone)
		{
			for (int i = 0; i < ZoneLibrary.All.Count && i < ByZone.Length; i++) if (ZoneLibrary.All[i] == zone) return Get(ByZone[i]);
			return null;
		}
	}
}
