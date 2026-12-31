// A stand-in for the part of Unity 6 UI Toolkit the game's interface uses: an element tree with classes,
// inline styles, event dispatch (trickle down, target, bubble up, pointer capture), scheduled items and a
// painter that records what it was told. No layout and no style sheets: Headless.UiSim gives tests clicks,
// drags and time, and can write the tree out as HTML for a browser to lay out. Test-only.
// Every public name here exists in UnityEngine.UIElements 6000.5; Docs/ui/tools/check_api.py compares them.
using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Text;

namespace UnityEngine
{
	public static partial class Screen { public static Rect safeArea = new(0, 0, 1920, 1080); public static float dpi = 96; }
	public static class GUIUtility { public static string systemCopyBuffer = ""; }
	[Flags] public enum EventModifiers { None = 0, Shift = 1, Control = 2, Alt = 4, Command = 8 }
	public enum KeyCode { None = 0, Backspace = 8, Return = 13, Escape = 27, Space = 32, Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, B = 98, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z }
	public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
}

namespace UnityEngine.UIElements
{
	#region Style values

	public enum Align { Auto, FlexStart, Center, FlexEnd, Stretch }
	public enum Justify { FlexStart, Center, FlexEnd, SpaceBetween, SpaceAround, SpaceEvenly }
	public enum FlexDirection { Column, ColumnReverse, Row, RowReverse }
	public enum Wrap { NoWrap, Wrap, WrapReverse }
	public enum DisplayStyle { Flex, None }
	public enum Visibility { Visible, Hidden }
	public enum Position { Relative, Absolute }
	public enum Overflow { Visible, Hidden }
	public enum WhiteSpace { Normal, NoWrap, Pre, PreWrap }
	public enum PickingMode { Position, Ignore }
	public enum LengthUnit { Pixel, Percent }
	public enum StyleKeyword { Undefined, Null, Auto, None, Initial }
	public enum TrickleDown { NoTrickleDown, TrickleDown }
	[Flags] public enum UsageHints { None = 0, DynamicTransform = 1, GroupTransform = 2, MaskContainer = 4, DynamicColor = 8 }

	public struct Length
	{
		public float value; public LengthUnit unit;
		public Length(float value) { this.value = value; unit = LengthUnit.Pixel; }
		public Length(float value, LengthUnit unit) { this.value = value; this.unit = unit; }
		public static Length Percent(float value) => new(value, LengthUnit.Percent);
		public static Length Pixels(float value) => new(value);
		public static implicit operator Length(float value) => new(value);
		public override string ToString() => value.ToString("0.###", CultureInfo.InvariantCulture) + (unit == LengthUnit.Percent ? "%" : "px");
	}
	public struct Angle { public float value; public Angle(float value) { this.value = value; } public static Angle Degrees(float value) => new(value); public static implicit operator Angle(float value) => new(value); }
	public struct Translate { public Length x, y; public Translate(Length x, Length y) { this.x = x; this.y = y; } }
	public struct Rotate { public Angle angle; public Rotate(Angle angle) { this.angle = angle; } }
	public struct Scale { public Vector3 value; public Scale(Vector2 scale) { value = new Vector3(scale.x, scale.y, 1); } }
	public struct Background { public Texture2D texture; public static Background FromTexture2D(Texture2D t) => new() { texture = t }; }

	public struct StyleLength { public Length value; public StyleKeyword keyword; public StyleLength(StyleKeyword k) { value = default; keyword = k; } public static implicit operator StyleLength(float v) => new() { value = v }; public static implicit operator StyleLength(Length v) => new() { value = v }; public static implicit operator StyleLength(StyleKeyword k) => new(k); public override string ToString() => keyword == StyleKeyword.Undefined ? value.ToString() : keyword == StyleKeyword.Auto ? "auto" : ""; }
	public struct StyleFloat { public float value; public StyleKeyword keyword; public static implicit operator StyleFloat(float v) => new() { value = v }; public static implicit operator StyleFloat(StyleKeyword k) => new() { keyword = k }; public override string ToString() => keyword == StyleKeyword.Undefined ? value.ToString("0.###", CultureInfo.InvariantCulture) : ""; }
	public struct StyleColor { public Color value; public StyleKeyword keyword; public StyleColor(Color v) { value = v; keyword = default; } public static implicit operator StyleColor(Color v) => new(v); public static implicit operator StyleColor(StyleKeyword k) => new() { keyword = k }; public override string ToString() => keyword == StyleKeyword.Undefined ? Headless.UiSim.Css(value) : ""; }
	public struct StyleEnum<T> where T : struct, IConvertible { public T value; public StyleKeyword keyword; public static implicit operator StyleEnum<T>(T v) => new() { value = v }; public static implicit operator StyleEnum<T>(StyleKeyword k) => new() { keyword = k }; public override string ToString() => keyword == StyleKeyword.Undefined ? value.ToString() : ""; }
	public struct StyleBackground { public Background value; public StyleKeyword keyword; public StyleBackground(Texture2D v) { value = new Background { texture = v }; keyword = default; } public static implicit operator StyleBackground(Texture2D v) => new(v); public static implicit operator StyleBackground(Background v) => new() { value = v }; public static implicit operator StyleBackground(StyleKeyword k) => new() { keyword = k }; }
	public struct StyleTranslate { public Translate value; public StyleKeyword keyword; public static implicit operator StyleTranslate(Translate v) => new() { value = v }; public static implicit operator StyleTranslate(StyleKeyword k) => new() { keyword = k }; }
	public struct StyleRotate { public Rotate value; public StyleKeyword keyword; public static implicit operator StyleRotate(Rotate v) => new() { value = v }; public static implicit operator StyleRotate(StyleKeyword k) => new() { keyword = k }; }
	public struct StyleScale { public Scale value; public StyleKeyword keyword; public static implicit operator StyleScale(Scale v) => new() { value = v }; public static implicit operator StyleScale(StyleKeyword k) => new() { keyword = k }; }

