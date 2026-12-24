using System.Collections.Generic;

namespace GemTD
{
	/// <summary>How one family of sounds behaves when a lot of it happens at once.</summary>
	public class SfxRule
	{
		public string Prefix;
		/// <summary>How loud it should come across, in LUFS over a 0.4 s window. Files are all peak-normalised, so this is where the mix is made.</summary>
		public float Loudness;
		/// <summary>Real seconds before the same sound may play again, and before any sound of the family may.</summary>
		public float Again, Gap;
		/// <summary>How many of the family may sound at once.</summary>
		public int Voices;
		/// <summary>Random pitch either way, as a fraction. 0 for anything that plays a tune.</summary>
		public float Pitch;
		/// <summary>When every voice is busy, a higher one takes over the oldest of the lowest.</summary>
		public int Priority;
		/// <summary>How far the music steps back, in dB, and for how many seconds.</summary>
		public float Duck, DuckFor;
	}

	/// <summary>
	/// The sound mix, one row per family; the longest matching prefix wins. For scale, zone music sits near
	/// -27 at the default volume and a sound 4 dB under its number here. Shots and hits at 3x with twenty
	/// gems are why Again, Gap and Voices exist: past a point more shots make the fight denser, not louder.
	/// </summary>
	public static class SfxRules
	{
		static readonly SfxRule[] rows =
		{
			new() { Prefix = "shot_",         Loudness = -33, Again = 0.14f, Gap = 0.10f,  Voices = 4, Pitch = 0.05f,  Priority = 1 },
			new() { Prefix = "hit_",          Loudness = -36, Again = 0.14f, Gap = 0.11f,  Voices = 4, Pitch = 0.06f,  Priority = 0 },
			new() { Prefix = "crit",          Loudness = -31, Again = 0.25f, Gap = 0.25f,  Voices = 2, Pitch = 0.04f,  Priority = 2 },
			new() { Prefix = "death_",        Loudness = -30, Again = 0.14f, Gap = 0.09f,  Voices = 4, Pitch = 0.07f,  Priority = 2 },

			new() { Prefix = "signal_",       Loudness = -28, Again = 0.60f, Gap = 0.25f,  Voices = 2, Pitch = 0.03f,  Priority = 3 },

			new() { Prefix = "boss_",         Loudness = -18, Again = 1.0f,  Voices = 2, Priority = 6, Duck = 5, DuckFor = 1.6f },
			new() { Prefix = "core_hit",      Loudness = -22, Again = 0.20f, Voices = 2, Pitch = 0.03f, Priority = 5, Duck = 2, DuckFor = 0.4f },
			new() { Prefix = "core_break",    Loudness = -19, Again = 2.0f,  Voices = 1, Priority = 7, Duck = 10, DuckFor = 1.8f },
			new() { Prefix = "wave_start",    Loudness = -25, Again = 1.0f,  Voices = 1, Priority = 4 },
			new() { Prefix = "round_clear",   Loudness = -25, Again = 1.0f,  Voices = 1, Priority = 4 },
			new() { Prefix = "stage_clear",   Loudness = -20, Again = 1.0f,  Voices = 1, Priority = 5, Duck = 4, DuckFor = 1.4f },

			new() { Prefix = "gem_",          Loudness = -25, Again = 0.05f, Voices = 3, Pitch = 0.02f, Priority = 4 },
			new() { Prefix = "rock_",         Loudness = -24, Again = 0.05f, Voices = 2, Pitch = 0.04f, Priority = 4 },
			new() { Prefix = "refuse",        Loudness = -25, Again = 0.15f, Voices = 1, Priority = 4 },
			new() { Prefix = "level_up",      Loudness = -24, Again = 0.07f, Voices = 2, Pitch = 0.01f, Priority = 4 },
			new() { Prefix = "freeze_",       Loudness = -24, Again = 0.10f, Voices = 1, Priority = 4 },
			new() { Prefix = "speed_",        Loudness = -26, Again = 0.05f, Voices = 1, Priority = 4 },

			new() { Prefix = "fuse_small",    Loudness = -22, Again = 0.20f, Voices = 2, Priority = 6, Duck = 2, DuckFor = 0.7f },
			new() { Prefix = "fuse_big",      Loudness = -21, Again = 0.30f, Voices = 1, Priority = 6, Duck = 5, DuckFor = 1.4f },
			new() { Prefix = "fuse_grand",    Loudness = -19, Again = 0.50f, Voices = 1, Priority = 7, Duck = 9, DuckFor = 2.6f },
			new() { Prefix = "discover",      Loudness = -19, Again = 0.80f, Voices = 1, Priority = 6, Duck = 6, DuckFor = 1.6f },
			new() { Prefix = "daily_gem",     Loudness = -19, Again = 0.80f, Voices = 1, Priority = 6, Duck = 5, DuckFor = 1.5f },

			new() { Prefix = "buy",           Loudness = -26, Again = 0.06f, Voices = 2, Pitch = 0.02f, Priority = 4 },
			new() { Prefix = "coins",         Loudness = -26, Again = 0.20f, Voices = 1, Pitch = 0.03f, Priority = 4 },
			new() { Prefix = "claim",         Loudness = -22, Again = 0.15f, Voices = 2, Priority = 5 },
			new() { Prefix = "goal_done",     Loudness = -25, Again = 0.60f, Voices = 1, Priority = 4 },
			new() { Prefix = "prism",         Loudness = -23, Again = 0.40f, Voices = 1, Priority = 5 },
			new() { Prefix = "research_done", Loudness = -22, Again = 0.50f, Voices = 1, Priority = 5 },
			new() { Prefix = "rune_",         Loudness = -23, Again = 0.10f, Voices = 2, Priority = 5 },
			new() { Prefix = "rune_epic",     Loudness = -21, Again = 0.10f, Voices = 1, Priority = 6, Duck = 3, DuckFor = 1.0f },
			new() { Prefix = "rune_legendary", Loudness = -18, Again = 0.10f, Voices = 1, Priority = 7, Duck = 7, DuckFor = 2.0f },

			new() { Prefix = "tap",           Loudness = -30, Again = 0.04f, Voices = 2, Pitch = 0.02f, Priority = 3 },
			new() { Prefix = "toggle",        Loudness = -30, Again = 0.04f, Voices = 1, Priority = 3 },
			new() { Prefix = "open",          Loudness = -30, Again = 0.08f, Voices = 1, Priority = 3 },
			new() { Prefix = "close",         Loudness = -30, Again = 0.08f, Voices = 1, Priority = 3 },
			new() { Prefix = "error",         Loudness = -26, Again = 0.20f, Voices = 1, Priority = 4 },
		};

		/// <summary>For a sound someone adds without a row.</summary>
		static readonly SfxRule other = new() { Prefix = "", Loudness = -26, Again = 0.1f, Voices = 2, Priority = 3 };

		static readonly Dictionary<string, SfxRule> found = new();

		public static IReadOnlyList<SfxRule> All => rows;

		public static SfxRule For(string name)
		{
			if (found.TryGetValue(name, out SfxRule rule)) return rule;
			rule = other;
			foreach (SfxRule row in rows)
			{
				if (row.Prefix.Length > rule.Prefix.Length && name.StartsWith(row.Prefix, System.StringComparison.Ordinal)) rule = row;
			}
			return found[name] = rule;
		}
	}
}
