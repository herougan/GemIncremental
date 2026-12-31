using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;

namespace GemTD
{
	/// <summary>Where a test's enemies come from.</summary>
	public enum LabWaves
	{
		/// <summary>The round's own, as WaveComposer makes them.</summary>
		Game,
		/// <summary>The rows the player put together, one a wave, over and over.</summary>
		Own,
		/// <summary>A crowd that can't be killed, for a minute: what the board deals, whoever wins.</summary>
		Dummies,
	}

	/// <summary>One wave of the player's own.</summary>
	[Serializable]
	public class LabRow
	{
		public string Enemy = "";
		public int Count = 8;
		/// <summary>Empty for none.</summary>
		public string Affix = "";
	}

	[Serializable]
	public class LabGem
	{
		public string Id = "";
		public int Level = 1;
		/// <summary>The plot, by the name that holds at every size of the map (Landmarks.ToName).</summary>
		public int Plot;
		/// <summary>Only mean something with the forge that made them, so only in a copy of the player's own board.</summary>
		public List<string> Runes = new();
		/// <summary>Which of the player's gems it is: the Hall of Champions knows its champion by this.</summary>
		public string Uid = "";
	}

	/// <summary>Everything a test depends on, in one piece: to keep, to go back to, and to hand to somebody else as a line of text.</summary>
	[Serializable]
	public class LabSetup
	{
		public string Name = "";
		/// <summary>The global round enemies are as strong as.</summary>
		public int Round;
		/// <summary>The stage whose map it is, and the furthest round that map has grown to.</summary>
		public int Stage, Size;
		/// <summary>The map was chosen, and stays when the round changes.</summary>
		public bool OwnMap;
		/// <summary>How many rounds in a row.</summary>
		public int Rounds = 1;
		/// <summary>Attack on top of everything else, as a power of ten.</summary>
		public double Power;
		/// <summary>With the forges, runes and places of the player's own game.</summary>
		public bool Mine;
		public LabWaves Waves;
		public List<LabRow> Rows = new();
		public string Dummy = "";
		public int Dummies = 10;
		public List<LabGem> Gems = new();
		public List<int> Rocks = new();

		public const int MostGems = 400, MostRows = 20, MostCount = 200, MostLevel = 20000, MostRound = 100000;
		public const double MostPower = 5000;

		public LabSetup Copy() => JsonUtility.FromJson<LabSetup>(JsonUtility.ToJson(this)).Tidy();

		/// <summary>The gems and rocks on a board as it stands.</summary>
		public static LabSetup Of(Board board, IEnumerable<GemInstance> gems)
		{
			LabSetup setup = new();
			setup.TakeBoard(board, gems);
			return setup;
		}

		public void TakeBoard(Board board, IEnumerable<GemInstance> gems)
		{
			Gems = gems.Select(g => new LabGem { Id = g.DefId, Level = g.Level, Plot = board.Marks.ToName(g.Tile), Runes = g.Runes.ToList(), Uid = g.Uid }).ToList();
			Rocks = board.Rocks.Select(board.Marks.ToName).ToList();
		}

		/// <summary>Whatever came from outside (an older version, a pasted line) brought within what the game can do.</summary>
		public LabSetup Tidy()
		{
			Name ??= "";
			if (Name.Length > 40) Name = Name.Substring(0, 40);
			Round = Math.Clamp(Round, 0, MostRound);
			Stage = Math.Clamp(Stage, 0, MostRound / Balance.RoundsPerStage);
			Size = Math.Clamp(Size, 0, MostRound);
			Rounds = Math.Clamp(Rounds, 1, Balance.RoundsPerStage);
			Power = double.IsNaN(Power) ? 0 : Math.Clamp(Power, -MostPower, MostPower);
			if (!Enum.IsDefined(typeof(LabWaves), Waves)) Waves = LabWaves.Game;
			Rows = (Rows ?? new()).Where(r => r != null && Knows(r.Enemy)).Take(MostRows).ToList();
			foreach (LabRow row in Rows)
			{
				row.Count = Math.Clamp(row.Count, 1, MostCount);
				if (EnemyAffixes.All.All(a => a.Id != row.Affix)) row.Affix = "";
			}
			if (!Knows(Dummy)) Dummy = "";
			Dummies = Math.Clamp(Dummies, 1, MostCount);
			Gems = (Gems ?? new()).Where(g => g != null && g.Id != null && GemLibrary.TryGet(g.Id, out _)).Take(MostGems).ToList();
			foreach (LabGem gem in Gems)
			{
				gem.Level = Math.Clamp(gem.Level, 1, MostLevel);
				gem.Runes ??= new List<string>();
			}
			Rocks ??= new List<int>();
			return this;
		}