	public interface IStyle
	{
		StyleLength width { get; set; } StyleLength height { get; set; } StyleLength minWidth { get; set; } StyleLength minHeight { get; set; } StyleLength maxWidth { get; set; } StyleLength maxHeight { get; set; }
		StyleLength left { get; set; } StyleLength right { get; set; } StyleLength top { get; set; } StyleLength bottom { get; set; }
		StyleLength marginLeft { get; set; } StyleLength marginRight { get; set; } StyleLength marginTop { get; set; } StyleLength marginBottom { get; set; }
		StyleLength paddingLeft { get; set; } StyleLength paddingRight { get; set; } StyleLength paddingTop { get; set; } StyleLength paddingBottom { get; set; }
		StyleFloat flexGrow { get; set; } StyleFloat flexShrink { get; set; } StyleFloat opacity { get; set; } StyleLength flexBasis { get; set; }
		StyleColor color { get; set; } StyleColor backgroundColor { get; set; } StyleColor unityBackgroundImageTintColor { get; set; }
		StyleBackground backgroundImage { get; set; } StyleTranslate translate { get; set; } StyleRotate rotate { get; set; } StyleScale scale { get; set; }
		StyleEnum<DisplayStyle> display { get; set; } StyleEnum<Visibility> visibility { get; set; } StyleEnum<Position> position { get; set; }
	}
	class InlineStyle : IStyle
	{
		public readonly Dictionary<string, object> Set = new();
		T G<T>(string k) => Set.TryGetValue(k, out object v) ? (T)v : default;
		void S(string k, object v) => Set[k] = v;
		public StyleLength width { get => G<StyleLength>("width"); set => S("width", value); } public StyleLength height { get => G<StyleLength>("height"); set => S("height", value); }
		public StyleLength minWidth { get => G<StyleLength>("min-width"); set => S("min-width", value); } public StyleLength minHeight { get => G<StyleLength>("min-height"); set => S("min-height", value); }
		public StyleLength maxWidth { get => G<StyleLength>("max-width"); set => S("max-width", value); } public StyleLength maxHeight { get => G<StyleLength>("max-height"); set => S("max-height", value); }
		public StyleLength left { get => G<StyleLength>("left"); set => S("left", value); } public StyleLength right { get => G<StyleLength>("right"); set => S("right", value); }
		public StyleLength top { get => G<StyleLength>("top"); set => S("top", value); } public StyleLength bottom { get => G<StyleLength>("bottom"); set => S("bottom", value); }
		public StyleLength marginLeft { get => G<StyleLength>("margin-left"); set => S("margin-left", value); } public StyleLength marginRight { get => G<StyleLength>("margin-right"); set => S("margin-right", value); }
		public StyleLength marginTop { get => G<StyleLength>("margin-top"); set => S("margin-top", value); } public StyleLength marginBottom { get => G<StyleLength>("margin-bottom"); set => S("margin-bottom", value); }
		public StyleLength paddingLeft { get => G<StyleLength>("padding-left"); set => S("padding-left", value); } public StyleLength paddingRight { get => G<StyleLength>("padding-right"); set => S("padding-right", value); }
		public StyleLength paddingTop { get => G<StyleLength>("padding-top"); set => S("padding-top", value); } public StyleLength paddingBottom { get => G<StyleLength>("padding-bottom"); set => S("padding-bottom", value); }
		public StyleLength flexBasis { get => G<StyleLength>("flex-basis"); set => S("flex-basis", value); }
		public StyleFloat flexGrow { get => G<StyleFloat>("flex-grow"); set => S("flex-grow", value); } public StyleFloat flexShrink { get => G<StyleFloat>("flex-shrink"); set => S("flex-shrink", value); } public StyleFloat opacity { get => G<StyleFloat>("opacity"); set => S("opacity", value); }
		public StyleColor color { get => G<StyleColor>("color"); set => S("color", value); } public StyleColor backgroundColor { get => G<StyleColor>("background-color"); set => S("background-color", value); } public StyleColor unityBackgroundImageTintColor { get => G<StyleColor>("tint"); set => S("tint", value); }
		public StyleBackground backgroundImage { get => G<StyleBackground>("image"); set => S("image", value); } public StyleTranslate translate { get => G<StyleTranslate>("translate"); set => S("translate", value); } public StyleRotate rotate { get => G<StyleRotate>("rotate"); set => S("rotate", value); } public StyleScale scale { get => G<StyleScale>("scale"); set => S("scale", value); }
		public StyleEnum<DisplayStyle> display { get => G<StyleEnum<DisplayStyle>>("display"); set => S("display", value); } public StyleEnum<Visibility> visibility { get => G<StyleEnum<Visibility>>("visibility"); set => S("visibility", value); } public StyleEnum<Position> position { get => G<StyleEnum<Position>>("position"); set => S("position", value); }
	}

