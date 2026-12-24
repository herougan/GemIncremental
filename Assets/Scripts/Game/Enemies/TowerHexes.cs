using System.Collections.Generic;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Everything enemies may do to a gem, in one place, so the limits in Balance ("Pressure on gems") hold
	/// however many enemies are at it. Three things only: less range, slower attacks, and out for a moment.
	/// The same kind never stacks: the strongest counts, and a gem that has been out gets a rest from it.
	/// Range and speed are ordinary StatMods, so forges, runes and auras keep adding up as they should.
	/// </summary>
	public static class TowerHexes
	{
		sealed class Hex
		{
			public Tower Tower;
			public Loss Range = new() { Stat = StatType.Range }, Speed = new() { Stat = StatType.AttackSpeed };
			public float DisabledLeft, RestLeft;
			public bool IsOver => Range.Left <= 0f && Speed.Left <= 0f && DisabledLeft <= 0f && RestLeft <= 0f;
		}

		sealed class Loss
		{
			public StatType Stat;
			public double Share;
			public float Left;
			IStatMod mod;

			public void Apply(Tower tower, double share, float seconds)
			{
				if (Left > 0f && share < Share) return;
				Left = Left > 0f && share == Share ? Mathf.Max(Left, seconds) : seconds;
				if (mod != null && share == Share) return;
				Lift(tower);
				Share = share;
				mod = new StatMod(1 - share, Stat, MathOperation.Multiply);
				tower.RegisterStatMod(mod);
			}

			public void Tick(Tower tower, float dt)
			{
				if (Left > 0f && (Left -= dt) <= 0f) Lift(tower);
			}

			public void Lift(Tower tower)
			{
				if (mod != null) tower.DeregisterStatMod(mod);
				mod = null;
				Share = 0;
			}
		}

		static readonly List<Hex> hexes = new();

		static Hex Find(Tower tower)
		{
			for (int i = 0; i < hexes.Count; i++) if (hexes[i].Tower == tower) return hexes[i];
			return null;
		}

		static Hex On(Tower tower)
		{
			Hex hex = Find(tower);
			if (hex == null) hexes.Add(hex = new Hex { Tower = tower });
			return hex;
		}

		/// <summary>How many gems are under some effect right now.</summary>
		public static int Count => hexes.Count;

		public static void Shorten(Tower tower, double share, float seconds)
		{
			if (tower == null || tower.HasLeftField || share <= 0) return;
			On(tower).Range.Apply(tower, System.Math.Min(share, Balance.MaxRangeLoss), seconds);
		}

		public static void Slow(Tower tower, double share, float seconds)
		{
			if (tower == null || tower.HasLeftField || share <= 0) return;
			On(tower).Speed.Apply(tower, System.Math.Min(share, Balance.MaxSpeedLoss), seconds);
		}

		public static bool IsResting(Tower tower)
		{
			Hex hex = Find(tower);
			return hex != null && (hex.RestLeft > 0f || hex.DisabledLeft > 0f);
		}

		/// <summary>False if it was knocked out too recently to be knocked out again.</summary>
		public static bool Disable(Tower tower, float seconds)
		{
			if (tower == null || tower.HasLeftField || IsResting(tower)) return false;
			Hex hex = On(tower);
			hex.DisabledLeft = Mathf.Min(seconds, Balance.MaxDisable);
			tower.Disabled = true;
			return true;
		}

		public static void ShortenNear(Vector3 at, float radius, double share, float seconds)
		{
			List<Tower> all = EnemyField.Towers;
			for (int i = 0; i < all.Count; i++) if (EnemyField.DistanceTo(all[i], at) <= radius) Shorten(all[i], share, seconds);
		}

		public static void SlowNear(Vector3 at, float radius, double share, float seconds)
		{
			List<Tower> all = EnemyField.Towers;
			for (int i = 0; i < all.Count; i++) if (EnemyField.DistanceTo(all[i], at) <= radius) Slow(all[i], share, seconds);
		}

		/// <summary>Whatever stands on the spot now, not whatever stood there when it was marked.</summary>
		public static bool DisableNear(Vector3 at, float radius, float seconds)
		{
			bool any = false;
			List<Tower> all = EnemyField.Towers;
			for (int i = 0; i < all.Count; i++) if (EnemyField.DistanceTo(all[i], at) <= radius) any |= Disable(all[i], seconds);
			return any;
		}

		internal static void Tick(float dt)
		{
			for (int i = hexes.Count - 1; i >= 0; i--)
			{
				Hex hex = hexes[i];
				hex.Range.Tick(hex.Tower, dt);
				hex.Speed.Tick(hex.Tower, dt);
				if (hex.DisabledLeft > 0f && (hex.DisabledLeft -= dt) <= 0f)
				{
					hex.Tower.Disabled = false;
					hex.RestLeft = Balance.DisableRest;
				}
				else if (hex.RestLeft > 0f) hex.RestLeft -= dt;

				if (hex.IsOver || hex.Tower.HasLeftField) hexes.RemoveAt(i);
			}
		}

		internal static void Reset()
		{
			foreach (Hex hex in hexes)
			{
				hex.Range.Lift(hex.Tower);
				hex.Speed.Lift(hex.Tower);
				hex.Tower.Disabled = false;
			}
			hexes.Clear();
		}
	}
}
