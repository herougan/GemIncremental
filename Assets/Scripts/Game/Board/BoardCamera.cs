using System;
using System.Collections.Generic;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Keeps the whole map in view, as large as the free part of the screen allows. The map is wide, so on an
	/// upright phone the camera looks along its long side instead: the same map comes out a third larger than
	/// it would lying across the screen.
	/// </summary>
	public class BoardCamera : MonoBehaviour
	{
		/// <summary>The part of the screen to fit the map into, 0 to 1 from the bottom left. The interface says what it leaves free.</summary>
		public static Func<Rect> Viewport = () => new Rect(0, 0, 1, 1);

		const float FieldOfView = 30, Pitch = 56;
		/// <summary>Seconds to cover most of the way to a new framing, when a panel opens or closes.</summary>
		const float Glide = 0.12f;

		Camera view;
		Board board;
		Vector3 target;
		float yaw;
		(int, int, float, float, float, float) framedFor;

		public static BoardCamera Create(Board board)
		{
			Camera camera = Camera.main;
			if (camera == null)
			{
				camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
			}
			BoardCamera framing = camera.gameObject.AddComponent<BoardCamera>();
			framing.view = camera;
			framing.board = board;
			camera.orthographic = false;
			camera.fieldOfView = FieldOfView;
			board.MapChanged += framing.Snap;
			framing.Snap();
			return framing;
		}

		void OnDestroy()
		{
			if (board != null) board.MapChanged -= Snap;
		}

		void Snap()
		{
			if (!Frame()) return;
			transform.position = target;
			transform.rotation = Quaternion.Euler(Pitch, yaw, 0);
		}

		static (int, int, float, float, float, float) ScreenNow
		{
			get
			{
				Rect free = Viewport();
				return (Screen.width, Screen.height, free.x, free.y, free.width, free.height);
			}
		}

		bool Frame()
		{
			if (board?.Map == null || Screen.width <= 0 || Screen.height <= 0) return false;
			Rect viewport = Viewport();
			framedFor = ScreenNow;
			yaw = Screen.height > Screen.width ? 90 : 0;
			target = Fit(Corners(board.Map.Width, board.Map.Height), yaw, Pitch, FieldOfView, Screen.width / (float)Screen.height, viewport);
			return true;
		}

		// Presentation only, so it runs on Update and real time: it has to glide while the game is frozen too.
		void LateUpdate()
		{
			if (board?.Map == null) return;
			if (framedFor != ScreenNow)
			{
				bool turned = Screen.height > Screen.width != (yaw == 90);
				if (turned) Snap();
				else Frame();
			}
			Vector3 gap = target - transform.position;
			if (gap.magnitude > 0.001f) transform.position += gap * (1 - Mathf.Exp(-Time.unscaledDeltaTime / Glide));
		}

		/// <summary>The outline of the map, low and at the height of what stands on it, so a boss in the back row isn't cropped.</summary>
		public static List<Vector3> Corners(int width, int height)
		{
			const float Tallest = 1.1f;
			List<Vector3> corners = new();
			foreach (float x in new[] { -0.5f, width - 0.5f })
			{
				foreach (float z in new[] { -0.5f, height - 0.5f })
				{
					corners.Add(new Vector3(x, 0, z));
					corners.Add(new Vector3(x, Tallest, z));
				}
			}
			return corners;
		}

		/// <summary>
		/// The nearest place a camera with this heading can stand and still have every point inside `viewport`.
		/// Exact, not a search: for each pair of points, "one touches the left edge while the other touches the
		/// right" puts a straight limit on how close the camera can be, and the tightest limit wins.
		/// </summary>
		public static Vector3 Fit(List<Vector3> points, float yaw, float pitch, float fieldOfView, float aspect, Rect viewport)
		{
			const double Degrees = Math.PI / 180;
			double sinYaw = Math.Sin(yaw * Degrees), cosYaw = Math.Cos(yaw * Degrees), sinPitch = Math.Sin(pitch * Degrees), cosPitch = Math.Cos(pitch * Degrees);
			(double x, double y, double z) right = (cosYaw, 0, -sinYaw), up = (sinYaw * sinPitch, cosPitch, cosYaw * sinPitch), ahead = (sinYaw * cosPitch, -sinPitch, cosYaw * cosPitch);
			double Along((double x, double y, double z) axis, Vector3 p) => axis.x * p.x + axis.y * p.y + axis.z * p.z;

			double tall = Math.Tan(fieldOfView * Degrees / 2), wide = tall * aspect;
			// Slopes of the four sides of the view through `viewport`, off the camera's own axis.
			double left = (viewport.x * 2 - 1) * wide, rightEdge = ((viewport.x + viewport.width) * 2 - 1) * wide;
			double bottom = (viewport.y * 2 - 1) * tall, top = ((viewport.y + viewport.height) * 2 - 1) * tall;

			double depth = double.PositiveInfinity;
			foreach (Vector3 a in points)
			{
				foreach (Vector3 b in points)
				{
					double az = Along(ahead, a), bz = Along(ahead, b);
					depth = Math.Min(depth, (Along(right, b) - Along(right, a) + rightEdge * az - left * bz) / (rightEdge - left));
					depth = Math.Min(depth, (Along(up, b) - Along(up, a) + top * az - bottom * bz) / (top - bottom));
				}
			}

			double Middle((double x, double y, double z) axis, double low, double high)
			{
				double from = double.NegativeInfinity, to = double.PositiveInfinity;
				foreach (Vector3 p in points)
				{
					double distance = Along(ahead, p) - depth;
					from = Math.Max(from, Along(axis, p) - high * distance);
					to = Math.Min(to, Along(axis, p) - low * distance);
				}
				return (from + to) / 2;
			}
			double across = Middle(right, left, rightEdge), over = Middle(up, bottom, top);
			return new Vector3(
				(float)(right.x * across + up.x * over + ahead.x * depth),
				(float)(right.y * across + up.y * over + ahead.y * depth),
				(float)(right.z * across + up.z * over + ahead.z * depth));
		}
	}
}