	#endregion Style values

	#region Events

	public delegate void EventCallback<in TEventType>(TEventType evt);
	public interface IEventHandler { }
	public abstract class EventBase : IDisposable
	{
		public IEventHandler target { get; set; } public IEventHandler currentTarget { get; internal set; }
		public bool isPropagationStopped { get; private set; }
		public void StopPropagation() => isPropagationStopped = true;
		internal virtual bool Bubbles => true;
		public void Dispose() { }
	}
	public abstract class EventBase<T> : EventBase where T : EventBase<T>, new() { public static T GetPooled() => new(); }
	public interface IPointerEvent { int pointerId { get; } Vector3 position { get; } int button { get; } string pointerType { get; } }
	public abstract class PointerEventBase<T> : EventBase<T>, IPointerEvent where T : PointerEventBase<T>, new()
	{
		public int pointerId { get; internal set; } public string pointerType { get; internal set; } = "mouse"; public int button { get; internal set; }
		public Vector3 position { get; internal set; } public Vector3 localPosition { get; internal set; } public Vector3 deltaPosition { get; internal set; }
		public bool shiftKey => false; public bool isPrimary => true;
	}
	public sealed class PointerDownEvent : PointerEventBase<PointerDownEvent> { } public sealed class PointerMoveEvent : PointerEventBase<PointerMoveEvent> { }
	public sealed class PointerUpEvent : PointerEventBase<PointerUpEvent> { } public sealed class PointerCancelEvent : PointerEventBase<PointerCancelEvent> { }
	public sealed class PointerEnterEvent : PointerEventBase<PointerEnterEvent> { internal override bool Bubbles => false; }
	public sealed class PointerLeaveEvent : PointerEventBase<PointerLeaveEvent> { internal override bool Bubbles => false; }
	public sealed class ClickEvent : PointerEventBase<ClickEvent> { }
	public class PointerCaptureOutEvent : EventBase<PointerCaptureOutEvent> { public int pointerId { get; internal set; } }
	public class KeyDownEvent : EventBase<KeyDownEvent> { public KeyCode keyCode { get; private set; } public char character { get; private set; } public static KeyDownEvent GetPooled(char c, KeyCode keyCode, EventModifiers modifiers) => new() { character = c, keyCode = keyCode }; }
	public class GeometryChangedEvent : EventBase<GeometryChangedEvent> { internal override bool Bubbles => false; public Rect oldRect { get; private set; } public Rect newRect { get; private set; } public static GeometryChangedEvent GetPooled(Rect oldRect, Rect newRect) => new() { oldRect = oldRect, newRect = newRect }; }
	public class AttachToPanelEvent : EventBase<AttachToPanelEvent> { internal override bool Bubbles => false; } public class DetachFromPanelEvent : EventBase<DetachFromPanelEvent> { internal override bool Bubbles => false; }
	public class ChangeEvent<T> : EventBase<ChangeEvent<T>> { public T previousValue { get; private set; } public T newValue { get; private set; } public static ChangeEvent<T> GetPooled(T previousValue, T newValue) => new() { previousValue = previousValue, newValue = newValue }; }
	public class NavigationMoveEvent : EventBase<NavigationMoveEvent> { } public class NavigationCancelEvent : EventBase<NavigationCancelEvent> { } public class NavigationSubmitEvent : EventBase<NavigationSubmitEvent> { }
	public static class PointerType { public static readonly string mouse = "mouse", touch = "touch", pen = "pen"; }

