using System;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The one place a mouse or finger on the world becomes a tile. The interface does its own dragging and
	/// needs only TileAt; the events below are for playing without it (see GameBootstrap). Unity reports the
	/// first finger as the left mouse button, so there's one path for both.
	/// </summary>
	public class BoardInput : MonoBehaviour
	{
		/// <summary>True for a point on the screen that belongs to something drawn over the board. Asked when a press begins, so a drag that started on the board may end anywhere.</summary>
		public static Func<Vector2, bool> Blocked = _ => false;

		public static event Action<Vector2Int> Tapped;
		/// <summary>Where the drag began, and the tile under the finger now.</summary>
		public static event Action<Vector2Int, Vector2Int> Dragged, Dropped;

		/// <summary>The tile under a screen point (pixels from the bottom left). False off the map or without a camera.</summary>
		public static bool TileAt(Vector2 screen, out Vector2Int tile)
		{
			tile = default;
			Camera camera = Camera.main;
			if (camera == null || Game.Board?.Map == null) return false;
			// Tiles have no colliders: the ground is a plane, and a tile is a rounding of where the ray meets it.
			Ray ray = camera.ScreenPointToRay(screen);
			if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return false;
			tile = Game.Board.WorldToTile(ray.GetPoint(distance));
			return Game.Board.Map.InBounds(tile);
		}

		Vector2Int? from;
		Vector2Int over;

		void Update()
		{
			Vector2 point = Input.mousePosition;
			if (Input.GetMouseButtonDown(0)) from = !Blocked(point) && TileAt(point, out Vector2Int start) ? over = start : null;
			if (from == null) return;

			if (TileAt(point, out Vector2Int now) && now != over)
			{
				over = now;
				Dragged?.Invoke(from.Value, over);
			}
			if (!Input.GetMouseButtonUp(0)) return;
			if (over == from) Tapped?.Invoke(over);
			else Dropped?.Invoke(from.Value, over);
			from = null;
		}

		/// <summary>Static events outlive the scene, like GameEvents.</summary>
		public static void Clear()
		{
			Tapped = null;
			Dragged = Dropped = null;
			Blocked = _ => false;
		}
	}
}
