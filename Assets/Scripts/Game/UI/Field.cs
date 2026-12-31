using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;

using PointerType = UnityEngine.UIElements.PointerType; // IMGUI has one too

namespace GemTD.UI
{
	/// <summary>
	/// Fingers on the battlefield: drag a gem from the tray or the field to place, move, swap or store it;
	/// or hold one and tap a tile; or lay rocks. While something is on the finger the overlay lights where
	/// it may go, and says why it may not where it may not.
	/// </summary>
	public class Field
	{
		readonly GameUi ui;
		public readonly VisualElement Surface = Ui.Box("layer field");
		public readonly FieldOverlay Overlay;
		public readonly VisualElement DragLayer = Ui.Box("layer");
		readonly GemGlyph ghost = new GemGlyph().With("drag");
		readonly Label why = Ui.Text("", "why");

		/// <summary>Finger travel, in interface units, before a press becomes a drag.</summary>
		const float Slop = 10;
		/// <summary>A finger hides what's under it, so the gem rides this far above.</summary>
		const float Lift = 44;

		class Press { public GemInstance Gem; public Vector2 From; public int Pointer; public bool FromTray, InList; public bool Touch; }
		Press press;

		public GemInstance Dragged { get; private set; }
		public bool Dragging => Dragged != null;
		/// <summary>Chosen in its sheet, waiting for a tap on a tile.</summary>
		public GemInstance Holding { get; private set; }
		public bool Rocks { get; private set; }
		public bool Busy => Dragging || Holding != null || Rocks;
		GemInstance about;
		Vector2Int? over;

		public Field(GameUi ui)
		{
			this.ui = ui;
			Overlay = new FieldOverlay(this);
			DragLayer.pickingMode = PickingMode.Ignore;
			DragLayer.Put(ghost, why);
			ghost.usageHints = why.usageHints = UsageHints.DynamicTransform;
			ghost.Show(false);
			why.Show(false);
			Surface.RegisterCallback<PointerDownEvent>(Pressed);
			// A mouse can look before it presses.
			Surface.RegisterCallback<PointerMoveEvent>(e => { if (press != null || e.pointerType != PointerType.mouse) return; if (Rocks) Preview(e.position); else Look(e.position); });
			Surface.RegisterCallback<PointerLeaveEvent>(e => LookAway());
		}

		GemInstance looked;

		/// <summary>The mouse over a gem on the field: its reach and what it is, before anything is clicked.</summary>
		void Look(Vector2 at)
		{
			GemInstance gem = ui.Desk && !Busy && PanelToTile(at, out Vector2Int tile) ? Game.Board?.GemAt(tile) : null;
			if (gem == looked) return;
			LookAway();
			looked = gem;
			Overlay.Looked = gem;
			if (gem != null) ui.Tips.Say(new Rect(at.x - 24, at.y - 36, 48, 72), UI.Look.About(gem));
		}

		void LookAway()
		{
			if (looked == null) return;
			looked = Overlay.Looked = null;
			ui.Tips.Hide();
		}

		/// <summary>The status pill's text while a tool is in hand.</summary>
		public string Prompt => Holding != null ? $"{ui.Press} a lit tile for {Holding.Def.Name}" : Rocks ? $"{ui.Press} the path to lay a rock, or a rock to lift it" : null;

		#region Pointer

		/// <summary>Makes a tray well something to pull a gem out of. Sideways pulls are left to the scrolling; in a list, whatever a finger pulls is.</summary>
		public GemWell Draggable(GemWell well, bool inList = false)
		{
			well.pickingMode = PickingMode.Position;
			well.With("tap");
			well.RegisterCallback<PointerDownEvent>(e => Begin(well.Gem, e, true, inList));
			return well;
		}

		void Pressed(PointerDownEvent e)
		{
			LookAway();
			if (e.button == 1) { if (Busy) StopTools(); else ui.Close(); ui.Flush(); return; } // the right button puts things away
			if (e.button != 0) return;
			Vector2 at = e.position;
			GemInstance gem = Holding == null && !Rocks && PanelToTile(at, out Vector2Int tile) ? Game.Board?.GemAt(tile) : null;
			Begin(gem, e, false);
			if (Rocks) Preview(at);
		}

