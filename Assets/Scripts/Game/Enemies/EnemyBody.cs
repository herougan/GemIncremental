using System.Collections.Generic;
using TowerDefence.Entity.Monster;
using UnityEngine;

namespace GemTD
{
	/// <summary>A look an enemy holds for a moment, over its usual way of moving.</summary>
	public enum EnemyPose { None, Buried, Faded, Heap, Curled, Casting }

	/// <summary>
	/// Makes one model move like what it is: hop, waddle, slither, flap. This moves the whole of it and
	/// EnemyLimbs its legs, wings and wheels. All from code, since the models have no bones, and all from the distance walked and the simulation's own clock, so it freezes and speeds up
	/// with the fight without knowing about either. Only ever touches the model under the enemy, never the
	/// enemy: nothing here can change a rule.
	/// </summary>
	public sealed class EnemyBody : MonoBehaviour
	{
		/// <summary>One body type's way of moving. Angles in degrees, lengths in tiles.</summary>
		sealed class Gait
		{
			/// <summary>Height it floats at, and how far it drifts up and down there.</summary>
			public float Hover, Drift, DriftSpeed = 2f;
			/// <summary>Steps per tile walked.</summary>
			public float Stride = 1.5f;
			public float Bounce, Roll, Yaw, Pitch, Squash;
		}

		static readonly Dictionary<string, Gait> gaits = new()
		{
			["blob"] = new Gait { Stride = 1.1f, Bounce = 0.22f, Squash = 0.22f },
			["biped"] = new Gait { Stride = 1.6f, Bounce = 0.06f, Roll = 8f },
			["quadruped"] = new Gait { Stride = 1.2f, Bounce = 0.12f, Pitch = 9f },
			["plant"] = new Gait { Stride = 1.0f, Bounce = 0.04f, Roll = 11f, Yaw = 6f },
			["flyer"] = new Gait { Hover = 0.95f, Drift = 0.08f, DriftSpeed = 9f, Stride = 0.5f, Roll = 7f },
			["insect"] = new Gait { Stride = 3.2f, Bounce = 0.03f, Yaw = 5f },
			["golem"] = new Gait { Stride = 0.9f, Bounce = 0.09f, Roll = 5f, Squash = 0.03f },
			["serpent"] = new Gait { Stride = 1.0f, Yaw = 20f, Squash = 0.05f },
			["floater"] = new Gait { Hover = 0.4f, Drift = 0.12f, DriftSpeed = 2.2f, Stride = 0.4f, Roll = 4f, Squash = 0.05f },
			["fish"] = new Gait { Hover = 0.3f, Drift = 0.05f, DriftSpeed = 3f, Stride = 1.4f, Yaw = 14f },
			["mollusc"] = new Gait { Stride = 1.0f, Squash = 0.16f },
			["ghost"] = new Gait { Hover = 0.3f, Drift = 0.09f, DriftSpeed = 1.6f, Stride = 0.5f, Yaw = 7f, Roll = 3f },
			["vehicle"] = new Gait { Stride = 6f, Bounce = 0.012f, Pitch = 0.8f },
			["robot"] = new Gait { Stride = 1.3f, Bounce = 0.05f, Yaw = 4f, Roll = 3f },
		};

		public static bool Knows(string body) => gaits.ContainsKey(body);

		EnemyUnit unit;
		MonsterController walker;
		Transform pivot;
		readonly List<Renderer> skins = new();
		readonly List<Color> colours = new();
		Gait gait;
		EnemyLimbs limbs;
		float size, targetSize, yaw, offbeat, flying;
		bool flashing;

		EnemyPose pose;
		float poseEnds, flashEnds, hopEnds, hopLength;
		Color flash, tint;
		float tintAmount;

		public void Init(EnemyUnit unit, Transform pivot, float size)
		{
			this.unit = unit;
			this.pivot = pivot;
			this.size = targetSize = size;
			walker = unit.Body;
			gait = gaits.TryGetValue(unit.Def.Body, out Gait known) ? known : gaits["biped"];
			flying = gait.Hover;
			offbeat = (unit.Seed & 0xFFFF) * 0.618034f % 1f;
			Collect(pivot);
			limbs = new EnemyLimbs(pivot, unit.Def);
			Face(1f);
			Place();
		}

		void Collect(Transform part)
		{
			Renderer skin = part.GetComponent<Renderer>();
			if (skin != null) skins.Add(skin);
			for (int i = 0; i < part.childCount; i++) Collect(part.GetChild(i));
		}

