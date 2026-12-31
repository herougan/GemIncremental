using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;

namespace GemTD.UI
{
	/// <summary>The places one goes now and then.</summary>
	public class MenuSheet : Sheet
	{
		protected override string Title => "Menu";
		public override string Tab => "menu";
		public override SheetSize Size => SheetSize.Fit;

		protected override void Fill()
		{
			void Go(string icon, string name, string sub, Func<Sheet> sheet) => Add(Ui.Row(Ui.Block(icon), name, sub, Ui.Icon("arrow_right"), () => Owner.Open(sheet())));
			if (Game.Arena != null) { Away(); if (Game.Teams != null) Go("element", "Gem teams", "What gems do that stand together", () => new TeamsSheet()); Go("settings", "Settings", "Sound, motion, numbers", () => new SettingsSheet()); return; }
			if (Game.Run != null) Go("travel", "Travel", "Go back to any stage you've reached", () => new TravelSheet());
			if (Game.Teams != null) Go("element", "Gem teams", TeamsSheet.Sum(), () => new TeamsSheet());
			if (PlacesSheet.AreOpen) Go("map", "Places next door", PlacesSheet.Sum(), () => new PlacesSheet());
			if (GemLibrary.All.Count > 0) Go("collection", "Collection", $"{Game.Inventory?.DiscoveredCount ?? 0} of {GemLibrary.All.Count} gems found", () => new CollectionSheet());
			if (EnemyLibrary.All.Count > 0) Go("bestiary", "Bestiary", BestiarySheet.Met(), () => new BestiarySheet());
			if (Game.Run != null && Game.Run.BestRound < Balance.ArenaOpensAt) Add(Ui.Row(Ui.Block("lock"), "Arena", $"Opens when you clear round {Balance.ArenaOpensAt}", null, null, "row--asleep"));
			else if (Game.Run != null) Add(Ui.Row(Ui.Block("trophy"), "Arena", "Your gems against other players' setups. Nobody has to be online", Ui.Icon("arrow_right"), () =>
			{
				ArenaPass.Hand();
				Owner.Leave(Mode.Arena);
			}));
			Go("settings", "Settings", "Sound, motion, numbers, your save", () => new SettingsSheet());
		}

		/// <summary>In the Arena.</summary>
		void Away()
		{
			Add(Ui.Row(Ui.Block("back"), "Back to your main game", "It earned while you were here. A battle that's on starts over next time", Ui.Icon("arrow_right"), () => Owner.Leave(Mode.Main)));
			if (Duel.Arena.Fighting) Add(Ui.Row(Ui.Block("close"), "Give up this battle", "It counts as lost", Ui.Icon("arrow_right"), () => Owner.Cards.GiveUp()));
			Add(Ui.Row(Ui.Block("heart"), Duel.Book.Name == "" ? "Choose a name" : Duel.Book.Name, "The name your rivals see, and how the Arena works", Ui.Icon("arrow_right"), () => Owner.Cards.Duellist()));
		}
	}

	/// <summary>Zones in order; the stages of the open one as buttons.</summary>
	public class TravelSheet : Sheet
	{
		int open = -1;

		protected override string Title => "Travel";
		public override string Tab => "menu";
		protected override string Note => Game.Run == null ? null : $"Furthest: {ForgeSheet.Stage(Game.Run.BestRound)}";
		protected override Func<Sheet> Back => () => new MenuSheet();

