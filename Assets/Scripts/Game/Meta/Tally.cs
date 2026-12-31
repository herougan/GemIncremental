using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>
	/// Everything the player has ever done, as numbers by key. Quests, achievements, the Journey and the
	/// Compendium are all just readings of this, so each thing is counted in one place and only when it
	/// really happened. Numbers never go down.
	///
	/// Keys are plain words, some with a detail after a colon: "kills", "kills:zone:forest", "kill:slimey",
	/// "forge:Foundry". The tables that read them name them in full.
	/// </summary>
	public class Tally : ISaveable
	{
		readonly Dictionary<string, double> counts = new();

		/// <summary>The key that changed.</summary>
		public event Action<string> Changed;

		public double this[string key] => counts.TryGetValue(key, out double n) ? n : 0;

		public void Add(string key, double amount = 1)
		{
			if (!(amount > 0)) return;
			counts[key] = Math.Min(1e300, this[key] + amount);
			Changed?.Invoke(key);
		}

		/// <summary>For records: keeps the highest value seen.</summary>
		public void Best(string key, double value)
		{
			if (!(value > this[key])) return;
			counts[key] = Math.Min(1e300, value);
			Changed?.Invoke(key);
		}

		/// <summary>How often this happens per cleared round, by this player. Falls back to a typical value until there's something to go by, and never strays absurdly far from it.</summary>
		public double PerRound(string key, double typical)
		{
			double rounds = this["rounds"];
			if (rounds < 10) return typical;
			return Math.Max(typical / 4, Math.Min(typical * 4, this[key] / rounds));
		}

		#region Listening

		// About the round being fought, not about the player, so none of it is saved.
		int roundStarted = -1, leaks, stageLeaks, stageRounds, freezes, defeatedAt = -1;
		readonly Dictionary<string, int> levels = new();
		readonly HashSet<string> onBoard = new();
		// Kills and hits come by the hundred a second at 3x, so their keys are glued together once per type.
		readonly Dictionary<EnemyDef, string[]> killKeys = new();
		readonly Dictionary<EnemyDef, string> seenKeys = new();
		readonly Dictionary<ElementType, string> hitKeys = new();

		public void Listen()
		{
			GameEvents.EnemyKilled += (def, _) => Killed(def);
			GameEvents.EnemyLeaked += (def, _) => { leaks++; stageLeaks++; Seen(def); Add("leaks"); };
			GameEvents.HitLanded += (gem, def, _, crit, _) =>
			{
				Seen(def);
				Add("hits");
				if (crit) Add("crits");
				if (gem != null && GemLibrary.TryGet(gem.DefId, out GemDef attacker)) Add(HitKey(attacker.Element));
			};
			GameEvents.RoundStarted += RoundStarted;
			GameEvents.RoundCleared += RoundCleared;
			GameEvents.StageCleared += stage =>
			{
				Add("stages");
				Best("best_stage", stage + 1);
				if (stageLeaks == 0 && stageRounds >= Balance.RoundsPerStage)
				{
					Add("clean_stages");
					if (stage % Balance.StagesPerZone == Balance.StagesPerZone - 1) Add("clean_zone_ends");
				}
			};
			GameEvents.ZoneCleared += zone => { Add("zones"); Best("best_zone", zone + 1); };

			GameEvents.GemGained += (gem, reason) => { levels[gem.Uid] = gem.Level; Add("gems"); Add($"gems:{reason}"); Best("top_level", gem.Level); };
			GameEvents.GemDiscovered += _ => Add("new_types");
			GameEvents.GemPlaced += _ => { Add("placed"); if (IsFrozen) Add("frozen_placed"); Look(); };
			GameEvents.GemScrapped += _ => Add("scrapped");
			GameEvents.GemFused += Fused;
			GameEvents.GemLevelled += gem =>
			{
				int before = levels.TryGetValue(gem.Uid, out int known) ? known : gem.Level - 1;
				levels[gem.Uid] = gem.Level;
				Add("levels", Math.Max(1, gem.Level - before));
				Best("top_level", gem.Level);
			};
			GameEvents.ForgeBought += Bought;
			GameEvents.RuneCrafted += rune =>
			{
				Add("runes");
				Best("rune_rarity", rune.Rarity + 1);
				Used(ForgeId.Runeforge, 1); // Crafting is what that forge is for.
			};
			GameEvents.MachineFitted += _ => Add("fitted");
			GameEvents.RockPlaced += _ => { Add("rocks"); Best("most_rocks", Game.Board?.RocksPlaced ?? 0); };
			GameEvents.FrozenChanged += frozen => { if (!frozen) return; Add("freezes"); Best("round_freezes", ++freezes); };
			GameEvents.Defeated += () => { defeatedAt = roundStarted; Add("defeats"); };
		}

		static bool IsFrozen => Game.Run != null && Game.Run.Frozen;

		void Killed(EnemyDef def)
		{
			if (!killKeys.TryGetValue(def, out string[] keys))
			{
				List<string> list = new() { "kills", $"kill:{def.Id}", $"kills:zone:{def.Zone}", $"kills:{def.Role}" };
				if (def.Flying) list.Add("kills:flying");
				killKeys[def] = keys = list.ToArray();
			}
			Seen(def);
			foreach (string key in keys) Add(key);
		}

		void Seen(EnemyDef def)
		{
			if (def == null) return;
			if (!seenKeys.TryGetValue(def, out string key)) seenKeys[def] = key = $"seen:{def.Id}";
			if (this[key] > 0) return;
			Add(key);
			Add("seen");
		}

		string HitKey(ElementType element)
		{
			if (!hitKeys.TryGetValue(element, out string key)) hitKeys[element] = key = $"hits:{element}";
			return key;
		}

		void RoundStarted(int round)
		{
			// A lost or restarted stage begins again from its first round, clean slate included.
			if (round % Balance.RoundsPerStage == 0) stageLeaks = stageRounds = 0;
			roundStarted = round;
			leaks = freezes = 0;
		}

		void RoundCleared(int round)
		{
			stageRounds++;
			Add("rounds");
			Best("best_round", round + 1);
			if (leaks == 0) Add("clean_rounds");

			IRunLoop run = Game.Run;
			if (run != null)
			{
				if (run.Speed >= 2) Add("fast_rounds");
				if (run.Farming) Add("farm_rounds");
				if (run.CoreMaxHealth > 0 && run.CoreHealth <= run.CoreMaxHealth * 0.1) Add("close_calls");
			}
			if (round == defeatedAt)
			{
				defeatedAt = -1;
				Add("comebacks");
			}
			Look();
			RateBoard(round);
		}

		/// <summary>Which kind of defence won the round.</summary>
		void RateBoard(int round)
		{
			if (Game.Inventory == null) return;
			HashSet<ElementType> elements = new();
			Dictionary<string, int> copies = new();
			int count = 0, twins = 0;
			bool basics = true;
			foreach (GemInstance gem in Game.Inventory.OnBoard)
			{
				if (!GemLibrary.TryGet(gem.DefId, out GemDef def)) continue;
				count++;
				elements.Add(def.Element);
				copies[def.Id] = copies.TryGetValue(def.Id, out int n) ? n + 1 : 1;
				twins = Math.Max(twins, copies[def.Id]);
				basics &= def.Tier == 1;
			}
			if (count == 0) return;
			if (elements.Count == 1) Add("mono_rounds");
			if (elements.Count >= 5) Add("rainbow_rounds");
			if (count < Game.Inventory.BoardSlots) Add("spare_rounds"); else Add("full_rounds");
			if (count == 1) Best("solo_round", round + 1);
			if (basics) Best("basics_round", round + 1);
			Best("most_twins", twins);
		}

		void Fused(GemInstance gem)
		{
			levels[gem.Uid] = gem.Level;
			Best("top_level", gem.Level);
			Add("fused");
			if (IsFrozen) Add("frozen_fused");
			if (!GemLibrary.TryGet(gem.DefId, out GemDef def)) return;
			Add($"fused:tier:{def.Tier}");
			Best("top_fused", def.Tier);
		}

		/// <summary>
		/// The things nobody raises an event for, read off the systems themselves. Called every so often, and
		/// whenever something nearby just changed.
		/// </summary>
		public void Look()
		{
			if (Game.Run != null) Best("best_round", Game.Run.BestRound);
			if (Game.Teams != null) Best("teams", TeamTable.All.Count(t => Game.Teams.Best(t) > 0));
			if (Game.Inventory != null)
			{
				Best("discovered", Game.Inventory.DiscoveredCount);
				int placed = 0, socketed = 0, stored = 0;
				foreach (GemInstance gem in Game.Inventory.All)
				{
					if (gem.Runes.Count > 0) socketed++;
					if (gem.OnBoard)
					{
						placed++;
						onBoard.Add(gem.Uid);
						continue;
					}
					stored++;
					if (onBoard.Remove(gem.Uid)) Add("stored");
				}
				Best("most_placed", placed);
				Best("most_stored", stored);
				Best("most_socketed", socketed);
				Best("board_slots", Game.Inventory.BoardSlots);
			}
			if (Game.Research != null)
			{
				// The lab only speaks up when a project is done. What was started is what's in the queue now, plus what has left it since.
				int queued = Game.Research.Running.Count;
				if (queuedBefore >= 0) Add("research_started", queued - queuedBefore + researched);
				queuedBefore = queued;
				researched = 0;
			}
		}

		int queuedBefore = -1, researched;

		void Bought(IForge forge, ForgeNode node)
		{
			if (forge.Id == ForgeId.Research) researched++;
			// One purchase can be ten levels, and the event doesn't say. The forge's own list isn't asked either: the Gem Cutter's leaves most of its lines out.
			string key = $"level:{forge.Id}:{node.Id}";
			double before = this[key];
			Best(key, node.Level);
			double levels = this[key] - before;
			Add("forge", levels);
			Used(forge.Id, levels);
			Look();
		}

		void Used(ForgeId forge, double levels)
		{
			string key = $"forge:{forge}";
			if (this[key] <= 0 && levels > 0) Add("forges_used");
			Add(key, levels);
		}

		#endregion Listening

		#region Save

		public string SaveKey => "tally";
		public string Save() => Json.Write(counts);

		public void Load(string json)
		{
			JsonMap map = Json.ReadMap(json);
			counts.Clear();
			foreach (KeyValuePair<string, object> entry in map) if (entry.Value is double n) counts[entry.Key] = n;
			levels.Clear();
			onBoard.Clear();
			roundStarted = defeatedAt = -1;
			leaks = stageLeaks = stageRounds = freezes = researched = 0;
			queuedBefore = -1;
			Changed?.Invoke(null);
		}

		#endregion Save
	}
}
