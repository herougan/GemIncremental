using System.Collections.Generic;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>Loads models from Resources by id, with a plain primitive standing in for any that's missing, so art can never stop the game from running.</summary>
	public static class ModelLibrary
	{
		static readonly Dictionary<string, GameObject> cache = new();

		public static GameObject Gem(string id, Transform parent) => Make($"Art/Gems/{id}", PrimitiveType.Sphere, 0.6f, parent);
		public static GameObject Enemy(string id, Transform parent) => Make($"Art/Enemies/{id}", PrimitiveType.Capsule, 0.5f, parent);
		public static GameObject Env(string zone, string piece, Transform parent) => Make($"Art/Env/{zone}/{piece}", PrimitiveType.Cube, 1f, parent);
		public static GameObject Projectile(ElementType element, Transform parent) => Make($"Art/Projectiles/{element.ToString().ToLowerInvariant()}", PrimitiveType.Sphere, 0.18f, parent);

		public static bool Exists(string path) => Load(path) != null;

		static GameObject Load(string path)
		{
			if (!cache.TryGetValue(path, out GameObject asset)) cache[path] = asset = Resources.Load<GameObject>(path);
			return asset;
		}

		static GameObject Make(string path, PrimitiveType fallback, float size, Transform parent)
		{
			GameObject asset = Load(path);
			GameObject model;
			if (asset != null) model = Object.Instantiate(asset);
			else
			{
				model = GameObject.CreatePrimitive(fallback);
				Object.Destroy(model.GetComponent<Collider>());
				model.transform.localScale = new Vector3(size, size, size);
			}
			model.name = "Model";
			model.transform.SetParent(parent, false);
			return model;
		}
	}
}