		protected override void Fill()
		{
			IRunLoop run = Game.Run;
			if (run == null || ZoneLibrary.All.Count == 0) { Add(Ui.Empty("travel", "There's nowhere to go yet.")); return; }
			int here = run.GlobalRound / Balance.RoundsPerStage, furthest = run.BestRound / Balance.RoundsPerStage;
			int world = furthest / (Balance.StagesPerZone * Balance.ZoneCount) * Balance.ZoneCount; // the first biome of this lap
			if (open < 0) open = here / Balance.StagesPerZone;
			for (int i = 0; i < ZoneLibrary.All.Count; i++)
			{
				int zone = world + i, first = zone * Balance.StagesPerZone;
				ZoneDef def = ZoneLibrary.All[i];
				string name = def.Name + (world > 0 ? " " + Look.Roman(world / Balance.ZoneCount + 1) : "");
				if (first > furthest)
				{
					Add(Ui.Row(Ui.Block("lock"), name, i == 0 ? "Not reached yet" : $"Opens when you clear {ZoneLibrary.All[i - 1].Name}", null, null, "row--asleep"));
					continue;
				}
				bool cleared = furthest >= first + Balance.StagesPerZone;
				if (i % Balance.ZonesPerWorld == 0) Add(Ui.Section($"World {(world + i) / Balance.ZonesPerWorld + 1}"));
				VisualElement head = Ui.Row(Ui.Block(cleared ? "check" : "push"), name, here / Balance.StagesPerZone == zone ? "You are here" : cleared ? "Cleared" : def.Blurb, zone == open ? null : Ui.Icon("arrow_right"), zone == open ? null : () => { open = zone; Rebuild(); });
				Add(head);
				if (zone != open) continue;
				VisualElement stages = Add(Ui.Box("flow mb8"));
				for (int s = 0; s < Balance.StagesPerZone; s++)
				{
					int stage = first + s;
					bool reached = stage <= furthest;
					Button button = Ui.Btn(reached ? $"{s + 1}" : "", "stage " + (stage == here ? "btn--go" : reached ? "" : "btn--off"), () =>
					{
						if (!reached) { Owner.Refuse("Clear the stage before it first"); return; }
						if (stage > run.Reach) { Owner.Refuse("Climb back up to it first"); return; }
						// Pushing from an earlier stage would only sweep straight back up, so whoever goes back stays to farm.
						run.Farming = stage < run.Reach;
						if (!run.GoToStage(stage)) { Owner.Refuse("You can't go there now"); return; }
						Owner.Toast("travel", $"{name}, stage {stage % Balance.StagesPerZone + 1}");
						Owner.Close();
						Owner.Mark(Dirty.All);
					});
					if (!reached) button.Add(Ui.Icon("lock", "icon--sm"));
					stages.Add(button);
				}
			}
		}
	}

	/// <summary>Every gem there is, by tier; what isn't found is a silhouette with a hint.</summary>
	public class CollectionSheet : Sheet
	{
		int tier;
		GemDef chosen;

		protected override string Title => "Collection";
		public override bool Broad => true;
		public override string Tab => "menu";
		protected override string Note => $"{Game.Inventory?.DiscoveredCount ?? 0} of {GemLibrary.All.Count} found";
		protected override Func<Sheet> Back => () => new MenuSheet();

		static bool Found(GemDef def) => Game.Inventory != null && Game.Inventory.HasDiscovered(def.Id);

		protected override void Fill()
		{
			if (GemLibrary.All.Count == 0) { Add(Ui.Empty("collection", "Nothing to collect yet.")); return; }
			int most = GemLibrary.All.Max(g => g.Tier);
			if (Owner.Desk)
			{
				// Room for all of it at once, with whichever was picked last explained above.
				Tools.Add(About(chosen ??= GemLibrary.All.FirstOrDefault(Found) ?? GemLibrary.All[0]));
				for (int t = 1; t <= most; t++) Shelf(t);
				return;
			}
			Tools.Add(Ui.Seg(Enumerable.Range(1, most).Select(t => "Tier " + t).Select((t, i) => i == 0 ? t : t.Substring(5)).ToArray(), tier, i => { tier = i; chosen = null; Rebuild(); Body.scrollOffset = default; }));
			if (chosen != null) Add(About(chosen));
			Shelf(tier + 1);
		}

		void Shelf(int tier)
		{
			List<GemDef> gems = GemLibrary.All.Where(g => g.Tier == tier).ToList();
			Add(Ui.Section($"Tier {tier}", $"{gems.Count(Found)} of {gems.Count}"));
			VisualElement grid = Add(Ui.Box("flow"));
			foreach (GemDef def in gems)
				grid.Add(Ui.Tap("cell", () => { chosen = def; Rebuild(); if (!Owner.Desk) Body.scrollOffset = default; }, new GemWell(def == chosen ? "well--sel" : "").Show(def, !Found(def)), Ui.Text(Found(def) ? def.Name : "Not found", "cell__name")));
		}