	public abstract class CallbackEventHandler : IEventHandler
	{
		readonly List<(Type type, bool down, Delegate call)> calls = new();
		public void RegisterCallback<TEventType>(EventCallback<TEventType> callback, TrickleDown useTrickleDown = TrickleDown.NoTrickleDown) where TEventType : EventBase<TEventType>, new()
		{
			var entry = (typeof(TEventType), useTrickleDown == TrickleDown.TrickleDown, (Delegate)callback);
			if (!calls.Contains(entry)) calls.Add(entry); // like Unity, the same callback isn't registered twice
		}
		public void UnregisterCallback<TEventType>(EventCallback<TEventType> callback, TrickleDown useTrickleDown = TrickleDown.NoTrickleDown) where TEventType : EventBase<TEventType>, new() => calls.Remove((typeof(TEventType), useTrickleDown == TrickleDown.TrickleDown, callback));
		internal void Run(EventBase evt, bool down)
		{
			evt.currentTarget = this;
			foreach (var c in calls.ToArray()) if (c.type == evt.GetType() && c.down == down) { try { c.call.DynamicInvoke(evt); } catch (System.Reflection.TargetInvocationException e) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw(); } }
		}
		public abstract void SendEvent(EventBase e);
	}

	#endregion Events

	#region Tree

	public interface IPanel { VisualElement visualTree { get; } VisualElement Pick(Vector2 point); }
	public interface IRuntimePanel : IPanel { }
	class Panel : IRuntimePanel
	{
		public readonly Dictionary<int, VisualElement> Capture = new(); public VisualElement Focused; public long Now; public readonly List<ScheduledItem> Items = new();
		public Panel() { visualTree = new VisualElement { name = "panel" }; visualTree.SetPanel(this); }
		public VisualElement visualTree { get; }
		/// <summary>Topmost pickable element whose rect, as set by a test, holds the point.</summary>
		public VisualElement Pick(Vector2 point) => Headless.UiSim.PickHook?.Invoke(point) ?? visualTree;
	}
	public interface IResolvedStyle { float width { get; } float height { get; } float opacity { get; } DisplayStyle display { get; } }
	class Resolved : IResolvedStyle { public VisualElement E; public float width => E.layout.width; public float height => E.layout.height; public float opacity => E.Inline.Set.ContainsKey("opacity") ? E.style.opacity.value : 1; public DisplayStyle display => E.style.display.value; }

	public class VisualElement : CallbackEventHandler
	{
		readonly List<VisualElement> kids = new(); readonly List<string> classes = new(); internal readonly InlineStyle Inline = new(); Panel own; Rect rect;
		public string name { get; set; } = ""; public object userData { get; set; } public string tooltip { get; set; } public PickingMode pickingMode { get; set; } public bool focusable { get; set; } public string viewDataKey { get; set; } public UsageHints usageHints { get; set; }
		public IStyle style => Inline; public IResolvedStyle resolvedStyle => new Resolved { E = this }; public StyleSheetSet styleSheets { get; } = new();
		public VisualElement parent { get; private set; } public IPanel panel => own; internal Panel OwnPanel => own;
		public virtual VisualElement contentContainer => this;
		public Rect layout => rect; public Rect contentRect => new(0, 0, rect.width, rect.height);
		/// <summary>Tests set this in panel space; nested offsets aren't added up.</summary>
		public Rect worldBound => rect;
		internal void SetRect(Rect r) { Rect old = rect; rect = r; Headless.UiSim.Send(this, GeometryChangedEvent.GetPooled(old, r)); }
		public bool enabledSelf { get; private set; } = true; public bool enabledInHierarchy => enabledSelf && (parent == null || parent.enabledInHierarchy);
		public bool visible { get => style.visibility.value == Visibility.Visible; set => style.visibility = value ? Visibility.Visible : Visibility.Hidden; }
		public Action<MeshGenerationContext> generateVisualContent { get; set; } internal int Repaints; public void MarkDirtyRepaint() => Repaints++;

		public int childCount => contentContainer.kids.Count; public VisualElement this[int key] => contentContainer.kids[key]; public VisualElement ElementAt(int index) => contentContainer.kids[index]; public IEnumerable<VisualElement> Children() => contentContainer.kids; public int IndexOf(VisualElement element) => contentContainer.kids.IndexOf(element);
		internal List<VisualElement> Kids => kids;
		public void Add(VisualElement child) => Insert(childCount, child);
		public void Insert(int index, VisualElement element) { if (contentContainer != this) contentContainer.Insert(index, element); else InsertHere(index, element); }
		internal void InsertHere(int index, VisualElement child)
		{
			if (child == null) throw new ArgumentException("Cannot insert null child");
			if (child == this) throw new ArgumentException("Cannot insert element as its own child");
			for (VisualElement up = this; up != null; up = up.parent) if (up == child) throw new ArgumentException("Cannot insert an ancestor");
			child.RemoveFromHierarchy();
			if (index < 0 || index > kids.Count) throw new ArgumentOutOfRangeException("Index out of range: " + index);
			kids.Insert(index, child); child.parent = this; child.SetPanel(own);
		}
		public void Remove(VisualElement element) { if (element.parent != contentContainer) throw new ArgumentException("This VisualElement is not my child"); element.RemoveFromHierarchy(); }
		public void RemoveAt(int index) => Remove(contentContainer.kids[index]);
		public void RemoveFromHierarchy() { if (parent == null) return; parent.kids.Remove(this); parent = null; SetPanel(null); }
		public void Clear() { while (childCount > 0) contentContainer.kids[childCount - 1].RemoveFromHierarchy(); }
		public bool Contains(VisualElement child) { for (; child != null; child = child.parent) if (child == this) return true; return false; }
		public void BringToFront() { VisualElement p = parent; if (p == null) return; p.kids.Remove(this); p.kids.Add(this); }
		internal void SetPanel(Panel panel)
		{
			if (own == panel) return;
			if (own != null) { foreach (var c in own.Capture.Where(c => c.Value == this).ToArray()) own.Capture.Remove(c.Key); if (own.Focused == this) own.Focused = null; Headless.UiSim.Send(this, new DetachFromPanelEvent()); }
			own = panel;
			foreach (VisualElement k in kids.ToArray()) k.SetPanel(panel);
			if (panel != null) { foreach (ScheduledItem i in waiting) i.Attach(panel); waiting.Clear(); Headless.UiSim.Send(this, new AttachToPanelEvent()); }
		}

		public IEnumerable<string> GetClasses() => classes; public void ClearClassList() => classes.Clear(); public bool ClassListContains(string cls) => classes.Contains(cls);
		public void AddToClassList(string className) { if (string.IsNullOrEmpty(className)) return; if (className.Contains(' ')) throw new ArgumentException($"'{className}' isn't one class"); if (!classes.Contains(className)) classes.Add(className); }
		public void RemoveFromClassList(string className) => classes.Remove(className); public void EnableInClassList(string className, bool enable) { if (enable) AddToClassList(className); else RemoveFromClassList(className); } public void ToggleInClassList(string className) => EnableInClassList(className, !ClassListContains(className));
		public void SetEnabled(bool value) => enabledSelf = value;
		public void Focus() { if (own != null && focusable) own.Focused = this; } public void Blur() { if (own?.Focused == this) own.Focused = null; }
		public override void SendEvent(EventBase e) => Headless.UiSim.Send(this, e);
		internal readonly List<ScheduledItem> waiting = new();
		public IVisualElementScheduler schedule => new Scheduler { E = this };
	}
	public class StyleSheetSet { readonly List<StyleSheet> list = new(); public int count => list.Count; public void Add(StyleSheet styleSheet) { if (styleSheet is null) throw new ArgumentNullException(nameof(styleSheet)); if (!list.Contains(styleSheet)) list.Add(styleSheet); } }
	public class StyleSheet : ScriptableObject { } public class ThemeStyleSheet : StyleSheet { }

	public static class PointerCaptureHelper
	{
		public static bool HasPointerCapture(this IEventHandler handler, int pointerId) => ((VisualElement)handler).OwnPanel is { } p && p.Capture.TryGetValue(pointerId, out VisualElement e) && e == handler;
		public static void CapturePointer(this IEventHandler handler, int pointerId) { if (((VisualElement)handler).OwnPanel is { } p) p.Capture[pointerId] = (VisualElement)handler; }
		public static void ReleasePointer(this IEventHandler handler, int pointerId) { if (HasPointerCapture(handler, pointerId)) { ((VisualElement)handler).OwnPanel.Capture.Remove(pointerId); Headless.UiSim.Send((VisualElement)handler, new PointerCaptureOutEvent { pointerId = pointerId }); } }
	}

	public interface IVisualElementScheduler { IVisualElementScheduledItem Execute(Action updateEvent); }
	public interface IVisualElementScheduledItem { bool isActive { get; } IVisualElementScheduledItem StartingIn(long delayMs); IVisualElementScheduledItem Every(long intervalMs); IVisualElementScheduledItem Until(Func<bool> stopCondition); void Pause(); void Resume(); void ExecuteLater(long delayMs); }
	class Scheduler : IVisualElementScheduler { public VisualElement E; public IVisualElementScheduledItem Execute(Action updateEvent) { var i = new ScheduledItem { E = E, Call = updateEvent }; if (E.OwnPanel != null) i.Attach(E.OwnPanel); else E.waiting.Add(i); return i; } }
	class ScheduledItem : IVisualElementScheduledItem
	{
		public VisualElement E; public Action Call; public long Due, Period = -1, Delay; Func<bool> stop; public bool isActive { get; private set; } = true; Panel panel;
		public void Attach(Panel p) { panel = p; Due = p.Now + Delay; if (!p.Items.Contains(this)) p.Items.Add(this); }
		public IVisualElementScheduledItem StartingIn(long delayMs) { Delay = delayMs; if (panel != null) Due = panel.Now + delayMs; return this; }
		public IVisualElementScheduledItem Every(long intervalMs) { Period = intervalMs; return this; }
		public IVisualElementScheduledItem Until(Func<bool> stopCondition) { stop = stopCondition; return this; }
		public void Pause() => isActive = false; public void Resume() { isActive = true; if (panel != null && !panel.Items.Contains(this)) panel.Items.Add(this); } public void ExecuteLater(long delayMs) { Resume(); StartingIn(delayMs); }
		public void Tick()
		{
			if (!isActive || panel.Now < Due) return;
			if (E.OwnPanel != panel) return; // off the panel: asleep, as in Unity
			Call(); if (Period < 0 || (stop?.Invoke() ?? false)) { isActive = false; panel.Items.Remove(this); } else Due = panel.Now + Period;
		}
	}

	public static class UQueryExtensions
	{
		internal static IEnumerable<VisualElement> All(VisualElement e) { foreach (VisualElement k in e.Kids.ToArray()) { yield return k; foreach (VisualElement d in All(k)) yield return d; } }
		public static UQueryBuilder<T> Query<T>(this VisualElement e, string name = null, string className = null) where T : VisualElement => new(All(e).OfType<T>().Where(k => (name == null || k.name == name) && (className == null || k.ClassListContains(className))).ToList());
		public static UQueryBuilder<VisualElement> Query(this VisualElement e, string name = null, string className = null) => e.Query<VisualElement>(name, className);
		public static T Q<T>(this VisualElement e, string name = null, string className = null) where T : VisualElement => e.Query<T>(name, className).First();
		public static VisualElement Q(this VisualElement e, string name = null, string className = null) => e.Q<VisualElement>(name, className);
	}
	public struct UQueryBuilder<T> where T : VisualElement { readonly List<T> found; internal UQueryBuilder(List<T> found) { this.found = found; } public List<T> ToList() => found; public T First() => found.FirstOrDefault(); public void ForEach(Action<T> funcCall) => found.ForEach(funcCall); }

	#endregion Tree

	#region Controls

	public class TextElement : VisualElement { public virtual string text { get; set; } = ""; public bool enableRichText { get; set; } = true; public TextElement() { AddToClassList("unity-text-element"); } }
	public class Label : TextElement { public Label() : this("") { } public Label(string text) { this.text = text; AddToClassList("unity-label"); } }
	public class Clickable { public event Action clicked; public Clickable(Action handler) { clicked = handler; } internal void Fire() => clicked?.Invoke(); }
	public class Button : TextElement
	{
		public Clickable clickable { get; set; }
		public event Action clicked { add => clickable.clicked += value; remove => clickable.clicked -= value; }
		public Button() : this(null) { } public Button(Action clickEvent) { clickable = new Clickable(clickEvent); focusable = true; RegisterCallback<NavigationSubmitEvent>(e => { clickable.Fire(); e.StopPropagation(); }); AddToClassList("unity-button"); }
	}
	public interface INotifyValueChanged<T> { T value { get; set; } void SetValueWithoutNotify(T newValue); }
	public abstract class BaseField<T> : VisualElement, INotifyValueChanged<T>
	{
		T held; public string label { get; set; }
		public virtual T value { get => held; set { if (EqualityComparer<T>.Default.Equals(held, value)) return; T old = held; held = value; Headless.UiSim.Send(this, ChangeEvent<T>.GetPooled(old, held)); } }
		public virtual void SetValueWithoutNotify(T newValue) => held = newValue;
	}
	public static class INotifyValueChangedExtensions { public static bool RegisterValueChangedCallback<T>(this INotifyValueChanged<T> control, EventCallback<ChangeEvent<T>> callback) { ((CallbackEventHandler)control).RegisterCallback(callback); return true; } }
	public class Slider : BaseField<float> { public bool fill { get; set; } public float lowValue { get; set; } public float highValue { get; set; } public Slider(float start, float end) { lowValue = start; highValue = end; AddToClassList("unity-base-slider"); AddToClassList("unity-slider"); } }
	public class TextField : BaseField<string> { public bool multiline { get; set; } public bool isDelayed { get; set; } public int maxLength { get; set; } = -1; public TextField() { SetValueWithoutNotify(""); AddToClassList("unity-base-text-field"); AddToClassList("unity-text-field"); } }
	public enum ScrollViewMode { Vertical, Horizontal, VerticalAndHorizontal } public enum ScrollerVisibility { Auto, AlwaysVisible, Hidden }
	public class ScrollView : VisualElement
	{
		readonly VisualElement content; public override VisualElement contentContainer => content; public VisualElement contentViewport { get; }
		public ScrollViewMode mode { get; set; } public ScrollerVisibility horizontalScrollerVisibility { get; set; } public ScrollerVisibility verticalScrollerVisibility { get; set; } public Vector2 scrollOffset { get; set; } public void ScrollTo(VisualElement child) { if (!Contains(child)) throw new ArgumentException("Cannot scroll to a VisualElement that's not a child of the ScrollView content-container."); }
		public ScrollView() : this(ScrollViewMode.Vertical) { }
		public ScrollView(ScrollViewMode scrollViewMode) { mode = scrollViewMode; AddToClassList("unity-scroll-view"); contentViewport = new VisualElement(); contentViewport.AddToClassList("unity-scroll-view__content-viewport"); content = new VisualElement(); content.AddToClassList("unity-scroll-view__content-container"); InsertHere(0, contentViewport); contentViewport.Add(content); }
	}

	#endregion Controls

	#region Painting

	public enum LineCap { Butt, Round } public enum LineJoin { Miter, Bevel, Round } public enum FillRule { NonZero, OddEven } public enum ArcDirection { Clockwise, CounterClockwise }
	/// <summary>Records SVG.</summary>
	public class Painter2D
	{
		readonly StringBuilder path = new(); internal readonly StringBuilder Svg = new(); string dash = "";
		public Color fillColor { get; set; } public Color strokeColor { get; set; } public float lineWidth { get; set; } = 1; public LineCap lineCap { get; set; } public LineJoin lineJoin { get; set; }
		public void SetDashPattern(float dash, float gap) => this.dash = $" stroke-dasharray=\"{N(dash)} {N(gap)}\""; public void SetDashPattern(ReadOnlySpan<float> pattern) => dash = "";
		static string N(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);
		public void BeginPath() => path.Clear(); public void ClosePath() => path.Append('Z');
		public void MoveTo(Vector2 pos) => path.Append($"M{N(pos.x)} {N(pos.y)}"); public void LineTo(Vector2 pos) => path.Append($"L{N(pos.x)} {N(pos.y)}");
		public void BezierCurveTo(Vector2 p1, Vector2 p2, Vector2 p3) => path.Append($"C{N(p1.x)} {N(p1.y)} {N(p2.x)} {N(p2.y)} {N(p3.x)} {N(p3.y)}");
		public void Arc(Vector2 center, float radius, Angle startAngle, Angle endAngle, ArcDirection direction = ArcDirection.Clockwise)
		{
			for (int i = 0; i <= 32; i++) { double a = (startAngle.value + (endAngle.value - startAngle.value) * i / 32) * Math.PI / 180; path.Append($"{(i == 0 && path.Length == 0 ? 'M' : 'L')}{N(center.x + radius * (float)Math.Cos(a))} {N(center.y + radius * (float)Math.Sin(a))}"); }
		}
		public void Fill(FillRule fillRule = FillRule.NonZero) => Svg.Append($"<path d=\"{path}\" fill=\"{Headless.UiSim.Css(fillColor)}\"{(fillRule == FillRule.OddEven ? " fill-rule=\"evenodd\"" : "")}/>");
		public void Stroke() => Svg.Append($"<path d=\"{path}\" fill=\"none\" stroke=\"{Headless.UiSim.Css(strokeColor)}\" stroke-width=\"{N(lineWidth)}\" stroke-linecap=\"{(lineCap == LineCap.Round ? "round" : "butt")}\" stroke-linejoin=\"{lineJoin.ToString().ToLowerInvariant()}\"{dash}/>");
	}
	public class MeshGenerationContext { public VisualElement visualElement { get; internal set; } public Painter2D painter2D { get; } = new(); }

	#endregion Painting

	#region Document

	public enum PanelScaleMode { ConstantPixelSize, ConstantPhysicalSize, ScaleWithScreenSize }
	public class PanelSettings : ScriptableObject { public ThemeStyleSheet themeStyleSheet { get; set; } public PanelScaleMode scaleMode { get; set; } public float scale { get; set; } = 1; public float sortingOrder { get; set; } }
	public sealed class UIDocument : MonoBehaviour
	{
		readonly Panel panel = new(); PanelSettings settings; public VisualElement rootVisualElement { get; private set; } public float sortingOrder { get; set; }
		public PanelSettings panelSettings { get => settings; set { settings = value; if (rootVisualElement.parent == null) panel.visualTree.Add(rootVisualElement); } }
		void OnEnable() { rootVisualElement ??= new VisualElement(); }
		void OnDisable() { rootVisualElement?.RemoveFromHierarchy(); rootVisualElement = null; }
	}
	public static class RuntimePanelUtils { public static Vector2 CameraTransformWorldToPanel(IPanel panel, Vector3 worldPosition, Camera camera) { Vector3 s = camera.WorldToScreenPoint(worldPosition); return new Vector2(s.x / Headless.UiSim.Scale, (Screen.height - s.y) / Headless.UiSim.Scale); } }

	#endregion Document
}

