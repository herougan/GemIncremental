using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>The errands page of the goals: who's out, and what else they could be doing.</summary>
	public partial class GoalsSheet
	{
		const int Shown = 15;
		// Which errand is being got ready, and who was picked for it.
		Errand planned;
		List<GemInstance> party = new();

		void Errands()
		{
			IErrands errands = Game.Errands;
			foreach (Errand errand in errands.Away.OrderBy(e => e.BackUtc)) Add(Out(errand));
			int free = errands.Slots - errands.Away.Count;
			Add(Ui.Section("Who's asking", errands.Skill > 1 ? $"+{Fmt.Percent(errands.Skill - 1)} from {errands.Done} errands run" : "New ones every day"));
			if (free <= 0) Add(Ui.Text($"{(errands.Slots == 1 ? "One party" : $"{errands.Slots} parties")} can be out at once. {Next(errands)}", "small soft mb8 wrap"));
			else if (!errands.Free.Any()) Add(Ui.Text("Only gems in storage can go, and there's nobody there.", "small soft mb8 wrap"));
			foreach (Errand errand in errands.Offers) Add(Offer(errand, free > 0));
		}

		static string Next(IErrands errands) => errands.Slots < Balance.ErrandRounds.Length ? $"One more from {ForgeSheet.Stage(Balance.ErrandRounds[errands.Slots])}." : "";

		static string Hours(double hours) => hours < 48 ? $"{Fmt.Fine(hours)} h" : $"{Fmt.Fine(hours / 24)} days";

		VisualElement Out(Errand errand)
		{
			IErrands errands = Game.Errands;
			bool back = errands.IsBack(errand);
			IReadOnlyList<GemInstance> gems = errands.PartyOf(errand);
			Label when = Ui.Text("", "row__sub");
			VisualElement meter = Ui.Meter(0, true);
			void Tell()
			{
				if (!back && errands.IsBack(errand)) { Owner.Mark(Dirty.Daily); return; }
				when.Say(back ? "Back" : "Back in " + Fmt.Time(errands.TimeLeft(errand)));
				Ui.SetMeter(meter[0], 1 - errands.TimeLeft(errand).TotalHours / errand.Def.Hours);
			}
			Tell();
			clocks.Add(Tell);
			VisualElement right = back ? Ui.Btn("Take", "btn--go", () =>
			{
				Reward got = errands.Collect(errand);
				Owner.Toast(errand.Def.Icon, got == null ? "They had all come home early" : Ui.Took(got.GemId == null && got.RandomGemTier > 0 ? got.Text : Ui.RewardText(got)));
			}) : Ui.Btn("Call back", "btn--quiet", () => errands.Recall(errand));
			VisualElement who = Ui.Box("line mt8");
			foreach (GemInstance gem in gems) who.Add(new GemWell("well--sm").Show(gem, false));
			who.Add(Ui.Text(gems.Count == 0 ? "They have all come home early." : Brings(errand, gems), "row__next wrap ml8 grow"));
			return Ui.Box("box", Ui.Box("line", Ui.Block(errand.Def.Icon), Ui.Box("row__text", Ui.Text(errand.Def.Title, "row__name"), when), right), who, Ui.Box("mt8", meter));
		}

		static string Brings(Errand errand, IReadOnlyList<GemInstance> gems) => gems.Count == 0 ? "" : Ui.RewardText(Game.Errands.Pay(errand, gems));

		VisualElement Offer(Errand errand, bool room)
		{
			IErrands errands = Game.Errands;
			bool picking = planned == errand && room;
			if (picking) party.RemoveAll(g => !errands.Free.Contains(g));
			List<GemInstance> go = picking ? party : errands.Best(errand);
			VisualElement head = Ui.Box("line line--top", Ui.Block(errand.Def.Icon),
				Ui.Box("row__text", Ui.Box("line", Ui.Text(errand.Def.Title, "row__name"), Ui.Text(Hours(errand.Def.Hours), "level")), Ui.Text(errand.Def.Text, "row__sub"),
					Ui.Box("line mt4", Ui.ElementTag(errand.Wants), Ui.Text("counts double", "small soft ml8"))));
			VisualElement box = Ui.Box(picking ? "box row--sel" : "box", head);
			if (!room) return box;

			if (picking)
			{
				VisualElement grid = Ui.Box("flow mt8");
				foreach (GemInstance gem in errands.Free.OrderByDescending(g => errands.Share(errand, g)).ThenByDescending(g => g.Level).Take(Shown))
				{
					bool on = party.Contains(gem);
					VisualElement cell = GemsSheet.Cell(gem, () =>
					{
						if (!party.Remove(gem))
						{
							if (party.Count >= Balance.ErrandParty) { Owner.Refuse($"{Balance.ErrandParty} at most"); return; }
							party.Add(gem);
						}
						Rebuild();
					});
					grid.Add(on ? cell.With("cell--on") : cell);
				}
				box.Add(grid);
			}
			VisualElement foot = Ui.Box("line mt8");
			if (!picking) foreach (GemInstance gem in go) foot.Add(new GemWell("well--sm").Show(gem, false));
			foot.Add(Ui.Text(go.Count == 0 ? (picking ? "Pick up to three" : "") : Brings(errand, go), "row__next wrap ml8 grow"));
			if (errands.Free.Any() && !picking) foot.Add(Ui.Btn("Choose", "btn--quiet", () => { planned = errand; party = errands.Best(errand); Rebuild(); }));
			if (go.Count > 0) foot.Add(Ui.Btn("Send", "btn--go ml8", () =>
			{
				if (!errands.Send(errand, go)) { Owner.Refuse("They can't go now"); return; }
				planned = null;
				Owner.Toast(errand.Def.Icon, $"Off they go: back in {Hours(errand.Def.Hours)}");
			}));
			box.Add(foot);
			return box;
		}
	}
}
