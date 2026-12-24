using TowerDefence.Projectile;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.Rendering;

namespace GemTD
{
	/// <summary>
	/// A shot's trail, and the flash where it leaves the gem. ModelLibrary puts it on every projectile
	/// model. Shots are pooled by parking them far below the board rather than switching them off, so it
	/// tells a launch by the shot turning up from down there.
	/// </summary>
	public class ProjectileLook : MonoBehaviour
	{
		const float ParkedBelow = -50, Jump = 6, TrailSeconds = 0.16f, TrailWidth = 0.16f;

		public ElementType Element;

		TrailRenderer trail;
		Vector3 last;
		bool flying, isShot, asked;

		public bool Flying => flying;

		void LateUpdate()
		{
			if (!asked)
			{
				// The same model also stands in for other things; only a real shot gets a trail.
				asked = true;
				isShot = GetComponentInParent<ProjectileController>() != null;
			}
			if (!isShot) return;

			Vector3 at = transform.position;
			bool up = at.y > ParkedBelow;
			// A shot can land, be parked and be thrown again all between two frames.
			bool launched = up && (!flying || Vector3.Distance(at, last) > Jump);
			if (launched)
			{
				Effects.Muzzle(Element, at);
				if (trail == null && VisualSettings.Quality != VisualQuality.Low) trail = MakeTrail();
				if (trail != null)
				{
					trail.Clear();
					trail.emitting = true;
				}
			}
			else if (!up && flying && trail != null)
			{
				trail.emitting = false;
				trail.Clear();
			}
			flying = up;
			last = at;
		}

		TrailRenderer MakeTrail()
		{
			Material material = VisualAssets.Fx(FxShape.Beam, width: 0.2f, strength: 1.6f);
			if (material == null) return null;
			GameObject holder = new GameObject("Trail");
			holder.transform.SetParent(transform, false);
			TrailRenderer made = holder.AddComponent<TrailRenderer>();
			made.sharedMaterial = material;
			made.applyActiveColorSpace = true;
			made.time = TrailSeconds;
			made.minVertexDistance = 0.08f;
			made.startWidth = TrailWidth;
			made.endWidth = 0;
			ElementStyle style = ElementStyle.Of(Element);
			made.startColor = style.Hot;
			Color end = style.Main;
			end.a = 0;
			made.endColor = end;
			made.shadowCastingMode = ShadowCastingMode.Off;
			made.receiveShadows = false;
			return made;
		}
	}
}
