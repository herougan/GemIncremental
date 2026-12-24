using System.Collections.Generic;
using TowerDefence.Entity.Monster;
using UnityEngine;
using MonsterEntity = TowerDefence.Entity.Monster.Monster;

namespace TowerDefence.Entity
{
	/// <summary>
	/// Every Monster in play with its position read once per step, for everything that looks for targets.
	/// Reading a Transform crosses into native code; twenty Towers each doing it for sixty Monsters on
	/// every step was most of the cost of a busy wave. Kept up to date by EntityManager's Position
	/// Registry (Add/Remove) and CombatLoop (Refresh).
	/// </summary>
	public static class Battlefield
	{
		public class Walker
		{
			public MonsterEntity Monster;
			public Transform Transform;
			public MonsterController Controller;
			/// <summary>As of this step, or the last place it was seen if it has just gone.</summary>
			public Vector3 Position;
			/// <summary>Tiles left to the Core.</summary>
			public float Left;

			/// <summary>In play and not hidden: what an area hit reaches, and what a Tower may aim at.</summary>
			public bool CanBeHit => !Monster.HasLeftField && Monster.Targetable;

			internal void Look()
			{
				if (Transform != null) Position = Transform.position;
				Left = Controller != null ? Controller.RemainingDistance : float.MaxValue;
			}
		}

		static readonly List<Walker> walkers = new();
		static readonly Dictionary<IEntity, Walker> byEntity = new();

		public static IReadOnlyList<Walker> Walkers => walkers;

		public static Walker Of(IEntity entity) => entity != null && byEntity.TryGetValue(entity, out Walker walker) ? walker : null;

		internal static void Add(MonsterEntity monster, Transform transform)
		{
			Remove(monster);
			Walker walker = new Walker { Monster = monster, Transform = transform, Controller = transform.GetComponent<MonsterController>() };
			walker.Look();
			walkers.Add(walker);
			byEntity[monster] = walker;
		}

		internal static void Remove(MonsterEntity monster)
		{
			if (byEntity.Remove(monster, out Walker walker)) walkers.Remove(walker); // Order kept: it breaks targeting ties, and has to break them the same way every time.
		}

		public static void Refresh()
		{
			for (int i = 0; i < walkers.Count; i++) walkers[i].Look();
		}

		/// <summary>Squared distance on the ground: a flyer's height doesn't put it out of reach.</summary>
		public static float SqrDistance(Vector3 a, Vector3 b)
		{
			float x = a.x - b.x, z = a.z - b.z;
			return x * x + z * z;
		}

		/// <summary>Everything that can be hit within range, into a list from Borrow.</summary>
		public static void InRange(Vector3 centre, float range, List<Walker> into)
		{
			into.Clear();
			float reach = range * range;
			for (int i = 0; i < walkers.Count; i++)
			{
				Walker walker = walkers[i];
				if (SqrDistance(walker.Position, centre) <= reach && walker.CanBeHit) into.Add(walker);
			}
		}

		// One area hit can set off another (something explodes as it dies), so each needs a list of its own -
		// but only as many as are ever nested, not a new one per hit.
		static readonly Stack<List<Walker>> spare = new();
		public static List<Walker> Borrow() => spare.Count > 0 ? spare.Pop() : new List<Walker>();
		public static void Return(List<Walker> list)
		{
			list.Clear();
			spare.Push(list);
		}
	}
}
