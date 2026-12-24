using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GemTD
{
	/// <summary>What a particle is, and so how it moves: embers drift, coins fall, puffs swell.</summary>
	public enum FxKind { Dot, Spark, Glint, Shard, Puff, Ring, Bubble, Leaf, Drop, Coin, Chunk }

	/// <summary>A handful of particles let go at once. Everything has a usable default, so a call names only what matters to it.</summary>
	public struct FxBurst
	{
		public FxKind Kind;
		public Vector3 At;
		public int Count;
		public Color Color;
		/// <summary>Colours are picked between Color and this, if it's set.</summary>
		public Color? Until;
		public float Size, Speed, Life;
		/// <summary>How far from At they start.</summary>
		public float Radius;
		/// <summary>Extra speed straight up.</summary>
		public float Lift;
		/// <summary>0 sends them every way, 1 keeps them level with the ground.</summary>
		public float Flat;
		/// <summary>Sent this way as a whole, on top of the spread.</summary>
		public Vector3 Push;
		/// <summary>Keeps moving while the game is frozen. For answers to what the player does, which they can do frozen.</summary>
		public bool Live;
	}

	/// <summary>
	/// Every particle in the game comes out of a few long-lived ParticleSystems, one per kind, told where to
	/// put each particle. Nothing is instantiated or destroyed while playing, each system has a hard cap, and
	/// a kind nobody has used yet costs nothing.
	/// </summary>
	public class FxParticles
	{
		/// <summary>Null in the table when its shader is missing, so that's only looked for once.</summary>
		class Stream
		{
			public ParticleSystem System;
			public bool Live;
		}

		readonly Transform parent;
		readonly Dictionary<(FxKind, bool), Stream> streams = new();
		// Its own dice: drawing from UnityEngine.Random would change what the simulation rolls next.
		readonly System.Random dice = new System.Random(7);
		int left;

		public FxParticles(Transform parent) => this.parent = parent;

		public int SystemCount => streams.Count;

		static int MostPerSystem => VisualSettings.Quality switch { VisualQuality.Low => 120, VisualQuality.Medium => 300, _ => 600 };
		static int MostPerFrame => VisualSettings.Quality switch { VisualQuality.Low => 40, VisualQuality.Medium => 120, _ => 240 };

		/// <summary>Once a frame: refills the frame's allowance, so ten splashes landing together can't stall it.</summary>
		public void NewFrame() => left = MostPerFrame;

		/// <summary>World effects hang in the air while time is frozen, and hurry when the game does.</summary>
		public void SetWorldTime(bool frozen, float speed)
		{
			if (frozen) speed = 0;
			if (speed == worldSpeed) return;
			worldSpeed = speed;
			foreach (Stream stream in streams.Values)
			{
				if (stream == null || stream.Live) continue;
				ParticleSystem.MainModule main = stream.System.main;
				main.simulationSpeed = speed;
			}
		}
		float worldSpeed = 1;

		public int Alive
		{
			get
			{
				int alive = 0;
				foreach (Stream stream in streams.Values) if (stream != null) alive += stream.System.particleCount;
				return alive;
			}
		}

		public void Clear()
		{
			foreach (Stream stream in streams.Values) stream?.System.Clear();
		}

		/// <summary>Applies a change of quality to what's already there.</summary>
		public void Resize()
		{
			foreach (Stream stream in streams.Values)
			{
				if (stream == null) continue;
				ParticleSystem.MainModule main = stream.System.main;
				main.maxParticles = MostPerSystem;
			}
		}

		public void Emit(FxBurst burst)
		{
			if (burst.Count <= 0) return;
			Stream stream = StreamOf(burst.Kind, burst.Live);
			if (stream == null) return;

			// Never fewer than one: at low quality an effect gets thinner, it doesn't vanish.
			int count = burst.Count == 1 ? 1 : Math.Max(1, (int)Math.Round(burst.Count * VisualSettings.Particles));
			count = Math.Min(count, left);
			left -= count;
			for (int i = 0; i < count; i++) EmitOne(stream.System, burst);
		}

		void EmitOne(ParticleSystem system, FxBurst burst)
		{
			// Evenly over a sphere, then pressed towards the ground plane.
			float up = Roll(-1, 1), around = Roll(0, 2 * Mathf.PI), across = Mathf.Sqrt(1 - up * up);
			up *= 1 - burst.Flat;
			Vector3 way = new Vector3(across * Mathf.Cos(around), up, across * Mathf.Sin(around));

			ParticleSystem.EmitParams one = new ParticleSystem.EmitParams
			{
				position = burst.At + way * (burst.Radius * Roll(0.6f, 1)),
				velocity = way * (burst.Speed * Roll(0.5f, 1)) + burst.Push + new Vector3(0, burst.Lift * Roll(0.7f, 1.2f), 0),
				startLifetime = (burst.Life > 0 ? burst.Life : 0.5f) * Roll(0.7f, 1),
				startSize = (burst.Size > 0 ? burst.Size : 0.2f) * (burst.Kind == FxKind.Ring ? 1 : Roll(0.65f, 1)),
				startColor = burst.Until.HasValue ? Color.Lerp(burst.Color, burst.Until.Value, Roll(0, 1)) : burst.Color,
			};
			if (burst.Kind == FxKind.Chunk) one.rotation3D = new Vector3(Roll(0, 360), Roll(0, 360), Roll(0, 360));
			else if (Tumbles(burst.Kind)) one.rotation = Roll(0, 360);
			system.Emit(one, 1);
		}

		float Roll(float from, float to) => from + (to - from) * (float)dice.NextDouble();

		static bool Tumbles(FxKind kind) => kind == FxKind.Shard || kind == FxKind.Leaf || kind == FxKind.Glint;

		Stream StreamOf(FxKind kind, bool live)
		{
			if (streams.TryGetValue((kind, live), out Stream stream)) return stream;
			stream = Build(kind, live);
			streams[(kind, live)] = stream;
			return stream;
		}

		Stream Build(FxKind kind, bool live)
		{
			Material material = MaterialOf(kind);
			if (material == null) return null;

			GameObject holder = new GameObject($"{kind}{(live ? " (live)" : "")}");
			holder.SetActive(false); // A new ParticleSystem plays the moment it wakes, before it's been told anything.
			holder.transform.SetParent(parent, false);
			ParticleSystem system = holder.AddComponent<ParticleSystem>();

			ParticleSystem.MainModule main = system.main;
			main.playOnAwake = true;
			main.loop = true;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = MostPerSystem;
			main.useUnscaledTime = live;
			main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; // Its own bounds sit at the origin and mean nothing.
			main.startSpeed = 0;
			main.gravityModifier = Weight(kind);
			main.startRotation3D = kind == FxKind.Chunk;
			if (!live) main.simulationSpeed = worldSpeed;

			ParticleSystem.EmissionModule emission = system.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = system.shape;
			shape.enabled = false;

			ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
			size.enabled = true;
			size.size = new ParticleSystem.MinMaxCurve(1, SizeOver(kind));

			if (kind != FxKind.Chunk) // Solid bits shrink away; they can't fade.
			{
				ParticleSystem.ColorOverLifetimeModule colour = system.colorOverLifetime;
				colour.enabled = true;
				colour.color = new ParticleSystem.MinMaxGradient(Fade(kind));
			}

			float drag = Drag(kind);
			if (drag > 0)
			{
				ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
				limit.enabled = true;
				limit.limit = 100; // Only the drag is wanted.
				limit.drag = drag;
				limit.multiplyDragByParticleSize = false;
				limit.multiplyDragByParticleVelocity = false;
			}

			if (Tumbles(kind) || kind == FxKind.Chunk)
			{
				ParticleSystem.RotationOverLifetimeModule turn = system.rotationOverLifetime;
				turn.enabled = true;
				turn.z = new ParticleSystem.MinMaxCurve(-4, 4);
			}

			ParticleSystemRenderer renderer = holder.GetComponent<ParticleSystemRenderer>();
			renderer.sharedMaterial = material;
			renderer.receiveShadows = false;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.enableGPUInstancing = false; // Our shaders have no instanced variant; the systems are few and small.
			renderer.applyActiveColorSpace = true;
			renderer.minParticleSize = 0;
			renderer.maxParticleSize = 2;
			switch (kind)
			{
				case FxKind.Spark:
					renderer.renderMode = ParticleSystemRenderMode.Stretch;
					renderer.lengthScale = 2.5f;
					renderer.velocityScale = 0.06f;
					break;
				case FxKind.Ring:
					renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
					break;
				case FxKind.Chunk:
					renderer.renderMode = ParticleSystemRenderMode.Mesh;
					renderer.mesh = VisualAssets.Chunk;
					// Toy decodes sRGB vertex colours itself, as it does for models.
					renderer.applyActiveColorSpace = false;
					break;
				default:
					renderer.renderMode = ParticleSystemRenderMode.Billboard;
					break;
			}
			renderer.SetActiveVertexStreams(kind == FxKind.Chunk ? solidStreams : flatStreams);

			holder.SetActive(true);
			return new Stream { System = system, Live = live };
		}

		static readonly List<ParticleSystemVertexStream>
			flatStreams = new() { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV },
			solidStreams = new() { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color };

		// Even the bright ones aren't purely additive: light added to a sunny floor turns white whatever its colour was.
		static Material MaterialOf(FxKind kind) => kind switch
		{
			FxKind.Dot => VisualAssets.Fx(FxShape.Dot, 0.5f, strength: 1.7f),
			FxKind.Spark => VisualAssets.Fx(FxShape.Spark, 0.35f, strength: 1.8f),
			FxKind.Glint => VisualAssets.Fx(FxShape.Glint, 0.7f, strength: 1.8f),
			FxKind.Shard => VisualAssets.Fx(FxShape.Shard, 0.35f),
			FxKind.Puff => VisualAssets.Fx(FxShape.Puff, 0),
			FxKind.Ring => VisualAssets.Fx(FxShape.Ring, 0.45f, width: 0.11f, strength: 1.5f),
			FxKind.Bubble => VisualAssets.Fx(FxShape.Bubble, 0.5f),
			FxKind.Leaf => VisualAssets.Fx(FxShape.Leaf, 0),
			FxKind.Drop => VisualAssets.Fx(FxShape.Drop, 0.15f),
			FxKind.Coin => VisualAssets.Fx(FxShape.Coin, 0.1f, strength: 1.2f),
			_ => VisualAssets.Role("Toy"),
		};

		static float Weight(FxKind kind) => kind switch
		{
			FxKind.Dot => -0.06f,
			FxKind.Spark => 0.5f,
			FxKind.Shard => 1.1f,
			FxKind.Puff => -0.04f,
			FxKind.Bubble => -0.12f,
			FxKind.Leaf => 0.22f,
			FxKind.Drop => 1.3f,
			FxKind.Coin => 1.3f,
			FxKind.Chunk => 1.8f,
			_ => 0,
		};

		static float Drag(FxKind kind) => kind switch
		{
			FxKind.Dot or FxKind.Glint or FxKind.Puff => 3,
			FxKind.Bubble or FxKind.Leaf => 2.5f,
			_ => 0,
		};

		static AnimationCurve SizeOver(FxKind kind) => kind switch
		{
			FxKind.Ring => new AnimationCurve(new Keyframe(0, 0.1f, 0, 3.2f), new Keyframe(1, 1, 0, 0)), // Fast, then settling.
			FxKind.Puff => new AnimationCurve(new Keyframe(0, 0.45f, 0, 2f), new Keyframe(1, 1, 0, 0)),
			FxKind.Glint => new AnimationCurve(new Keyframe(0, 0.2f), new Keyframe(0.25f, 1), new Keyframe(1, 0)),
			_ => new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.55f, 0.85f), new Keyframe(1, 0)),
		};

		static Gradient Fade(FxKind kind)
		{
			Gradient fade = new Gradient();
			float hold = kind == FxKind.Puff || kind == FxKind.Ring ? 0.1f : 0.6f;
			fade.SetKeys(
				new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
				new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, hold), new GradientAlphaKey(0, 1) });
			return fade;
		}
	}
}
