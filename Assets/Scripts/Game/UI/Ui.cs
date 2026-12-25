using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;

using PointerType = UnityEngine.UIElements.PointerType; // IMGUI has one too

namespace GemTD.UI
{
	/// <summary>The small parts everything is built from. Class names are gem.uss's.</summary>
	public static class Ui
	{
		public static T With<T>(this T element, string classes) where T : VisualElement
		{
			foreach (string name in classes.Split(' ')) if (name.Length > 0) element.AddToClassList(name);
			return element;
		}

		public static T Put<T>(this T parent, params VisualElement[] children) where T : VisualElement
		{
			foreach (VisualElement child in children) if (child != null) parent.Add(child);
			return parent;
		}

		public static void Show(this VisualElement element, bool show) => element.EnableInClassList("gone", !show);

		public static VisualElement Box(string classes, params VisualElement[] children) => new VisualElement().With(classes).Put(children);

		/// <summary>Unity's own label classes carry padding and colours we don't want, so they go first.</summary>
		public static Label Text(string text, string classes = "")
		{
			Label label = new Label(text) { pickingMode = PickingMode.Ignore };
			label.ClearClassList();
			return label.With(classes);
		}

		/// <summary>Setting the same text again would still cost a layout.</summary>
		public static void Say(this TextElement label, string text)
		{
			if (label.text != text) label.text = text;
		}

		public static VisualElement Icon(string name, string classes = "") => new Icon().Of(name, classes);

		/// <summary>A few words when the mouse rests on it.</summary>
		public static T Tip<T>(this T element, Func<(string, string)> say) where T : VisualElement
		{
			element.RegisterCallback<PointerEnterEvent>(e => { if (e.pointerType == PointerType.mouse) GameUi.Instance?.Tips.Rest(element, say); });
			element.RegisterCallback<PointerLeaveEvent>(e => GameUi.Instance?.Tips.Leave(element));
			return element;
		}

		/// <summary>The key that does the same. Only shown where there's a keyboard.</summary>
		public static VisualElement Key(string key) => Text(key, "key");

		#region Buttons

		/// <summary>Anything that can be tapped. The sound comes first and what changed is drawn at once, so every tap is answered in the frame it lands.</summary>
		public static Button Tap(string classes, Action act, params VisualElement[] children)
		{
			Button button = new Button();
			Dress(button, classes, act);
			return button.Put(children);
		}

		public static void Dress(Button button, string classes, Action act, string sound = "tap")
		{
			button.ClearClassList();
			button.With(classes).With("tap");
			button.clicked += () =>
			{
				Game.Audio?.Sfx(sound);
				act?.Invoke();
				GameUi.Instance?.Flush();
			};
		}

		public static Button Btn(string text, string classes, Action act)
		{
			Button button = Tap("btn " + classes, act);
			button.text = text;
			return button;
		}

		public static Button IconBtn(string icon, string classes, Action act) => Tap("btn btn--icon " + classes, act, Icon(icon));

		#endregion Buttons

		#region Pieces

		public static VisualElement Block(string icon, bool large = false) => Box(large ? "block block--lg" : "block", Icon(icon, large ? "icon--xl" : "icon--lg"));

		/// <summary>Picture, a name with a line under it, and something at the right edge.</summary>
		public static VisualElement Row(VisualElement left, string name, string sub, VisualElement right = null, Action act = null, string classes = "")
		{
			VisualElement text = Box("row__text", Text(name, "row__name"), string.IsNullOrEmpty(sub) ? null : Text(sub, "row__sub"));
			return act == null ? Box("row " + classes, left, text, right) : Tap("row " + classes, act, left, text, right);
		}

		public static VisualElement Section(string title, string note = null) => Box("section", Text(title, "h3"), Box("push"), note == null ? null : Text(note, "small soft"));

		/// <summary>Never a dead end: says why there's nothing here and offers the way on.</summary>
		public static VisualElement Empty(string icon, string text, string button = null, Action act = null) =>
			Box("empty", Block(icon, true), Text(text, "empty__text mt12"), button == null ? null : Btn(button, "btn--go mt12", act));

		public static VisualElement Meter(double fraction, bool flag = false)
		{
			VisualElement fill = Box(flag ? "meter__fill meter__fill--flag" : "meter__fill");
			SetMeter(fill, fraction);
			return Box("meter", fill);
		}

		public static void SetMeter(VisualElement fill, double fraction) => fill.style.width = Length.Percent((float)(Math.Clamp(fraction, 0, 1) * 100));

