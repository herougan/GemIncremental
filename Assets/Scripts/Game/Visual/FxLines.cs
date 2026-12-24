using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GemTD
{
	/// <summary>Beams and lightning: a fixed set of LineRenderers handed round. When they're all busy the oldest one is taken, so a busy board shows the newest shots and never makes more.</summary>
	public class FxLines
	{
		public const int Most = 28;
		const int BendsPerHop = 6;
		const float RezapSeconds = 0.035f;

		class Line
		{
			public LineRenderer Renderer;
			public Vector3 From, To;
			public float Left, Lasts, Width, SinceZap;
			public bool Jagged;
			public Color Color;
		}

		readonly Transform parent;
		readonly List<Line> idle = new(), busy = new();
		readonly System.Random dice = new System.Random(11);

		public FxLines(Transform parent) => this.parent = parent;

		public int Busy => busy.Count;
		public int Made => idle.Count + busy.Count;

		public void Draw(Vector3 from, Vector3 to, Color color, float width, float seconds, bool jagged)
		{
			if ((to - from).magnitude < 0.01f) return;
			Line line = Take();
			if (line == null) return;
			line.From = from;
			line.To = to;
			line.Color = color;
			line.Width = width;
			line.Left = line.Lasts = seconds;
			line.Jagged = jagged;
			line.SinceZap = 0;
			line.Renderer.enabled = true;
			Lay(line);
			Show(line);
			busy.Add(line);
		}

		Line Take()
		{
			if (idle.Count > 0)
			{
				Line line = idle[idle.Count - 1];
				idle.RemoveAt(idle.Count - 1);
				return line;
			}
			if (busy.Count >= Most)
			{
				Line oldest = busy[0];
				busy.RemoveAt(0);
				return oldest;
			}
			return Make();
		}

		Line Make()
		{
			Material material = VisualAssets.Fx(FxShape.Beam, width: 0.3f, scroll: 2.5f, strength: 2.2f);
			if (material == null) return null;
			GameObject holder = new GameObject("Line");
			holder.transform.SetParent(parent, false);
			LineRenderer renderer = holder.AddComponent<LineRenderer>();
			renderer.sharedMaterial = material;
			renderer.useWorldSpace = true;
			renderer.applyActiveColorSpace = true;
			renderer.textureMode = LineTextureMode.Tile; // u counts tiles along the line, so light runs at one speed on long and short ones.
			renderer.alignment = LineAlignment.View;
			renderer.numCornerVertices = 2;
			renderer.numCapVertices = 2;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			return new Line { Renderer = renderer };
		}

		/// <summary>Jagged lines get new bends every few frames, straight ones never move.</summary>
		void Lay(Line line)
		{
			if (!line.Jagged)
			{
				line.Renderer.positionCount = 2;
				line.Renderer.SetPosition(0, line.From);
				line.Renderer.SetPosition(1, line.To);
				return;
			}
			Vector3 way = line.To - line.From;
			float wild = Mathf.Min(0.22f, way.magnitude * 0.12f);
			line.Renderer.positionCount = BendsPerHop + 1;
			for (int i = 0; i <= BendsPerHop; i++)
			{
				float along = i / (float)BendsPerHop;
				bool end = i == 0 || i == BendsPerHop;
				Vector3 off = end ? Vector3.zero : new Vector3(Roll(), Roll(), Roll()) * wild;
				line.Renderer.SetPosition(i, line.From + way * along + off);
			}
		}

		float Roll() => (float)dice.NextDouble() * 2 - 1;

		static void Show(Line line)
		{
			float left = Mathf.Clamp01(line.Left / line.Lasts);
			line.Renderer.widthMultiplier = line.Width * (0.35f + 0.65f * left);
			Color color = line.Color;
			color.a *= Mathf.Min(1, left * 1.6f);
			line.Renderer.startColor = line.Renderer.endColor = color;
		}

		public void Tick(float dt)
		{
			for (int i = busy.Count - 1; i >= 0; i--)
			{
				Line line = busy[i];
				line.Left -= dt;
				if (line.Left <= 0)
				{
					line.Renderer.enabled = false;
					busy.RemoveAt(i);
					idle.Add(line);
					continue;
				}
				line.SinceZap += dt;
				if (line.Jagged && line.SinceZap >= RezapSeconds && !VisualSettings.ReducedMotion)
				{
					line.SinceZap = 0;
					Lay(line);
				}
				Show(line);
			}
		}

		public void Clear()
		{
			foreach (Line line in busy)
			{
				line.Renderer.enabled = false;
				idle.Add(line);
			}
			busy.Clear();
		}
	}
}