		void Begin(GemInstance gem, PointerDownEvent e, bool fromTray, bool inList = false)
		{
			if (press != null || Dragging) return; // a second finger
			press = new Press { Gem = gem, From = e.position, Pointer = e.pointerId, FromTray = fromTray, InList = inList, Touch = e.pointerType != PointerType.mouse };
			// Caught at the top on the way down, whatever is under the finger by then.
			ui.App.RegisterCallback<PointerMoveEvent>(Moved, TrickleDown.TrickleDown);
			ui.App.RegisterCallback<PointerUpEvent>(Released, TrickleDown.TrickleDown);
			ui.App.RegisterCallback<PointerCancelEvent>(Cancelled, TrickleDown.TrickleDown);
		}

		void End()
		{
			ui.App.UnregisterCallback<PointerMoveEvent>(Moved, TrickleDown.TrickleDown);
			ui.App.UnregisterCallback<PointerUpEvent>(Released, TrickleDown.TrickleDown);
			ui.App.UnregisterCallback<PointerCancelEvent>(Cancelled, TrickleDown.TrickleDown);
			if (press != null) ui.App.ReleasePointer(press.Pointer);
			press = null;
		}

		void Moved(PointerMoveEvent e)
		{
			if (press == null || e.pointerId != press.Pointer) return;
			Vector2 at = e.position;
			float x = at.x - press.From.x, y = at.y - press.From.y;
			if (Rocks) { Preview(at); return; }
			if (!Dragging)
			{
				if (press.Gem == null || Math.Abs(x) + Math.Abs(y) < Slop) return;
				bool along = ui.Low ? Math.Abs(y) > Math.Abs(x) : Math.Abs(x) > Math.Abs(y);
				if (press.FromTray && press.Touch && (along || press.InList)) { End(); return; } // that's a scroll
				Start(press.Gem);
				ui.App.CapturePointer(press.Pointer); // from here no list scrolls and no button clicks
			}
			Carry(at);
		}

		void Start(GemInstance gem)
		{
			Holding = null;
			Dragged = gem;
			ghost.Show(gem.Def);
			ghost.Show(true);
			Overlay.Offer(gem);
			ui.Hud.Dragging(true);
			ui.Mark(Dirty.Board);
			Game.Audio?.Sfx("gem_pickup");
		}

		void Carry(Vector2 at)
		{
			if (press.Touch) at.y -= Lift;
			ghost.style.translate = new Translate(at.x - 36, at.y - 44);
			string reason = null;
			if (OverTray(at, press.Touch))
			{
				over = null;
				reason = Dragged.OnBoard ? Game.Board?.WhyNotStore(Dragged) : null;
			}
			else
			{
				over = Overlay.Snap(at);
				if (over is Vector2Int tile) reason = Game.Board.WhyNotPlace(Dragged, tile);
			}
			if (over is Vector2Int home && Dragged.OnBoard && home == Dragged.Tile) reason = null;
			Overlay.Point(over, reason == null);
			Explain(reason, at);
		}

		void Explain(string reason, Vector2 at)
		{
			// Nothing wrong with it: then what it would make there, before it's let go.
			string good = reason == null && over is Vector2Int tile && Dragging ? Makes(Dragged, tile) : null;
			why.EnableInClassList("why--good", good != null);
			why.Show(reason != null || good != null);
			if (reason == null && good == null) return;
			why.Say(reason ?? good);
			float width = 220;
			why.style.translate = new Translate(Math.Clamp(at.x - width / 2, 8, Math.Max(8, ui.Units.x - width - 8)), Math.Max(ui.Safe.Top + 8, at.y - 110));
		}

		/// <summary>The team this gem would make or join there, in a line. Null for none.</summary>
		static string Makes(GemInstance gem, Vector2Int tile)
		{
			Team team = Game.Teams?.With(gem, tile).OrderByDescending(t => t.Gems.Count).FirstOrDefault();
			if (team == null) return null;
			return team.Step == 0 ? $"{team.Def.Name}: {TeamsSheet.Count(team)}" : $"{team.Def.Name}{(team.Step == 2 ? " doubled" : "")}. {team.Def.Says(team.Step)}";
		}

