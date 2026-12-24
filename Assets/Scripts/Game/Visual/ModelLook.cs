using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Sits on an extra Transform between a gem or enemy and its model, so squashing it never fights with
	/// whoever animates the model itself or moves the whole thing about. ModelLibrary puts it there.
	/// Reads the simulation and never writes to it, and runs on real time: it's an answer to what just
	/// happened, whatever speed the game is at.
	/// </summary>
	public abstract class ModelLook : MonoBehaviour
	{
		const float Stiffness = 420, Damping = 16, FlashSeconds = 0.1f;

		Renderer[] renderers;
		uint shown;
		float squash, squashSpeed, flash;

		protected float Height { get; private set; } = 0.7f;
		public float Squash => squash;
		public float Flash => flash;
		/// <summary>Where the model is now: a flyer's is well above the enemy's own place on the ground.</summary>
		Vector3 Feet => transform.childCount > 0 ? transform.GetChild(0).position : transform.position;
		public Vector3 Middle => Feet + new Vector3(0, Height * 0.5f, 0);
		public Vector3 Top => Feet + new Vector3(0, Height, 0);

		/// <summary>Positive flattens, negative stretches; it springs back by itself. About 1 is a firm hit, 3 a landing.</summary>
		public void Knock(float strength)
		{
			if (VisualSettings.ReducedMotion) return;
			squashSpeed = Mathf.Clamp(squashSpeed + strength * 2.2f, -9, 9);
		}

		public void FlashWhite(float strength)
		{
			// A fast volley would otherwise hold a target solid white, or strobe it.
			if (flash > 0.05f) return;
			flash = VisualSettings.ReducedMotion ? strength * 0.35f : strength;
		}

		/// <summary>Tint to show just now; alpha is how strong.</summary>
		protected virtual Color Tint => new Color(1, 1, 1, 0);

		protected virtual void Awake() => Measure();

		/// <summary>Finds the renderers again, if the model under this has changed.</summary>
		public void Measure()
		{
			renderers = GetComponentsInChildren<Renderer>(true);
			float top = 0;
			foreach (Renderer renderer in renderers) top = Mathf.Max(top, renderer.bounds.max.y - Feet.y);
			if (top > 0.05f) Height = Mathf.Min(top, 3);
		}

		protected virtual void LateUpdate()
		{
			float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
			Spring(dt);
			flash = Mathf.Max(0, flash - dt / FlashSeconds);

			Color tint = Tint;
			uint word = ModelTint.Pack(flash, tint, tint.a);
			if (word == shown) return;
			shown = word;
			ModelTint.Set(renderers, word);
		}

		void Spring(float dt)
		{
			if (squash == 0 && squashSpeed == 0) return;
			squashSpeed += (-Stiffness * squash - Damping * squashSpeed) * dt;
			squash = Mathf.Clamp(squash + squashSpeed * dt, -0.4f, 0.4f);
			if (Mathf.Abs(squash) < 0.002f && Mathf.Abs(squashSpeed) < 0.02f) squash = squashSpeed = 0;
			// What it loses in height it gains around the waist.
			transform.localScale = new Vector3(1 + squash * 0.5f, 1 - squash, 1 + squash * 0.5f);
		}
	}

	/// <summary>A gem on the board: lands, swells and shines when something happens to it. Spin and recoil are GemBody's.</summary>
	public class GemLook : ModelLook
	{
		public void Land()
		{
			Knock(3);
			FlashWhite(0.5f);
		}

		public void Swell()
		{
			Knock(-2.2f);
			FlashWhite(0.7f);
		}
	}
}