		public static VisualElement Pips(int count, int of = 0)
		{
			VisualElement pips = Box("pips");
			for (int i = 0; i < Math.Max(count, of); i++) pips.Add(Box(i < count ? "pip" : "pip pip--off"));
			return pips;
		}

		public static VisualElement Money(CurrencyKind kind, string amount, string classes = "") => Box("line " + classes, Icon(Look.Icon(kind), "icon--sm"), Text(amount, "btn__sub money"));

		public static VisualElement ElementTag(TowerDefence.Stats.ElementType element)
		{
			VisualElement icon = Icon(Look.Icon(element), "icon--sm");
			((Icon)icon).Tint(Look.Tint(element));
			return Box("tag", icon, Text(element.ToString(), "tag__text"));
		}

		/// <summary>A row of choices, one of them on.</summary>
		public static VisualElement Seg(IReadOnlyList<string> items, int now, Action<int> pick)
		{
			VisualElement seg = Box("seg");
			for (int i = 0; i < items.Count; i++)
			{
				int index = i;
				Button item = new Button();
				Dress(item, "seg__item", null, "toggle");
				item.text = items[i];
				item.EnableInClassList("seg__item--on", i == now);
				item.clicked += () =>
				{
					for (int k = 0; k < seg.childCount; k++) seg[k].EnableInClassList("seg__item--on", k == index);
					pick(index);
					GameUi.Instance?.Flush();
				};
				seg.Add(item);
			}
			return seg;
		}

		public static string RewardText(IReadOnlyList<Reward> rewards)
		{
			List<string> parts = new();
			foreach (Reward reward in rewards) parts.Add(RewardText(reward));
			return string.Join(", ", parts);
		}

		/// <summary>"Took a tier 1 gem, 40 gold": what a reward's own words look like inside a sentence.</summary>
		public static string Took(string rewards) => "Took " + (rewards.StartsWith("A ", StringComparison.Ordinal) ? "a" + rewards.Substring(1) : rewards);

		public static string RewardText(Reward reward)
		{
			if (reward.Currency is CurrencyKind kind) return $"{Fmt.Num(reward.Amount)} {Look.Name(kind, reward.Amount == 1)}";
			if (!string.IsNullOrEmpty(reward.Text)) return reward.Text;
			if (GemLibrary.TryGet(reward.GemId, out GemDef def)) return def.Name;
			return reward.RandomGemTier > 0 ? $"A tier {reward.RandomGemTier} gem" : "";
		}

		#endregion Pieces

		/// <summary>"Needs 340 more dust": what stands between the player and this price, or null.</summary>
		public static string Short(CurrencyKind kind, ddouble cost)
		{
			if (Game.Wallet == null) return "There's nothing to pay with yet";
			if (Game.Wallet.CanAfford(kind, cost)) return null;
			ddouble missing = cost - Game.Wallet.Get(kind);
			return $"Needs {(missing < 1 ? "1" : Fmt.Num(missing))} more {Look.Name(kind, missing <= 1)}";
		}
	}

	/// <summary>A picture by name. White ones are tinted by gem.uss to suit what they sit on. Without the picture it shows a short word, where one helps.</summary>
	public class Icon : VisualElement
	{
		string shown;

		static readonly Dictionary<string, string> Words = new()
		{
			["gold"] = "G", ["dust"] = "D", ["prism"] = "P", ["close"] = "X", ["back"] = "<", ["arrow_right"] = ">", ["check"] = "Yes", ["menu"] = "Menu", ["lock"] = "Locked", ["unlock"] = "Lock",
			["core"] = "Core", ["rock"] = "Rock", ["streak"] = "", ["boss"] = "!",
		};
		/// <summary>These have colours of their own.</summary>
		static readonly HashSet<string> Coloured = new() { "gold", "dust", "prism", "crystal", "mile", "spark", "starlight" };

		public Icon() { pickingMode = PickingMode.Ignore; }

		public Icon Of(string name, string classes = "")
		{
			if (shown == name) return this;
			shown = name;
			ClearClassList();
			Clear();
			this.With("icon " + classes);
			Texture2D picture = UiAssets.Icon(name);
			style.backgroundImage = picture;
			if (picture == null)
			{
				AddToClassList("icon--text");
				Words.TryGetValue(name ?? "", out string word);
				if (word == null && name != null && name.StartsWith("element_")) word = name.Substring(8, 1).ToUpperInvariant();
				if (!string.IsNullOrEmpty(word)) Add(Ui.Text(word));
			}
			if (Coloured.Contains(name)) style.unityBackgroundImageTintColor = Color.white;
			return this;
		}

		public void Tint(Color color)
		{
			style.unityBackgroundImageTintColor = color;
			style.color = color;
		}
	}
}