		bool OverTray(Vector2 at, bool touch)
		{
			Rect tray = ui.Hud.Tray.worldBound;
			return tray.Contains(at) || (touch && tray.Contains(new Vector2(at.x, at.y + Lift)));
		}

		void Released(PointerUpEvent e)
		{
			if (press == null || e.pointerId != press.Pointer) return;
			Press was = press;
			Vector2 at = e.position;
			bool dragging = Dragging;
			GemInstance gem = Dragged;
			if (dragging) Carry(at);
			Vector2Int? tile = over;
			End();
			if (dragging)
			{
				if (was.Touch) at.y -= Lift;
				bool tray = OverTray(at, was.Touch);
				Drop();
				if (tray) { if (gem.OnBoard) Store(gem); }
				else if (tile is Vector2Int spot) Place(gem, spot);
			}
			else if (Math.Abs(at.x - was.From.x) + Math.Abs(at.y - was.From.y) < Slop * 2)
			{
				if (was.FromTray)
				{
					if (was.Gem == null) { }
					else if (Game.Lab?.IsSample(was.Gem) != true) ui.Open(ui.SheetOf(was.Gem));
					else if (Holding == was.Gem) StopTools();
					else Hold(was.Gem);
				}
				else Tap(at);
			}
			else if (Rocks) Tap(at);
			ui.Flush();
		}

		void Cancelled(PointerCancelEvent e)
		{
			if (press == null || e.pointerId != press.Pointer) return;
			End();
			Drop();
			ui.Flush();
		}

		void Drop()
		{
			Dragged = null;
			over = null;
			ghost.Show(false);
			why.Show(false);
			Overlay.Offer(Holding);
			ui.Hud.Dragging(false);
			ui.Mark(Dirty.Board);
		}

		void Tap(Vector2 at)
		{
			if (Game.Board != null && PanelToTile(at, out Vector2Int tile)) TapTile(tile, Overlay.Snap(at));
		}

		/// <summary>snapped: the lit tile nearest to where the finger came down, for a finger that just missed one.</summary>
		public void TapTile(Vector2Int tile, Vector2Int? snapped = null)
		{
			if (Game.Board == null) return;
			if (Rocks) { Rock(tile); return; }
			if (Holding != null)
			{
				GemInstance gem = Holding;
				// The lab's samples never run out.
				if (Place(gem, snapped ?? tile) && Game.Lab?.IsSample(gem) != true) StopTools();
				return;
			}
			GemInstance there = Game.Board.GemAt(tile);
			if (there != null) ui.Open(ui.SheetOf(there));
			else ui.Close();
		}

		#endregion Pointer

		#region Controller

		/// <summary>The controller's cursor is here now, or gone.</summary>
		public void PointAt(Vector2Int? tile)
		{
			Overlay.Cursor = tile;
			if (tile is not Vector2Int at) { why.Show(false); return; }
			if (Holding != null)
			{
				string reason = Game.Board.WhyNotPlace(Holding, at), good = reason == null ? Makes(Holding, at) : null;
				Overlay.Point(at, reason == null);
				why.EnableInClassList("why--good", good != null);
				why.Show(good != null);
				if (good != null && TileToPanel(at, out Vector2 there))
				{
					why.Say(good);
					why.style.translate = new Translate(Math.Clamp(there.x - 110, 8, Math.Max(8, ui.Units.x - 228)), Math.Max(ui.Safe.Top + 8, there.y - 110));
				}
			}
			else if (Rocks && TileToPanel(at, out Vector2 spot)) Preview(at, spot);
		}

		/// <summary>Picks up the gem on this tile; on an empty plot, asks which gem goes there.</summary>
		public void Grab(Vector2Int tile)
		{
			if (Holding != null) { StopTools(); return; }
			GemInstance gem = Game.Board?.GemAt(tile);
			if (gem == null) { ui.Open(Game.Lab != null ? new LabGemsSheet() : new GemsSheet()); return; }
			Hold(gem);
			PointAt(tile);
			Game.Audio?.Sfx("gem_pickup");
		}