namespace Headless
{
	using UnityEngine; using UnityEngine.UIElements;

	/// <summary>What a finger, a clock and a browser would do to the tree above.</summary>
	public static class UiSim
	{
		public static float Scale = 1; public static Func<Vector2, VisualElement> PickHook;
		public static string Css(Color c) => $"rgba({(int)Math.Round(c.r * 255)},{(int)Math.Round(c.g * 255)},{(int)Math.Round(c.b * 255)},{c.a.ToString("0.###", CultureInfo.InvariantCulture)})";

		public static void Send(VisualElement target, EventBase e)
		{
			if (e is IPointerEvent p && e is not PointerLeaveEvent && e is not PointerEnterEvent && target.OwnPanel != null && target.OwnPanel.Capture.TryGetValue(p.pointerId, out VisualElement holder)) target = holder;
			e.target = target;
			List<VisualElement> up = new(); for (VisualElement v = target.parent; v != null; v = v.parent) up.Add(v);
			bool tree = e.GetType() != typeof(GeometryChangedEvent) && e.GetType() != typeof(AttachToPanelEvent) && e.GetType() != typeof(DetachFromPanelEvent);
			if (tree) foreach (VisualElement v in Enumerable.Reverse(up)) { v.Run(e, true); if (e.isPropagationStopped) return; }
			target.Run(e, true); if (!e.isPropagationStopped) target.Run(e, false);
			if (tree && e.Bubbles) foreach (VisualElement v in up) { if (e.isPropagationStopped) return; v.Run(e, false); }
		}

