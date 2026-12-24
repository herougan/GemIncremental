using System.Collections.Generic;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The few marks enemies draw on the ground: a ring of beads for "this far", a marked spot for "here,
	/// soon". Made of little cubes (a primitive sphere is 768 triangles, far too many for this), reused
	/// rather than remade, and with a hard cap, so a busy wave can't slow a phone down. Purely for the eye: nothing in the rules reads it.
	/// </summary>
	public static class EnemyFx
	{
		public static readonly Color White = new(1f, 1f, 1f), Red = new(0.95f, 0.25f, 0.2f), Orange = new(1f, 0.55f, 0.15f),
			Yellow = new(1f, 0.85f, 0.25f), Green = new(0.45f, 0.85f, 0.35f), Cyan = new(0.45f, 0.85f, 1f),
			Violet = new(0.6f, 0.35f, 0.9f), Pink = new(1f, 0.6f, 0.8f), Grey = new(0.6f, 0.6f, 0.65f);

		public static Color ColourOf(ElementType element) => element switch
		{
			ElementType.Fire => Red,
			ElementType.Ice => Cyan,
			ElementType.Water => new Color(0.25f, 0.5f, 0.95f),
			ElementType.Nature => Green,
			ElementType.Poison => new Color(0.55f, 0.8f, 0.2f),
			ElementType.Electric => Yellow,
			ElementType.Dark => Violet,
			ElementType.Light => White,
			ElementType.Earth => new Color(0.6f, 0.45f, 0.3f),
			ElementType.Metal => Grey,
			ElementType.Gold => Orange,
			_ => White,
		};

		/// <summary>Off for simulations, and for a "fewer effects" setting.</summary>
		public static bool Enabled = true;

		public const int Beads = 8, MaxRings = 12;
		const float Height = 0.08f;

		sealed class RingOfBeads
		{
			public GameObject Root;
			public readonly Transform[] Beads = new Transform[EnemyFx.Beads];
			public readonly Renderer[] Skins = new Renderer[EnemyFx.Beads];
			public Vector3 At;
			public float Radius, Seconds, Age;
			/// <summary>A mark closes in on its spot; a ring opens out.</summary>
			public bool ClosesIn;
			public bool Busy;
		}

		static readonly List<RingOfBeads> rings = new();

		public static void Ring(Vector3 at, float radius, Color colour, float seconds) => Show(at, Mathf.Min(radius, 6f), colour, seconds, false);
		public static void Mark(Vector3 at, float radius, float seconds) => Show(at, radius, Red, seconds, true);
		public static void Puff(Vector3 at, Color colour) => Show(at, 0.5f, colour, 0.35f, false);

		static void Show(Vector3 at, float radius, Color colour, float seconds, bool closesIn)
		{
			if (!Enabled || seconds <= 0f) return;
			RingOfBeads ring = Free(closesIn);
			if (ring == null) return;
			ring.At = at;
			ring.Radius = radius;
			ring.Seconds = seconds;
			ring.Age = 0f;
			ring.ClosesIn = closesIn;
			ring.Busy = true;
			for (int i = 0; i < Beads; i++) ring.Skins[i].material.color = colour;
			Place(ring);
		}

		static RingOfBeads Free(bool important)
		{
			// A scene change destroys the beads but not this list.
			for (int i = rings.Count - 1; i >= 0; i--) if (rings[i].Root == null) rings.RemoveAt(i);
			for (int i = 0; i < rings.Count; i++) if (!rings[i].Busy) return rings[i];
			if (rings.Count < MaxRings) return Make();
			if (!important) return null;
			// A warning always gets through, over the oldest decoration.
			RingOfBeads oldest = null;
			for (int i = 0; i < rings.Count; i++) if (!rings[i].ClosesIn && (oldest == null || rings[i].Age > oldest.Age)) oldest = rings[i];
			return oldest;
		}

		static RingOfBeads Make()
		{
			RingOfBeads ring = new RingOfBeads { Root = new GameObject("Enemy ring") };
			for (int i = 0; i < Beads; i++)
			{
				GameObject bead = GameObject.CreatePrimitive(PrimitiveType.Cube);
				Object.Destroy(bead.GetComponent<Collider>());
				VisualAssets.Dress(bead); // Unity's default material is pink in a build.
				bead.transform.SetParent(ring.Root.transform, false);
				ring.Beads[i] = bead.transform;
				ring.Skins[i] = bead.GetComponent<Renderer>();
			}
			rings.Add(ring);
			return ring;
		}

		internal static void Tick(float dt)
		{
			for (int i = 0; i < rings.Count; i++)
			{
				RingOfBeads ring = rings[i];
				if (!ring.Busy || ring.Root == null) continue;
				ring.Age += dt;
				if (ring.Age >= ring.Seconds) ring.Busy = false;
				Place(ring);
			}
		}

		static void Place(RingOfBeads ring)
		{
			float t = Mathf.Clamp01(ring.Age / ring.Seconds);
			float radius = ring.ClosesIn ? ring.Radius * (1.6f - 1.1f * t) : ring.Radius * Mathf.Min(1f, 0.4f + 3f * t);
			// Finished ones wait out of sight for their next turn.
			float size = !ring.Busy ? 0f : ring.ClosesIn ? 0.14f : 0.12f * (1f - 0.7f * t);
			Vector3 scale = new Vector3(size, size, size);
			for (int i = 0; i < Beads; i++)
			{
				float angle = 2f * (float)System.Math.PI * i / Beads + (ring.ClosesIn ? t * 3f : 0f);
				ring.Beads[i].position = ring.Busy
					? new Vector3(ring.At.x + radius * (float)System.Math.Cos(angle), ring.At.y + Height, ring.At.z + radius * (float)System.Math.Sin(angle))
					: new Vector3(0f, -100f, 0f);
				ring.Beads[i].localScale = scale;
			}
		}

		public static int Showing
		{
			get
			{
				int busy = 0;
				for (int i = 0; i < rings.Count; i++) if (rings[i].Busy) busy++;
				return busy;
			}
		}

		internal static void Reset()
		{
			for (int i = 0; i < rings.Count; i++)
			{
				rings[i].Busy = false;
				if (rings[i].Root != null) Place(rings[i]);
			}
		}
	}
}