		#endregion Controller

		#region Doing

		public bool Place(GemInstance gem, Vector2Int tile)
		{
			if (Game.Board == null || (gem.OnBoard && gem.Tile == tile)) return false;
			string reason = Game.Board.WhyNotPlace(gem, tile);
			bool swap = Game.Board.GemAt(tile) != null;
			if (reason != null || !(Game.Lab?.IsSample(gem) == true ? Game.Lab.Stamp(gem, tile) : Game.Board.Place(gem, tile))) { ui.Refuse(reason ?? "It can't go there"); return false; }
			if (swap) Game.Audio?.Sfx("gem_swap");
			ui.Mark(Dirty.Board | Dirty.Gems);
			return true;
		}

		public bool Store(GemInstance gem)
		{
			if (Game.Board == null) return false;
			if (Game.Lab != null) { Game.Lab.Remove(gem); return true; }
			string reason = Game.Board.WhyNotStore(gem);
			if (reason != null || !Game.Board.Store(gem)) { ui.Refuse(reason ?? "It can't be stored now"); return false; }
			ui.Mark(Dirty.Board | Dirty.Gems);
			return true;
		}

		/// <summary>From the gem's sheet: closes it and waits for a tile.</summary>
		public void Hold(GemInstance gem)
		{
			ui.Close();
			StopTools();
			Holding = gem;
			Overlay.Offer(gem);
			ui.Mark(Dirty.Board | Dirty.Run);
		}

		public void ToggleRocks()
		{
			bool start = !Rocks;
			ui.Close();
			StopTools();
			if (!start || Game.Board == null) return;
			Rocks = true;
			Overlay.Lay(true);
			ui.Mark(Dirty.Board | Dirty.Run);
		}

		void Preview(Vector2 at)
		{
			bool on = PanelToTile(at, out Vector2Int tile);
			if (on) Preview(tile, at);
			else { Overlay.Trial(null); why.Show(false); }
		}

		void Preview(Vector2Int tile, Vector2 at)
		{
			Overlay.Trial(tile);
			Explain(!Game.Board.HasRock(tile) ? Game.Board.WhyNotRock(tile) : null, at);
		}

		void Rock(Vector2Int tile)
		{
			why.Show(false);
			if (Game.Board.HasRock(tile))
			{
				if (Game.Board.RemoveRock(tile)) ui.Toast("rock", "Rock lifted");
			}
			else
			{
				string reason = Game.Board.WhyNotRock(tile);
				if (reason != null || !Game.Board.PlaceRock(tile)) ui.Refuse(reason ?? "A rock can't go there");
			}
			Overlay.Trial(null);
			ui.Mark(Dirty.Board | Dirty.Run);
		}

		public void StopTools()
		{
			if (Dragging) { End(); Drop(); }
			if (Holding == null && !Rocks) return;
			Holding = null;
			Rocks = false;
			why.Show(false);
			Overlay.Lay(false);
			Overlay.Offer(null);
			ui.Mark(Dirty.Board | Dirty.Run);
		}

		/// <summary>Shows a placed gem's reach while its sheet is open.</summary>
		public void About(GemInstance gem)
		{
			about = gem;
			Overlay.About = gem != null && gem.OnBoard ? gem : null;
		}

		public void Refresh(Dirty what)
		{
			if ((what & (Dirty.Board | Dirty.Gems)) == 0) return;
			About(about);
			Overlay.Again();
		}

		/// <summary>The overlay is drawn in screen space, so it has to follow when the camera moves.</summary>
		public void Watch() => Overlay.Watch();

		#endregion Doing

		#region Where things are

		public bool PanelToTile(Vector2 at, out Vector2Int tile)
		{
			tile = default;
			if (Game.Board?.Map == null || !PanelToWorld(at, out Vector3 world)) return false;
			tile = Game.Board.WorldToTile(world);
			return Game.Board.Map.InBounds(tile);
		}

