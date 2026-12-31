using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GemTD
{
	/// <summary>Marks lying on the board: a gem's reach, the way the enemies will walk, and the way they would walk if a rock went there.</summary>
	public class BoardMarks
	{
		// Paths lie on the floor. The ring crosses plots as well, so it lies just over those.
		const float PathHeight = ZonePalette.FloorTop + 0.045f, DetourHeight = PathHeight + 0.015f, RangeHeight = ZonePalette.BuildableTop + 0.03f, SkyHeight = 0.75f;
		const float ArrowWidth = 0.4f;

		static readonly Color pathColour = new Color(1, 1, 1, 0.5f), detourColour = ElementStyle.Hex(0xFFB03A, 0.8f), skyColour = ElementStyle.Hex(0x9CDCFF, 0.35f);

		readonly Transform parent;
		readonly List<LineRenderer> path = new(), detour = new(), sky = new(), bonds = new();
		MeshRenderer range;

		public BoardMarks(Transform parent) => this.parent = parent;

		public bool RangeShown => range != null && range.enabled;
		public int PathsShown => Shown(path);
		public int DetoursShown => Shown(detour);

		static int Shown(List<LineRenderer> lines)
		{
			int shown = 0;
			foreach (LineRenderer line in lines) if (line.enabled) shown++;
			return shown;
		}

		public void ShowRange(Vector3 centre, float radius, Color color)
		{
			if (range == null)
			{
				Material material = VisualAssets.New("Fx");
				if (material == null) return;
				GameObject holder = new GameObject("Range");
				holder.transform.SetParent(parent, false);
				holder.transform.rotation = Quaternion.Euler(90, 0, 0);
				holder.AddComponent<MeshFilter>().sharedMesh = VisualAssets.Quad;
				range = holder.AddComponent<MeshRenderer>();
				range.sharedMaterial = material;
				range.shadowCastingMode = ShadowCastingMode.Off;
				range.receiveShadows = false;
				material.SetFloat("_Shape", (int)FxShape.Range);
				material.SetFloat("_Additive", 0.5f);
			}
			radius = Mathf.Max(0.1f, radius);
			// The line stays as thick on a wide ring as on a small one.
			range.sharedMaterial.SetFloat("_Width", 0.09f / radius);
			range.sharedMaterial.SetFloat("_Scroll", VisualSettings.ReducedMotion ? 0 : 0.5f);
			// An [HDR] colour reaches the shader as it is, so it has to be linear already.
			color = color.linear;
			color.a = 0.85f;
			range.sharedMaterial.SetColor("_BaseColor", color);
			range.transform.position = new Vector3(centre.x, RangeHeight, centre.z);
			range.transform.localScale = new Vector3(radius * 2, radius * 2, 1);
			range.enabled = true;
		}

		public void HideRange()
		{
			if (range != null) range.enabled = false;
		}

		public void ShowPaths(IBoard board, IReadOnlyList<IReadOnlyList<Vector2Int>> routes) => Lay(path, board, routes, pathColour, PathHeight);
		public void HidePaths()
		{
			Hide(path, 0);
			Hide(sky, 0);
		}

		/// <summary>The roads flyers take, high over everything.</summary>
		public void ShowSky(IReadOnlyList<IReadOnlyList<Vector3>> roads)
		{
			int used = 0;
			foreach (IReadOnlyList<Vector3> road in roads)
			{
				LineRenderer line = Next(sky, ref used);
				if (line == null) break;
				line.positionCount = road.Count;
				for (int i = 0; i < road.Count; i++) line.SetPosition(i, new Vector3(road[i].x, SkyHeight, road[i].z));
				line.startColor = line.endColor = skyColour;
				line.enabled = true;
			}
			Hide(sky, used);
		}

		/// <summary>A band of its colour from gem to gem of every team that works, always there: thicker when it's doubled.</summary>
		public void ShowTeams(IBoard board, IReadOnlyList<Team> teams)
		{
			int used = 0;
			foreach (Team team in teams)
			{
				if (team.Step == 0) continue;
				Color colour = ElementStyle.Of(team.Def.Element).Main;
				colour.a = 0.8f;
				for (int i = 0; i < team.Gems.Count; i++)
				{
					for (int j = i + 1; j < team.Gems.Count; j++)
					{
						if (!TeamTable.Touch(team.Gems[i].Tile, team.Gems[j].Tile)) continue;
						LineRenderer line = Next(bonds, ref used, FxShape.Beam);
						if (line == null) return;
						line.positionCount = 2;
						line.SetPosition(0, Over(board, team.Gems[i]));
						line.SetPosition(1, Over(board, team.Gems[j]));
						line.widthMultiplier = team.Step == 2 ? 0.34f : 0.2f;
						line.startColor = line.endColor = colour;
						line.enabled = true;
					}
				}
			}
			Hide(bonds, used);
		}

		static Vector3 Over(IBoard board, GemInstance gem) => board.TileToWorld(gem.Tile) + new Vector3(0, RangeHeight, 0);

		LineRenderer Next(List<LineRenderer> lines, ref int used, FxShape shape = FxShape.Chevron)
		{
			if (used == lines.Count)
			{
				LineRenderer made = Make(shape);
				if (made == null) return null;
				lines.Add(made);
			}
			return lines[used++];
		}

		/// <summary>How they'd walk with a rock in place. Null or empty hides it.</summary>
		public void ShowDetour(IBoard board, IReadOnlyList<IReadOnlyList<Vector2Int>> routes) => Lay(detour, board, routes, detourColour, DetourHeight);
		public void HideDetour() => Hide(detour, 0);

		public void HideAll()
		{
			HideRange();
			HidePaths();
			HideDetour();
		}

		void Lay(List<LineRenderer> lines, IBoard board, IReadOnlyList<IReadOnlyList<Vector2Int>> routes, Color color, float height)
		{
			int used = 0;
			if (routes != null && board != null)
			{
				foreach (IReadOnlyList<Vector2Int> route in routes)
				{
					if (route == null || route.Count < 2) continue;
					LineRenderer line = Next(lines, ref used);
					if (line == null) break;
					line.positionCount = route.Count;
					for (int i = 0; i < route.Count; i++)
					{
						Vector3 at = board.TileToWorld(route[i]);
						line.SetPosition(i, new Vector3(at.x, at.y + height, at.z));
					}
					line.startColor = line.endColor = color;
					line.enabled = true;
				}
			}
			Hide(lines, used);
		}

		static void Hide(List<LineRenderer> lines, int from)
		{
			for (int i = from; i < lines.Count; i++) lines[i].enabled = false;
		}

		LineRenderer Make(FxShape shape)
		{
			Material material = VisualAssets.Fx(shape, 0.3f, scroll: VisualSettings.ReducedMotion ? 0 : 0.9f);
			if (material == null) return null;
			GameObject holder = new GameObject("Path");
			holder.transform.SetParent(parent, false);
			holder.transform.rotation = Quaternion.Euler(-90, 0, 0); // Its Z points up, and TransformZ lays the ribbon flat across it.
			LineRenderer line = holder.AddComponent<LineRenderer>();
			line.sharedMaterial = material;
			line.useWorldSpace = true;
			line.applyActiveColorSpace = true;
			line.alignment = LineAlignment.TransformZ;
			line.textureMode = LineTextureMode.Tile;
			line.textureScale = new Vector2(1.6f, 1); // Arrows per tile.
			line.numCornerVertices = 3;
			line.widthMultiplier = ArrowWidth;
			line.shadowCastingMode = ShadowCastingMode.Off;
			line.receiveShadows = false;
			return line;
		}
	}
}
