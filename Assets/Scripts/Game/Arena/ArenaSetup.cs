using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using TowerDefence.Map;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Everything somebody else needs to fight you while you're not there: a ground, the gems and rocks on it, and the
	/// waves you send. It's small enough to be a line of text, and that line (Code) is how setups travel.
	/// </summary>
	public class ArenaSetup
	{
		public string Name = "";
		public int Rating = Balance.ArenaStartRating;
		/// <summary>Zone id. See ArenaGrounds.</summary>
		public string Ground = "forest";
		/// <summary>Gem ids and the plot each stands on, by its name on the map (Landmarks.ToName).</summary>
		public List<(string gem, int plot)> Gems = new();
		public List<int> Rocks = new();
		public ArenaWave[] Band = Enumerable.Range(0, Balance.ArenaWaves).Select(_ => new ArenaWave()).ToArray();

		public ArenaSetup Copy() => new()
		{
			Name = Name, Rating = Rating, Ground = Ground, Gems = new(Gems), Rocks = new(Rocks), Band = Band.Select(w => new ArenaWave(w.Enemy, w.Charm)).ToArray(),
		};

		/// <summary>The teams its gems make where they stand.</summary>
		public List<Team> Teams()
		{
			Landmarks marks = new ArenaGround(Ground).Marks;
			return TeamTable.Find(Gems.Select(g => (new GemInstance { Uid = g.gem, DefId = g.gem }, marks.TryFind(g.plot, out Vector2Int tile) ? tile : new Vector2Int(-9, -9))));
		}

		/// <summary>The same in any order of placing, so the same battle whoever watches it.</summary>
		public ArenaSetup Sorted()
		{
			ArenaSetup copy = Copy();
			copy.Gems = copy.Gems.OrderBy(g => g.plot).ToList();
			return copy;
		}

		#region Rules

		public const int LongestName = 18;

		/// <summary>What's wrong with it in player words, or null. Whoever made it, and however it got here, this has to hold before it's played.</summary>
		public string Problem()
		{
			if (string.IsNullOrWhiteSpace(Name) || Name.Length > LongestName) return "It has no proper name.";
			if (Rating < 0 || Rating > 9999) return "Its rating makes no sense.";
			if (!ArenaGrounds.Has(Ground)) return "It stands on a ground this version doesn't know.";
			return GemProblem() ?? BandProblem();
		}

		string GemProblem()
		{
			if (Gems.Count == 0) return "There isn't a gem on the field.";
			if (Gems.Count > Balance.ArenaGems) return $"It has more than {Balance.ArenaGems} gems.";
			if (Rocks.Count > Balance.ArenaRocks) return $"It has more than {Balance.ArenaRocks} rocks.";
			if (Gems.Any(g => !GemLibrary.TryGet(g.gem, out _))) return "It has a gem this version doesn't know.";
			if (Gems.Select(g => g.gem).Distinct().Count() != Gems.Count) return "It has the same gem twice.";
			if (Gems.Select(g => g.plot).Distinct().Count() != Gems.Count) return "Two of its gems share a plot.";

			ArenaGround ground = new(Ground);
			foreach ((string _, int plot) in Gems) if (!ground.IsPlot(plot)) return "One of its gems isn't on a plot.";
			foreach (int rock in Rocks) if (!ground.PlaceRock(rock)) return "One of its rocks can't lie there.";
			return null;
		}

		public string BandProblem()
		{
			if (Band.Length != Balance.ArenaWaves) return $"A warband has {Balance.ArenaWaves} waves.";
			if (Band.Any(w => w.IsEmpty)) return "The warband isn't complete.";
			if (Band.Any(w => !EnemyLibrary.TryGet(w.Enemy, out _))) return "It sends an enemy this version doesn't know.";
			if (Band.Select(w => w.Enemy).Distinct().Count() != Band.Length) return "It sends the same enemy twice.";
			if (Band.Count(w => w.Def.Role == EnemyRole.Elite) > Balance.ArenaElites) return "One elite is the most a warband can have.";
			if (Band.Count(w => w.Def.Role == EnemyRole.Boss) > Balance.ArenaBosses) return "One boss is the most a warband can have.";
			List<string> charms = Band.Where(w => w.Charm != "").Select(w => w.Charm).ToList();
			if (charms.Distinct().Count() != charms.Count) return "It uses the same charm twice.";
			foreach (ArenaWave wave in Band) if (!wave.CharmFits) return "One of its charms doesn't fit.";
			return null;
		}

		#endregion Rules

		#region As text

		const string Prefix = "GEMDUEL1.";
		const int LongestCode = 4000, MostBytes = 8000;

		/// <summary>One line, to send to a friend. Only letters, digits and - _ . so that no messenger mangles it.</summary>
		public string Code()
		{
			string body = Pack(Text());
			return $"{Prefix}{body}.{Check(body)}";
		}

		string Text() => Json.Write(new List<object>
		{
			Name, Rating, Ground,
			Gems.Select(g => new List<object> { g.gem, g.plot }).ToList(),
			Rocks, Band.Select(w => new List<object> { w.Enemy, w.Charm }).ToList(),
		});

		/// <summary>Decides the dice of a battle: what's fought with, and nothing about who.</summary>
		public string Essence() => Json.Write(new List<object> { Ground, Gems.OrderBy(g => g.plot).Select(g => new List<object> { g.gem, g.plot }).ToList(), Rocks, Band.Select(w => w.Enemy + "+" + w.Charm).ToList() });

		/// <summary>The code in a pasted text, whatever is around it. False, with the reason in player words, if there's none that can be played.</summary>
		public static bool TryRead(string text, out ArenaSetup setup, out string why)
		{
			setup = null;
			why = "That isn't a setup code. It starts with " + Prefix.TrimEnd('.') + ".";
			text = new string((text ?? "").Where(c => !char.IsWhiteSpace(c) && c != '\u200b').ToArray());
			int from = text.IndexOf(Prefix, StringComparison.OrdinalIgnoreCase);
			if (from < 0) return false;
			why = "That code is damaged. Copy the whole of it.";
			string rest = text.Substring(from + Prefix.Length);
			int dot = rest.IndexOf('.');
			if (dot <= 0 || dot > LongestCode || rest.Length < dot + 5) return false;
			string body = rest.Substring(0, dot);
			if (Check(body) != rest.Substring(dot + 1, 4).ToLowerInvariant()) return false;
			try
			{
				List<object> parts = (List<object>)Json.Read(Unpack(body));
				setup = new ArenaSetup
				{
					Name = Clean((string)parts[0]), Rating = Whole(parts[1]), Ground = (string)parts[2],
					Gems = ((List<object>)parts[3]).Cast<List<object>>().Select(g => ((string)g[0], Whole(g[1]))).ToList(),
					Rocks = ((List<object>)parts[4]).Select(Whole).ToList(),
					Band = ((List<object>)parts[5]).Cast<List<object>>().Select(w => new ArenaWave((string)w[0], (string)w[1])).ToArray(),
				};
			}
			// It comes from a stranger: whatever is wrong with it, it's only a bad code.
			catch (Exception e) when (e is FormatException or InvalidCastException or ArgumentException or InvalidDataException or IOException or NullReferenceException or OverflowException)
			{
				setup = null;
				return false;
			}
			why = setup.Problem();
			if (why == null) return true;
			setup = null;
			return false;
		}

		static int Whole(object number) => number is double d && d == Math.Floor(d) && Math.Abs(d) < 1e9 ? (int)d : throw new FormatException("Not a whole number");

		/// <summary>A name as it may be shown: one line, nothing that a label would take for markup.</summary>
		public static string Clean(string name)
		{
			string clean = new string((name ?? "").Where(c => !char.IsControl(c) && !char.IsSurrogate(c) && c != '<' && c != '>').ToArray()).Trim();
			return clean.Length > LongestName ? clean.Substring(0, LongestName).Trim() : clean;
		}

		static string Pack(string text)
		{
			byte[] bytes = Encoding.UTF8.GetBytes(text);
			using MemoryStream packed = new();
			using (DeflateStream deflate = new(packed, System.IO.Compression.CompressionLevel.Optimal)) deflate.Write(bytes, 0, bytes.Length);
			return Convert.ToBase64String(packed.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
		}

		static string Unpack(string body)
		{
			string base64 = body.Replace('-', '+').Replace('_', '/');
			using MemoryStream packed = new(Convert.FromBase64String(base64 + new string('=', (4 - base64.Length % 4) % 4)));
			using DeflateStream inflate = new(packed, CompressionMode.Decompress);
			byte[] bytes = new byte[MostBytes];
			int length = 0, got;
			while (length < bytes.Length && (got = inflate.Read(bytes, length, bytes.Length - length)) > 0) length += got;
			if (length == bytes.Length) throw new FormatException("Too long");
			return Encoding.UTF8.GetString(bytes, 0, length);
		}

		static string Check(string body)
		{
			uint hash = 2166136261;
			foreach (char c in body) hash = (hash ^ c) * 16777619;
			return ((hash >> 16) ^ (hash & 0xffff)).ToString("x4");
		}

		#endregion As text
	}

	/// <summary>One wave of a warband: who leads it, and the charm it carries.</summary>
	public class ArenaWave
	{
		public string Enemy = "", Charm = "";

		public ArenaWave() { }
		public ArenaWave(string enemy, string charm = "")
		{
			Enemy = enemy ?? "";
			Charm = charm ?? "";
		}

		public bool IsEmpty => Enemy == "";
		public EnemyDef Def => EnemyLibrary.TryGet(Enemy, out EnemyDef def) ? def : null;
		public bool CharmFits => Charm == "" || EnemyAffixes.All.FirstOrDefault(a => a.Id == Charm) is EnemyAffix { Rolls: true } charm && Def != null && charm.Fits(Def);

		/// <summary>Its groups, at the strength everybody's waves have. `index` is its place in the warband, which the enemies carry as their round.</summary>
		public List<WaveSpawn> Groups(int index, string ground)
		{
			List<string> affixes = new();
			if (Charm != "") affixes.Add(Charm);
			List<WaveSpawn> groups = WaveComposer.Band(Def, affixes, Balance.ArenaWaveSize);
			double strength = Balance.ArenaHealth * ArenaWeights.Of(Enemy, Charm, ground) / (double)Balance.HealthScale(index);
			foreach (WaveSpawn group in groups) group.HealthFactor *= strength;
			return groups;
		}

		/// <summary>The plain health of everybody in such groups, as they arrive.</summary>
		public static double HealthOf(List<WaveSpawn> groups, int index)
		{
			double total = 0;
			foreach (WaveSpawn group in groups)
			{
				double each = group.Enemy.Health * group.HealthFactor;
				foreach (string id in group.Affixes) each *= EnemyAffixes.Get(id).Health;
				total += each * group.Count;
			}
			return total * Balance.BaseHealth * (double)Balance.HealthScale(index);
		}
	}

	/// <summary>The grounds battles are fought on: the first map of every biome, whole, with its honeypot and nothing else on it.</summary>
	public static class ArenaGrounds
	{
		public static IReadOnlyList<ZoneDef> All => ZoneLibrary.All;
		public static bool Has(string id) => All.Any(z => z.Id == id);
		public static ZoneDef Get(string id) => All.First(z => z.Id == id);
		/// <summary>The stage of the main game that has this map.</summary>
		public static int StageOf(string id) => Get(id).Index * Balance.StagesPerZone;
		public static string KeyOf(string id) => Board.MapKeyFor(StageOf(id));
	}

	/// <summary>One of them by itself, without a board or anything on screen: for checking a setup, and for the house rivals to plan on.</summary>
	public class ArenaGround
	{
		public readonly Landmarks Marks;
		public Ways Ways { get; private set; }
		int rocks;

		public ArenaGround(string id)
		{
			string drawn = ArenaGrounds.Get(id).Maps[0];
			Marks = new Landmarks(MapSize.Of(drawn, MapSize.StepsToWhole(drawn)), drawn, Balance.MapWholeRound, null);
			Ways = new Ways(Marks);
		}

		public bool IsPlot(int name) => Marks.TryFind(name, out Vector2Int tile) && Marks.Map.GetTile(tile).Type == TileType.Buildable;
		public IEnumerable<Vector2Int> Plots => Marks.Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position);
		public IEnumerable<IReadOnlyList<Vector2Int>> Routes => Marks.Map.GetTilesOfType(TileType.Source).Select(s => (IReadOnlyList<Vector2Int>)Ways.RouteFrom(s.Position));

		public bool PlaceRock(int name) => Marks.TryFind(name, out Vector2Int tile) && PlaceRock(tile);

		/// <summary>By the board's own rules.</summary>
		public bool PlaceRock(Vector2Int tile)
		{
			if (rocks >= Balance.ArenaRocks || Marks.Map.GetTile(tile).Type != TileType.Floor || Marks.At(tile) != null) return false;
			Ways blocked = new(Marks, tile);
			if (Marks.Map.GetTilesOfType(TileType.Source).Any(s => !blocked.Reaches(s.Position))) return false;
			Marks.Map.SetTile(tile.x, tile.y, TileType.Rock);
			Ways = new Ways(Marks);
			rocks++;
			return true;
		}

		/// <summary>How long the walk would be with a rock here, or 0 if it can't lie there.</summary>
		public int LengthWithRock(Vector2Int tile)
		{
			if (rocks >= Balance.ArenaRocks || Marks.Map.GetTile(tile).Type != TileType.Floor || Marks.At(tile) != null) return 0;
			Ways blocked = new(Marks, tile);
			int length = 0;
			foreach (TileData source in Marks.Map.GetTilesOfType(TileType.Source))
			{
				if (!blocked.Reaches(source.Position)) return 0;
				length += blocked.RouteFrom(source.Position).Count;
			}
			return length;
		}
	}
}
