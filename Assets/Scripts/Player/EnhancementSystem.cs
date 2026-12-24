using System.Collections.Generic;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Stats;

namespace Player
{
	/// <summary>
	/// Shared contract for Player-owned systems whose upgrades lastingly modify Entities: the eight forges,
	/// and whatever joins them (Achievements, Compendium, Collection, ...). Separate from the dynamic
	/// in-combat IStatMod stacking (Skill.ApplyPassive), which its own Skill or Buff adds and removes.
	///
	/// A system only answers "what do you give this Entity right now?" - the answer can depend on its
	/// element, type, level or place. EntityManager does the applying: once at spawn, and again on
	/// everything in play whenever a system calls MarkEnhancementsDirty (see its Enhancement Systems region),
	/// taking the old mods off first so nothing counts twice.
	/// </summary>
	public interface IEnhancementSystem
	{
		IEnumerable<IStatMod> GetMods(IEntity entity);
	}

	/// <summary>A system whose bonuses go by the owned gem, so it can also answer for one still in storage, which has no Entity.</summary>
	public interface IGemEnhancement : IEnhancementSystem
	{
		IEnumerable<IStatMod> GetMods(GemInstance gem);
	}
}
