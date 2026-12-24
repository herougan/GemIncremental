using UnityEngine;
using UnityEngine.Rendering;

namespace GemTD
{
	/// <summary>
	/// A small knock to the camera. It's moved only while its picture is being drawn and put back straight
	/// after, so whatever steers the camera, or turns a touch into a tile, never sees it anywhere but
	/// where it was left.
	/// </summary>
	public class CameraShake
	{
		const float MostTiles = 0.16f, FadePerSecond = 2.2f;

		float knock, time;
		Camera moved;
		Vector3 home;

		public float Strength => knock;

		/// <summary>0 to 1. Knocks don't pile up: the strongest one counts.</summary>
		public void Knock(float strength)
		{
			if (VisualSettings.Shake) knock = Mathf.Max(knock, Mathf.Clamp01(strength));
		}

		public void Tick(float dt)
		{
			time += dt;
			knock = VisualSettings.Shake ? Mathf.Max(0, knock - dt * FadePerSecond) : 0;
		}

		public Vector3 Offset
		{
			get
			{
				float size = knock * knock * MostTiles;
				return new Vector3(Mathf.Sin(time * 71) * 0.7f + Mathf.Sin(time * 113) * 0.3f, Mathf.Sin(time * 83 + 1) * 0.7f + Mathf.Sin(time * 131) * 0.3f, 0) * size;
			}
		}

		public void Listen()
		{
			RenderPipelineManager.beginCameraRendering += Before;
			RenderPipelineManager.endCameraRendering += After;
		}

		public void Unlisten()
		{
			RenderPipelineManager.beginCameraRendering -= Before;
			RenderPipelineManager.endCameraRendering -= After;
			Restore();
		}

		void Before(ScriptableRenderContext context, Camera camera)
		{
			if (knock <= 0 || camera != Camera.main) return;
			Restore();
			moved = camera;
			home = camera.transform.position;
			camera.transform.position = home + camera.transform.rotation * Offset;
		}

		void After(ScriptableRenderContext context, Camera camera)
		{
			if (camera == moved) Restore();
		}

		void Restore()
		{
			if (moved != null) moved.transform.position = home;
			moved = null;
		}
	}
}
