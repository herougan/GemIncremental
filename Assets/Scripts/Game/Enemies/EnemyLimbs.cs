using System;
using System.Collections.Generic;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Swings the legs, flaps the wings and turns the wheels of one enemy model, going by its parts' names
	/// (ArtSource/enemies/PARTS.md). A part that isn't there is simply not moved, so a stand-in shape is fine.
	/// Like EnemyBody, it runs on the distance walked and the simulation's clock and touches nothing but the model.
	/// </summary>
	public sealed class EnemyLimbs
	{
		/// <summary>Degrees.</summary>
		const float LegSwing = 30f, ArmSwing = 22f, GallopSwing = 34f, InsectSwing = 11f, WingBeat = 34f, FinBeat = 12f, TailSway = 20f, Nod = 4f, ArmFloat = 9f;
		const float InsectLift = 0.03f, Wriggle = 0.09f, Shudder = 0.008f, SpringStretch = 0.25f;
		const float RotorTurn = 900f, OrbitTurn = 60f;

		enum Move { Leg, Arm, Trot, Scuttle, Wing, Tail, Head, SideHead, Segment, Spring, Wheel, Track, Rotor }

		sealed class Part
		{
			public Transform Limb;
			public Vector3 Rest;
			public Move Move;
			/// <summary>+1 or -1: which half of the step it takes, or which side it's on.</summary>
			public float Side;
			/// <summary>For segments, how far down the body.</summary>
			public int Order;
		}

		readonly List<Part> parts = new();
		readonly string id;
		readonly bool flies, slides;

		public int Count => parts.Count;

		public EnemyLimbs(Transform model, EnemyDef def)
		{
			id = def.Id;
			flies = def.Body == "flyer";
			slides = def.Body is "ghost" or "floater" or "fish";
			Collect(model, def.Body == "insect");
			// The tail of a serpent is the end of its row of segments, not a thing that sways by itself.
			int segments = 0;
			foreach (Part part in parts) if (part.Move == Move.Segment) segments++;
			foreach (Part part in parts)
			{
				if (segments == 1 && part.Move == Move.Segment) part.Move = Move.Spring;
				if (segments > 1 && part.Move == Move.Tail) { part.Move = Move.Segment; part.Order = segments + 1; }
			}
		}

		void Collect(Transform under, bool insect)
		{
			for (int i = 0; i < under.childCount; i++)
			{
				Transform child = under.GetChild(i);
				if (Read(child.gameObject.name, insect, out Move move, out float side, out int order))
					parts.Add(new Part { Limb = child, Rest = child.localPosition, Move = move, Side = side, Order = order });
				Collect(child, insect);
			}
		}

		static bool Read(string name, bool insect, out Move move, out float side, out int order)
		{
			move = default;
			side = 1;
			order = 0;
			switch (name)
			{
				case "LegL": move = insect ? Move.Scuttle : Move.Leg; return true;
				case "LegR": move = insect ? Move.Scuttle : Move.Leg; side = -1; return true;
				case "LegB": move = Move.Leg; return true;
				case "LegFL": case "LegBR": move = Move.Trot; return true;
				case "LegFR": case "LegBL": move = Move.Trot; side = -1; return true;
				// Against the leg on the same side.
				case "ArmL": move = Move.Arm; side = -1; return true;
				case "ArmR": move = Move.Arm; return true;
				case "WingL": move = Move.Wing; side = -1; return true;
				case "WingR": move = Move.Wing; return true;
				case "Tail": move = Move.Tail; return true;
				case "Head": move = Move.Head; return true;
				case "HeadL": move = Move.SideHead; return true;
				case "HeadR": move = Move.SideHead; side = -1; return true;
			}
			if (name.StartsWith("Seg", StringComparison.Ordinal) && int.TryParse(name.Substring(3), out order)) { move = Move.Segment; return true; }
			if (name.StartsWith("Wheel", StringComparison.Ordinal)) { move = Move.Wheel; return true; }
			if (name.StartsWith("Track", StringComparison.Ordinal)) { move = Move.Track; side = name.EndsWith("L", StringComparison.Ordinal) ? 1 : -1; return true; }
			if (name.StartsWith("Rotor", StringComparison.Ordinal)) { move = Move.Rotor; order = name.Length > 5 && int.TryParse(name.Substring(5), out int n) ? n : 1; return true; }
			return false;
		}

		/// <param name="stride">Half-turns of the walk: one step for each whole number.</param>
		/// <param name="walked">Tiles.</param>
		/// <param name="age">Simulated seconds.</param>
		/// <param name="beat">How fast its wings go, in radians a second.</param>
		public void Swing(float stride, float walked, float age, float beat)
		{
			float step = Sin(stride * Mathf.PI), twice = Sin(stride * 2 * Mathf.PI), slow = Sin(age * 2.2f);
			foreach (Part part in parts)
			{
				Transform limb = part.Limb;
				if (limb == null) continue;
				float side = part.Side;
				switch (part.Move)
				{
					case Move.Leg: limb.localRotation = Quaternion.Euler(slides ? 8f * side * slow : LegSwing * side * step, 0, 0); break;
					case Move.Trot: limb.localRotation = Quaternion.Euler(GallopSwing * side * step, 0, 0); break;
					case Move.Arm: limb.localRotation = Quaternion.Euler(slides || flies ? ArmFloat * Sin(age * 2.6f + side) : ArmSwing * side * step, 0, 0); break;
					case Move.Scuttle:
						limb.localRotation = Quaternion.Euler(0, InsectSwing * side * step, 0);
						// Whichever set is swinging forward is off the ground.
						limb.localPosition = part.Rest + new Vector3(0, InsectLift * Mathf.Max(0, side * Sin(stride * Mathf.PI + Mathf.PI / 2)), 0);
						break;
					case Move.Wing: limb.localRotation = Quaternion.Euler(0, 0, side * (flies ? WingBeat : FinBeat) * Sin(age * (flies ? beat : 3f))); break;
					case Move.Tail: limb.localRotation = Quaternion.Euler(0, TailSway * Sin(age * 4f + stride), 0); break;
					case Move.Head: limb.localRotation = Quaternion.Euler(Nod * twice, Nod * slow, 0); break;
					case Move.SideHead: limb.localRotation = Quaternion.Euler(Nod * 2 * Sin(age * 3f + side * 1.4f), 0, 0); break;
					// A wave that runs from the head to the tail, wider the further back it gets.
					case Move.Segment: limb.localPosition = part.Rest + new Vector3(Wriggle * Mathf.Min(1, 0.35f + part.Order * 0.15f) * Sin(stride * Mathf.PI + age * 2f - part.Order * 0.8f), 0, 0); break;
					case Move.Spring: limb.localScale = new Vector3(1, 1 + SpringStretch * step, 1); break;
					// It rests on the ground, so its height is its radius.
					case Move.Wheel: limb.localRotation = Quaternion.Euler(Turn(walked / Mathf.Max(0.08f, part.Rest.y) * Mathf.Rad2Deg), 0, 0); break;
					case Move.Track: limb.localPosition = part.Rest + new Vector3(0, Shudder * side * Sin(walked * 60f), 0); break;
					case Move.Rotor: limb.localRotation = Rotor(part, walked, age); break;
				}
			}
		}

		Quaternion Rotor(Part part, float walked, float age) => id switch
		{
			"bust_roller" or "saw_roller" => Quaternion.Euler(Turn(walked / Mathf.Max(0.08f, part.Rest.y) * Mathf.Rad2Deg), 0, 0),
			"mineral_miner" => Quaternion.Euler(0, 0, Turn(age * RotorTurn * 0.6f)),
			"scout_drone" => Quaternion.Euler(0, Turn(age * RotorTurn * (part.Order % 2 == 0 ? -1 : 1)), 0),
			_ => Quaternion.Euler(0, Turn(age * OrbitTurn), 0),
		};

		static float Turn(float degrees) => degrees % 360f;
		static float Sin(float radians) => (float)Math.Sin(radians);
	}
}
