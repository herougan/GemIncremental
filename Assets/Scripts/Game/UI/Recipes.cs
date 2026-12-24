using System.Collections.Generic;
using System.Linq;

namespace GemTD.UI
{
	/// <summary>What the recipes say about the gems the player has: near misses, and where to get a missing piece. Reads only; IFusion decides what can really be made.</summary>
	public static class Recipes
	{
		public class NearMiss { public GemDef Result, Missing; }

		static Dictionary<string, int> Owned()
		{
			Dictionary<string, int> owned = new();
			if (Game.Inventory == null) return owned;
			foreach (GemInstance gem in Game.Inventory.All) if (!gem.Locked) owned[gem.DefId] = owned.TryGetValue(gem.DefId, out int n) ? n + 1 : 1;
			return owned;
		}

		/// <summary>The ingredients not covered by what's owned, duplicates counted.</summary>
		static List<string> Lacking(GemDef def, Dictionary<string, int> owned)
		{
			List<string> lacking = new();
			foreach (IGrouping<string, string> need in def.Recipe.GroupBy(id => id))
			{
				int have = owned.TryGetValue(need.Key, out int n) ? n : 0;
				for (int i = have; i < need.Count(); i++) lacking.Add(need.Key);
			}
			return lacking;
		}

		/// <summary>One gem away, kinds never found first, then the strongest.</summary>
		public static List<NearMiss> OneAway()
		{
			Dictionary<string, int> owned = Owned();
			List<NearMiss> found = new();
			foreach (GemDef def in GemLibrary.All)
			{
				if (def.Recipe.Length < 2) continue;
				List<string> lacking = Lacking(def, owned);
				if (lacking.Count == 1 && GemLibrary.TryGet(lacking[0], out GemDef missing)) found.Add(new NearMiss { Result = def, Missing = missing });
			}
			return found.OrderBy(m => Game.Inventory != null && Game.Inventory.HasDiscovered(m.Result.Id)).ThenByDescending(m => m.Result.Tier).ThenBy(m => m.Result.Name).ToList();
		}

		/// <summary>The best gem that one more of this kind would let the player make, or null.</summary>
		public static GemDef CompletedBy(string id) => OneAway().Where(m => m.Missing.Id == id).OrderByDescending(m => m.Result.Tier).FirstOrDefault()?.Result;

		public static string WhereFrom(GemDef def)
		{
			if (def.Recipe.Length > 0)
			{
				List<string> parts = def.Recipe.GroupBy(id => id).Select(g => (g.Count() > 1 ? g.Count() + " " : "") + (GemLibrary.TryGet(g.Key, out GemDef part) ? part.Name : g.Key)).ToList();
				string last = parts[parts.Count - 1];
				parts.RemoveAt(parts.Count - 1);
				return "Fuse it from " + (parts.Count == 0 ? last : string.Join(", ", parts) + " and " + last);
			}
			if (def.Source == GemSource.Trophy) return "The trophy for clearing " + (ZoneLibrary.All.FirstOrDefault(z => z.Id == def.TrophyZone)?.Name ?? "its zone");
			return "From the daily gem, stage picks and goals";
		}
	}
}
