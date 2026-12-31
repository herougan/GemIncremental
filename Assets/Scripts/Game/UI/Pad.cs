using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>
	/// Playing with a controller. Over the field the stick moves a cursor from tile to tile; over a sheet or a card it moves
	/// from button to button, always to the nearest one that way as it lies on the screen, so no screen needs a word about it.
	///
	/// It steps aside the moment a finger or the mouse is used, and comes back with the next press.
	/// </summary>
	public class Pad
	{
		/// <summary>Where the presses come from. A test brings its own.</summary>
		public static Func<PadState> Read = PadState.Read;

		/// <summary>Seconds a direction is held before it repeats, and between repeats.</summary>
		const float Delay = 0.32f, Repeat = 0.1f;
		const float ScrollSpeed = 900;

		readonly GameUi ui;
		public readonly Label Hint = Ui.Text("", "padhint");
		PadState before;
		Vector2Int way;
		float untilRepeat;

		public Pad(GameUi ui)
		{
			this.ui = ui;
			Hint.Show(false);
			// Unity's own idea of what a controller does to a focused button would come on top of this one.
			ui.App.RegisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
			ui.App.RegisterCallback<NavigationCancelEvent>(Swallow, TrickleDown.TrickleDown);
			ui.App.RegisterCallback<NavigationSubmitEvent>(e => { if (InUse && !pressing) e.StopPropagation(); }, TrickleDown.TrickleDown);
			ui.App.RegisterCallback<PointerDownEvent>(e => PutDown(), TrickleDown.TrickleDown);
		}

		void Swallow(EventBase e) { if (InUse) e.StopPropagation(); }

		public bool InUse { get; private set; }

		void PutDown()
		{
			if (!InUse) return;
			InUse = false;
			Focus(null);
			ui.Field.PointAt(null);
			Hint.Show(false);
		}

		/// <summary>Every frame, in real time: it works while the game is frozen.</summary>
		public void Tick(float dt)
		{
			PadState now = Read();
			PadState was = before;
			before = now;
			if (!InUse)
			{
				if (!now.Any) return;
				InUse = true;
				Hint.Show(true);
				if (ui.Splash.Dismiss()) return;
				Settle();
				Prompt();
				if (now.Confirm) return; // The first press only takes over. Anything else already does what it says.
			}
			else if (now.Any && !was.Any && ui.Splash.Dismiss()) return;

			if (Stale) Settle();
			bool acted = false;
			void On(bool pressed, bool held, Action act)
			{
				if (!pressed || held || acted) return;
				acted = true;
				act();
			}
			On(now.Confirm, was.Confirm, Confirm);
			On(now.Back, was.Back, Back);
			On(now.Grab, was.Grab, () => { if (inField) ui.Field.Grab(tile); });
			On(now.Rocks, was.Rocks, () => { if (!ui.Cards.Showing) ui.Field.ToggleRocks(); });
			On(now.Freeze, was.Freeze, () => { if (!ui.Cards.Showing) ui.Hud.BigButton(); });
			On(now.Speed, was.Speed, () => { if (Game.Run != null) ui.Hud.SetSpeed(Game.Run.Speed % Math.Max(1, Game.Run.MaxSpeed) + 1); });
			On(now.Earlier, was.Earlier, () => Turn(-1));
			On(now.Later, was.Later, () => Turn(1));
			On(now.Menu, was.Menu, () => { if (!ui.Cards.Showing) ui.Toggle("menu", () => new MenuSheet()); });
			On(now.Gems, was.Gems, () => { if (!ui.Cards.Showing) ui.Toggle("gems", () => new GemsSheet()); });
			Move(now.Move, dt);
			if (now.Scroll.y != 0 && !inField) Scroll(-now.Scroll.y * ScrollSpeed * dt);
			if (acted)
			{
				ui.Flush();
				if (inField && InField) ui.Field.PointAt(tile); // What it would do here may have changed with the tool.
			}
			if (Stale) Settle();
			Prompt();
		}

		void Confirm()
		{
			if (inField) { ui.Field.TapTile(tile); return; }
			Press(focused);
		}

		void Back()
		{
			if (ui.Cards.Showing) { ui.Cards.Dismiss(); return; }
			if (ui.Field.Busy) { ui.Field.StopTools(); return; }
			if (ui.Sheet != null) ui.StepBack();
		}

		static (string Tab, Func<Sheet> Make)[] tabs => Game.Arena != null ? duelTabs : mainTabs;
		static readonly (string Tab, Func<Sheet> Make)[] duelTabs =
		{
			("gems", () => new GemsSheet()), ("warband", () => new WarbandSheet()), ("rivals", () => new RivalsSheet()), ("friends", () => new FriendsSheet()),
		};
		static readonly (string Tab, Func<Sheet> Make)[] mainTabs =
		{
			("gems", () => new GemsSheet()), ("fuse", () => new FuseSheet()), ("forges", ForgesSheet.Start), ("goals", () => new GoalsSheet()),
		};

		/// <summary>Along the bar, and round.</summary>
		void Turn(int by)
		{
			if (ui.Cards.Showing) return;
			int now = ui.Sheet == null ? -1 : Array.FindIndex(tabs, t => t.Tab == ui.Sheet.Tab);
			int next = now < 0 ? by > 0 ? 0 : tabs.Length - 1 : (now + by + tabs.Length) % tabs.Length;
			ui.Open(tabs[next].Make());
			Settle();
		}

		void Move(Vector2 to, float dt)
		{
			Vector2Int now = Math.Abs(to.x) + Math.Abs(to.y) < 0.1f ? default : Math.Abs(to.x) > Math.Abs(to.y) ? new Vector2Int(Math.Sign(to.x), 0) : new Vector2Int(0, Math.Sign(to.y));
			if (now == default) { way = default; return; }
			if (now == way)
			{
				if ((untilRepeat -= dt) > 0) return;
				untilRepeat = Repeat;
			}
			else
			{
				way = now;
				untilRepeat = Delay;
			}
			if (inField) Step(now);
			else if (focused is Slider slider && now.x != 0) slider.value = Math.Clamp(slider.value + now.x * 0.05f, slider.lowValue, slider.highValue);
			else Focus(Next(now) ?? focused);
		}

		#region On the field

		bool InField => !ui.Cards.Showing && ui.Sheet == null;
		bool inField;
		Vector2Int tile;
		bool placed;

		/// <summary>One tile that way as it looks on the screen: on an upright phone the board lies on its side.</summary>
		void Step(Vector2Int to)
		{
			if (Game.Board?.Map == null) return;
			Vector2Int best = tile;
			float bestAlong = 0;
			bool seen = ui.Field.TileToPanel(tile, out Vector2 from);
			foreach (Vector2Int side in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
			{
				if (!Game.Board.Map.InBounds(tile + side)) continue;
				// The panel counts downwards.
				float along = seen && ui.Field.TileToPanel(tile + side, out Vector2 at) ? (at.x - from.x) * to.x - (at.y - from.y) * to.y : side.x * to.x + side.y * to.y;
				if (along <= bestAlong) continue;
				bestAlong = along;
				best = tile + side;
			}
			tile = best;
			ui.Field.PointAt(tile);
		}

		/// <summary>Where the cursor starts: on a gem if there's one, since that's what there is to look at.</summary>
		void FirstTile()
		{
			TowerDefence.Map.Map map = Game.Board?.Map;
			if (map == null) return;
			if (placed && map.InBounds(tile)) return;
			placed = true;
			tile = new Vector2Int(map.Width / 2, map.Height / 2);
			if (Game.Inventory == null) return;
			foreach (GemInstance gem in Game.Inventory.OnBoard) { tile = gem.Tile; break; }
		}

		#endregion On the field

		#region On sheets and cards

		VisualElement focused;
		/// <summary>How many buttons came before it. A list built anew has no positions yet, but the same order.</summary>
		int index;
		VisualElement lastRoot;
		bool pressing;

		VisualElement Root => ui.Cards.Showing ? ui.Cards.Layer : ui.Sheet?.Root;

		/// <summary>Whether something else is on top now, or the list was built anew under it.</summary>
		bool Stale => InField != inField || !inField && (lastRoot != Root || !CanUse(focused));

		static bool CanUse(VisualElement e)
		{
			if (e?.panel == null) return false;
			for (; e != null; e = e.parent) if (e.ClassListContains("gone")) return false;
			return true;
		}

		/// <summary>After whatever is on top has changed.</summary>
		void Settle()
		{
			inField = InField;
			if (inField)
			{
				Focus(null);
				FirstTile();
				ui.Field.PointAt(tile);
				return;
			}
			ui.Field.PointAt(null);
			List<VisualElement> all = Choices();
			bool same = lastRoot == Root;
			lastRoot = Root;
			VisualElement best = null;
			if (same && all.Count > 0) best = all[Math.Min(index, all.Count - 1)];
			else
			{
				// The thing to do here, if there is one, else the first in the list; the close button is never what's meant.
				best = all.Find(e => e.ClassListContains("btn--go")) ?? all.Find(e => !IsHead(e)) ?? (all.Count > 0 ? all[0] : null);
			}
			Focus(best, same);
		}

		static bool IsHead(VisualElement e) => e.ClassListContains("sheet__close") || e.ClassListContains("sheet__back") || e.ClassListContains("seg__item");

		List<VisualElement> Choices()
		{
			List<VisualElement> found = new();
			if (Root != null) Collect(Root, found);
			return found;
		}

		static void Collect(VisualElement from, List<VisualElement> found)
		{
			if (from.ClassListContains("gone") || !from.enabledSelf || !from.visible) return;
			if (from is Slider || from.ClassListContains("tap") && from.pickingMode == PickingMode.Position) { found.Add(from); return; }
			foreach (VisualElement child in from.Children()) Collect(child, found);
		}

		static Vector2 Middle(VisualElement e)
		{
			Rect at = e.worldBound;
			return new Vector2(at.x + at.width / 2, at.y + at.height / 2);
		}

		/// <summary>The nearest one that way. Being out of line counts for more than being far, or a long row would never lead to its neighbour.</summary>
		VisualElement Next(Vector2Int to)
		{
			if (focused == null) return Choices() is { Count: > 0 } any ? any[0] : null;
			Rect from = focused.worldBound;
			VisualElement best = null;
			float bestScore = float.MaxValue;
			foreach (VisualElement one in Choices())
			{
				if (one == focused) continue;
				Rect at = one.worldBound;
				// From edge to edge along the way, and how far the two are apart across it.
				float along = to.x > 0 ? at.x - (from.x + from.width) : to.x < 0 ? from.x - (at.x + at.width) : to.y > 0 ? from.y - (at.y + at.height) : at.y - (from.y + from.height);
				if (along < -4) continue;
				float across = to.x != 0 ? Apart(from.y, from.height, at.y, at.height) : Apart(from.x, from.width, at.x, at.width);
				Vector2 middles = Middle(one) - Middle(focused);
				float score = Math.Max(0, along) + across * 3 + (to.x != 0 ? Math.Abs(middles.y) : Math.Abs(middles.x)) * 0.1f;
				if (score >= bestScore) continue;
				bestScore = score;
				best = one;
			}
			return best;
		}

		static float Apart(float a, float aLong, float b, float bLong) => Math.Max(0, Math.Max(b - (a + aLong), a - (b + bLong)));

		void Focus(VisualElement e, bool stay = false)
		{
			if (focused != e)
			{
				focused?.RemoveFromClassList("pad");
				focused = e;
				if (e != null) Game.Audio?.Sfx("toggle");
			}
			if (e == null) return;
			e.AddToClassList("pad");
			index = Math.Max(0, Choices().IndexOf(e));
			// A sheet just opened has no layout to scroll by until the next frame; one built anew keeps its place.
			if (!stay && List(e) is ScrollView list) list.schedule.Execute(() => { if (e == focused && list.Contains(e)) list.ScrollTo(e); }).StartingIn(20);
		}

		static ScrollView List(VisualElement e)
		{
			for (; e != null; e = e.parent) if (e is ScrollView list) return list;
			return null;
		}

		void Scroll(float by)
		{
			ScrollView list = List(focused) ?? Find(Root);
			if (list == null) return;
			Vector2 now = list.scrollOffset;
			list.scrollOffset = new Vector2(now.x, Math.Max(0, now.y + by));
		}

		static ScrollView Find(VisualElement e)
		{
			if (e == null || e is ScrollView) return e as ScrollView;
			foreach (VisualElement child in e.Children()) if (Find(child) is ScrollView found) return found;
			return null;
		}

		void Press(VisualElement e)
		{
			if (e?.panel == null) return;
			pressing = true;
			try
			{
				// What Enter does to a focused button: it goes through the button's own click, sound and all.
				using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
				submit.target = e;
				e.SendEvent(submit);
			}
			finally { pressing = false; }
		}

		#endregion On sheets and cards

		/// <summary>What the buttons do right now, in a line at the foot of the screen.</summary>
		void Prompt()
		{
			(string yes, string no, string grab, string rocks) = PadState.Names();
			Hint.Say(!inField ? $"{yes}  Choose     {no}  Back     L R  Pages"
				: ui.Field.Rocks ? $"{yes}  Lay or lift     {no}  Done"
				: ui.Field.Holding != null ? $"{yes}  Put down     {no}  Cancel"
				: Game.Board?.GemAt(tile) != null ? $"{yes}  Look     {grab}  Pick up     {rocks}  Rocks     L R  Pages"
				: $"{grab}  Place a gem     {rocks}  Rocks     L R  Pages");
		}
	}
}
