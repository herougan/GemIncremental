using System.Collections.Generic;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>Loads models from Resources by id, with a plain primitive standing in for any that's missing, so art can never stop the game from running.</summary>
	public static class ModelLibrary
	{
		static readonly Dictionary<string, GameObject> cache = new();

		public static GameObject Gem(string id, Transform parent)
		{
			ElementType element = GemLibrary.TryGet(id, out GemDef def) ? def.Element : ElementType.None;
			return Make($"Art/Gems/{id}", PrimitiveType.Sphere, 0.6f, Look<GemLook>(parent, out GemLook look), ElementStyle.Of(element).Main, "Gem", look);
		}

		static readonly Dictionary<ElementType, Material> places = new();

		/// <summary>The plot under a gem, lit in its element's colour: which ones are taken, and by what, shows from across the board.</summary>
		public static void GemPlace(string id, Transform parent)
		{
			ElementType element = GemLibrary.TryGet(id, out GemDef def) ? def.Element : ElementType.None;
			if (!places.TryGetValue(element, out Material light) || light == null)
			{
				light = VisualAssets.New("Fx");
				if (light == null) return;
				light.SetFloat("_Shape", (int)FxShape.Tile);
				light.SetFloat("_Additive", 0);
				light.SetFloat("_Width", 0.17f);
				light.SetColor("_BaseColor", ElementStyle.Of(element).Main.linear); // An [HDR] colour reaches the shader as it is.
				places[element] = light;
			}
			GameObject place = new GameObject("Place");
			place.transform.SetParent(parent, false);
			place.transform.localPosition = new Vector3(0, 0.02f, 0);
			place.transform.rotation = Quaternion.Euler(90, 0, 0);
			place.AddComponent<MeshFilter>().sharedMesh = VisualAssets.Quad;
			MeshRenderer renderer = place.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = light;
			renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			renderer.receiveShadows = false;
		}

		public static GameObject Enemy(string id, Transform parent) =>
			Make($"Art/Enemies/{id}", PrimitiveType.Capsule, 0.5f, Look<EnemyLook>(parent, out EnemyLook look), ColourFor(id), "Toy", look);

		public static GameObject Env(string zone, string piece, Transform parent) => Make($"Art/Env/{zone}/{piece}", PrimitiveType.Cube, 1f, parent, ColourFor(piece), "Toy");

		public static GameObject Projectile(ElementType element, Transform parent)
		{
			string path = $"Art/Projectiles/{element.ToString().ToLowerInvariant()}";
			if (!Exists(path)) path = "Art/Projectiles/none"; // Elements no gem has yet share the plain one.
			GameObject model = Make(path, PrimitiveType.Sphere, 0.18f, parent, ElementStyle.Of(element).Main, "Gem");
			model.AddComponent<ProjectileLook>().Element = element;
			return model;
		}

		public static bool Exists(string path) => Load(path) != null;

		static GameObject Load(string path)
		{
			if (!cache.TryGetValue(path, out GameObject asset)) cache[path] = asset = Resources.Load<GameObject>(path);
			return asset;
		}

		/// <summary>A Transform of its own between the owner and the model, for squash and flash. The model under it is left to whoever animates it.</summary>
		static Transform Look<T>(Transform parent, out T look) where T : ModelLook
		{
			GameObject pivot = new GameObject("Look");
			pivot.transform.SetParent(parent, false);
			look = pivot.AddComponent<T>();
			return pivot.transform;
		}

		static GameObject Make(string path, PrimitiveType fallback, float size, Transform parent, Color colour, string role, ModelLook look = null)
		{
			GameObject asset = Load(path);
			GameObject model;
			if (asset != null)
			{
				model = Object.Instantiate(asset);
				VisualAssets.Dress(model);
			}
			else
			{
				model = GameObject.CreatePrimitive(fallback);
				Object.Destroy(model.GetComponent<Collider>());
				model.transform.localScale = new Vector3(size, size, size);
				Paint(model.GetComponent<Renderer>(), role, colour);
			}
			model.name = "Model";
			model.transform.SetParent(parent, false);
			look?.Measure();
			return model;
		}

		static readonly Dictionary<(string, Color), Material> paints = new();

		/// <summary>A primitive comes in Unity's default grey, which a build shows as pink. Its element's colour at least says what it is.</summary>
		static void Paint(Renderer renderer, string role, Color colour)
		{
			if (!paints.TryGetValue((role, colour), out Material paint) || paint == null)
			{
				Material plain = VisualAssets.Role(role);
				if (plain == null || renderer == null) return;
				paint = new Material(plain);
				paint.SetColor("_BaseColor", colour);
				paints[(role, colour)] = paint;
			}
			renderer.sharedMaterial = paint;
		}

		/// <summary>Always the same colour for the same name, and never too dark or too pale to see.</summary>
		static Color ColourFor(string name)
		{
			int hash = 17;
			foreach (char letter in name) hash = hash * 31 + letter; // string.GetHashCode differs from run to run.
			return Color.HSVToRGB((hash & 0xFF) / 255f, 0.45f, 0.75f);
		}
	}
}