		public bool PanelToWorld(Vector2 at, out Vector3 world)
		{
			world = default;
			Camera camera = Camera.main;
			float width = ui.App.worldBound.width;
			if (camera == null || !(width > 1)) return false;
			float scale = Screen.width / width;
			Ray ray = camera.ScreenPointToRay(new Vector3(at.x * scale, Screen.height - at.y * scale, 0));
			if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return false;
			world = ray.GetPoint(distance);
			return true;
		}

		public bool WorldToPanel(Vector3 world, out Vector2 at)
		{
			at = default;
			Camera camera = Camera.main;
			if (camera == null || ui.App.panel == null) return false;
			at = RuntimePanelUtils.CameraTransformWorldToPanel(ui.App.panel, world, camera);
			return true;
		}

		public bool TileToPanel(Vector2Int tile, out Vector2 at)
		{
			at = default;
			return Game.Board != null && WorldToPanel(Game.Board.TileToWorld(tile), out at);
		}

		#endregion Where things are
	}

	/// <summary>What's drawn over the board: lit tiles, the pointed-at tile, a gem's reach, and routes before and after a rock.</summary>
	public class FieldOverlay : VisualElement
	{
		readonly Field field;
		readonly HashSet<Vector2Int> good = new();
		/// <summary>Plots where the gem in hand would make a team or grow one, by its element.</summary>
		readonly Dictionary<Vector2Int, ElementType> teamed = new();
		GemInstance offered, about;
		Vector2Int? point, trial;
		bool pointGood, rocks;
		Vector2 seenA, seenB;

		public FieldOverlay(Field field)
		{
			this.field = field;
			pickingMode = PickingMode.Ignore;
			this.With("layer");
			generateVisualContent = Draw;
		}

		public GemInstance About { get => about; set { if (about != value) { about = value; MarkDirtyRepaint(); } } }
		GemInstance looked;
		/// <summary>The gem under the mouse.</summary>
		public GemInstance Looked { set { if (looked != value) { looked = value; MarkDirtyRepaint(); } } }
		bool Busy => offered != null || about != null || looked != null || rocks || cursor != null;

		Vector2Int? cursor;
		/// <summary>The tile a controller is on.</summary>
		public Vector2Int? Cursor { get => cursor; set { if (cursor != value) { cursor = value; MarkDirtyRepaint(); } } }

		/// <summary>Lights every tile this gem may go to.</summary>
		public void Offer(GemInstance gem)
		{
			offered = gem;
			point = null;
			Again();
		}

		public void Again()
		{
			good.Clear();
			teamed.Clear();
			if (offered != null && Game.Board?.Map != null)
			{
				foreach (TileData tile in Game.Board.Map.GetTilesOfType(TileType.Buildable))
					if (Game.Board.WhyNotPlace(offered, tile.Position) == null) good.Add(tile.Position);
				foreach (Vector2Int tile in good) if (Game.Teams?.With(offered, tile).Where(t => t.Step > 0).OrderByDescending(t => t.Gems.Count).FirstOrDefault() is Team team) teamed[tile] = team.Def.Element;
			}
			MarkDirtyRepaint();
		}

		public void Point(Vector2Int? tile, bool allowed)
		{
			if (point == tile && pointGood == allowed) return;
			point = tile;
			pointGood = allowed;
			MarkDirtyRepaint();
		}

		public void Lay(bool on)
		{
			rocks = on;
			trial = null;
			MarkDirtyRepaint();
		}

		public void Trial(Vector2Int? tile)
		{
			if (trial == tile) return;
			trial = tile;
			MarkDirtyRepaint();
		}

		/// <summary>The tile meant: the one pointed at if it's allowed, else a lit one within a tile's reach, else the one pointed at after all, to say why not.</summary>
		public Vector2Int? Snap(Vector2 at)
		{
			if (Game.Board?.Map == null || !field.PanelToWorld(at, out Vector3 world)) return null;
			Vector2Int tile = Game.Board.WorldToTile(world);
			if (good.Contains(tile)) return tile;
			float best = 0.95f;
			Vector2Int? nearest = null;
			foreach (Vector2Int option in good)
			{
				Vector3 there = Game.Board.TileToWorld(option);
				float distance = Vector3.Distance(new Vector3(there.x, 0, there.z), new Vector3(world.x, 0, world.z));
				if (distance < best) { best = distance; nearest = option; }
			}
			return nearest ?? (Game.Board.Map.InBounds(tile) ? tile : null);
		}

