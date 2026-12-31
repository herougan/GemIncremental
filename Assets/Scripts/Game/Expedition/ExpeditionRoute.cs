using System;
using System.Collections.Generic;
using System.Linq;

namespace GemTD
{
	public enum RoomKind { Fight, Elite, Boss, Shop, Camp, Curio, Chest }

	/// <summary>
	/// One act's rooms: three lanes, a row at a time, ending in the boss. Worked out from the run's seed
	/// alone, so it never has to be saved and looks the same after a restart.
	/// </summary>
	public class ExpeditionRoute
	{
		readonly RoomKind[,] rooms = new RoomKind[Balance.ExpeditionRows, Balance.ExpeditionLanes];
		/// <summary>Whether a room also leads one lane down (index 0) or up (index 1).</summary>
		readonly bool[,,] crossings = new bool[Balance.ExpeditionRows, Balance.ExpeditionLanes, 2];

		public const int BossRow = Balance.ExpeditionRows - 1;
		/// <summary>The boss is one room, in the middle.</summary>
		public const int BossLane = Balance.ExpeditionLanes / 2;

		public RoomKind this[int row, int lane] => rooms[row, lane];
		public static bool Exists(int row, int lane) => row >= 0 && row <= BossRow && lane >= 0 && lane < Balance.ExpeditionLanes && (row != BossRow || lane == BossLane);

		readonly OmenDef[,] omens = new OmenDef[Balance.ExpeditionRows, Balance.ExpeditionLanes];
		/// <summary>What's odd about the fight there, or null.</summary>
		public OmenDef OmenAt(int row, int lane) => omens[row, lane];

		public ExpeditionRoute(int seed, int act, int heat = 0)
		{
			Random random = new(unchecked(seed * 486187739 + act * 7919 + 17));
			for (int row = 0; row < Balance.ExpeditionRows; row++)
			{
				for (int lane = 0; lane < Balance.ExpeditionLanes; lane++) rooms[row, lane] = Fixed(row) ?? Deal(row, random);
				// Three of the same is no choice at all.
				while (Fixed(row) == null && rooms[row, 0] == rooms[row, 1] && rooms[row, 1] == rooms[row, 2]) rooms[row, random.Next(Balance.ExpeditionLanes)] = Deal(row, random);
			}
			// Every act has somewhere to spend dust and somewhere to earn a relic.
			Ensure(RoomKind.Shop, 1, random);
			Ensure(RoomKind.Elite, 2, random);

			for (int row = 0; row < BossRow - 1; row++)
			{
				for (int lane = 0; lane < Balance.ExpeditionLanes - 1; lane++)
				{
					// One diagonal between two lanes, never both: paths that cross can't be read.
					if (random.NextDouble() >= Balance.ExpeditionCrossing) continue;
					if (random.Next(2) == 0) crossings[row, lane, 1] = true;
					else crossings[row, lane + 1, 0] = true;
				}
			}
			// Dealt last and from dice of their own, so heat adds omens to a word's route without changing the rest of it.
			random = new(unchecked(seed * 16777619 + act * 104729 + 3));
			for (int row = 1; row < BossRow; row++)
			{
				for (int lane = 0; lane < Balance.ExpeditionLanes; lane++)
				{
					double roll = random.NextDouble();
					OmenDef omen = OmenLibrary.All[random.Next(OmenLibrary.All.Count)];
					if (rooms[row, lane] is RoomKind.Fight or RoomKind.Elite && roll < (heat >= Balance.HeatOmens ? Balance.OmenChanceHot : Balance.OmenChance)) omens[row, lane] = omen;
				}
			}
		}

		static RoomKind? Fixed(int row) =>
			row == BossRow ? RoomKind.Boss : row == Balance.ExpeditionCampRow ? RoomKind.Camp : row == Balance.ExpeditionChestRow ? RoomKind.Chest : row == 0 ? RoomKind.Fight : null;

		static RoomKind Deal(int row, Random random)
		{
			double roll = random.NextDouble() * Balance.ExpeditionRooms.Sum();
			RoomKind[] kinds = { RoomKind.Fight, RoomKind.Elite, RoomKind.Shop, RoomKind.Curio };
			for (int i = 0; i < kinds.Length; i++)
			{
				if ((roll -= Balance.ExpeditionRooms[i]) > 0) continue;
				// Nobody is ready for an elite after a single fight.
				return kinds[i] == RoomKind.Elite && row < 2 ? RoomKind.Fight : kinds[i];
			}
			return RoomKind.Fight;
		}

		void Ensure(RoomKind kind, int from, Random random)
		{
			for (int row = 0; row < Balance.ExpeditionRows; row++) for (int lane = 0; lane < Balance.ExpeditionLanes; lane++) if (rooms[row, lane] == kind) return;
			List<(int row, int lane)> free = new();
			for (int row = from; row < Balance.ExpeditionCampRow; row++)
			{
				if (Fixed(row) != null) continue;
				// Taking a fight away must not leave a row of three alike, and a fight is what there's most of.
				for (int lane = 0; lane < Balance.ExpeditionLanes; lane++) if (rooms[row, lane] == RoomKind.Fight && Enumerable.Range(0, Balance.ExpeditionLanes).Count(l => rooms[row, l] == kind) == 0) free.Add((row, lane));
			}
			if (free.Count == 0) free.Add((from, random.Next(Balance.ExpeditionLanes)));
			(int r, int l) at = free[random.Next(free.Count)];
			rooms[at.r, at.l] = kind;
		}

		/// <summary>Lanes of the next row a room leads to. From before the first row (row -1) that's all of them.</summary>
		public IEnumerable<int> Onward(int row, int lane)
		{
			if (row < 0) { for (int i = 0; i < Balance.ExpeditionLanes; i++) yield return i; yield break; }
			if (row >= BossRow) yield break;
			if (row == BossRow - 1) { yield return BossLane; yield break; }
			if (lane > 0 && crossings[row, lane, 0]) yield return lane - 1;
			yield return lane;
			if (lane < Balance.ExpeditionLanes - 1 && crossings[row, lane, 1]) yield return lane + 1;
		}
	}
}