		static VisualElement About(GemDef def)
		{
			bool found = Found(def);
			VisualElement text = Ui.Box("row__text", Ui.Text(found ? def.Name : "Not found yet", "row__name"), Ui.Text($"{Look.Elements(def)}, tier {def.Tier}", "row__sub"), Ui.Text(found ? def.Blurb : Recipes.WhereFrom(def) + ".", "wrap mt4"));
			VisualElement box = Ui.Box("box", Ui.Box("line", new GemWell("well--lg").Show(def, !found), text));
			if (found && !string.IsNullOrEmpty(def.Lore)) box.Add(Ui.Text(def.Lore, "row__sub mt8"));
			if (Recipes.Ways(def).Any()) box.Add(Ui.Box("line mt8", Ui.Box("push"), Ui.Btn("Recipe", "", () => Owner.Open(new FuseSheet(def)))));
			return box;
		}
	}

	/// <summary>Monsters met: how many beaten and what that's worth against them.</summary>
	public class BestiarySheet : Sheet
	{
		int zone = -1;

		protected override string Title => "Bestiary";
		public override bool Broad => true;
		public override string Tab => "menu";
		protected override string Note => Met();
		protected override Func<Sheet> Back => () => new MenuSheet();
		protected override Dirty Rebuilds => Dirty.None;

		static bool Seen(EnemyDef def) => Game.Compendium != null && Game.Compendium.IsSeen(def.Id);
		public static string Met() => $"{EnemyLibrary.All.Count(Seen)} of {EnemyLibrary.All.Count} met";

		protected override void Fill()
		{
			if (EnemyLibrary.All.Count == 0) { Add(Ui.Empty("bestiary", "No monsters met yet.")); return; }
			List<ZoneDef> zones = ZoneLibrary.All.ToList();
			if (zone < 0) zone = Math.Max(0, zones.IndexOf(Game.Run?.Zone));
			if (zones.Count > 0)
			{
				ZoneDef now = zones[zone];
				void Turn(int by) { zone = (zone + by + zones.Count) % zones.Count; Rebuild(); Body.scrollOffset = default; }
				Tools.Add(Ui.Box("line", Ui.IconBtn("back", "", () => Turn(-1)), Ui.Text(now.Name, "h2 center grow"), Ui.IconBtn("arrow_right", "", () => Turn(1))));
			}
			string id = zones.Count > 0 ? zones[zone].Id : null;
			VisualElement list = Add(Ui.Box("pairs"));
			foreach (EnemyDef def in EnemyLibrary.All.Where(e => id == null || e.Zone == id)) list.Add(Line(def));
		}

		static VisualElement Line(EnemyDef def)
		{
			if (!Seen(def)) return Ui.Row(Ui.Block("help"), "Not met yet", def.Role == EnemyRole.Boss ? "Waits at the end of the zone" : null, null, null, "row--asleep");
			Texture2D picture = UiAssets.Enemy(def.Id);
			VisualElement left = Ui.Block(def.Role == EnemyRole.Boss ? "boss" : def.Role == EnemyRole.Elite ? "elite" : def.Flying ? "wing" : "kill");
			if (picture != null)
			{
				left = Ui.Box("block block--picture");
				left.style.backgroundImage = picture;
			}
			Label kills = Ui.Text(Fmt.Num(Game.Compendium.Kills(def.Id)) + " beaten", "small strong right");
			double bonus = Game.Compendium.DamageBonus(def.Id);
			VisualElement text = Ui.Box("row__text", Ui.Text(def.Name, "row__name"), Ui.Text(def.Blurb, "row__sub"));
			List<ElementType> weak = def.Weakness.Where(w => w.Value > 1).Select(w => w.Key).ToList(), strong = def.Weakness.Where(w => w.Value < 1).Select(w => w.Key).ToList();
			if (weak.Count > 0) text.Add(Ui.Text("Weak to " + string.Join(", ", weak).ToLowerInvariant(), "row__next"));
			if (strong.Count > 0) text.Add(Ui.Text("Resists " + string.Join(", ", strong).ToLowerInvariant(), "row__sub"));
			return Ui.Box("row", left, text, Ui.Box("", kills, Ui.Text(bonus > 0 ? $"+{Fmt.Percent(bonus)} damage" : "", "small go-ink right"), Ui.Text("Level " + Game.Compendium.Level(def.Id), "small soft right")));
		}
	}

