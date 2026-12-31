using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>
	/// Moments that want an answer, one at a time: earnings, the daily gem, a pick, a cleared zone, a broken
	/// Core, a last warning. Others queue behind, and none opens while a gem is on the player's finger.
	/// Each has one primary button, at the bottom, in the same place.
	/// </summary>
	public class Cards
	{
		readonly GameUi ui;
		public readonly VisualElement Layer = Ui.Box("layer scrim gone");
		readonly Queue<Func<VisualElement>> queue = new();
		readonly List<string> queued = new();
		VisualElement open;
		string openName;
		/// <summary>Whether Escape or a tap beside it may close it: not when a decision is owed.</summary>
		bool canDismiss;
		Action refresh;

		public Cards(GameUi ui)
		{
			this.ui = ui;
			Layer.RegisterCallback<PointerDownEvent>(e => { if (e.target == Layer && Dismiss()) ui.Flush(); });
		}

		public bool Showing => open != null;
		public string Name => openName;

		#region Queue

		void Add(string name, Func<VisualElement> build)
		{
			if (openName == name || queued.Contains(name)) return;
			queued.Add(name);
			queue.Enqueue(build);
			Next();
		}

		public void Next()
		{
			if (open != null || queue.Count == 0 || ui.Field.Dragging || ui.Splash.Showing) return;
			openName = queued[0];
			queued.RemoveAt(0);
			canDismiss = true;
			refresh = null;
			VisualElement card = queue.Dequeue()();
			if (card == null) { openName = null; return; } // no longer true by the time its turn came
			open = card;
			Layer.Clear();
			Layer.Add(card);
			Layer.Show(true);
			card.AddToClassList("card--out");
			card.schedule.Execute(() => card.RemoveFromClassList("card--out")).StartingIn(20);
			Game.Audio?.Sfx("open");
		}

		public void Close()
		{
			if (open == null) return;
			open = null;
			openName = null;
			refresh = null;
			Layer.Clear();
			Layer.Show(false);
			ui.App.Focus();
			Next();
		}

		public bool Dismiss()
		{
			if (open == null || !canDismiss) return false;
			Close();
			return true;
		}

		public void Refresh(Dirty what)
		{
			if (open != null && (what & (Dirty.Picks | Dirty.Money | Dirty.Gems)) != 0) refresh?.Invoke();
		}

		static VisualElement Card(string title, string text, params VisualElement[] children) =>
			Ui.Box("card", Ui.Text(title, "card__title"), string.IsNullOrEmpty(text) ? null : Ui.Text(text, "card__text")).Put(children);

		/// <summary>The card with a painted strip across its top, if there is one of that name.</summary>
		static VisualElement Under(string picture, VisualElement card)
		{
			if (Splash.Banner(picture) is VisualElement banner) card.Insert(0, banner);
			return card;
		}

		static VisualElement Picture(GemDef def) => Ui.Box("card__gem", Glyph(def, "card__glyph"));
		static GemGlyph Glyph(GemDef def, string classes, bool dim = false) { GemGlyph glyph = new GemGlyph().With(classes); glyph.Show(def, dim); return glyph; }

		#endregion Queue

		#region Coming back

		/// <summary>Shown when the game opens: what was earned, then today's gem.</summary>
		public void Welcome()
		{
			if (Game.Offline?.Pending != null) Add("offline", Offline);
			// On the very first day the guide leads to the daily gem; a card before the first round would be in the way.
			if (Game.Daily != null && Game.Daily.IsReady && (Game.Run == null || Game.Run.BestRound > Balance.RoundsPerStage / 2)) Add("daily", Daily);
		}

		/// <summary>Looked at every second: on a phone the game is mostly put aside for the night, not closed, and then nothing opens again.</summary>
		public void Returned()
		{
			if (Game.Offline?.Pending != null) Welcome();
		}

		VisualElement Offline()
		{
			OfflineReport report = Game.Offline?.Pending;
			if (report == null) return null;
			canDismiss = false;
			string text = report.Counted < report.Away ? $"{Fmt.Time(report.Counted)} counted of the {Fmt.Time(report.Away)} you were gone. The Treasury raises that." : $"You were gone for {Fmt.Time(report.Away)}.";
			VisualElement felt = Ui.Box("card__felt", Ui.Box("line line--center", Ui.Icon("gold", "icon--xl"), Ui.Text(Fmt.Num(report.Gold), "card__big ml8")));
			if (report.Dust > 0) felt.Add(Ui.Box("line line--center mt8", Ui.Icon("dust", "icon--lg"), Ui.Text(Fmt.Num(report.Dust), "h2 ml8")));
			if (Game.Works?.Machines.Any(m => m.IsOpen) == true) felt.Add(Ui.Box("line line--center mt8", Ui.Icon("forge_works"), Ui.Text("Your machines kept turning", "ml8")));
			return Under("offline", Card("While you were away", text, felt, Ui.Btn("Collect", "btn--go btn--wide", () =>
			{
				Game.Offline?.Collect();
				Close();
			})));
		}

		public void ShowDaily() => Add("daily", Daily);

		VisualElement Daily()
		{
			IDailyGem daily = Game.Daily;
			if (daily == null || !daily.IsReady) return null;
			Reward today = daily.Calendar.Count > 0 ? daily.Calendar[0] : null;
			GemDef def = today != null && GemLibrary.TryGet(today.GemId, out GemDef known) ? known : null;
			bool isNew = def != null && Game.Inventory != null && !Game.Inventory.HasDiscovered(def.Id);
			VisualElement felt = Ui.Box("card__felt card__felt--gem");
			if (def != null) felt.Put(Picture(def), Ui.Text(def.Name, "card__big"), Ui.Text($"{Look.Elements(def)}, tier {def.Tier}", "pick__sub"));
			else felt.Put(Ui.Box("card__gem", Ui.Icon("gem", "icon--xl")), Ui.Text(today == null || today.RandomGemTier <= 0 ? "A gem" : $"A gem, up to tier {today.RandomGemTier}", "card__big"));
			// The day's money comes on top of the gem, never instead of it.
			if (today?.Currency != null) felt.Add(Ui.Text("and " + Ui.RewardText(today), "pick__sub"));
			string text = $"{(daily.Streak > 0 ? $"Day {daily.Streak + 1} in a row." : "One every day.")}{(isNew ? " You have never owned this one." : "")}";
			return Under("daily", Card("Today's gem", text, felt, Week(daily), Ui.Btn("Take it", "btn--go btn--wide mt12", () =>
			{
				GemInstance gem = daily.Claim();
				Close();
				if (gem != null) ui.Toast("gem", $"{gem.Def.Name} is in storage");
			})));
		}

		/// <summary>Today and the six days after it, as far as they're known.</summary>
		public static VisualElement Week(IDailyGem daily)
		{
			VisualElement week = Ui.Box("line");
			DateTime day = Clock.UtcNow + Clock.Offset(Clock.UtcNow); // the player's own day, as the calendar counts them
			for (int i = 0; i < Math.Min(7, daily.Calendar.Count); i++)
			{
				Reward reward = daily.Calendar[i];
				bool known = GemLibrary.TryGet(reward.GemId, out GemDef def);
				VisualElement picture = known ? Glyph(def, "day__gem", i > 0 && Game.Inventory != null && !Game.Inventory.HasDiscovered(def.Id)) : Ui.Icon("gem", "icon--lg");
				int tier = known ? def.Tier : reward.RandomGemTier;
				VisualElement extra = reward.Currency is CurrencyKind kind ? Ui.Icon(Look.Icon(kind), "icon--sm") : null;
				week.Add(Ui.Box(i == 0 ? "day day--today" : "day", Ui.Text(i == 0 ? "Today" : day.AddDays(i).ToString("ddd", System.Globalization.CultureInfo.InvariantCulture), "small"), picture, Ui.Text(tier > 0 ? "T" + tier : "", "small strong"), extra));
			}
			return week;
		}

		#endregion Coming back

		#region Playing

		public void Pick() => Add("pick", PickCard);

		VisualElement PickCard()
		{
			IMulligan mulligan = Game.Mulligan;
			if (mulligan == null || mulligan.PendingPicks <= 0) return null;
			int chosen = -1;
			VisualElement row = Ui.Box("line line--stretch mt12");
			Label more = Ui.Text("", "card__text");
			Button take = null, reroll = null;
			void Choose(int index)
			{
				chosen = index;
				for (int i = 0; i < row.childCount; i++) row[i].EnableInClassList("pick--sel", i == index);
				take.text = index < 0 ? "Choose one" : "Take " + mulligan.Choices[index].Name;
				take.EnableInClassList("btn--go", index >= 0);
				take.EnableInClassList("btn--off", index < 0);
			}
			void Deal()
			{
				if (mulligan.PendingPicks <= 0) { Close(); return; }
				row.Clear();
				for (int i = 0; i < mulligan.Choices.Count; i++)
				{
					int index = i;
					GemDef def = mulligan.Choices[i];
					row.Add(Ui.Tap("pick", () => Choose(index), Glyph(def, "pick__gem"), Ui.Text(def.Name, "pick__name"), Ui.Text($"{Look.Elements(def)}, tier {def.Tier}", "pick__sub"), Ui.Text(def.Blurb, "pick__sub pick__blurb"), Ui.Text(Use(def), "pick__sub strong mt4")));
				}
				more.Say(mulligan.PendingPicks > 1 ? $"{mulligan.PendingPicks} picks waiting" : "For coming this far");
				reroll.text = mulligan.RerollsLeft > 0 ? $"Reroll, {mulligan.RerollsLeft} left" : "No rerolls left";
				reroll.EnableInClassList("btn--off", mulligan.RerollsLeft <= 0);
				Choose(-1);
			}
			reroll = Ui.Btn("", "", () =>
			{
				if (mulligan.RerollsLeft <= 0) { ui.Refuse("You get another reroll with the next pick"); return; }
				if (mulligan.Reroll()) Deal();
			});
			take = Ui.Btn("", "btn--wide", () =>
			{
				if (chosen < 0) { ui.Refuse($"{ui.Press} one of the gems first"); return; }
				int left = mulligan.PendingPicks;
				GemInstance gem = mulligan.Pick(chosen);
				if (gem != null) ui.Toast("gem", $"{gem.Def.Name} is in storage");
				if (mulligan.PendingPicks > 0 && mulligan.PendingPicks < left) Deal();
				else Close();
			});
			VisualElement card = Card("Pick a gem", null, more, row, Ui.Box("actions", reroll, Ui.Box("push"), Ui.Btn("Decide later", "btn--quiet", Close), take));
			card.AddToClassList("card--pick");
			Deal();
			return card;
		}

		/// <summary>The most useful thing to know about a gem on offer: a fusion it would finish, or how many the player has.</summary>
		static string Use(GemDef def)
		{
			GemDef done = Recipes.CompletedBy(def.Id);
			if (done != null) return "Makes " + done.Name;
			int have = Game.Inventory?.All.Count(g => g.DefId == def.Id) ?? 0;
			return have == 0 ? "You have none" : $"You have {have}";
		}

		public void ZoneCleared(int globalZone) => Add("zone" + globalZone, () =>
		{
			IReadOnlyList<ZoneDef> zones = ZoneLibrary.All;
			ZoneDef cleared = zones.Count > 0 ? zones[globalZone % zones.Count] : null, next = zones.Count > 0 ? zones[(globalZone + 1) % zones.Count] : null;
			GemDef trophy = cleared == null ? null : GemLibrary.All.FirstOrDefault(g => g.TrophyZone == cleared.Id);
			int world = zones.Count > 0 ? (globalZone + 1) / zones.Count : 0;
			bool worldDone = zones.Count > 0 && (globalZone + 1) % zones.Count == 0;
			VisualElement card = Card(worldDone ? $"World {world} is yours" : $"{cleared?.Name ?? "Zone"} cleared", worldDone ? "You held the Core through every zone there is. The road starts over with everything stronger, and pays more for it." : trophy == null ? null : "Its trophy is yours, and the way on is open.");
			if (worldDone) Under("victory", card);
			if (trophy != null) card.Add(Ui.Box("card__felt card__felt--gem", Picture(trophy), Ui.Text(trophy.Name, "card__big"), Ui.Text($"Trophy gem, tier {trophy.Tier}", "pick__sub")));
			string onward = next == null ? null : next.Name + (world > 0 ? " " + Look.Roman(world + 1) : "");
			if (next != null) card.Add(Ui.Row(Ui.Block("push"), $"Next: {onward}", next.Blurb));
			card.Add(Ui.Btn(next == null ? "Go on" : $"Go to {onward}", "btn--go btn--wide", () =>
			{
				Close();
				ui.Splash.Zone(next, world);
			}));
			ui.Floaters.Confetti(new UnityEngine.Vector2(ui.Units.x / 2, ui.Units.y * 0.35f));
			return card;
		});

		public void Defeated()
		{
			ui.Field.StopTools();
			Add("defeat", () =>
			{
				if (Game.Run != null && Game.Run.Phase != RunPhase.Defeated) return null;
				VisualElement felt = Ui.Box("card__felt");
				List<VisualElement> help = Help().Take(ui.Low ? 2 : 3).ToList();
				if (help.Count > 0) felt.Add(Ui.Text("What would help most", "small center"));
				foreach (VisualElement row in help) felt.Add(row);
				if (help.Count == 0) felt.Add(Ui.Text("Farm for a while, or move your gems to where the path bends.", "wrap center"));
				bool canFarm = Game.Run != null && Game.Run.BestRound >= Balance.RoundsPerStage;
				Button again = Ui.Btn("Try again", "btn--go btn--wide grow", () =>
				{
					Close();
					Game.Run?.StartRun();
					ui.Mark(Dirty.Run);
				});
				Button farm = !canFarm ? null : Ui.Btn("Farm instead", "btn--wide grow mr8", () =>
				{
					Close();
					Game.Run.Farming = true;
					Game.Run.StartRun();
					ui.Mark(Dirty.Run);
				});
				return Under("defeat", Card("The Core broke", "You keep every gem, coin and upgrade. You fall back ten stages, and sweep through what you've outgrown.", felt, Ui.Box("line", farm, again)));
			});
		}

		/// <summary>The round that broke the Core had flyers in it, and hardly a gem can shoot at them.</summary>
		static bool FlyersGotBy()
		{
			if (Game.Board == null || Game.Run == null || Game.Board.SkyGap == 0) return false;
			for (int wave = 0; wave < Balance.WavesPerRound; wave++) if (WaveComposer.Compose(Game.Run.GlobalRound, wave).Any(group => group.Enemy.Flying)) return true;
			return false;
		}

		/// <summary>Things the player could do right now that would make them stronger, best first. Losing should always point somewhere.</summary>
		IEnumerable<VisualElement> Help()
		{
			VisualElement To(string icon, string text, Func<Sheet> sheet) => Ui.Row(Ui.Block(icon), text, null, Ui.Icon("arrow_right"), () => { Close(); ui.Open(sheet()); }, "mt8");
			int open = Game.Inventory == null ? 0 : Math.Min(Game.Inventory.BoardSlots - Game.Inventory.OnBoard.Count(), Game.Inventory.Stored.Count());
			if (open > 0) yield return To("slot", $"{Fmt.Count(open, "slot is", "slots are")} empty", () => new GemsSheet());
			if (FlyersGotBy()) yield return Ui.Row(Ui.Block("range"), "Too few gems reach the flyers", "Tap to move some under their road", Ui.Icon("arrow_right"), () =>
			{
				bool moved = ui.CoverSky();
				Close();
				if (moved) Defeated();
			}, "mt8");
			int picks = Game.Mulligan?.PendingPicks ?? 0;
			if (picks > 0) yield return Ui.Row(Ui.Block("gem"), "A free gem is waiting", null, Ui.Icon("arrow_right"), () => { Close(); Pick(); }, "mt8");
			int fusions = Game.Fusion?.Available().Count ?? 0;
			if (fusions > 0) yield return To("fuse", $"{Fmt.Count(fusions, "fusion is", "fusions are")} ready", () => new FuseSheet());
			GemInstance best = Game.Levels == null ? null : Game.Inventory?.OnBoard.OrderByDescending(g => Game.Levels.Affordable(g)).FirstOrDefault();
			int levels = best == null ? 0 : Game.Levels.Affordable(best);
			if (levels > 0) yield return To("level", $"{best.Def.Name} can gain {Fmt.Count(levels, "level", "levels")}", () => new GemSheet(best));
			int forges = Game.Forges.Values.Count(ForgesSheet.HasWork);
			if (forges > 0) yield return To("forge", $"{Fmt.Count(forges, "forge has", "forges have")} an upgrade in reach", ForgesSheet.Start);
		}

		#endregion Playing

		#region The Arena

		/// <summary>Who are you, and in short what this is.</summary>
		public void Duellist(Action after = null) => Add("duellist", () =>
		{
			ArenaBook book = Duel.Book;
			TextField typed = new TextField().With("field-text mt4");
			typed.maxLength = ArenaSetup.LongestName;
			typed.SetValueWithoutNotify(book.Name);
			VisualElement Line(string icon, string name, string sub) => Ui.Row(Ui.Block(icon), name, sub, null, null, "mt8");
			return Card("The Arena", "Fight setups that other players made. Nobody has to be online.",
				Ui.Box("card__felt", Line("shield", $"Build a defence of {Balance.ArenaGems} gems", "And lay up to five rocks to bend the path"), Line("skull", "Choose six waves to send", "They walk into your rival's defence, and theirs into yours"), Line("trophy", "More damage to the Core wins", "Everyone fights at the same strength, so planning decides")),
				Ui.Text("The name your rivals see", "h3"), typed, Ui.Btn("That's me", "btn--go btn--wide mt12", () =>
				{
					string name = ArenaSetup.Clean(typed.value);
					if (name == "") { ui.Refuse("Type a name first"); return; }
					book.Name = name;
					Duel.Arena.SaveNow();
					ui.Mark(Dirty.Run);
					Close();
					after?.Invoke();
				}));
		});

		public void GiveUp() => Add("giveup", () => !Duel.Arena.Fighting ? null : Card("Give up?", $"It counts as lost against {Duel.Arena.Rival.Name}. You can also see the result at once.", Ui.Box("line mt12",
			Ui.Btn("Fight on", "btn--wide grow", Close), Ui.Btn("Give up", "btn--stop btn--wide grow ml8", () =>
			{
				Close();
				Duel.Arena.GiveUp();
			}))));

		/// <summary>How a battle ended. ArenaFlow takes the player home when it's put away.</summary>
		public void Outcome(ArenaResult result, ArenaHalf mine, ArenaHalf theirs)
		{
			// Asked now: by the time another card has gone, it may be home again.
			ArenaSetup sent = Duel.Arena.Mine.Copy(), met = Duel.Arena.Rival.Setup;
			Add("outcome", () => OutcomeCard(result, mine, theirs, sent, met));
		}

		VisualElement OutcomeCard(ArenaResult result, ArenaHalf mine, ArenaHalf theirs, ArenaSetup sent, ArenaSetup met)
		{
			string title = result.Outcome > 0 ? "You won" : result.Outcome < 0 ? "You lost" : "A draw";
			string text = result.GaveUp ? $"You gave up against {result.Name}."
				: result.Outcome == 0 ? $"You and {result.Name} are level in everything."
				: result.Close ? $"Level on damage. {(result.Outcome > 0 ? "Your" : result.Name + "'s")} warband got further." : $"Against {result.Name}.";
			VisualElement card = Card(title, text);
			if (!result.GaveUp)
			{
				VisualElement Side(string who, double damage, ArenaHalf half, ArenaSetup from)
				{
					VisualElement line = Ui.Box("line mt4");
					for (int i = 0; i < from.Band.Length; i++) line.Add(Duel.Face(from.Band[i], Duel.Score(half.Waves[i])));
					return Ui.Box("duel__side", Ui.Box("line", Ui.Text(who, "strong"), Ui.Box("push"), Ui.Text(Duel.Score(damage), "card__big")), Ui.Meter(damage / Balance.ArenaCore, true), line);
				}
				card.Add(Ui.Box("card__felt duel", Side("Your damage", result.Mine, mine, sent), Side($"{result.Name}'s damage", result.Theirs, theirs, met)));
			}
			if (result.Kind == RivalKind.House) card.Add(Ui.Row(Ui.Block("trophy"), $"Rating {result.Rating} ({Duel.Signed(result.Change)})", result.NewLeague >= 0 ? $"Welcome to the {Duel.League(result.NewLeague)} league. New grounds or charms are open" : $"{Duel.League(Duel.Book.League)} league", null, null, "mt8"));
			if (result.Paid || result.NewLeague >= 0) card.Add(Ui.Row(Ui.Block("gem"), "Paid in your main game", string.Join(" and ", new[] { result.Paid ? "A round's Dust" : null, result.NewLeague >= 0 ? $"{Balance.ArenaLeaguePrisms} Prisms" : null }.Where(s => s != null)), null, null, "mt8"));
			card.Add(Ui.Btn("Go on", "btn--go btn--wide mt12", Close));
			if (result.Outcome > 0) ui.Floaters.Confetti(new UnityEngine.Vector2(ui.Units.x / 2, ui.Units.y * 0.35f));
			return Under(result.Outcome > 0 ? "victory" : result.Outcome < 0 ? "defeat" : "", card);
		}

		#endregion The Arena

		#region Last warnings

		/// <summary>Typed, not tapped: nothing here can be brought back.</summary>
		public void Wipe() => Add("wipe", () =>
		{
			const string Word = "erase";
			TextField typed = new TextField().With("field-text mt4");
			typed.maxLength = 12;
			Button erase = null;
			erase = Ui.Btn("Erase", "btn--off btn--wide grow ml8", () =>
			{
				if (!string.Equals(typed.value.Trim(), Word, StringComparison.OrdinalIgnoreCase)) { ui.Refuse($"Type {Word} first"); return; }
				Game.Save?.Wipe();
				Close();
				ui.Close();
				ui.Mark(Dirty.All);
				ui.Toast("check", "Erased. A fresh start");
			});
			typed.RegisterValueChangedCallback(e =>
			{
				bool right = string.Equals(e.newValue.Trim(), Word, StringComparison.OrdinalIgnoreCase);
				erase.EnableInClassList("btn--stop", right);
				erase.EnableInClassList("btn--off", !right);
			});
			int kinds = Game.Inventory?.DiscoveredCount ?? 0;
			return Card("Erase everything?", $"{Fmt.Count(kinds, "gem type", "gem types")}, every forge and all your progress will be gone. Nobody can bring them back.",
				Ui.Text($"Type {Word} to confirm", "h3 mt12"), typed, Ui.Box("line mt12", Ui.Btn("Keep my game", "btn--wide grow", Close), erase));
		});

		/// <summary>Brings a copied save in, after saying what it replaces.</summary>
		public void Import() => Add("import", () =>
		{
			TextField paste = new TextField().With("field-text mt8");
			paste.multiline = false;
			return Card("Load a save", "Paste a save you copied earlier. It replaces the game on this device.", paste, Ui.Box("line mt12", Ui.Btn("Cancel", "btn--wide grow", Close), Ui.Btn("Replace my game", "btn--stop btn--wide grow ml8", () =>
			{
				if (string.IsNullOrWhiteSpace(paste.value)) { ui.Refuse("Paste a save first"); return; }
				if (Game.Save == null || !Game.Save.Import(paste.value.Trim())) { ui.Refuse("That isn't a save from this game. Nothing was changed"); return; }
				Close();
				ui.Close();
				ui.Mark(Dirty.All);
				ui.Toast("check", "Save loaded");
			})));
		});

		#endregion Last warnings
	}
}
