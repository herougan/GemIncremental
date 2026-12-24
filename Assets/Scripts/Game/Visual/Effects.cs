using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// What anyone may ask to see. Every call is safe at any time and from anywhere: with no VisualDirector
	/// running (a test, a simulation, a menu) or with a shader missing, it simply draws nothing.
	/// Most effects need no call at all - VisualDirector listens to GameEvents and asks for them itself.
	/// </summary>
	public static class Effects
	{
		static VisualDirector Stage => VisualDirector.Live;
		/// <summary>False when nothing would be drawn, for a caller with a stand-in of its own.</summary>
		public static bool Live => Stage != null;
		/// <summary>Time is frozen, so the world's own effects hang in the air.</summary>
		public static bool WorldStopped => Stage != null && Stage.WorldStopped;

		static void Emit(FxBurst burst) => Stage?.Particles.Emit(burst);
		static readonly Vector3 up = new Vector3(0, 1, 0);

		#region Shots

		/// <summary>The flash as a shot leaves.</summary>
		public static void Muzzle(ElementType element, Vector3 at)
		{
			if (!Live) return;
			ElementStyle style = ElementStyle.Of(element);
			Emit(new FxBurst { Kind = FxKind.Glint, At = at, Count = 1, Color = style.Hot, Size = 0.4f, Life = 0.16f });
			Emit(new FxBurst { Kind = FxKind.Dot, At = at, Count = 3, Color = style.Main, Until = style.Hot, Size = 0.16f, Speed = 1.2f, Life = 0.25f, Radius = 0.05f });
		}

		/// <summary>A hit landing.</summary>
		public static void Impact(ElementType element, Vector3 at, bool crit = false)
		{
			if (!Live) return;
			ElementStyle style = ElementStyle.Of(element);
			Emit(new FxBurst { Kind = FxKind.Dot, At = at, Count = 1, Color = style.Hot, Size = crit ? 0.7f : 0.45f, Life = 0.14f });
			Emit(new FxBurst { Kind = style.Bit, At = at, Count = crit ? 9 : 5, Color = style.Main, Until = style.Hot, Size = SizeOf(style.Bit) * (crit ? 1.25f : 1), Speed = crit ? 3.2f : 2.2f, Life = 0.45f, Radius = 0.08f, Lift = LiftOf(style.Bit), Flat = 0.3f });
			if (!crit) return;
			Emit(new FxBurst { Kind = FxKind.Glint, At = at + up * 0.15f, Count = 1, Color = Color.white, Size = 0.9f, Life = 0.24f });
			Emit(new FxBurst { Kind = FxKind.Spark, At = at, Count = 5, Color = style.Hot, Size = 0.09f, Speed = 5, Life = 0.25f });
		}

		/// <summary>A beam, or one jump of a chain: lightning is jagged, the rest are straight.</summary>
		public static void Line(ElementType element, Vector3 from, Vector3 to, float width = 0.16f)
		{
			if (!Live) return;
			ElementStyle style = ElementStyle.Of(element);
			Stage.Lines.Draw(from, to, style.Main, style.Jagged ? width * 1.3f : width, style.Jagged ? 0.17f : 0.2f, style.Jagged);
		}

		/// <summary>A chain through several points in turn.</summary>
		public static void Chain(ElementType element, IReadOnlyList<Vector3> points)
		{
			if (points == null) return;
			for (int i = 1; i < points.Count; i++) Line(element, points[i - 1], points[i]);
		}

		/// <summary>Everything within the radius was struck at once: a pulse from a gem, or a splash.</summary>
		public static void Burst(ElementType element, Vector3 centre, float radius)
		{
			if (!Live) return;
			ElementStyle style = ElementStyle.Of(element);
			Ring(centre, radius, style.Main, 0.4f);
			Emit(new FxBurst { Kind = style.Bit, At = centre + up * 0.2f, Count = 4 + Mathf.RoundToInt(radius * 3), Color = style.Main, Until = style.Hot, Size = SizeOf(style.Bit), Speed = radius * 2.6f, Life = 0.45f, Radius = 0.15f, Lift = LiftOf(style.Bit), Flat = 0.85f });
		}

		/// <summary>A ring opening out over the ground, in any colour: "this far", "something happened here".</summary>
		public static void Ring(Vector3 at, float radius, Color colour, float seconds = 0.45f) =>
			Emit(new FxBurst { Kind = FxKind.Ring, At = at + up * 0.12f, Count = 1, Color = colour, Size = radius * 2, Life = seconds });

		#endregion Shots

		#region Enemies

		/// <summary>A status at work on an enemy: called a few times a second for as long as it lasts.</summary>
		public static void Status(StatusType status, ModelLook on)
		{
			if (!Live || on == null) return;
			switch (status)
			{
				case StatusType.Burn:
					Emit(new FxBurst { Kind = FxKind.Dot, At = on.Middle, Count = 3, Color = ElementStyle.Of(ElementType.Fire).Main, Until = ElementStyle.Of(ElementType.Fire).Hot, Size = 0.42f, Speed = 0.3f, Lift = 1.2f, Life = 0.5f, Radius = 0.3f });
					break;
				case StatusType.Poison:
					Emit(new FxBurst { Kind = FxKind.Bubble, At = on.Middle, Count = 2, Color = ElementStyle.Of(ElementType.Poison).Main, Size = 0.24f, Speed = 0.3f, Lift = 0.7f, Life = 0.7f, Radius = 0.34f });
					break;
				case StatusType.Freeze:
					Emit(new FxBurst { Kind = FxKind.Glint, At = on.Middle, Count = 1, Color = ElementStyle.Of(ElementType.Ice).Hot, Size = 0.45f, Life = 0.45f, Radius = 0.4f });
					break;
				case StatusType.Slow:
					Emit(new FxBurst { Kind = FxKind.Dot, At = on.transform.position + up * 0.08f, Count = 1, Color = ElementStyle.Of(ElementType.Ice).Main, Size = 0.3f, Speed = 0.25f, Life = 0.5f, Radius = 0.32f, Flat = 1 });
					break;
				case StatusType.Stun:
				case StatusType.Paralyse:
					Emit(new FxBurst { Kind = FxKind.Glint, At = on.Top + up * 0.1f, Count = 2, Color = ElementStyle.Of(ElementType.Electric).Main, Size = 0.36f, Speed = 0.35f, Life = 0.4f, Radius = 0.28f, Flat = 1 });
					break;
				case StatusType.Curse:
				case StatusType.Weak:
					Emit(new FxBurst { Kind = FxKind.Puff, At = on.Middle, Count = 1, Color = Faded(ElementStyle.Of(ElementType.Dark).Deep, 0.55f), Size = 0.3f, Speed = 0.2f, Lift = 0.4f, Life = 0.7f, Radius = 0.2f });
					break;
				case StatusType.Charm:
				case StatusType.Confuse:
					Emit(new FxBurst { Kind = FxKind.Glint, At = on.Top, Count = 1, Color = ElementStyle.Hex(0xFF8AC8), Size = 0.26f, Lift = 0.5f, Life = 0.6f, Radius = 0.2f });
					break;
			}
		}

		/// <summary>A burn or poison taking its toll: the damage tick itself, on top of the flames or bubbles that show the status is on.</summary>
		public static void StatusHurt(StatusType status, Vector3 at)
		{
			if (!Live) return;
			Vector3 middle = at + up * 0.45f;
			if (status == StatusType.Burn)
			{
				ElementStyle fire = ElementStyle.Of(ElementType.Fire);
				Emit(new FxBurst { Kind = FxKind.Dot, At = middle, Count = 1, Color = fire.Main, Size = 0.7f, Life = 0.2f });
				Emit(new FxBurst { Kind = FxKind.Puff, At = middle + up * 0.2f, Count = 1, Color = Faded(fire.Deep, 0.45f), Size = 0.3f, Speed = 0.2f, Lift = 0.9f, Life = 0.6f, Radius = 0.1f });
			}
			else
			{
				ElementStyle poison = ElementStyle.Of(ElementType.Poison);
				Emit(new FxBurst { Kind = FxKind.Drop, At = middle, Count = 3, Color = poison.Main, Until = poison.Hot, Size = 0.17f, Speed = 1, Lift = 1.3f, Life = 0.45f, Radius = 0.15f });
			}
		}

		/// <summary>An enemy bursting. Where it stood on the ground.</summary>
		public static void Death(EnemyDef def, Vector3 at)
		{
			if (!Live) return;
			ElementStyle style = ElementStyle.Of(def?.Element ?? ElementType.None);
			float size = BulkOf(def);
			Vector3 middle = at + up * (0.35f * size);
			Emit(new FxBurst { Kind = FxKind.Puff, At = middle, Count = Mathf.RoundToInt(3 * size), Color = Faded(Color.Lerp(style.Deep, Color.white, 0.45f), 0.8f), Size = 0.5f * size, Speed = 1.1f * size, Life = 0.55f, Radius = 0.12f * size, Lift = 0.5f });
			Emit(new FxBurst { Kind = FxKind.Chunk, At = middle, Count = Mathf.RoundToInt(4 * size), Color = style.Main, Until = style.Deep, Size = 0.14f * size, Speed = 2.4f, Life = 0.7f, Radius = 0.1f * size, Lift = 2.4f });
			Emit(new FxBurst { Kind = style.Bit, At = middle, Count = Mathf.RoundToInt(5 * size), Color = style.Main, Until = style.Hot, Size = SizeOf(style.Bit) * 1.2f, Speed = 2.6f, Life = 0.55f, Radius = 0.12f, Lift = LiftOf(style.Bit) });
			if (def == null || def.Role != EnemyRole.Boss && def.Role != EnemyRole.Elite) return;

			bool boss = def.Role == EnemyRole.Boss;
			Emit(new FxBurst { Kind = FxKind.Ring, At = at + up * 0.1f, Count = 1, Color = style.Main, Size = boss ? 6 : 3, Life = 0.6f });
			Emit(new FxBurst { Kind = FxKind.Coin, At = middle, Count = boss ? 16 : 6, Color = ElementStyle.Of(ElementType.Gold).Main, Size = 0.2f, Speed = 2.2f, Life = 1, Lift = 4, Radius = 0.2f });
			Stage.Shake.Knock(boss ? 0.8f : 0.3f);
		}

		/// <summary>An enemy has just come in. Only a boss makes an entrance.</summary>
		public static void Arrived(EnemyDef def, Vector3 at)
		{
			if (!Live || def.Role != EnemyRole.Boss) return;
			ElementStyle style = ElementStyle.Of(def.Element);
			Emit(new FxBurst { Kind = FxKind.Ring, At = at + up * 0.1f, Count = 1, Color = style.Main, Size = 7, Life = 0.9f });
			Emit(new FxBurst { Kind = FxKind.Ring, At = at + up * 0.12f, Count = 1, Color = style.Hot, Size = 4, Life = 0.6f });
			Emit(new FxBurst { Kind = FxKind.Puff, At = at + up * 0.15f, Count = 12, Color = Faded(style.Deep, 0.7f), Size = 0.8f, Speed = 3, Life = 0.9f, Radius = 0.4f, Flat = 1 });
			Emit(new FxBurst { Kind = FxKind.Chunk, At = at + up * 0.1f, Count = 10, Color = style.Deep, Until = style.Main, Size = 0.18f, Speed = 2.5f, Life = 0.9f, Radius = 0.4f, Lift = 4 });
			Stage.Shake.Knock(0.9f);
		}

		/// <summary>An enemy got through to the Core.</summary>
		public static void CoreHit(EnemyDef def, Vector3 at)
		{
			if (!Live) return;
			bool heavy = def != null && (def.Role == EnemyRole.Boss || def.Role == EnemyRole.Elite);
			Color red = ElementStyle.Hex(0xFF4030);
			Emit(new FxBurst { Kind = FxKind.Ring, At = at + up * 0.2f, Count = 1, Color = red, Size = heavy ? 4 : 2.4f, Life = 0.45f });
			Emit(new FxBurst { Kind = FxKind.Spark, At = at + up * 0.4f, Count = heavy ? 18 : 9, Color = red, Until = ElementStyle.Hex(0xFFD0A0), Size = 0.1f, Speed = 5, Life = 0.4f });
			Stage.Wash.Hurt(heavy ? 1 : 0.55f);
			Stage.Shake.Knock(heavy ? 0.9f : 0.45f);
		}

		static float BulkOf(EnemyDef def) => def == null ? 1 : def.Role switch { EnemyRole.Boss => 2.6f, EnemyRole.Elite => 1.6f, EnemyRole.Special => 1.15f, _ => 1 };

		#endregion Enemies

		#region What the player does

		// All Live: every one of these can be done while time is frozen, and still deserves an answer.

		public static void GemPlaced(GemInstance gem, Vector3 at)
		{
			if (!Live) return;
			ElementStyle style = ElementStyle.Of(gem.Def.Element);
			Dust(at, 6, 0.32f);
			Emit(new FxBurst { Kind = FxKind.Ring, At = at + up * 0.08f, Count = 1, Color = style.Main, Size = 1.7f, Life = 0.4f, Live = true });
			Emit(new FxBurst { Kind = FxKind.Glint, At = at + up * 0.7f, Count = 3, Color = style.Hot, Size = 0.3f, Speed = 0.6f, Life = 0.4f, Radius = 0.25f, Live = true });
			LookOf(gem)?.Land();
		}

		public static void GemLevelled(GemInstance gem, Vector3 at)
		{
			if (!Live) return;
			ElementStyle style = ElementStyle.Of(gem.Def.Element);
			Emit(new FxBurst { Kind = FxKind.Ring, At = at + up * 0.35f, Count = 1, Color = style.Hot, Size = 1.3f, Life = 0.45f, Live = true });
			Emit(new FxBurst { Kind = FxKind.Spark, At = at + up * 0.2f, Count = 7, Color = style.Main, Until = style.Hot, Size = 0.09f, Speed = 0.5f, Lift = 3.4f, Life = 0.45f, Radius = 0.3f, Flat = 1, Live = true });
			LookOf(gem)?.Swell();
		}

		/// <summary>Two or more gems becoming one. The higher the tier, the more there is to see.</summary>
		public static void GemFused(GemInstance gem, Vector3 at)
		{
			if (!Live) return;
			ElementStyle style = ElementStyle.Of(gem.Def.Element);
			Color second = gem.Def.Secondary != ElementType.None ? ElementStyle.Of(gem.Def.Secondary).Main : style.Hot;
			int tier = Mathf.Clamp(gem.Def.Tier, 1, 7);
			Vector3 heart = at + up * 0.65f;
			Emit(new FxBurst { Kind = FxKind.Dot, At = heart, Count = 1, Color = style.Hot, Size = 1 + 0.25f * tier, Life = 0.3f, Live = true });
			Emit(new FxBurst { Kind = FxKind.Shard, At = heart, Count = 5 + 2 * tier, Color = style.Main, Until = second, Size = 0.2f, Speed = 2 + 0.3f * tier, Life = 0.8f, Radius = 0.1f, Lift = 1.6f, Live = true });
			Emit(new FxBurst { Kind = FxKind.Glint, At = heart, Count = 2 + tier, Color = style.Hot, Size = 0.4f, Speed = 1.5f, Life = 0.6f, Radius = 0.3f, Live = true });
			for (int i = 0; i < 1 + tier / 2; i++)
				Emit(new FxBurst { Kind = FxKind.Ring, At = at + up * (0.1f + 0.25f * i), Count = 1, Color = i % 2 == 0 ? style.Main : second, Size = 1.6f + 0.35f * tier - 0.3f * i, Life = 0.45f + 0.12f * i, Live = true });
			if (tier >= 5)
			{
				Emit(new FxBurst { Kind = FxKind.Spark, At = at + up * 0.3f, Count = 6 * (tier - 3), Color = style.Hot, Until = second, Size = 0.11f, Speed = 0.8f, Lift = 6, Life = 0.7f, Radius = 0.35f, Flat = 1, Live = true });
				Stage.Shake.Knock(0.2f + 0.1f * (tier - 4));
			}
			LookOf(gem)?.Swell();
		}

		public static void RockPlaced(Vector3 at)
		{
			if (!Live) return;
			Dust(at, 8, 0.42f);
			Emit(new FxBurst { Kind = FxKind.Chunk, At = at + up * 0.1f, Count = 5, Color = ElementStyle.Hex(0x8B8378), Until = ElementStyle.Hex(0x5F584F), Size = 0.11f, Speed = 1.6f, Life = 0.5f, Radius = 0.3f, Lift = 1.6f, Live = true });
			Stage.Shake.Knock(0.25f);
		}

		static void Dust(Vector3 at, int count, float size) =>
			Emit(new FxBurst { Kind = FxKind.Puff, At = at + up * 0.06f, Count = count, Color = ElementStyle.Hex(0xD9CDB4, 0.6f), Size = size, Speed = 1.6f, Life = 0.5f, Radius = 0.3f, Flat = 1, Live = true });

		static GemLook LookOf(GemInstance gem)
		{
			Tower tower = GemFactory.TowerOf(gem);
			Transform place = tower != null ? EntityManager.GetTransform(tower) : null;
			return place != null ? place.GetComponentInChildren<GemLook>() : null;
		}

		#endregion What the player does

		#region Moments

		/// <summary>A small cheer over the Core: a stage cleared.</summary>
		public static void StageCleared(Vector3 core)
		{
			if (!Live) return;
			ElementStyle gold = ElementStyle.Of(ElementType.Gold);
			Emit(new FxBurst { Kind = FxKind.Ring, At = core + up * 0.15f, Count = 1, Color = gold.Main, Size = 4, Life = 0.7f, Live = true });
			Emit(new FxBurst { Kind = FxKind.Glint, At = core + up * 0.8f, Count = 10, Color = gold.Main, Until = gold.Hot, Size = 0.4f, Speed = 2, Life = 0.8f, Radius = 0.3f, Lift = 1, Live = true });
		}

		static readonly ElementType[] confetti = { ElementType.Fire, ElementType.Ice, ElementType.Nature, ElementType.Electric, ElementType.Dark };

		/// <summary>A whole zone cleared, and the next one open: the five elements thrown into the air.</summary>
		public static void ZoneUnlocked(Vector3 core)
		{
			if (!Live) return;
			StageCleared(core);
			foreach (ElementType element in confetti)
			{
				ElementStyle style = ElementStyle.Of(element);
				Emit(new FxBurst { Kind = FxKind.Shard, At = core + up * 0.6f, Count = 9, Color = style.Main, Until = style.Hot, Size = 0.2f, Speed = 3, Life = 1.6f, Radius = 0.2f, Lift = 6.5f, Live = true });
			}
			Emit(new FxBurst { Kind = FxKind.Ring, At = core + up * 0.1f, Count = 1, Color = Color.white, Size = 9, Life = 1.1f, Live = true });
			Stage.Shake.Knock(0.4f);
		}

		public static void Defeated(Vector3 core)
		{
			if (!Live) return;
			Emit(new FxBurst { Kind = FxKind.Shard, At = core + up * 0.6f, Count = 24, Color = ElementStyle.Hex(0xFF5A48), Until = ElementStyle.Hex(0xFFE0D0), Size = 0.24f, Speed = 4, Life = 1.2f, Radius = 0.2f, Lift = 3, Live = true });
			Emit(new FxBurst { Kind = FxKind.Ring, At = core + up * 0.15f, Count = 1, Color = ElementStyle.Hex(0xFF4030), Size = 8, Life = 0.9f, Live = true });
			Stage.Wash.Hurt(1);
			Stage.Shake.Knock(1);
		}

		#endregion Moments

		#region Marks on the board

		/// <summary>The ring a gem can reach, until HideRange.</summary>
		public static void ShowRange(Vector3 centre, float radius, ElementType element = ElementType.None)
		{
			if (Live) Stage.Marks.ShowRange(centre, radius, Color.Lerp(ElementStyle.Of(element).Main, Color.white, 0.35f));
		}

		public static void HideRange() => Stage?.Marks.HideRange();

		/// <summary>Arrows along the way enemies would walk with a rock on this tile. Nothing is shown if the rock would be refused.</summary>
		public static void PreviewRock(Vector2Int tile)
		{
			if (Live && Game.Board != null) Stage.Marks.ShowDetour(Game.Board, Game.Board.RoutesWithRock(tile));
		}

		public static void HideRockPreview() => Stage?.Marks.HideDetour();

		#endregion Marks on the board

		static Color Faded(Color color, float alpha)
		{
			color.a = alpha;
			return color;
		}

		static float SizeOf(FxKind kind) => kind switch
		{
			FxKind.Dot => 0.3f,
			FxKind.Spark => 0.13f,
			FxKind.Glint => 0.4f,
			FxKind.Chunk => 0.15f,
			FxKind.Puff => 0.34f,
			_ => 0.25f,
		};

		static float LiftOf(FxKind kind) => kind switch
		{
			FxKind.Dot => 0.7f,
			FxKind.Spark => 0.8f,
			FxKind.Chunk or FxKind.Drop or FxKind.Coin or FxKind.Shard => 1.9f,
			FxKind.Leaf => 1.2f,
			_ => 0.5f,
		};
	}
}