		#region What behaviours ask of it

		public void Hold(EnemyPose pose, float seconds)
		{
			this.pose = pose;
			poseEnds = unit.Age + seconds;
		}

		public void Flash(Color colour)
		{
			flash = colour;
			flashEnds = unit.Age + 0.15f;
			Paint();
		}

		/// <summary>Stays until the next one. 0 is its own colour, 1 all paint.</summary>
		public void Tint(Color colour, float amount)
		{
			tint = colour;
			tintAmount = amount;
			Paint();
		}

		public void Resize(float times) => targetSize *= times;

		/// <summary>In the air for this long, for enemies whose walk really does stop and start.</summary>
		public void Bound(float seconds)
		{
			hopLength = seconds;
			hopEnds = unit.Age + seconds;
		}

		public void TakeOff() => gait = gaits["flyer"];

		#endregion What behaviours ask of it

		void Update()
		{
			if (unit == null || pivot == null) return;
			Face(0.2f);
			size += (targetSize - size) * 0.15f;
			flying += (gait.Hover - flying) * 0.1f;
			if (pose != EnemyPose.None && unit.Age >= poseEnds) pose = EnemyPose.None;
			if (flashing && unit.Age >= flashEnds) Paint();
			Place();
		}

		void Face(float turn)
		{
			Vector3 heading = walker.Heading;
			float difference = (Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg - yaw) % 360f;
			if (difference > 180f) difference -= 360f;
			else if (difference < -180f) difference += 360f;
			yaw += difference * turn;
		}

		void Place()
		{
			// One full swing per two steps, so left and right come out as a waddle and up comes out twice.
			float swing = (float)System.Math.Sin((walker.Walked * gait.Stride + offbeat) * System.Math.PI), up = Mathf.Abs(swing);

			float height = flying + gait.Bounce * up;
			if (gait.Drift > 0f) height += gait.Drift * (float)System.Math.Sin((unit.Age + offbeat) * gait.DriftSpeed);
			if (hopLength > 0f && unit.Age < hopEnds) height += 0.55f * (float)System.Math.Sin(System.Math.PI * (hopEnds - unit.Age) / hopLength);

			float tall = 1f + gait.Squash * (up - 0.5f), wide = 1f - gait.Squash * 0.5f * (up - 0.5f), spin = 0f;
			switch (pose)
			{
				case EnemyPose.Buried: height -= 0.35f; tall *= 0.25f; break;
				case EnemyPose.Faded: tall *= 1.1f; wide *= 0.55f; break;
				case EnemyPose.Heap: height = 0f; tall *= 0.2f; wide *= 1.25f; break;
				case EnemyPose.Curled: tall *= 0.6f; wide *= 1.1f; spin = unit.Age * 500f % 360f; break;
				case EnemyPose.Casting: height += 0.05f; tall *= 1f + 0.06f * (float)System.Math.Sin(unit.Age * 14f); break;
			}

			Vector3 at = walker.transform.position;
			pivot.position = new Vector3(at.x, at.y + height * size, at.z);
			pivot.rotation = Quaternion.Euler(gait.Pitch * swing, yaw + gait.Yaw * swing + spin, gait.Roll * swing);
			pivot.localScale = new Vector3(wide * size, tall * size, wide * size);
			limbs.Swing(walker.Walked * gait.Stride + offbeat, walker.Walked, unit.Age + offbeat, gait.DriftSpeed);
		}

		void Paint()
		{
			// Colours are read the first time they're needed: touching .material gives a Renderer its own
			// copy, and most enemies live and die in the colours they came in.
			if (colours.Count == 0) for (int i = 0; i < skins.Count; i++) colours.Add(skins[i].material.color);
			flashing = unit.Age < flashEnds;
			for (int i = 0; i < skins.Count; i++)
			{
				Color colour = Mix(colours[i], tint, tintAmount);
				skins[i].material.color = flashing ? Mix(colour, flash, 0.7f) : colour;
			}
		}

		static Color Mix(Color a, Color b, float t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a);

		// Materials made by Paint belong to this enemy alone, and Unity doesn't collect them by itself.
		void OnDestroy()
		{
			if (colours.Count == 0) return;
			for (int i = 0; i < skins.Count; i++) if (skins[i] != null) Destroy(skins[i].material);
		}
	}
}
