using System;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>
	/// Damage numbers and confetti, from fixed pools. When every number is in use new small hits are dropped:
	/// a crowd of them says nothing, and a crit may take the oldest one's place. Hits that land together on one spot
	/// add up to one number, so a pack under fire doesn't vanish behind its own damage.
	/// </summary>
	public class Floaters
	{
		class Number
		{
			public Label Label;
			public ddouble Amount;
			public Vector2 At;
			public float Age = Life;
			public bool Crit;
		}

		const int NumberCount = 24, ChipCount = 18;
		const float Life = 0.7f, Step = 0.033f, Together = 0.25f, Near = 40;

		public readonly VisualElement Layer = Ui.Box("layer");
		readonly Number[] numbers = new Number[NumberCount];
		readonly VisualElement[] chips = new VisualElement[ChipCount];
		IVisualElementScheduledItem moving;
		int live;
		static readonly Color[] Paint = { Look.Flag, Look.Go, Look.Frost, Look.Stop, Look.Cream };

		public Floaters()
		{
			Layer.pickingMode = PickingMode.Ignore;
			for (int i = 0; i < NumberCount; i++)
			{
				Label label = Ui.Text("", "num gone");
				label.usageHints = UsageHints.DynamicTransform;
				Layer.Add(label);
				numbers[i] = new Number { Label = label };
			}
			for (int i = 0; i < ChipCount; i++)
			{
				chips[i] = Ui.Box("chipping gone");
				chips[i].pickingMode = PickingMode.Ignore;
				chips[i].usageHints = UsageHints.DynamicTransform;
				chips[i].style.backgroundColor = Paint[i % Paint.Length];
				Layer.Add(chips[i]);
			}
		}

		public int Showing => live;

		public void Hit(ddouble amount, bool crit, Vector2 at)
		{
			if (UiPrefs.Numbers == DamageNumbers.Off || (UiPrefs.Numbers == DamageNumbers.Crits && !crit)) return;
			if (!(amount > 0)) return; // Dodged or soaked up whole.
			foreach (Number n in numbers)
			{
				if (n.Age >= Together || (n.At - at).magnitude > Near) continue;
				n.Crit |= crit;
				Write(n, n.Amount + amount);
				return;
			}
			Number free = null, oldest = null;
			foreach (Number n in numbers)
			{
				if (n.Age >= Life) { free = n; break; }
				if (!n.Crit && (oldest == null || n.Age > oldest.Age)) oldest = n;
			}
			if (free == null && crit) { free = oldest; live--; }
			if (free == null) return;
			live++;
			free.Age = 0;
			free.At = at;
			free.Crit = crit;
			Write(free, amount);
			free.Label.Show(true);
			Place(free);
			moving ??= Layer.schedule.Execute(Move).Every((long)(Step * 1000));
			moving.Resume();
		}

		static void Write(Number n, ddouble amount)
		{
			n.Amount = amount;
			n.Label.Say(Fmt.Num(amount));
			n.Label.EnableInClassList("num--crit", n.Crit);
		}

		void Move()
		{
			foreach (Number n in numbers)
			{
				if (n.Age >= Life) continue;
				n.Age += Step;
				if (n.Age >= Life) { n.Label.Show(false); live--; }
				else Place(n);
			}
			if (live == 0) moving.Pause();
		}

		static void Place(Number n)
		{
			float t = n.Age / Life, rise = UiPrefs.Calm ? 0 : 34 * (1 - (1 - t) * (1 - t));
			n.Label.style.translate = new Translate(n.At.x - 14, n.At.y - 26 - rise);
			n.Label.style.opacity = t < 0.6f ? 1 : (1 - t) / 0.4f;
		}

		/// <summary>A handful of painted chips from a point. For a fusion, a new kind of gem and a cleared zone, nothing smaller.</summary>
		public void Confetti(Vector2 from)
		{
			if (UiPrefs.Calm) return;
			for (int i = 0; i < ChipCount; i++)
			{
				VisualElement chip = chips[i];
				chip.Show(true);
				chip.style.opacity = 1;
				chip.style.translate = new Translate(from.x, from.y);
				double angle = Math.PI * 2 * i / ChipCount + i % 3 * 0.2;
				float reach = 70 + i * 37 % 60;
				Vector2 to = new Vector2(from.x + (float)Math.Cos(angle) * reach, from.y + (float)Math.Sin(angle) * reach + 30);
				float turn = i * 40;
				chip.schedule.Execute(() =>
				{
					chip.style.translate = new Translate(to.x, to.y);
					chip.style.rotate = new Rotate(Angle.Degrees(turn));
					chip.style.opacity = 0;
				}).StartingIn(30);
				chip.schedule.Execute(() => chip.Show(false)).StartingIn(800);
			}
		}
	}
}
