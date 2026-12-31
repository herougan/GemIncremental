using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>
	/// The Journey's current step, pointed at rather than explained: a ring round the thing to touch and a
	/// line beside it. If that thing is on another screen the ring sits on the way there. It never takes a
	/// tap that was meant for something else, and "Later" tucks it into a small tag.
	/// </summary>
	public class Guide
	{
		readonly GameUi ui;
		public readonly VisualElement Layer = Ui.Box("layer");
		readonly VisualElement ring = Ui.Box("guide__ring"), say;
		readonly Label title = Ui.Text("", "guide__title"), text = Ui.Text("", "guide__text"), reward = Ui.Text("", "guide__text strong");
		readonly Button take, later, tucked;
		string shownId;
		bool tuckedAway;
		int beat;

		public Guide(GameUi ui)
		{
			this.ui = ui;
			take = Ui.Btn("Take", "btn--go", Take);
			later = Ui.Btn("Later", "btn--quiet", () => { tuckedAway = true; Follow(); });
			tucked = Ui.Tap("chip chip--flag guide__tag", () => { tuckedAway = false; Follow(); }, Ui.Icon("help", "icon--sm"), Ui.Text("What next?", "chip__text"));
			say = Ui.Box("guide__say", title, text, reward, Ui.Box("line guide__row", Ui.Box("push"), later, take));
			Layer.Put(ring, say, tucked);
			Layer.pickingMode = ring.pickingMode = PickingMode.Ignore;
			Hide();
		}

		static Goal Step => Game.Quests?.Journey;
		static bool Stalled => Game.Run != null && Game.Run.Farming;
		static bool Done => Step != null && Step.IsDone && !Step.Claimed;

		/// <summary>Which screen part a step is about, from its id. Ids are JourneyTable's; an unknown one still gets its line, without a ring.</summary>
		static string TargetOf(Goal step)
		{
			string id = (step.Id ?? "").Replace("journey_", "");
			switch (id)
			{
				case "place": case "three": return "tray";
				case "round_1": return "start";
				case "level": case "level_5": case "store": case "scrap": case "types_12": case "socket": return "gems";
				case "freeze": case "frozen_place": return "freeze";
				case "rock": return "rock";
				case "fuse": case "fuse_3": case "tier_3": return "fuse";
				case "mulligan": return "pick";
				case "daily": case "quest": case "achievements": case "streak_7": return "goals";
				case "foundry": case "attunement": case "sanctum": case "treasury": case "architect": case "cutter": case "rune": case "research": case "eight": case "machine": return "forges";
				case "speed": return "speed";
				case "farm": return "farm";
				// Further along is out of reach while the gems repeat the same stage, and that's easily forgotten.
				case "round_3": case "round_20": case "round_30": case "round_50": case "stage_1": case "zone_1": return Stalled ? "farm" : null;
				default: return null;
			}
		}

		/// <summary>True if the current step is about this part, so the HUD shows it even when it would still be asleep.</summary>
		public bool Wants(string key) => Step != null && !Step.Claimed && TargetOf(Step) == key;

		void Take()
		{
			Goal step = Step;
			if (step == null || !Game.Quests.Claim(step)) { ui.Refuse("It can't be taken now"); return; }
			string got = Ui.RewardText(step.Rewards);
			if (got != "") ui.Toast("check", Ui.Took(got));
			ui.Mark(Dirty.Quests | Dirty.Gems);
		}

		public void Refresh(Dirty what)
		{
			if ((what & (Dirty.Quests | Dirty.Prefs)) != 0) Tell();
			Follow();
		}

		void Tell()
		{
			Goal step = Step;
			if (step == null) return;
			if (step.Id != shownId) { shownId = step.Id; tuckedAway = false; }
			if (Done) tuckedAway = false;
			title.Say(step.Title);
			text.Show(!Done);
			text.Say(step.Target > 1 ? $"{step.Description} {Fmt.Num(step.Progress)} of {Fmt.Num(step.Target)}." : step.Description);
			string earns = Ui.RewardText(step.Rewards);
			reward.Show(earns != "");
			reward.Say("Reward: " + earns);
			take.Show(Done);
			later.Show(!Done);
			take.parent.Show(true);
		}

		void Hide()
		{
			ring.Show(false);
			say.Show(false);
			tucked.Show(false);
		}

		/// <summary>Puts the ring where its target is now. Called ten times a second; costs two rectangle reads.</summary>
		public void Follow()
		{
			beat++;
			// Never over a sheet or a card: by then the player is already doing something.
			if (Step == null || Step.Claimed || ui.Cards.Showing || (ui.Sheet != null && !Done) || ui.Field.Busy) { Hide(); return; }
			if (ui.Sheet != null) { Hide(); return; }
			tucked.Show(tuckedAway);
			say.Show(!tuckedAway);
			VisualElement target = tuckedAway || Done ? null : ui.Hud.Target(TargetOf(Step) ?? "");
			Rect at = target == null || target.ClassListContains("gone") ? default : target.worldBound;
			bool visible = at.width > 1;
			ring.Show(visible);
			float width = 270, gap = 14;
			if (visible)
			{
				ring.style.left = at.x - 6;
				ring.style.top = at.y - 6;
				ring.style.width = at.width + 12;
				ring.style.height = at.height + 12;
				if (beat % 6 == 0 && !UiPrefs.Calm) ring.ToggleInClassList("guide__ring--wide");
			}
			// Above the target when it's low, below when it's high; without one, just over the tray.
			Rect tray = ui.Hud.Tray.worldBound;
			float bottom = visible ? at.y - gap : (tray.width > 1 && ui.Tall ? tray.y - 60 : ui.Units.y - ui.Safe.Bottom - 90);
			float left = visible ? at.x + at.width / 2 - width / 2 : ui.Units.x / 2 - width / 2;
			if (visible && !ui.Tall && at.x > ui.Units.x * 0.7f) { left = at.x - width - gap; bottom = at.y + at.height; }
			say.style.left = Math.Clamp(left, ui.Safe.Left + 12, Math.Max(ui.Safe.Left + 12, ui.Units.x - ui.Safe.Right - width - 12));
			if (visible && ui.Desk && at.y < 200)
			{
				// Nothing fits above a tab at the top of the screen.
				say.style.bottom = StyleKeyword.Null;
				say.style.top = at.y + at.height + gap;
				say.style.left = Math.Clamp(at.x + at.width / 2 - width / 2, 12, Math.Max(12, ui.Units.x - ui.Safe.Right - width - 12));
			}
			else
			{
				say.style.top = StyleKeyword.Null;
				say.style.bottom = Math.Max(8, ui.Units.y - bottom);
			}
			tucked.style.right = ui.Tall ? 10 + ui.Safe.Right : (ui.Desk ? ui.PanelWidth + 26 : 110) + ui.Safe.Right;
			tucked.style.top = ui.Safe.Top + (ui.Tall ? 118 : 70);
		}
	}
}
