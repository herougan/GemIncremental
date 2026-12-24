using System;
using System.Collections.Generic;
using UnityEngine;

namespace GemTD
{
	/// <summary>Shapes GemTD/Fx can draw. The numbers are the ones in Fx.shader.</summary>
	public enum FxShape { Dot, Spark, Glint, Shard, Puff, Ring, Bubble, Leaf, Drop, Coin, Chevron, Beam, Range, Tile }

	/// <summary>Shaders, shared materials and the few meshes effects are made of. Shaders and materials are found through Resources, which is also what gets them into a build. Any of these can be null if a file is missing, and whoever asks then draws nothing.</summary>
	public static class VisualAssets
	{
		static readonly Dictionary<string, Material> materials = new();
		static Mesh quad, chunk;

		public static Shader FindShader(string name) => Resources.Load<Shader>($"Shaders/{name}");

		/// <summary>A material on one of our shaders that only this caller uses and may change.</summary>
		public static Material New(string shader)
		{
			Shader found = FindShader(shader);
			return found == null ? null : new Material(found);
		}

		/// <summary>The effects material for a shape, shared by everything that draws it the same way.</summary>
		public static Material Fx(FxShape shape, float additive = 1, float width = 0.12f, float scroll = 0, float strength = 1)
		{
			string key = $"{shape} {additive} {width} {scroll} {strength}";
			if (materials.TryGetValue(key, out Material material) && material != null) return material;
			material = New("Fx");
			if (material == null) return null;
			material.name = $"Fx {shape}";
			material.SetFloat("_Shape", (int)shape);
			material.SetFloat("_Additive", additive);
			material.SetFloat("_Width", width);
			material.SetFloat("_Scroll", scroll);
			material.SetColor("_BaseColor", new Color(strength, strength, strength, 1));
			materials[key] = material;
			return material;
		}

		#region Model materials

		/// <summary>The shared materials there are, all in Resources/Art/Materials.</summary>
		public static readonly string[] Roles = { "Toy", "Stone", "Gloss", "Metal", "Glow", "Gem", "Halo" };

		// What the Blender kits call their materials, by the shared one that stands in for it. The rest are Toy.
		static readonly Dictionary<string, string> named = new(StringComparer.OrdinalIgnoreCase)
		{
			["Gem"] = "Gem",
			["Metal"] = "Metal", ["Gold"] = "Metal",
			["Glow"] = "Glow", ["Halo"] = "Halo",
			["Stone"] = "Stone", ["Ground"] = "Stone", ["Wood"] = "Stone", ["Bone"] = "Stone", ["Cloth"] = "Stone", ["Fur"] = "Stone",
			["Gloss"] = "Gloss", ["Eye"] = "Gloss", ["Shell"] = "Gloss", ["Ice"] = "Gloss", ["Wax"] = "Gloss",
		};

		/// <summary>The shared material a modelled one stands for. Blender numbers its copies ("Gem.001") and Unity adds "(Instance)", so only the first word counts.</summary>
		public static string RoleOf(string materialName)
		{
			if (materialName == null) return "Toy";
			int end = materialName.IndexOfAny(new[] { '.', ' ', '_' });
			return named.TryGetValue(end < 0 ? materialName : materialName.Substring(0, end), out string role) ? role : "Toy";
		}

		public static Material Role(string role)
		{
			if (materials.TryGetValue(role, out Material material) && material != null) return material;
			material = Resources.Load<Material>($"Art/Materials/{role}");
			// The .mat is the one place its numbers are set. Without it, the shader's own defaults are close enough.
			if (material == null) material = New(role == "Gem" ? "Gem" : role == "Halo" ? "Glow" : "Toy");
			if (material != null) materials[role] = material;
			return material;
		}

		/// <summary>Puts our shared materials on a model wherever the import didn't. Usually there's nothing to do; without it a model imported before the materials were, or a stand-in primitive, would show in plain grey, or pink in a build.</summary>
		public static void Dress(GameObject model)
		{
			foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
			{
				Material[] worn = renderer.sharedMaterials;
				bool changed = false;
				for (int i = 0; i < worn.Length; i++)
				{
					if (worn[i] != null && worn[i].shader != null && worn[i].shader.name.StartsWith("GemTD/")) continue;
					Material ours = Role(RoleOf(worn[i] != null ? worn[i].name : null));
					if (ours == null) continue;
					worn[i] = ours;
					changed = true;
				}
				if (changed) renderer.sharedMaterials = worn;
			}
		}

		#endregion Model materials

		#region Meshes

		/// <summary>One unit square in XY, facing -Z like Unity's own quad, with UVs.</summary>
		public static Mesh Quad
		{
			get
			{
				if (quad != null) return quad;
				quad = new Mesh { name = "Fx quad" };
				quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
				quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
				quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
				quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
				quad.RecalculateBounds();
				return quad;
			}
		}

		/// <summary>A lopsided low-poly pebble: what comes off when something chunky breaks.</summary>
		public static Mesh Chunk
		{
			get
			{
				if (chunk != null) return chunk;
				Vector3 top = new Vector3(0.1f, 0.5f, 0), bottom = new Vector3(-0.05f, -0.45f, 0.05f);
				Vector3[] belt = { new Vector3(0.5f, 0.05f, 0.1f), new Vector3(0.1f, -0.08f, 0.45f), new Vector3(-0.45f, 0.1f, 0.2f), new Vector3(-0.25f, -0.05f, -0.45f), new Vector3(0.3f, 0.08f, -0.4f) };
				List<Vector3> corners = new();
				for (int i = 0; i < belt.Length; i++)
				{
					Vector3 a = belt[i], b = belt[(i + 1) % belt.Length];
					corners.Add(top); corners.Add(b); corners.Add(a);
					corners.Add(bottom); corners.Add(a); corners.Add(b);
				}
				// No shared corners, so every face stays flat.
				int[] order = new int[corners.Count];
				Color[] white = new Color[corners.Count];
				for (int i = 0; i < order.Length; i++)
				{
					order[i] = i;
					white[i] = Color.white;
				}
				chunk = new Mesh { name = "Fx chunk" };
				chunk.vertices = corners.ToArray();
				chunk.colors = white;
				chunk.triangles = order;
				chunk.RecalculateNormals();
				chunk.RecalculateBounds();
				return chunk;
			}
		}

		#endregion Meshes

		/// <summary>Forgets everything made so far. For tests.</summary>
		public static void Clear()
		{
			materials.Clear();
			quad = chunk = null;
		}
	}
}
