using System.Collections.Generic;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Named multipliers on one thing (speed, damage taken), each lasting until it's cleared or runs out.
	/// The same name replaces itself rather than stacking, which is what keeps five shamans from being
	/// five times one shaman. Total is worked out on change, so reading it every tick is free.
	/// </summary>
	public sealed class Factors
	{
		struct Entry
		{
			public string Name;
			public float Value;
			/// <summary>Infinite when it's only ever cleared by hand.</summary>
			public float Left;
		}

		readonly List<Entry> entries = new();
		readonly float most;

		public float Total { get; private set; } = 1f;

		public Factors(float most = float.MaxValue) => this.most = most;

		public void Set(string name, float value, float seconds = float.PositiveInfinity)
		{
			Entry entry = new Entry { Name = name, Value = value, Left = seconds };
			int at = IndexOf(name);
			if (at < 0) entries.Add(entry);
			else entries[at] = entry;
			Recount();
		}

		public void Clear(string name)
		{
			int at = IndexOf(name);
			if (at < 0) return;
			entries.RemoveAt(at);
			Recount();
		}

		public bool Has(string name) => IndexOf(name) >= 0;

		public void Tick(float dt)
		{
			bool changed = false;
			for (int i = entries.Count - 1; i >= 0; i--)
			{
				Entry entry = entries[i];
				entry.Left -= dt;
				if (entry.Left > 0f) { entries[i] = entry; continue; }
				entries.RemoveAt(i);
				changed = true;
			}
			if (changed) Recount();
		}

		int IndexOf(string name)
		{
			for (int i = 0; i < entries.Count; i++) if (entries[i].Name == name) return i;
			return -1;
		}

		void Recount()
		{
			float total = 1f;
			for (int i = 0; i < entries.Count; i++) total *= entries[i].Value;
			Total = Mathf.Min(total, most);
		}
	}
}
