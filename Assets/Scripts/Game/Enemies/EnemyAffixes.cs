using System;
using System.Collections.Generic;
using UnityEngine;

namespace GemTD
{
	/// <summary>A modifier a whole group can carry, shown by its colour and size.</summary>
	public sealed class EnemyAffix
	{
		public string Id;
		/// <summary>Goes in front of the enemy's name: "Swift Dire Wolf".</summary>
		public string Name;
		/// <summary>What it does, in player words.</summary>
		public string Blurb;
		public Color Tint;
		public double Health = 1, Attack = 1, Speed = 1;
		public double Armour, MagicResist, Dodge, Shield, Regen;
		public float Size = 1f;
		public string[] Behaviours = Array.Empty<string>();
		/// <summary>False for the ones a wave is given on purpose rather than by the roll.</summary>
		public bool Rolls = true;

		/// <summary>Not on a boss, and not where it would only repeat what the enemy already does.</summary>
		public bool Fits(EnemyDef def)
		{
			if (def.Role == EnemyRole.Boss) return false;
			if (Regen > 0 && def.Regen > 0 || Dodge > 0 && def.Dodge > 0 || Shield > 0 && def.Shield > 0) return false;
			foreach (string mine in Behaviours)
			{
				string key = BehaviourSpec.Of(mine).Key;
				foreach (string theirs in def.Behaviours) if (BehaviourSpec.Of(theirs).Key == key) return false;
			}
			return true;
		}
	}

	/// <summary>Twelve that roll onto groups from World 2 on, and two that mark a leader.</summary>
	public static class EnemyAffixes
	{
		static readonly EnemyAffix[] all =
		{
			new EnemyAffix { Id = "armoured", Name = "Armoured", Blurb = "Plated against plain hits.", Tint = new Color(0.62f, 0.66f, 0.72f), Armour = 80, Size = 1.05f },
			new EnemyAffix { Id = "warded", Name = "Warded", Blurb = "Wrapped in a charm against magic hits.", Tint = new Color(0.62f, 0.4f, 0.95f), MagicResist = 80 },
			new EnemyAffix { Id = "swift", Name = "Swift", Blurb = "A third faster, a little frailer.", Tint = new Color(1f, 0.9f, 0.3f), Speed = 1.35, Health = 0.85, Size = 0.92f },
			new EnemyAffix { Id = "regenerating", Name = "Regenerating", Blurb = "Heals all the time.", Tint = new Color(0.4f, 0.85f, 0.4f), Regen = 0.02 },
			new EnemyAffix { Id = "shielded", Name = "Shielded", Blurb = "Starts with a shield worth a third of its health.", Tint = new Color(0.45f, 0.85f, 1f), Shield = 0.33 },
			new EnemyAffix { Id = "splitting", Name = "Splitting", Blurb = "Comes apart into two small ones.", Tint = new Color(0.7f, 1f, 0.45f), Behaviours = new[] { "split count=2 health=0.2 size=0.6" } },
			new EnemyAffix { Id = "phasing", Name = "Phasing", Blurb = "Blinks out of reach now and then.", Tint = new Color(0.9f, 0.9f, 1f), Behaviours = new[] { "phase every=4.5 seconds=0.8" } },
			new EnemyAffix { Id = "giant", Name = "Giant", Blurb = "Nearly twice the health, and slow.", Tint = new Color(0.8f, 0.55f, 0.4f), Health = 1.8, Speed = 0.8, Size = 1.35f, Attack = 1.5 },
			new EnemyAffix { Id = "prickly", Name = "Prickly", Blurb = "A gem that hits it attacks slower for a moment.", Tint = new Color(0.35f, 0.6f, 0.3f), Behaviours = new[] { "thorns slow=0.12 seconds=1" } },
			new EnemyAffix { Id = "vengeful", Name = "Vengeful", Blurb = "Speeds up everyone near it when it dies.", Tint = new Color(1f, 0.35f, 0.25f), Behaviours = new[] { "popcorn radius=1.8 factor=1.3 seconds=2" } },
			new EnemyAffix { Id = "elusive", Name = "Elusive", Blurb = "Dodges one hit in five.", Tint = new Color(0.75f, 0.8f, 0.85f), Dodge = 0.2 },
			new EnemyAffix { Id = "plated", Name = "Plated", Blurb = "No single hit can take more than a third of its health.", Tint = new Color(1f, 0.75f, 0.25f), Behaviours = new[] { "segments count=3" } },

			new EnemyAffix { Id = "leader", Name = "Pack Leader", Blurb = "Bigger, stronger, and in charge.", Tint = new Color(1f, 0.6f, 0.2f), Health = 5, Attack = 3, Speed = 0.85, Size = 1.45f, Rolls = false },
			new EnemyAffix { Id = "captain", Name = "Captain", Blurb = "The one who has been running this stage.", Tint = new Color(1f, 0.8f, 0.2f), Health = 1.5, Attack = 1.5, Size = 1.15f, Rolls = false },
		};

		static readonly Dictionary<string, EnemyAffix> byId = Index();
		static Dictionary<string, EnemyAffix> Index()
		{
			Dictionary<string, EnemyAffix> index = new();
			foreach (EnemyAffix affix in all) index.Add(affix.Id, affix);
			return index;
		}

		public static IReadOnlyList<EnemyAffix> All => all;
		public static EnemyAffix Get(string id) => byId.TryGetValue(id, out EnemyAffix affix) ? affix : throw new KeyNotFoundException($"No affix '{id}'");
	}
}
