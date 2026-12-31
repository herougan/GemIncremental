using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>Something about one fight that's known before going in. Most make it harder and pay for it; the weathers only favour some gems over others.</summary>
	public class OmenDef
	{
		public string Id, Name, Icon;
		/// <summary>What it does, and what it's worth. The second is empty for the weathers.</summary>
		public string Text, Pays = "";
		public double Health = 1, Gold = 1, Speed = 1, LeakHurt = 1;
		/// <summary>Share of its health everyone comes in shielded for.</summary>
		public double Shield;
		public int Waves;
		/// <summary>While the fight lasts.</summary>
		public RelicEffect[] Effects = System.Array.Empty<RelicEffect>();
		public double Dust;
		public int Picks, Echoes;
		public bool Flask;
	}

	/// <summary>The omens. Which rooms have one is part of the route, so it can be planned for. Ids are fixed: saves don't hold them, but words are learned by them.</summary>
	public static class OmenLibrary
	{
		static RelicEffect Of(ElementType element, double attack) => new() { Stat = StatType.Attack, Value = attack, Per = gem => Share.IsOf(gem.Def, element) ? 1 : 0 };
		static OmenDef Weather(string id, string name, string icon, ElementType good, ElementType bad) => new()
		{
			Id = id, Name = name, Icon = icon, Text = $"{good} gems have 40% more attack, {bad} gems 40% less.", Effects = new[] { Of(good, 0.40), Of(bad, -0.40) },
		};

		static readonly OmenDef[] all =
		{
			Weather("heatwave", "Heatwave", "element_fire", ElementType.Fire, ElementType.Ice),
			Weather("cold_snap", "Frosty Morning", "element_ice", ElementType.Ice, ElementType.Nature),
			Weather("green_rain", "Green Rain", "element_nature", ElementType.Nature, ElementType.Electric),
			Weather("static_air", "Static Air", "element_electric", ElementType.Electric, ElementType.Dark),
			Weather("eclipse", "Long Shadows", "element_dark", ElementType.Dark, ElementType.Fire),
			new() { Id = "tailwind", Name = "Tailwind", Icon = "speed", Speed = 1.25, Dust = 7, Text = "Enemies run a quarter faster.", Pays = "7 more dust" },
			new() { Id = "thick_hides", Name = "Thick Hides", Icon = "shield", Health = 1.3, Gold = 2, Text = "Enemies have 30% more health.", Pays = "Twice the gold" },
			new() { Id = "fog", Name = "Fog", Icon = "status_blind", Picks = 1, Effects = new[] { new RelicEffect { Stat = StatType.Range, Value = -0.15 } }, Text = "Gems reach 15% less far.", Pays = "A second gem to pick" },
			new() { Id = "thin_ice", Name = "Thin Ice", Icon = "core", LeakHurt = 2, Flask = true, Text = "Whoever gets through hurts the Core twice as much.", Pays = "A flask" },
			new() { Id = "long_night", Name = "Long Night", Icon = "clock", Waves = 1, Picks = 1, Text = "One more wave comes.", Pays = "A second gem to pick" },
			new() { Id = "bubble_wrap", Name = "Bubble Wrap", Icon = "perfection", Shield = 0.25, Dust = 8, Text = "Everyone comes in with a shield worth a quarter of their health.", Pays = "8 more dust" },
			new() { Id = "hungry_ghosts", Name = "Hungry Ghosts", Icon = "skull", Gold = 0.25, Echoes = 4, Text = "Enemies drop hardly any gold.", Pays = "4 echoes" },
		};

		public static IReadOnlyList<OmenDef> All => all;
		public static OmenDef Get(string id) => all.FirstOrDefault(o => o.Id == id);
	}

	/// <summary>Something to manage during a fight, for a little more. Failing one costs nothing.</summary>
	public class DareDef
	{
		public string Id, Name, Text;
		public double Dust;
		public System.Func<FightNotes, bool> Holds;
		/// <summary>Whether it can be dared at this act, from 0.</summary>
		public int LastAct = 99;
	}

	/// <summary>What a dare may ask about, noted while the fight goes on.</summary>
	public class FightNotes
	{
		public bool Leaked, Levelled, Flask;
		public double Seconds;
		public int Waves, MostGems, MostRocks, MostElements, HighestTier, MostBeside, Slots;
	}

	public static class DareLibrary
	{
		public static readonly DareDef[] All =
		{
			new() { Id = "flawless", Name = "Not One", Text = "Let nobody through.", Dust = 6, Holds = f => !f.Leaked },
			new() { Id = "swift", Name = "Quick About It", Text = "Win within 14 seconds a wave.", Dust = 6, Holds = f => f.Seconds <= f.Waves * 14 },
			new() { Id = "spare", Name = "One Left Out", Text = "Keep one gem slot empty all through.", Dust = 7, Holds = f => f.MostGems < f.Slots },
			new() { Id = "bare", Name = "Bare Floor", Text = "No rocks on the path.", Dust = 7, Holds = f => f.MostRocks == 0 },
			new() { Id = "two_colours", Name = "Two Colours", Text = "Never more than two elements on the field.", Dust = 8, Holds = f => f.MostElements <= 2 },
			new() { Id = "elbow_room", Name = "Elbow Room", Text = "No gem beside another.", Dust = 6, Holds = f => f.MostBeside == 0 },
			new() { Id = "simple_tools", Name = "Simple Tools", Text = "Nothing above tier 2 on the field.", Dust = 8, LastAct = 1, Holds = f => f.HighestTier <= 2 },
			new() { Id = "hands_off", Name = "Hands Off", Text = "Level nothing while they come.", Dust = 5, Holds = f => !f.Levelled },
		};

		public static DareDef Get(string id) => All.FirstOrDefault(d => d.Id == id);
	}
}
