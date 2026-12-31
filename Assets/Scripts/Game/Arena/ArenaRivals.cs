using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The house rivals: setups the game makes up, so there's always someone to fight. Made from words and a rating alone,
	/// so the same words are the same rival on everybody's device. That's what makes the rival of the day, and one named after
	/// a word, something to compare notes about.
	///
	/// They fight by the rules everyone has. The rating only says how well they plan: which gems, where, how many rocks, and
	/// how many of them.
	/// </summary>
	public static class ArenaRivals
	{
		public const int LowestRating = 900, HighestRating = 1900;

		static readonly string[] firsts =
		{
			"Bramble", "Cobble", "Dapple", "Ember", "Fennel", "Gravel", "Hazel", "Inkwell", "Juniper", "Kestrel", "Lichen", "Marrow",
			"Nettle", "Oriel", "Pepper", "Quill", "Rook", "Sorrel", "Thistle", "Umber", "Velvet", "Wicket", "Yarrow", "Zinnia",
		};
		static readonly string[] lasts =
		{
			"Ash", "Bell", "Crow", "Dove", "Elm", "Finch", "Gale", "Hobb", "Ives", "Jay", "Knott", "Lamb", "Moss", "Nook", "Oakes", "Pike",
			"Reed", "Stone", "Tully", "Vane", "Wren", "York",
		};

		/// <summary>The one everybody meets on this day.</summary>
		public static ArenaSetup OfDay(DateTime utc) => Make("day " + utc.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), 1250);

		/// <summary>The one that belongs to a word. Its rating comes from the word too: some words are nasty.</summary>
		public static ArenaSetup OfWord(string word)
		{
			word = ArenaSetup.Clean(word).ToLowerInvariant();
			ArenaSetup rival = Make("word " + word, 1000 + Seed.Random("rating " + word).Next(700));
			rival.Name = word;
			return rival;
		}

		public static ArenaSetup Make(string words, int rating)
		{
			System.Random dice = Seed.Random(words);
			double wit = Math.Clamp((rating - LowestRating) / (double)(HighestRating - LowestRating), 0, 1);
			ArenaSetup rival = new() { Name = dice.Pick(firsts) + " " + dice.Pick(lasts), Rating = rating, Ground = dice.Pick(ArenaGrounds.All).Id };
			Defend(rival, wit, dice);
			rival.Band = Send(wit, dice);
			return rival;
		}

		#region Defence

		static void Defend(ArenaSetup rival, double wit, System.Random dice)
		{
			ArenaGround ground = new(rival.Ground);
			LayRocks(rival, ground, (int)Math.Round(wit * 1.4 * Balance.ArenaRocks));

			int count = Math.Min(Balance.ArenaGems, 4 + (int)Math.Round(wit * 5)), top = Math.Clamp(1 + (int)Math.Round(wit * 5 + dice.NextDouble()), 2, Balance.MaxTier);
			int supports = wit > 0.3 ? dice.Next(1, 3) : 0;
			ElementType love = dice.Pick(GemLibrary.All.Where(g => g.Source == GemSource.Basic).ToList()).Element;

			List<GemDef> chosen = new();
			void Choose(Func<GemDef, bool> from, int many)
			{
				for (int i = 0; i < many; i++)
				{
					List<GemDef> pool = GemLibrary.All.Where(g => g.Tier <= top && !chosen.Contains(g) && !ArenaForm.IsIdle(g) && from(g)).ToList();
					if (pool.Count == 0) return;
					// Higher tiers are a little better and a favourite element makes a team; the rest is taste.
					chosen.Add(pool.OrderByDescending(g => dice.NextDouble() * 3 + g.Tier * wit + (g.IsOf(love) ? 1 + 2 * wit : 0)).First());
				}
			}
			Choose(g => g.Shoots, count - supports);
			Choose(g => !g.Shoots && (g.Auras.All(a => a.Element == ElementType.None) || g.Auras.Any(a => chosen.Any(c => c.IsOf(a.Element)))), supports);

			PlaceOn(rival, ground, chosen, wit, dice);
		}

		/// <summary>These gems, where they see the most of the way.</summary>
		public static void Place(ArenaSetup setup, List<GemDef> gems) => PlaceOn(setup, new ArenaGround(setup.Ground), gems, 1, new System.Random(1));

		static void PlaceOn(ArenaSetup rival, ArenaGround ground, List<GemDef> chosen, double wit, System.Random dice)
		{
			List<Vector2Int> free = ground.Plots.ToList(), walked = ground.Routes.SelectMany(r => r).ToList(), flown = Sky(ground).ToList();
			List<(GemDef gem, Vector2Int at)> placed = new();
			foreach (GemDef gem in chosen)
			{
				bool sky = wit > 0.25 && placed.Count % 3 == 2;
				double Worth(Vector2Int plot)
				{
					double worth;
					if (gem.Shoots) worth = Seen(plot, walked, gem.Range) + (sky ? 2.5 : 0.5) * Seen(plot, flown, gem.Range);
					else worth = 10 * placed.Count(p => Distance(p.at, plot) <= gem.Auras.Select(a => a.Radius).DefaultIfEmpty(2).Max());
					// Three of an element that touch make a team.
					int friends = placed.Count(p => TeamTable.Touch(p.at, plot) && (p.gem.IsOf(gem.Element) || gem.Secondary != ElementType.None && p.gem.IsOf(gem.Secondary)));
					worth *= 1 + 0.18 * wit * Math.Min(2, friends);
					return worth * (1 - (1 - wit) * dice.NextDouble());
				}
				Vector2Int best = free.OrderByDescending(Worth).First();
				free.Remove(best);
				placed.Add((gem, best));
			}
			rival.Gems = placed.Select(p => (p.gem.Id, ground.Marks.ToName(p.at))).ToList();
		}

		/// <summary>Each where it makes the walk longest, as long as it makes it longer at all.</summary>
		static void LayRocks(ArenaSetup rival, ArenaGround ground, int count)
		{
			for (int i = 0; i < Math.Min(count, Balance.ArenaRocks); i++)
			{
				int now = ground.Routes.Sum(r => r.Count);
				Vector2Int? best = null;
				foreach (Vector2Int tile in ground.Routes.SelectMany(r => r).Distinct().ToList())
				{
					int length = ground.LengthWithRock(tile);
					if (length <= now) continue;
					now = length;
					best = tile;
				}
				if (best is not Vector2Int at || !ground.PlaceRock(at)) return;
				rival.Rocks.Add(ground.Marks.ToName(at));
			}
		}

		static IEnumerable<Vector2Int> Sky(ArenaGround ground)
		{
			Vector3 middle = new((ground.Marks.Map.Width - 1) / 2f, 0, (ground.Marks.Map.Height - 1) / 2f);
			foreach (IReadOnlyList<Vector2Int> route in ground.Routes)
			{
				foreach (Vector3 at in Landmarks.SkyRoad(new Vector3(route[0].x, 0, route[0].y), new Vector3(route[^1].x, 0, route[^1].y), middle)) yield return new Vector2Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.z));
			}
		}

		static int Seen(Vector2Int plot, List<Vector2Int> tiles, double range) => tiles.Count(t => Distance(t, plot) <= range);

		static double Distance(Vector2Int a, Vector2Int b)
		{
			Vector2Int gap = a - b;
			return Math.Sqrt(gap.x * gap.x + gap.y * gap.y);
		}

		#endregion Defence

		#region Warband

		static ArenaWave[] Send(double wit, System.Random dice)
		{
			List<EnemyDef> pool = EnemyLibrary.All.ToList();
			List<ArenaWave> band = new();
			void Add(Func<EnemyDef, bool> from)
			{
				EnemyDef one = dice.Pick(pool.Where(e => from(e) && band.All(w => w.Enemy != e.Id)).ToList());
				if (one != null) band.Add(new ArenaWave(one.Id));
			}
			bool boss = dice.NextDouble() < 0.3 + wit / 2, elite = dice.NextDouble() < 0.4 + wit / 2;
			int walkers = Balance.ArenaWaves - (boss ? 1 : 0) - (elite ? 1 : 0);
			for (int i = 0; i < walkers; i++) Add(e => e.Role <= EnemyRole.Special);
			if (elite) Add(e => e.Role == EnemyRole.Elite);
			if (boss) Add(e => e.Role == EnemyRole.Boss);

			int charms = (int)Math.Round(wit * 5);
			foreach (EnemyAffix charm in EnemyAffixes.All.Where(a => a.Rolls).OrderBy(_ => dice.Next()).Take(charms))
			{
				ArenaWave wave = dice.Pick(band.Where(w => w.Charm == "" && charm.Fits(w.Def)).ToList());
				if (wave != null) wave.Charm = charm.Id;
			}
			return band.ToArray();
		}

		#endregion Warband
	}
}
