using System;
using System.Collections.Generic;

namespace GemTD
{
	/// <summary>
	/// The bestiary: who has been met, how many have fallen, and what that teaches. Kills are the Tally's own
	/// numbers, so there is nothing to save here. The damage goes to work in Player.Compendium.
	/// </summary>
	public class Compendium : ICompendium
	{
		readonly Tally tally;
		/// <summary>Asked for on every hit, so worked out only when a level changes.</summary>
		readonly Dictionary<string, double> bonuses = new();
		readonly Dictionary<string, int> levels = new();
		bool dirty;

		public event Action Changed;

		public Compendium(Tally tally)
		{
			this.tally = tally;
			tally.Changed += Count;
		}

		public long Kills(string enemyId) => (long)tally[$"kill:{enemyId}"];

		public bool IsSeen(string enemyId) => tally[$"seen:{enemyId}"] > 0;

		public int Level(string enemyId)
		{
			if (enemyId == null) return 0;
			if (!levels.TryGetValue(enemyId, out int level)) levels[enemyId] = level = LevelAt(Kills(enemyId), RoleOf(enemyId));
			return level;
		}

		/// <summary>Kills needed for the next level, or 0 at the top.</summary>
		public long NextAt(string enemyId)
		{
			int[] steps = Balance.CompendiumKills(RoleOf(enemyId));
			int level = Level(enemyId);
			return level < steps.Length ? steps[level] : 0;
		}

		/// <summary>As a fraction: 0.12 is 12% more damage against this enemy.</summary>
		public double DamageBonus(string enemyId)
		{
			if (enemyId == null) return 0;
			if (bonuses.TryGetValue(enemyId, out double bonus)) return bonus;
			int zoneLevels = 0;
			if (TryGet(enemyId, out EnemyDef def))
			{
				foreach (EnemyDef other in EnemyLibrary.All) if (other.Zone == def.Zone) zoneLevels += Level(other.Id);
			}
			return bonuses[enemyId] = Level(enemyId) * Balance.CompendiumOwnBonus + zoneLevels * Balance.CompendiumZoneBonus;
		}

		static int LevelAt(long kills, EnemyRole role)
		{
			int level = 0;
			foreach (int step in Balance.CompendiumKills(role)) if (kills >= step) level++;
			return level;
		}

		static bool TryGet(string id, out EnemyDef def)
		{
			def = null;
			foreach (EnemyDef row in EnemyLibrary.All) if (row.Id == id) { def = row; return true; }
			return false; // A save may know enemies this version doesn't.
		}

		static EnemyRole RoleOf(string id) => TryGet(id, out EnemyDef def) ? def.Role : EnemyRole.Common;

		void Count(string key)
		{
			if (key == null)
			{
				levels.Clear();
				bonuses.Clear();
				Changed?.Invoke();
				return;
			}
			if (key.StartsWith("seen:", StringComparison.Ordinal)) { dirty = true; return; }
			if (!key.StartsWith("kill:", StringComparison.Ordinal)) return;

			dirty = true;
			string id = key.Substring(5);
			long next = NextAt(id);
			if (next == 0 || Kills(id) < next) return;
			levels.Remove(id);
			bonuses.Clear(); // The whole zone learns from it.
			Changed?.Invoke();
			tally.Add("compendium_levels");
		}

		/// <summary>Plain kill counts reach the UI a few times a second, not a hundred.</summary>
		public void Tick()
		{
			if (!dirty) return;
			dirty = false;
			Changed?.Invoke();
		}
	}
}
