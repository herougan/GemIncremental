using System;
using System.Collections.Generic;

namespace GemTD
{
	/// <summary>Every gem type, by id. Rows are in GemTable.cs.</summary>
	public static partial class GemLibrary
	{
		static Dictionary<string, GemDef> byId;
		static List<GemDef> all;

		public static IReadOnlyList<GemDef> All { get { Build(); return all; } }

		/// <summary>Throws on an unknown id: that's a typo in a table, or a save from a newer version, and the caller has to decide.</summary>
		public static GemDef Get(string id)
		{
			Build();
			return byId.TryGetValue(id, out GemDef def) ? def : throw new KeyNotFoundException($"No gem '{id}'");
		}

		public static bool TryGet(string id, out GemDef def)
		{
			Build();
			return byId.TryGetValue(id ?? "", out def);
		}

		static void Build()
		{
			if (all != null) return;
			all = new List<GemDef>(Table());
			byId = new Dictionary<string, GemDef>();
			foreach (GemDef def in all) byId.Add(def.Id, def);
		}

		static partial void AddRows(List<GemDef> rows);

		static IEnumerable<GemDef> Table()
		{
			List<GemDef> rows = new();
			AddRows(rows);
			return rows;
		}
	}

	/// <summary>Every enemy type, by id. Rows are in EnemyTable.cs.</summary>
	public static partial class EnemyLibrary
	{
		static Dictionary<string, EnemyDef> byId;
		static List<EnemyDef> all;

		public static IReadOnlyList<EnemyDef> All { get { Build(); return all; } }

		public static EnemyDef Get(string id)
		{
			Build();
			return byId.TryGetValue(id, out EnemyDef def) ? def : throw new KeyNotFoundException($"No enemy '{id}'");
		}

		static void Build()
		{
			if (all != null) return;
			all = new List<EnemyDef>();
			AddRows(all);
			byId = new Dictionary<string, EnemyDef>();
			foreach (EnemyDef def in all) byId.Add(def.Id, def);
		}

		static partial void AddRows(List<EnemyDef> rows);
	}

	/// <summary>The twelve zones, in the order they're played. Rows are in ZoneTable.cs.</summary>
	public static partial class ZoneLibrary
	{
		static List<ZoneDef> all;

		public static IReadOnlyList<ZoneDef> All
		{
			get
			{
				if (all == null)
				{
					all = new List<ZoneDef>();
					AddRows(all);
				}
				return all;
			}
		}

		public static ZoneDef ForRound(int globalRound) => All[globalRound / Balance.RoundsPerZone % All.Count];

		static partial void AddRows(List<ZoneDef> rows);
	}
}
