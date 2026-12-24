using System.Collections.Generic;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// What attacks without a projectile look like: a streak for beams and chain jumps, a ring flying
	/// outwards for pulses and splashes. Built from the element's projectile model, pooled, and only for
	/// show. Quietly draws less when a lot is going on.
	/// </summary>
	public class ShotArt : MonoBehaviour
	{
		const int Most = 120, RingPieces = 6;
		const float StreakSeconds = 0.12f, RingSeconds = 0.22f, Thickness = 0.5f, Height = 0.4f;

		static readonly Dictionary<ElementType, Stack<ShotArt>> idle = new();
		static readonly Vector3 parked = new Vector3(0, -100, 0);
		static int showing;

		/// <summary>Off for simulations nobody watches.</summary>
		public static bool Enabled = true;

		ElementType element;
		Vector3 size, from, to;
		float life, lasts;
		bool streak;

		public static void Line(ElementType element, Vector3 from, Vector3 to)
		{
			GameEvents.RaiseLineFired(element, from, to);
			if (Effects.Live) return; // Drawn from the event. What follows stands in when there's nothing to draw it with.
			ShotArt art = Rent(element);
			if (art == null) return;
			from.y += Height;
			to.y += Height;
			art.Begin(from, to, StreakSeconds, true);
		}

		public static void Burst(ElementType element, Vector3 centre, float radius)
		{
			GameEvents.RaiseAreaStruck(element, centre, radius);
			if (Effects.Live) return;
			centre.y += Height * 0.5f;
			for (int i = 0; i < RingPieces; i++)
			{
				ShotArt art = Rent(element);
				if (art == null) return;
				Vector3 way = Quaternion.Euler(0, i * 360f / RingPieces, 0) * Vector3.forward;
				art.Begin(centre, centre + way * radius, RingSeconds, false);
			}
		}

		static ShotArt Rent(ElementType element)
		{
			if (!Enabled || showing >= Most) return null;
			showing++;
			if (idle.TryGetValue(element, out Stack<ShotArt> waiting))
			{
				while (waiting.Count > 0)
				{
					ShotArt old = waiting.Pop();
					if (old != null) return old; // Null if its scene has been unloaded.
				}
			}
			GameObject root = new GameObject($"{element} flash");
			ShotArt art = root.AddComponent<ShotArt>();
			art.element = element;
			Transform model = ModelLibrary.Projectile(element, root.transform).transform;
			art.size = root.transform.localScale;
			return art;
		}

		void Begin(Vector3 from, Vector3 to, float seconds, bool streak)
		{
			this.from = from;
			this.to = to;
			this.streak = streak;
			life = lasts = seconds;
			enabled = true;
			Vector3 way = to - from;
			if (way.magnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(way);
			Show();
		}

		void Show()
		{
			float left = life / lasts;
			if (streak)
			{
				// The model is about 0.2 tiles long: stretched until it reaches.
				transform.position = from + (to - from) * 0.5f;
				transform.localScale = new Vector3(size.x * Thickness * left, size.y * Thickness * left, size.z * (to - from).magnitude * 5f);
				return;
			}
			transform.position = from + (to - from) * (1 - left);
			transform.localScale = size * (0.4f + 0.6f * left);
		}

		void Update()
		{
			if (life <= 0) return;
			life -= Time.deltaTime;
			if (life > 0) Show();
			else Park();
		}

		void Park()
		{
			life = 0;
			showing--;
			transform.position = parked;
			enabled = false;
			if (!idle.TryGetValue(element, out Stack<ShotArt> waiting)) idle[element] = waiting = new Stack<ShotArt>();
			waiting.Push(this);
		}

		void OnDestroy()
		{
			if (life > 0) showing--;
		}
	}
}