		public void Watch()
		{
			if (!Busy || Game.Board?.Map == null) return;
			if (!field.TileToPanel(default, out Vector2 a) || !field.TileToPanel(new Vector2Int(Game.Board.Map.Width, Game.Board.Map.Height), out Vector2 b)) return;
			if (Vector2.Distance(a, seenA) + Vector2.Distance(b, seenB) < 0.5f) return;
			seenA = a;
			seenB = b;
			MarkDirtyRepaint();
		}

		void Draw(MeshGenerationContext context)
		{
			if (!Busy || Game.Board?.Map == null) return;
			Painter2D painter = context.painter2D;
			painter.lineJoin = LineJoin.Round;
			painter.lineCap = LineCap.Round;

			if (about != null) Reach(painter, Game.Board.TileToWorld(about.Tile), RangeOf(about));
			if (looked != null && looked != about && looked.OnBoard) Reach(painter, Game.Board.TileToWorld(looked.Tile), RangeOf(looked));
			if (offered == null && Game.Teams != null && (looked ?? about) is GemInstance seen) foreach (Team team in Game.Teams.Of(seen)) Bonds(painter, team, seen.Tile);
			if (offered != null)
			{
				foreach (Vector2Int tile in good)
				{
					Tile(painter, tile, 0.08f, Look.Fade(Look.Cream, 0.4f), null);
					Dot(painter, tile);
					if (teamed.TryGetValue(tile, out ElementType element)) Tile(painter, tile, 0.08f, Look.Fade(Look.Body(element), 0.45f), Look.Body(element));
				}
				if (point is Vector2Int spot)
				{
					Tile(painter, spot, 0.02f, Look.Fade(pointGood ? Look.Go : Look.Stop, 0.3f), pointGood ? Look.Go : Look.Stop);
					if (!pointGood) Cross(painter, spot);
					else Reach(painter, Game.Board.TileToWorld(spot), RangeOf(offered));
					if (pointGood && Game.Teams != null) foreach (Team team in Game.Teams.With(offered, spot)) Bonds(painter, team, spot);
				}
			}
			if (rocks) DrawRocks(painter);
			if (cursor is Vector2Int here && offered == null) Tile(painter, here, 0.02f, Look.Fade(Look.Frost, 0.18f), Look.Frost);
		}

		/// <summary>Who's in it, joined up. The gem in hand counts as standing where it's held.</summary>
		void Bonds(Painter2D painter, Team team, Vector2Int spot)
		{
			Vector2Int At(GemInstance gem) => gem == offered ? spot : gem.Tile;
			painter.strokeColor = Look.Fade(Look.Body(team.Def.Element), team.Step > 0 ? 0.95f : 0.5f);
			painter.lineWidth = team.Step == 2 ? 8 : 5;
			painter.BeginPath();
			for (int i = 0; i < team.Gems.Count; i++)
			{
				for (int j = i + 1; j < team.Gems.Count; j++)
				{
					if (!TeamTable.Touch(At(team.Gems[i]), At(team.Gems[j])) || !Corner(At(team.Gems[i]), 0, 0, out Vector2 a) || !Corner(At(team.Gems[j]), 0, 0, out Vector2 b)) continue;
					painter.MoveTo(a);
					painter.LineTo(b);
				}
			}
			painter.Stroke();
		}

		void DrawRocks(Painter2D painter)
		{
			foreach (IReadOnlyList<Vector2Int> route in Game.Board.Routes) Route(painter, route, Look.Fade(Look.Cream, 0.95f), 6, false);
			if (!(trial is Vector2Int tile)) return;
			bool lift = Game.Board.HasRock(tile);
			IReadOnlyList<IReadOnlyList<Vector2Int>> then = lift ? null : Game.Board.RoutesWithRock(tile);
			bool fine = lift || (then != null && Game.Board.WhyNotRock(tile) == null);
			Tile(painter, tile, 0.04f, Look.Fade(fine ? Look.Frost : Look.Stop, 0.45f), fine ? Look.Frost : Look.Stop);
			if (!fine) Cross(painter, tile);
			if (then != null) foreach (IReadOnlyList<Vector2Int> route in then) Route(painter, route, Look.Frost, 5, true);
		}

