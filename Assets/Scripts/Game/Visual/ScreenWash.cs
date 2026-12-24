using UnityEngine;
using UnityEngine.Rendering;

namespace GemTD
{
	/// <summary>Two films over the picture: frost at its edges for as long as time is frozen, and a red edge that comes and goes when the Core is hurt. Each is switched off entirely when there's nothing to see, because a full-screen quad is the dearest thing a phone can be asked to draw.</summary>
	public class ScreenWash
	{
		const float FrostSeconds = 0.35f, HurtSeconds = 0.55f;

		readonly Transform parent;
		MeshRenderer frost, hurt;
		float frostAmount, hurtAmount;
		bool frozen;

		public ScreenWash(Transform parent) => this.parent = parent;

		public float Frost => frostAmount;
		public float HurtAmount => hurtAmount;

		public void Freeze(bool on) => frozen = on;

		/// <summary>0 to 1.</summary>
		public void Hurt(float strength) => hurtAmount = Mathf.Max(hurtAmount, Mathf.Clamp01(strength) * (VisualSettings.ReducedMotion ? 0.5f : 1));

		public void Tick(float dt)
		{
			frostAmount = Mathf.MoveTowards(frostAmount, frozen ? 1 : 0, dt / FrostSeconds);
			hurtAmount = Mathf.MoveTowards(hurtAmount, 0, dt / HurtSeconds);
			Show(ref frost, "Frost", frostAmount, ElementStyle.Hex(0xBFE9FF, 0.9f), 1, 0.06f, 3000);
			Show(ref hurt, "Hurt", hurtAmount, ElementStyle.Hex(0xD0162A, 0.85f), 0, 0.03f, 3001);
		}

		void Show(ref MeshRenderer film, string name, float amount, Color color, float crystals, float middle, int order)
		{
			if (film != null) film.enabled = amount > 0.002f;
			if (amount <= 0.002f) return;

			if (film == null)
			{
				Material material = VisualAssets.New("Wash");
				if (material == null) return;
				material.SetColor("_BaseColor", color);
				material.SetFloat("_Frost", crystals);
				material.SetFloat("_Middle", middle);
				GameObject holder = new GameObject(name);
				holder.transform.SetParent(parent, false);
				holder.AddComponent<MeshFilter>().sharedMesh = VisualAssets.Quad;
				film = holder.AddComponent<MeshRenderer>();
				film.sharedMaterial = material;
				film.shadowCastingMode = ShadowCastingMode.Off;
				film.receiveShadows = false;
				film.sortingOrder = order;
			}
			film.sharedMaterial.SetFloat("_Amount", amount);
			// The shader ignores where the quad is, but culling doesn't: keep it where the camera looks.
			Camera camera = Camera.main;
			if (camera != null) film.transform.position = camera.transform.position + camera.transform.rotation * new Vector3(0, 0, camera.nearClipPlane + 1);
		}
	}
}