		public static bool Shown(VisualElement e) { if (e.panel == null) return false; for (; e != null; e = e.parent) if (e.ClassListContains("gone") || e.style.display.value == DisplayStyle.None || e.style.visibility.value == Visibility.Hidden || e.ClassListContains("bar__item--asleep")) return false; return true; }
		public static bool CanClick(VisualElement e) => Shown(e) && e.enabledInHierarchy && e.pickingMode == PickingMode.Position;
		/// <summary>A full tap: down, up, then the button's own click.</summary>
		public static void Click(VisualElement e)
		{
			if (!CanClick(e)) throw new InvalidOperationException($"{Path(e)} can't be clicked");
			Rect r = e.worldBound; Vector2 at = new(r.x + r.width / 2, r.y + r.height / 2);
			Down(e, at); if (e.panel != null) Up(e, at);
			if (e is Button b && b.panel != null) b.clickable.Fire();
			if (e.panel != null) Send(e, new ClickEvent { position = at });
		}
		public static void Down(VisualElement e, Vector2 at, string type = "touch") => Send(e, new PointerDownEvent { position = at, pointerId = 1, pointerType = type });
		public static void Move(VisualElement e, Vector2 at, string type = "touch") => Send(e, new PointerMoveEvent { position = at, pointerId = 1, pointerType = type });
		public static void Up(VisualElement e, Vector2 at, string type = "touch") => Send(e, new PointerUpEvent { position = at, pointerId = 1, pointerType = type });
		public static void Cancel(VisualElement e) => Send(e, new PointerCancelEvent { pointerId = 1 });
		public static void Key(VisualElement e, KeyCode key) => Send(e, KeyDownEvent.GetPooled('\0', key, EventModifiers.None));
		/// <summary>Runs scheduled items as time passes, in 50 ms steps.</summary>
		public static void Pass(VisualElement any, long ms) { Panel p = any.OwnPanel; for (long t = 0; t < ms; t += 50) { p.Now += 50; foreach (ScheduledItem i in p.Items.ToArray()) i.Tick(); p.Items.RemoveAll(i => i.E.OwnPanel != p); } }
		public static void Layout(VisualElement e, Rect r) => e.SetRect(r);
		public static int Repaints(VisualElement e) => e.Repaints; public static IEnumerable<VisualElement> Everything(VisualElement root) => UQueryExtensions.All(root);
		public static string Texts(VisualElement root) => string.Join(" | ", Everything(root).OfType<TextElement>().Where(t => !string.IsNullOrEmpty(t.text) && Shown(t)).Select(t => t.text));
		public static string Path(VisualElement e) => (e.parent == null ? "" : Path(e.parent) + ">") + (e.GetClasses().LastOrDefault() ?? e.GetType().Name) + (e is TextElement t && t.text != "" ? $"'{t.text}'" : "");