		static float RangeOf(GemInstance gem)
		{
			double range = Game.Levels != null ? (double)Game.Levels.Stat(gem, StatType.Range) : gem.Def.Range;
			return gem.Def.Shape == AttackShape.Support && gem.Def.Auras.Count > 0 ? (float)gem.Def.Auras[0].Radius : (float)range;
		}

		bool Corner(Vector2Int tile, float x, float z, out Vector2 at) => field.WorldToPanel(Game.Board.TileToWorld(tile) + new Vector3(x, 0, z), out at);

		void Tile(Painter2D painter, Vector2Int tile, float inset, Color fill, Color? line)
		{
			float k = 0.5f - inset;
			if (!Corner(tile, -k, -k, out Vector2 a) || !Corner(tile, k, -k, out Vector2 b) || !Corner(tile, k, k, out Vector2 c) || !Corner(tile, -k, k, out Vector2 d)) return;
			painter.BeginPath();
			painter.MoveTo(a);
			painter.LineTo(b);
			painter.LineTo(c);
			painter.LineTo(d);
			painter.ClosePath();
			painter.fillColor = fill;
			painter.Fill();
			if (line == null) return;
			painter.strokeColor = line.Value;
			painter.lineWidth = 3;
			painter.Stroke();
		}

		/// <summary>So "allowed" isn't told by colour alone.</summary>
		void Dot(Painter2D painter, Vector2Int tile)
		{
			if (!Corner(tile, 0, 0, out Vector2 at)) return;
			painter.BeginPath();
			painter.Arc(at, 3, Angle.Degrees(0), Angle.Degrees(360));
			painter.fillColor = Look.Go;
			painter.Fill();
		}

		void Cross(Painter2D painter, Vector2Int tile)
		{
			if (!Corner(tile, 0, 0, out Vector2 at)) return;
			painter.strokeColor = Look.Cream;
			painter.lineWidth = 3;
			painter.BeginPath();
			painter.MoveTo(new Vector2(at.x - 6, at.y - 6));
			painter.LineTo(new Vector2(at.x + 6, at.y + 6));
			painter.MoveTo(new Vector2(at.x + 6, at.y - 6));
			painter.LineTo(new Vector2(at.x - 6, at.y + 6));
			painter.Stroke();
		}

		void Reach(Painter2D painter, Vector3 centre, float radius)
		{
			const int Steps = 48;
			painter.BeginPath();
			for (int i = 0; i < Steps; i++)
			{
				double angle = i * 2 * Math.PI / Steps;
				if (!field.WorldToPanel(centre + new Vector3((float)Math.Cos(angle) * radius, 0, (float)Math.Sin(angle) * radius), out Vector2 at)) return;
				if (i == 0) painter.MoveTo(at);
				else painter.LineTo(at);
			}
			painter.ClosePath();
			painter.fillColor = Look.Fade(Look.Cream, 0.12f);
			painter.Fill();
			painter.strokeColor = Look.Fade(Look.Cream, 0.9f);
			painter.lineWidth = 2;
			painter.Stroke();
		}

		/// <summary>A solid line for the way they walk now; short dashes for the way they'd walk then.</summary>
		void Route(Painter2D painter, IReadOnlyList<Vector2Int> route, Color color, float width, bool dashed)
		{
			painter.strokeColor = color;
			painter.lineWidth = width;
			painter.BeginPath();
			Vector2 last = default;
			for (int i = 0; i < route.Count; i++)
			{
				if (!Corner(route[i], 0, 0, out Vector2 at)) return;
				if (i == 0) painter.MoveTo(at);
				else if (!dashed) painter.LineTo(at);
				else
				{
					Vector2 part(float t) => new Vector2(last.x + (at.x - last.x) * t, last.y + (at.y - last.y) * t);
					painter.MoveTo(part(0.2f));
					painter.LineTo(part(0.7f));
				}
				last = at;
			}
			painter.Stroke();
		}
	}
}
