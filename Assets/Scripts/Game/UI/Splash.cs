using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>
	/// Painted pictures that set a scene: the game opening, and a zone seen for the first time. One fills the
	/// screen, says a line, and goes by itself or at a tap. Without its picture nothing is shown at all.
	/// The game runs on behind it, and cards wait until it's gone.
	/// </summary>
	public class Splash
	{
		const int TitleTime = 3200, ZoneTime = 3600, FadeTime = 360;

		readonly GameUi ui;
		public readonly VisualElement Layer = Ui.Box("layer splash splash--out gone");
		readonly VisualElement words = Ui.Box("splash__words");
		readonly Label title = Ui.Text("", "splash__title"), text = Ui.Text("", "splash__text");
		/// <summary>The game's name as a drawing, for the title.</summary>
		readonly VisualElement logo = Ui.Box("splash__logo gone");
		string picture;
		/// <summary>Counts showings, so a timer left over from one can't end the next.</summary>
		int turn;

		public Splash(GameUi ui)
		{
			this.ui = ui;
			Layer.Put(Ui.Box("push"), logo, words.Put(title, text));
			logo.pickingMode = PickingMode.Ignore;
			words.pickingMode = PickingMode.Ignore;
			Layer.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); Dismiss(); });
		}

		public bool Showing { get; private set; }

		public void Title() => Show("title", "Gem Incremental", "Tower defence, one gem at a time", TitleTime, true);

		/// <summary>Beside each other on a wide screen, above each other on a tall one. Without the drawing the words say it.</summary>
		void ShowLogo()
		{
			Texture2D drawn = picture == "title" ? UiAssets.Logo(ui.Tall ? "logo_stacked" : "logo_wide") : null;
			logo.Show(drawn != null);
			words.Show(drawn == null);
			if (drawn != null) logo.style.backgroundImage = drawn;
		}

		/// <summary>The first sight of a zone.</summary>
		public void Zone(ZoneDef zone, int world)
		{
			if (zone != null) Show("zone_" + zone.Id, zone.Name + (world > 0 ? " " + Look.Roman(world + 1) : ""), zone.Blurb, ZoneTime, false);
		}

		void Show(string name, string says, string more, int time, bool atOnce)
		{
			Texture2D found = Find(name);
			if (found == null) return;
			if (Showing) Release();
			picture = name;
			title.text = says;
			text.text = more ?? "";
			Layer.style.backgroundImage = found;
			ShowLogo();
			Layer.Show(true);
			Showing = true;
			int mine = ++turn;
			// The title is there from the first frame, so the board is never seen half made.
			if (atOnce) Layer.RemoveFromClassList("splash--out");
			else Layer.schedule.Execute(() => { if (mine == turn) Layer.RemoveFromClassList("splash--out"); }).StartingIn(20);
			Layer.schedule.Execute(() => { if (mine == turn) Dismiss(); }).StartingIn(time);
		}

		public bool Dismiss()
		{
			if (!Showing) return false;
			Showing = false;
			int mine = ++turn;
			Layer.AddToClassList("splash--out");
			Layer.pickingMode = PickingMode.Ignore; // what's fading no longer takes taps
			Layer.schedule.Execute(() =>
			{
				if (mine != turn) return;
				Layer.Show(false);
				Layer.pickingMode = PickingMode.Position;
				Layer.style.backgroundImage = StyleKeyword.Null;
				Release();
			}).StartingIn(FadeTime);
			return true;
		}

		/// <summary>Turned on its side, the screen wants the other crop.</summary>
		public void Arrange()
		{
			if (!Showing) return;
			Layer.style.backgroundImage = Find(picture);
			ShowLogo();
		}

		/// <summary>Each scene is painted wide, and tall as "name_p". Either will do for the other: it fills the screen and loses its edges.</summary>
		Texture2D Find(string name)
		{
			Texture2D tall = ui.Tall ? UiAssets.Splash(name + "_p") : null;
			return tall != null ? tall : UiAssets.Splash(name);
		}

		void Release()
		{
			if (picture == null) return;
			UiAssets.ReleaseSplash(picture);
			UiAssets.ReleaseSplash(picture + "_p");
			picture = null;
		}

		/// <summary>The same pictures as a strip across the top of a card; null without one.</summary>
		public static VisualElement Banner(string name)
		{
			Texture2D found = UiAssets.Splash(name);
			if (found == null) return null;
			VisualElement banner = Ui.Box("card__banner");
			banner.style.backgroundImage = found;
			banner.RegisterCallback<DetachFromPanelEvent>(e => UiAssets.ReleaseSplash(name));
			return banner;
		}
	}
}