		static readonly Dictionary<string, string> Inline = new() { ["Flex"] = "flex", ["None"] = "none", ["Hidden"] = "hidden", ["Visible"] = "visible", ["Absolute"] = "absolute", ["Relative"] = "relative" };
		public static string Html(VisualElement e)
		{
			StringBuilder css = new(); string body = "";
			foreach (var (k, v) in e.Inline.Set)
			{
				if (k == "translate") { var t = (StyleTranslate)v; if (t.keyword == StyleKeyword.Undefined) css.Append($"translate:{t.value.x} {t.value.y};"); }
				else if (k == "rotate") css.Append($"rotate:{((StyleRotate)v).value.angle.value.ToString(CultureInfo.InvariantCulture)}deg;");
				else if (k == "scale") css.Append($"scale:{((StyleScale)v).value.value.x.ToString(CultureInfo.InvariantCulture)};");
				else if (k == "image") { Texture2D t = ((StyleBackground)v).value.texture; if (t != null) body += $"<i data-image=\"{t.name}\"></i>"; }
				else if (k == "tint") css.Append($"color:{v};");
				else { string s = v.ToString(); if (s != "") css.Append($"{k}:{(Inline.TryGetValue(s, out string w) ? w : s)};"); }
			}
			if (e.generateVisualContent != null) { MeshGenerationContext c = new() { visualElement = e }; e.generateVisualContent(c); body += $"<svg class=\"paint\" data-w=\"{e.layout.width}\" data-h=\"{e.layout.height}\">{c.painter2D.Svg}</svg>"; }
			if (e is TextElement { text: { Length: > 0 } } x) body += "<span>" + System.Text.RegularExpressions.Regex.Replace(x.text.Replace("\n", "<br>"), "<color=(#[0-9A-Fa-f]+)>(.*?)</color>", "<b style=\"color:$1\">$2</b>") + "</span>";
			if (e is Slider s2) body += $"<u style=\"left:{((s2.value - s2.lowValue) / (s2.highValue - s2.lowValue) * 100).ToString("0", CultureInfo.InvariantCulture)}%\"></u>";
			if (e is TextField f) body += $"<span class=\"typed\">{f.value}</span>";
			string kind = e is ScrollView v2 ? $" data-scroll=\"{v2.mode}\"" : "";
			return $"<div class=\"{string.Join(" ", e.GetClasses())}\"{kind} style=\"{css}\">{body}{string.Concat(e.Kids.Select(Html))}</div>";
		}
	}
}
