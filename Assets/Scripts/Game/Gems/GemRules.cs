using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>Rules about gems that aren't numbers.</summary>
	public static class GemRules
	{
		/// <summary>Heat, cold, lightning, light and shadow are magic; everything you could pick up and throw is physical. Magic resistance stops the one, armour the other.</summary>
		public static bool IsMagic(ElementType element) =>
			element == ElementType.Fire || element == ElementType.Ice || element == ElementType.Electric || element == ElementType.Light || element == ElementType.Dark;
	}
}
