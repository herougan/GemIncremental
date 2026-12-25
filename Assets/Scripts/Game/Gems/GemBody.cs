using UnityEngine;

namespace GemTD
{
	/// <summary>Brings a gem's model to life in code: the part named Gem turns, and the whole thing kicks back and squashes when it fires. Only for show - nothing here is read by the simulation.</summary>
	public class GemBody : MonoBehaviour
	{
		const float SpinDegrees = 40f, KickSeconds = 0.18f, KickTiles = 0.12f, Squash = 0.14f;
		/// <summary>On a whole board the stone is what says which gem this is, not its stand. So it's drawn as much bigger than its model as its tile and the plots behind it allow.</summary>
		const float Reach = 0.45f, Tallest = 1.3f, MostGrowth = 1.35f;

		Transform model, pivot;
		Vector3 modelScale, away;
		float spin, kick;

		public void Init(Transform model)
		{
			this.model = model;
			modelScale = model.localScale;
			// Neighbours of the same type shouldn't turn in step. Not Random: that's the simulation's dice, and a
			// model has no business rolling them.
			spin = Mathf.Abs(transform.position.x * 97f + transform.position.z * 211f) % 360f;

			// Turned through a pivot, never directly: a part imported from Blender stands upright thanks to a
			// rotation of its own, which setting its rotation would wipe out.
			Transform stone = Find(model, "Gem");
			if (stone == null) return;
			pivot = new GameObject("Spin").transform;
			pivot.SetParent(stone.parent, false);
			pivot.position = stone.position;
			pivot.rotation = Quaternion.identity;
			stone.SetParent(pivot, true);
			Grow(stone);
		}

		void Grow(Transform stone)
		{
			Vector3 middle = pivot.position;
			float reach = 0, foot = float.MaxValue, top = float.MinValue;
			foreach (Renderer part in stone.GetComponentsInChildren<Renderer>())
			{
				Bounds box = part.bounds;
				reach = Mathf.Max(reach, Mathf.Max(Mathf.Max(box.max.x - middle.x, middle.x - box.min.x), Mathf.Max(box.max.z - middle.z, middle.z - box.min.z)));
				foot = Mathf.Min(foot, box.min.y);
				top = Mathf.Max(top, box.max.y);
			}
			if (reach < 0.01f || top - foot < 0.01f) return;
			float growth = Mathf.Min(MostGrowth, Mathf.Min(Reach / reach, (transform.position.y + Tallest - foot) / (top - foot)));
			if (growth <= 1) return;
			pivot.localScale *= growth;
			pivot.position = new Vector3(middle.x, foot + (middle.y - foot) * growth, middle.z); // It grows upwards, off its stand.
			ModelLook look = model.GetComponentInParent<ModelLook>();
			if (look != null) look.Measure();
		}

		static Transform Find(Transform under, string name)
		{
			for (int i = 0; i < under.childCount; i++)
			{
				Transform child = under.GetChild(i);
				if (child.gameObject.name == name) return child;
				Transform deeper = Find(child, name);
				if (deeper != null) return deeper;
			}
			return null;
		}

		/// <summary>It has just attacked something in this direction.</summary>
		public void Kick(Vector3 towards)
		{
			towards.y = 0;
			float length = towards.magnitude;
			away = length > 1e-4f ? towards / -length : Vector3.zero;
			kick = 1;
		}

		void Update()
		{
			if (model == null) return;
			spin = (spin + SpinDegrees * Time.deltaTime) % 360f;
			if (pivot != null) pivot.rotation = Quaternion.Euler(0, spin, 0);
			if (kick <= 0) return;

			kick = Mathf.Max(0, kick - Time.deltaTime / KickSeconds);
			model.position = transform.position + away * (KickTiles * kick);
			float flat = 1 + Squash * 0.5f * kick, tall = 1 - Squash * kick;
			model.localScale = new Vector3(modelScale.x * flat, modelScale.y * tall, modelScale.z * flat);
		}
	}
}