	/// <summary>Sound, motion, numbers, size, and the save.</summary>
	public class SettingsSheet : Sheet
	{
		static readonly int[] Sizes = { 90, 100, 115, 130 };

		protected override string Title => "Settings";
		public override string Tab => "menu";
		protected override Func<Sheet> Back => () => new MenuSheet();

		protected override void Fill()
		{
			if (Game.Audio != null)
			{
				Add(Volume("music", "Music", () => Game.Audio.MusicVolume, v => Game.Audio.MusicVolume = v));
				Add(Volume("sound", "Sounds", () => Game.Audio.SfxVolume, v => Game.Audio.SfxVolume = v));
			}
			Add(Choice("Motion", "Calm keeps short fades and drops everything else.", new[] { "Full", "Calm" }, UiPrefs.Calm ? 1 : 0, i => UiPrefs.Calm = VisualSettings.ReducedMotion = i == 1));
			Add(Choice("Picture", "Lower is lighter on the battery.", new[] { "Low", "Medium", "High" }, (int)VisualSettings.Quality, i => VisualSettings.Quality = (VisualQuality)i));
			Add(Choice("Damage numbers", "Shown over monsters as they're hit.", new[] { "All", "Crits", "Off" }, (int)UiPrefs.Numbers, i => UiPrefs.Numbers = (DamageNumbers)i));
			Add(Choice("Big numbers", "1.28B, or 1.28e9.", new[] { "Letters", "Scientific" }, UiPrefs.Scientific ? 1 : 0, i => UiPrefs.Scientific = i == 1));
			Add(Choice("Size of everything", null, Sizes.Select(s => s + "%").ToArray(), Math.Max(0, Array.IndexOf(Sizes, UiPrefs.Size)), i => UiPrefs.Size = Sizes[i]));
			if (Game.Save != null && GameMode.Now == Mode.Main) Saves(); // The others keep one each, and a save pasted there would be the wrong one.
			Add(Ui.Text("Instruments: FluidR3 GM by Frank Wen (MIT). Lettering: Caprasimo and M PLUS Rounded 1c (Open Font License).", "small soft wrap mt8"));
		}

		static VisualElement Volume(string icon, string name, Func<float> get, Action<float> set)
		{
			Label value = Ui.Text(Fmt.Percent(Math.Round(get(), 2)), "strong");
			Slider slider = new Slider(0, 1).With("slider mt4");
			slider.fill = true;
			slider.SetValueWithoutNotify(get());
			slider.RegisterValueChangedCallback(e =>
			{
				set(e.newValue);
				value.Say(Fmt.Percent(Math.Round(e.newValue, 2)));
			});
			return Ui.Box("box", Ui.Box("line", Ui.Icon(icon), Ui.Text(name, "h3 ml8"), Ui.Box("push"), value), slider);
		}

		static VisualElement Choice(string name, string sub, string[] items, int now, Action<int> pick) =>
			Ui.Box("box", Ui.Text(name, "h3"), sub == null ? null : Ui.Text(sub, "small soft wrap"), Ui.Seg(items, now, pick).With("mt8"));

		void Saves()
		{
			Add(Ui.Box("box", Ui.Text("Your save", "h3"), Ui.Text("Kept on this device. Copy it to move it to another, or just to be safe.", "small soft wrap"), Ui.Box("line mt8", Ui.Btn("Copy save", "grow", () =>
			{
				Game.Save.SaveNow();
				string text = Game.Save.Export();
				if (string.IsNullOrEmpty(text)) { Owner.Refuse("The save couldn't be read"); return; }
				GUIUtility.systemCopyBuffer = text;
				Owner.Toast("check", "Save copied. Paste it somewhere safe");
			}), Ui.Btn("Load save", "grow ml8", () => Owner.Cards.Import()))));
			Add(Ui.Box("box", Ui.Text("Start over", "h3"), Ui.Text("Erases every gem, forge and record. It can't be undone, so copy your save first.", "small soft wrap"), Ui.Box("line mt8", Ui.Box("push"), Ui.Btn("Erase everything", "btn--stop", () => Owner.Cards.Wipe()))));
		}
	}
}