		static bool Knows(string enemy) => EnemyLibrary.All.Any(e => e.Id == enemy);

		#region As a line of text

		const string Prefix = "GEMLAB1.";
		const int MostBytes = 1024 * 1024;

		public string ToCode()
		{
			LabSetup plain = Copy();
			plain.Mine = false; // Nobody else has this player's forges, and runes are nothing without them.
			foreach (LabGem gem in plain.Gems) { gem.Runes.Clear(); gem.Uid = ""; }
			byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(plain));
			using MemoryStream packed = new();
			using (DeflateStream deflate = new(packed, System.IO.Compression.CompressionLevel.Optimal, true)) deflate.Write(bytes, 0, bytes.Length);
			return Prefix + Convert.ToBase64String(packed.ToArray());
		}

		/// <summary>Null if that isn't a setup.</summary>
		public static LabSetup FromCode(string text)
		{
			string clean = new((text ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray()); // Chat apps wrap long lines.
			if (!clean.StartsWith(Prefix, StringComparison.Ordinal)) return null;
			try
			{
				using DeflateStream inflate = new(new MemoryStream(Convert.FromBase64String(clean.Substring(Prefix.Length))), CompressionMode.Decompress);
				using MemoryStream bytes = new();
				byte[] buffer = new byte[8192];
				for (int read; (read = inflate.Read(buffer, 0, buffer.Length)) > 0;)
				{
					bytes.Write(buffer, 0, read);
					if (bytes.Length > MostBytes) return null;
				}
				return JsonUtility.FromJson<LabSetup>(Encoding.UTF8.GetString(bytes.ToArray()))?.Tidy();
			}
			catch (Exception e) when (e is FormatException or InvalidDataException or IOException or ArgumentException) { return null; }
		}

		#endregion As a line of text
	}

	/// <summary>What one gem did in a test.</summary>
	[Serializable]
	public class LabShare
	{
		public string Id = "";
		public int Level;
		public Util.Maths.ddouble Damage;
		public int Hits;
	}

	/// <summary>Who got through, and how many.</summary>
	[Serializable]
	public class LabLeak { public string Enemy = ""; public int Count; }

	public enum LabKind { Test, Climb, Strength }

	/// <summary>How a test went. It keeps the setup it was made with, so any result can be gone back to.</summary>
	[Serializable]
	public class LabResult
	{
		public int Number;
		public LabKind Kind;
		public LabSetup Setup = new();
		public bool Held;
		/// <summary>The board was changed while it ran, so it says less than it seems to.</summary>
		public bool Touched;
		public int Cleared, Wave, Killed, Leaked;
		/// <summary>Share of the Core left.</summary>
		public double Core;
		/// <summary>Simulated seconds of fighting.</summary>
		public double Seconds;
		public Util.Maths.ddouble Damage;
		public List<LabShare> Gems = new();
		public List<LabLeak> Leaks = new();
		/// <summary>For a search: the last round held (-1 for none), or the power of ten that was enough. How many tries it took, and whether it stopped at its limit.</summary>
		public double Answer;
		public int Tries;
		public bool Open;

		public Util.Maths.ddouble PerSecond => Seconds > 0 ? Damage * (Util.Maths.ddouble)(1 / Seconds) : 0;
	}
}
