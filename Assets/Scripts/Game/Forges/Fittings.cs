using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Map;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// A part that can be put in a machine, one at a time out of three. Each is worth more the more the player plays its way:
	/// where the enemies fall, what's on the board, how many rocks are laid. So which is best changes, and never by itself.
	/// </summary>
	public class Fitting
	{
		public string Id, Name, Description;
		public MachineId Machine;
		/// <summary>What it multiplies whatever the machine counts by, where that's known at any moment. Null if it depends on what is counted, or if it does something else.</summary>
		public Func<double> Speed;
		/// <summary>What it multiplies the machine's product by. Null for none.</summary>
		public Func<double> More;
		/// <summary>Counts some things for more than others, so what it's worth has to be watched: Works does.</summary>
		public bool Watched;
		/// <summary>For one whose worth isn't a multiplier: what it does, in a few words.</summary>
		public string Does;
		/// <summary>For the Bell: which machine it rings for.</summary>
		public MachineId Rings;
	}

	public static class Fittings
	{
		public static readonly Fitting[] All =
		{
			Watched("crush_gate", MachineId.Crushinator, "Doorstep Chute", $"Whoever falls within {Balance.FitNear} tiles of where they came in fills the vat {Times(Balance.FitGate)}."),
			Watched("crush_core", MachineId.Crushinator, "Last-Ditch Drain", $"Whoever falls within {Balance.FitNear} tiles of your Core fills the vat {Times(Balance.FitCore)}. Let them come close."),
			Watched("crush_big", MachineId.Crushinator, "Big Game Jaws", $"Elites and bosses fill the vat {Times(Balance.FitBig)}."),

			new Fitting { Id = "press_mixed", Machine = MachineId.Press, Name = "Rainbow Plate", Description = $"+{Percent(Balance.FitColour)} crystals for each different element on your board.", More = () => 1 + Balance.FitColour * Elements().Count() },
			new Fitting { Id = "press_pure", Machine = MachineId.Press, Name = "Single-Colour Plate", Description = $"+{Percent(Balance.FitColour)} crystals for each gem of the element you have most of on your board, up to ten.", More = () => 1 + Balance.FitColour * Math.Min(10, Elements().Select(e => e.Count()).DefaultIfEmpty(0).Max()) },
			new Fitting { Id = "press_spare", Machine = MachineId.Press, Name = "Spare Parts Tray", Description = $"+{Percent(Balance.FitSpare)} crystals for each gem in storage.", More = () => 1 + Balance.FitSpare * (Game.Inventory?.Stored.Count() ?? 0) },

			new Fitting { Id = "wheel_rocks", Machine = MachineId.Wheel, Name = "Cobbled Rim", Description = $"Turns {Percent(Balance.FitRock)} faster for each rock you have laid.", Speed = () => 1 + Balance.FitRock * (Game.Board?.RocksPlaced ?? 0) },
			new Fitting { Id = "wheel_open", Machine = MachineId.Wheel, Name = "Open Road", Description = $"Turns {Percent(Balance.FitNoRock)} faster for each rock you could lay and haven't.", Speed = () => 1 + Balance.FitNoRock * Math.Max(0, (Game.Board?.RockLimit ?? 0) - (Game.Board?.RocksPlaced ?? 0)) },
			Watched("wheel_wings", MachineId.Wheel, "Wind Vane", $"Tiles flown count {Times(Balance.FitWings)}."),

			Watched("bench_gems", MachineId.Bench, "Jeweller's Loupe", $"Levels of gems teach {Times(Balance.FitLesson)}, forge upgrades half."),
			Watched("bench_forge", MachineId.Bench, "Smith's Notebook", $"Forge upgrades teach {Times(Balance.FitLesson)}, levels of gems half."),
			new Fitting { Id = "bench_fuse", Machine = MachineId.Bench, Name = "Fusion Diary", Description = "Every fusion is worth a good part of a lesson.", Does = $"{Percent(Balance.FitFusion)} of a loop per fusion" },

			Watched("dial_here", MachineId.Dial, "Sundial Cap", $"Minutes you play count {Percent(Balance.FitHere)} more."),
			Watched("dial_away", MachineId.Dial, "Night Shade", $"Minutes you're away count {Percent(Balance.FitAway)} more."),
			new Fitting { Id = "dial_drive", Machine = MachineId.Dial, Name = "Second Drive Belt", Description = "When it comes round, every machine before it goes round twice instead of once.", Does = "Drives the others twice" },

			Watched("orrery_inner", MachineId.Orrery, "Inner Planets", $"Loops of the Crushinator and the Press count {Times(Balance.FitInner)}."),
			Watched("orrery_outer", MachineId.Orrery, "Outer Planets", $"Loops of the Wheel, the Bench and the Dial count {Times(Balance.FitOuter)}."),
			Rope("bell_crush", MachineId.Crushinator, "Rope to the Vat", "Slime Crushinator, which drives the Press", "For Crystals"),
			Rope("bell_wheel", MachineId.Wheel, "Rope to the Wheel", "Wayfarer's Wheel", "For Miles"),
			Rope("bell_bench", MachineId.Bench, "Rope to the Bench", "Apprentice's Bench", "For Sparks"),

			new Fitting { Id = "box_long", Machine = MachineId.Box, Name = "Long Cylinder", Description = $"A run goes on counting for more up to {Balance.FitLongRun} rounds, not {Balance.BoxRun}.", Does = "For a gate that never opens" },
			new Fitting { Id = "box_soft", Machine = MachineId.Box, Name = "Soft Pedal", Description = "Whoever reaches your Core halves the run and doesn't end it.", Does = "For playing near your limit" },
			new Fitting { Id = "box_finale", Machine = MachineId.Box, Name = "Grand Finale", Description = $"A stage's last round counts {Times(Balance.FitFinale)}.", Does = "For taking captains and bosses down clean" },

			new Fitting { Id = "loom_colour", Machine = MachineId.Loom, Name = "Dyed Yarn", Description = "Each different element among them spins a thread as well.", Does = "For a board of many colours" },
			new Fitting { Id = "loom_fine", Machine = MachineId.Loom, Name = "Gold Shuttle", Description = $"Kinds of tier {Balance.FitFineTier} and up spin two threads.", Does = "For a few great gems" },
			new Fitting { Id = "loom_dust", Machine = MachineId.Loom, Name = "Ragman's Basket", Description = "It weaves Dust and no gems.", Does = "For a full storage" },

			new Fitting { Id = "orrery_kinds", Machine = MachineId.Orrery, Name = "Star Chart", Description = $"+{Percent(Balance.FitKind)} stars for each kind of gem you have discovered.", More = () => 1 + Balance.FitKind * (Game.Inventory == null ? 0 : GemLibrary.All.Count(g => Game.Inventory.HasDiscovered(g.Id))) },
		};

		static Fitting Rope(string id, MachineId to, string name, string rings, string why) => new() { Id = id, Machine = MachineId.Bell, Name = name, Rings = to, Description = $"Rings for the {rings}.", Does = why };

		static Fitting Watched(string id, MachineId machine, string name, string description) => new() { Id = id, Machine = machine, Name = name, Description = description, Watched = true };

		public static IEnumerable<Fitting> For(MachineId machine) => All.Where(f => f.Machine == machine);

		static string Percent(double part) => $"{part * 100:0.#}%";
		static string Times(double times) => times == 2 ? "twice over" : times == 3 ? "three times over" : $"{times:0.#} times over";

		static IEnumerable<IGrouping<TowerDefence.Stats.ElementType, GemInstance>> Elements() =>
			(Game.Inventory?.OnBoard ?? Enumerable.Empty<GemInstance>()).GroupBy(g => g.Def.Element);

		/// <summary>Whether a spot is within reach of a way in, and of the Core.</summary>
		public static (bool Gate, bool Core) Near(Vector3 at)
		{
			IBoard board = Game.Board;
			if (board?.Routes == null) return default;
			bool gate = false, core = false;
			foreach (IReadOnlyList<Vector2Int> route in board.Routes)
			{
				if (route.Count == 0) continue;
				gate |= Close(route[0]);
				core |= Close(route[route.Count - 1]);
			}
			return (gate, core);

			bool Close(Vector2Int tile)
			{
				Vector3 away = board.TileToWorld(tile) - at;
				return away.x * away.x + away.z * away.z <= Balance.FitNear * Balance.FitNear;
			}
		}
	}
}
