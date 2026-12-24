using System;
using System.Collections.Generic;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>
	/// A gem's picture: the rendered thumbnail if there is one, else a cut stone drawn from its outline. Each
	/// facet is shaded by which way it faces, the light being at the upper left; the lower half takes the
	/// second element's colour, so two-element gems can be told apart.
	/// </summary>
	public class GemGlyph : VisualElement
	{
		GemDef def;
		bool dim;

		public GemGlyph()
		{
			pickingMode = PickingMode.Ignore;
			generateVisualContent = Draw;
		}

		/// <summary>dim draws only the silhouette: a gem not found yet.</summary>
		public void Show(GemDef gem, bool silhouette = false)
		{
			if (def == gem && dim == silhouette) return;
			def = gem;
			dim = silhouette;
			Texture2D picture = gem == null ? null : UiAssets.Gem(gem.Id);
			style.backgroundImage = picture;
			style.unityBackgroundImageTintColor = silhouette ? Look.Fade(Look.FeltDeep, 0.9f) : Color.white;
			MarkDirtyRepaint();
		}

		static readonly Dictionary<string, Vector2[]> Cuts = new()
		{
			["oval"] = Ring(12, 0.82f, 1), ["round"] = Ring(10, 1, 1, 0.3f), ["hex"] = Ring(6, 0.95f, 1),
			["cushion"] = Points(-.6f, -.95f, .6f, -.95f, .95f, -.6f, .95f, .6f, .6f, .95f, -.6f, .95f, -.95f, .6f, -.95f, -.6f),
			["step"] = Points(-.45f, -1, .45f, -1, .75f, -.7f, .75f, .7f, .45f, 1, -.45f, 1, -.75f, .7f, -.75f, -.7f),
			["marquise"] = Points(0, -1.05f, .45f, -.62f, .66f, 0, .45f, .62f, 0, 1.05f, -.45f, .62f, -.66f, 0, -.45f, -.62f),
			["trillion"] = Points(-.25f, -.85f, .25f, -.85f, 1, .45f, .8f, .8f, -.8f, .8f, -1, .45f),
			["drop"] = Points(0, -1.05f, .35f, -.45f, .72f, .15f, .6f, .7f, .22f, .98f, -.22f, .98f, -.6f, .7f, -.72f, .15f, -.35f, -.45f),
			["kite"] = Points(0, -1.05f, .8f, -.25f, .45f, .55f, 0, 1.05f, -.45f, .55f, -.8f, -.25f),
			["shield"] = Points(-.8f, -.8f, 0, -1, .8f, -.8f, .85f, .1f, .45f, .75f, 0, 1.05f, -.45f, .75f, -.85f, .1f),
		};
		static readonly string[] Names = { "oval", "round", "hex", "cushion", "step", "marquise", "trillion", "drop", "kite", "shield" };

		static Vector2[] CutOf(GemDef gem)
		{
			string cut = gem.Id switch { "ruby" => "oval", "sapphire" => "cushion", "emerald" => "step", "topaz" => "marquise", "amethyst" => "hex", _ => null };
			if (cut == null)
			{
				uint hash = 2166136261; // string.GetHashCode changes from run to run
				foreach (char c in gem.Id) hash = (hash ^ c) * 16777619;
				cut = Names[hash % Names.Length];
			}
			return Cuts[cut];
		}

		void Draw(MeshGenerationContext context)
		{
			if (def == null || UiAssets.Gem(def.Id) != null) return;
			Rect box = contentRect;
			float size = Math.Min(box.width, box.height);
			if (!(size > 2)) return; // also false for NaN, before the first layout
			Painter2D painter = context.painter2D;
			Vector2[] cut = CutOf(def);
			Color main = Look.Body(def.Element), second = def.Secondary == ElementType.None ? main : Look.Body(def.Secondary);
			Vector2 At(Vector2 p, float k) => new Vector2(box.width / 2 + p.x * size * 0.42f * k, box.height / 2 + p.y * size * 0.42f * k);

			for (int i = 0; i < cut.Length; i++)
			{
				Vector2 a = cut[i], b = cut[(i + 1) % cut.Length];
				float x = (a.x + b.x) / 2, y = (a.y + b.y) / 2;
				float light = -(x * 0.55f + y * 0.83f) / (float)Math.Sqrt(x * x + y * y);
				Color facet = y > 0.15f ? second : main;
				facet = dim ? Look.FeltDeep : light > 0 ? Look.Mix(facet, Color.white, light * 0.5f) : Look.Mix(facet, new Color(0.1f, 0.04f, 0.13f), -light * 0.5f);
				Shape(painter, facet, At(a, 1), At(b, 1), At(b, 0.56f), At(a, 0.56f));
			}
			Vector2[] table = new Vector2[cut.Length];
			for (int i = 0; i < cut.Length; i++) table[i] = At(cut[i], 0.57f);
			Shape(painter, dim ? Look.Mix(Look.FeltDeep, Look.Felt, 0.5f) : Look.Mix(main, Color.white, 0.14f), table);
			if (!dim) Shape(painter, new Color(1, 1, 1, 0.55f), At(new Vector2(-.4f, -.42f), 1), At(new Vector2(.05f, -.5f), 1), At(new Vector2(-.32f, .12f), 1));
		}

		static void Shape(Painter2D painter, Color color, params Vector2[] points)
		{
			painter.fillColor = color;
			painter.BeginPath();
			painter.MoveTo(points[0]);
			for (int i = 1; i < points.Length; i++) painter.LineTo(points[i]);
			painter.ClosePath();
			painter.Fill();
		}

		static Vector2[] Ring(int n, float width, float height, float turn = 0)
		{
			Vector2[] ring = new Vector2[n];
			for (int i = 0; i < n; i++)
			{
				double angle = i * 2 * Math.PI / n + turn;
				ring[i] = new Vector2((float)Math.Sin(angle) * width, -(float)Math.Cos(angle) * height);
			}
			return ring;
		}

		static Vector2[] Points(params float[] xy)
		{
			Vector2[] points = new Vector2[xy.Length / 2];
			for (int i = 0; i < points.Length; i++) points[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
			return points;
		}
	}
}
