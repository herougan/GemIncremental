using System;
using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Monster;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// The conditions forge nodes and runes hang bonuses on: how many times over, or how much of, a bonus
	/// applies. The first group reads the gem and the board and feeds StatMods; the second reads the hit and
	/// feeds the damage tree. Everything answers 0 when what it needs isn't there yet.
	/// </summary>
	public static class Share
	{
		/// <summary>Tiles from the Core that count as near it.</summary>
		public const float CoreRadius = 3.5f;
		/// <summary>Fraction of health below which an enemy counts as nearly dead.</summary>
		public const double WoundedBelow = 0.3;

		#region The gem and the board

		static readonly Vector2Int[] sides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

		static IEnumerable<GemInstance> Placed => Game.Inventory?.OnBoard ?? Array.Empty<GemInstance>();
		static bool Beside(GemInstance a, GemInstance b) => a != b && Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1;

		public static double PerTenLevels(GemInstance gem) => gem.Level / 10;

		/// <summary>Different gem types on the board, this one included.</summary>
		public static double PerTypeOnBoard(GemInstance gem)
		{
			if (!gem.OnBoard) return 0;
			HashSet<string> types = new();
			foreach (GemInstance other in Placed) types.Add(other.DefId);
			return types.Count;
		}

		/// <summary>Other copies of this type on the board.</summary>
		public static double PerTwin(GemInstance gem)
		{
			if (!gem.OnBoard) return 0;
			int twins = 0;
			foreach (GemInstance other in Placed) if (other != gem && other.DefId == gem.DefId) twins++;
			return twins;
		}

		/// <summary>1 with a gem sharing an element on a touching tile.</summary>
		public static double BesideKin(GemInstance gem)
		{
			if (!gem.OnBoard) return 0;
			foreach (GemInstance other in Placed)
			{
				if (Beside(gem, other) && (IsOf(other.Def, gem.Def.Element) || IsOf(other.Def, gem.Def.Secondary))) return 1;
			}
			return 0;
		}

		/// <summary>1 with no gem on any touching tile.</summary>
		public static double Alone(GemInstance gem)
		{
			if (!gem.OnBoard) return 0;
			foreach (GemInstance other in Placed) if (Beside(gem, other)) return 0;
			return 1;
		}

		public static double BesideRock(GemInstance gem)
		{
			if (!gem.OnBoard || Game.Board == null) return 0;
			foreach (Vector2Int side in sides) if (Game.Board.HasRock(gem.Tile + side)) return 1;
			return 0;
		}

		/// <summary>1 within CoreRadius of where the routes end.</summary>
		public static double NearCore(GemInstance gem)
		{
			if (!gem.OnBoard || Game.Board?.Routes == null) return 0;
			foreach (IReadOnlyList<Vector2Int> route in Game.Board.Routes)
			{
				if (route.Count == 0) continue;
				Vector2Int away = route[route.Count - 1] - gem.Tile;
				if (away.x * away.x + away.y * away.y <= CoreRadius * CoreRadius) return 1;
			}
			return 0;
		}

		public static double PerTypeFound(GemInstance gem) => Game.Inventory?.DiscoveredCount ?? 0;
		public static double PerZoneCleared(GemInstance gem) => (Game.Run?.BestRound ?? 0) / Balance.RoundsPerZone;
		public static double HasTwoElements(GemInstance gem) => gem.Def.Secondary != ElementType.None ? 1 : 0;

		public static bool IsOf(GemDef def, ElementType element) => element != ElementType.None && (def.Element == element || def.Secondary == element);

		#endregion The gem and the board

		#region The hit

		// A Damage with no Target is a damage-per-second readout asking what a hit is worth in general, so
		// anything about the enemy answers 0 to it.

		public static double IsBig(GemInstance gem, Damage hit)
		{
			EnemyDef def = EnemyFactory.DefOf(hit.Target);
			bool big = def != null ? def.Role == EnemyRole.Elite || def.Role == EnemyRole.Boss : hit.Target?.Plan is MonsterPlan { IsBoss: true };
			return big ? 1 : 0;
		}

		public static double IsFlying(GemInstance gem, Damage hit) => EnemyFactory.DefOf(hit.Target) is { Flying: true } ? 1 : 0;

		/// <summary>Slowed, frozen, burning, poisoned, cursed...: carrying anything bad.</summary>
		public static double IsAfflicted(GemInstance gem, Damage hit)
		{
			if (hit.Target == null) return 0;
			if (hit.Target.Statuses.Count > 0) return 1;
			foreach (var buff in hit.Target.Buffs) if (!buff.IsPositive) return 1;
			return 0;
		}

		public static double IsWounded(GemInstance gem, Damage hit) => HealthLeft(hit.Target) < WoundedBelow ? 1 : 0;
		public static double IsUnhurt(GemInstance gem, Damage hit) => hit.Target != null && HealthLeft(hit.Target) >= 0.999 ? 1 : 0;

		public static double HitsWeakness(GemInstance gem, Damage hit)
		{
			EnemyDef def = EnemyFactory.DefOf(hit.Target);
			return def != null && def.Weakness.TryGetValue(hit.Element, out double taken) && taken > 1 ? 1 : 0;
		}

		/// <summary>The fraction of the Core's health that's gone.</summary>
		public static double CoreLost(GemInstance gem, Damage hit) => 1 - CoreLeft;
		public static double CoreWhole(GemInstance gem, Damage hit) => CoreLeft >= 0.999 ? 1 : 0;

		static double CoreLeft => Game.Run is { CoreMaxHealth: > 0 } run ? Math.Clamp(run.CoreHealth / run.CoreMaxHealth, 0, 1) : 1;

		static double HealthLeft(IEntity target)
		{
			if (target == null) return 1;
			ddouble most = target.GetStat(StatType.Health);
			return most > 0 ? ddouble.Ratio(target.StatBlock.GetCurrent(StatType.Health), most) : 1; // Never as doubles: late Health is past what one holds.
		}

		#endregion The hit
	}
}
