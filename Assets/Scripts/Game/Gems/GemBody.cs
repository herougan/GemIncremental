using UnityEngine;

namespace GemTD
{
	/// <summary>Brings a gem's model to life in code: the part named Gem turns, and the whole thing kicks back and squashes when it fires. Only for show - nothing here is read by the simulation.</summary>
	public class GemBody : MonoBehaviour
	{
		const float SpinDegrees = 40f, KickSeconds = 0.18f, KickTiles = 0.12f, Squash = 0.14f;

		Transform model, stone;
		Vector3 modelScale, away;
		float spin, kick;

		public void Init(Transform model)
		{
			this.model = model;
			modelScale = model.localScale;
			stone = Find(model, "Gem") ?? model;
			// Neighbours of the same type shouldn't turn in step.
			spin = Random.value * 360f;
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
			stone.rotation = Quaternion.Euler(0, spin, 0);
			if (kick <= 0) return;

			kick = Mathf.Max(0, kick - Time.deltaTime / KickSeconds);
			model.position = transform.position + away * (KickTiles * kick);
			float flat = 1 + Squash * 0.5f * kick, tall = 1 - Squash * kick;
			model.localScale = new Vector3(modelScale.x * flat, modelScale.y * tall, modelScale.z * flat);
		}
	}
}
