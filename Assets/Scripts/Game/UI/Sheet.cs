using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>What has changed since the screens were last drawn.</summary>
	[Flags]
	public enum Dirty
	{
		None = 0, Money = 1, Gems = 2, Board = 4, Run = 8, Picks = 16, Forges = 32, Quests = 64, Achievements = 128, Daily = 256, Compendium = 512, Prefs = 1024, Places = 2048, Lab = 4096,
		All = ~0,
	}

	public enum SheetSize
	{
		/// <summary>Half a phone's height: the field above stays in play.</summary>
		Half,
		/// <summary>As tall as its contents.</summary>
		Fit,
		Full,
	}

	/// <summary>
	/// A panel over or beside the field. Fill builds the contents; after that, events decide: a change in
	/// Rebuilds runs Fill again (scroll position kept), and any other change only runs the updaters that
	/// Fill registered, so a stream of gold doesn't rebuild lists.
	/// </summary>
	public abstract class Sheet
	{
		readonly List<Action> updaters = new();
		protected ScrollView Body { get; private set; }
		protected VisualElement Tools { get; private set; }
		protected VisualElement Foot { get; private set; }
		Label title, note;
		Button back;
		VisualElement strip;

		public VisualElement Root { get; private set; }

		protected abstract string Title { get; }
		protected virtual string Note => null;
		/// <summary>Which bar item is lit while this is open.</summary>
		public virtual string Tab => null;
		public virtual SheetSize Size => SheetSize.Full;
		/// <summary>On a computer: remains in the panel when nothing else is asked for.</summary>
		public virtual bool Stays => false;
		/// <summary>On a computer: a picture book rather than a tool, so it takes the field's place too.</summary>
		public virtual bool Broad => false;
		/// <summary>On a computer: the sheets beside this one, one click away, as a row of buttons.</summary>
		protected virtual VisualElement Strip() => null;
		protected virtual Dirty Rebuilds => Dirty.None;
		/// <summary>Where the back button goes, or null for none.</summary>
		protected virtual Func<Sheet> Back => null;
		/// <summary>What the back button does; without one, false.</summary>
		public bool GoBack()
		{
			if (Back == null) return false;
			Owner.Open(Back());
			return true;
		}

		/// <summary>The gem on the field this is about, for its range ring.</summary>
		public virtual GemInstance About => null;

		protected static GameUi Owner => GameUi.Instance;

		public VisualElement Build()
		{
			title = Ui.Text("", "sheet__title");
			note = Ui.Text("", "sheet__note");
			back = Ui.IconBtn("back", "btn--quiet sheet__back", () => Owner.Open(Back()));
			Button close = Ui.IconBtn("close", "sheet__close", () => Owner.Close());
			strip = Ui.Box("sheet__strip");
			Tools = Ui.Box("sheet__tools");
			Foot = Ui.Box("sheet__foot");
			Body = new ScrollView(ScrollViewMode.Vertical).With("sheet__body");
			Body.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			Body.contentContainer.With("sheet__pad");
			Root = Ui.Box("sheet sheet--" + Size.ToString().ToLowerInvariant(), Ui.Box("sheet__head", back, title, note, close), strip, Tools, Body, Foot);
			Root.RegisterCallback<PointerDownEvent>(e => Press(), TrickleDown.TrickleDown);
			Root.RegisterCallback<PointerUpEvent>(e => Lift(), TrickleDown.TrickleDown);
			Root.RegisterCallback<PointerCancelEvent>(e => Lift(), TrickleDown.TrickleDown);
			Rebuild();
			return Root;
		}

		#region A finger on it

		// A tap lasts about a tenth of a second and only counts if the button is still there when it ends. In a
		// fight something changes several times in that time, so a rebuild waits for the finger to lift.
		bool pressed;
		Dirty held;
		int press;

		void Press()
		{
			pressed = true;
			int mine = ++press;
			// Should the lift never be heard of (the pointer was taken over by something else), it isn't waited for longer than this.
			Root.schedule.Execute(() => { if (mine == press) Lift(); }).StartingIn(800);
		}

		void Lift()
		{
			if (!pressed) return;
			pressed = false;
			if (held != Dirty.None) Owner?.Mark(held); // The next Flush does it, which is after the click.
			held = Dirty.None;
		}

		#endregion A finger on it

		public void Rebuild()
		{
			updaters.Clear();
			Tools.Clear();
			Foot.Clear();
			Body.Clear();
			strip.Clear();
			if (Owner.Desk) strip.Put(Strip());
			strip.Show(strip.childCount > 0);
			back.Show(Back != null);
			Root?.EnableInClassList("sheet--stays", Stays);
			Fill();
			Tools.Show(Tools.childCount > 0);
			Foot.Show(Foot.childCount > 0);
			Heading();
		}

		void Heading()
		{
			title.Say(Title);
			note.Say(Note ?? "");
		}

		protected abstract void Fill();

		/// <summary>Runs now and whenever something changes without a rebuild.</summary>
		protected void Keep(Action update)
		{
			update();
			updaters.Add(update);
		}

		protected T Add<T>(T element) where T : VisualElement
		{
			Body.Add(element);
			return element;
		}

		public void Refresh(Dirty what)
		{
			if ((what & Rebuilds) != 0)
			{
				if (pressed) held |= what;
				else Rebuild();
				return;
			}
			foreach (Action update in updaters.ToArray()) update();
			Heading();
		}

		/// <summary>Once a second while open, for clocks.</summary>
		public virtual void Second() { }
		public virtual void Closed() { }
	}
}
