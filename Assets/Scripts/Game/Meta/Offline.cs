using System;
using System.Collections.Generic;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// What the best farm brought in while nobody was looking. It never asks whether the app was closed,
	/// suspended or asleep: any stretch in which the game didn't tick is time away.
	/// </summary>
	public class Offline : IOffline, ISaveable
	{
		readonly GameCalendar calendar;
		readonly Tally tally;
		DateTime lastSeen;
		/// <summary>Time already paid for in a future that turned out to be false. Real time away works it off first.</summary>
		TimeSpan debt;
		/// <summary>When the last few stretches ended, and how much of each was paid or went to the debt, in case they never really happened.</summary>
		readonly List<(DateTime End, TimeSpan Used)> recent = new();

		public OfflineReport Pending { get; private set; }

		/// <summary>The best gold per minute the player has kept up for a while: what time away earns by.</summary>
		public ddouble Rate { get; private set; }

		// GoldPerMinute can spike as a boss dies. Only the lowest reading of a whole minute counts as kept up.
		ddouble windowLow;
		DateTime windowStart;

		public Offline(GameCalendar calendar, Tally tally)
		{
			this.calendar = calendar;
			this.tally = tally;
			calendar.Rewound += now =>
			{
				foreach ((DateTime end, TimeSpan used) in recent) if (end > now) debt += used;
				recent.RemoveAll(r => r.End > now);
				lastSeen = now;
			};
		}

		/// <summary>Of the farm rate, as a fraction.</summary>
		public static double Efficiency => Math.Min(Balance.OfflineMaxEfficiency, Balance.OfflineEfficiency + Game.NodeValue(ForgeId.Treasury, "offline_rate"));

		public static TimeSpan Cap => TimeSpan.FromHours(Balance.OfflineCapHours + Game.NodeValue(ForgeId.Treasury, "offline_cap"));

		/// <summary>Call often while the game runs, and once when it comes back.</summary>
		public void Tick()
		{
			DateTime now = calendar.Now;
			if (lastSeen == default) lastSeen = now;
			TimeSpan away = now - lastSeen;
			lastSeen = now;
			if (away >= TimeSpan.FromMinutes(Balance.OfflineMinMinutes)) Credit(now, away);
			else Measure(now);
		}

		void Credit(DateTime now, TimeSpan away)
		{
			TimeSpan worked = away < debt ? away : debt;
			debt -= worked;

			OfflineReport report = Pending ?? new OfflineReport();
			TimeSpan room = Cap - report.Counted;
			TimeSpan counted = away - worked < room ? away - worked : room;
			if (counted < TimeSpan.Zero) counted = TimeSpan.Zero;
			windowStart = default;
			recent.Add((now, worked + counted));
			if (recent.Count > 20) recent.RemoveAt(0);

			ddouble rate = Game.Run != null ? ddouble.Max(Rate, Game.Run.GoldPerMinute) : Rate;
			ddouble minutes = counted.TotalMinutes * Efficiency;
			ddouble gold = rate * minutes;
			if (!gold.IsFinite || gold <= 0) return; // The cap is full, or nothing has ever been farmed.

			report.Away += away;
			report.Counted += counted;
			report.Gold += gold;
			report.Minutes += counted.TotalMinutes * Efficiency;
			report.Dust += Balance.DustPerRound(Rewards.BestRound) * (ddouble)(Balance.OfflineDustShare / Balance.RoundMinutes) * minutes;
			Pending = report;
		}

		void Measure(DateTime now)
		{
			if (Game.Run == null) return;
			ddouble current = Game.Run.GoldPerMinute;
			if (windowStart == default || now < windowStart)
			{
				windowStart = now;
				windowLow = current;
				return;
			}
			windowLow = ddouble.Min(windowLow, current);
			if (now - windowStart < TimeSpan.FromMinutes(1)) return;
			if (windowLow.IsFinite) Rate = ddouble.Max(Rate, windowLow);
			windowStart = default;
		}

		public void Collect()
		{
			OfflineReport report = Pending;
			if (report == null) return;
			Pending = null;
			Game.Wallet.Add(CurrencyKind.Gold, report.Gold);
			Game.Wallet.Add(CurrencyKind.Dust, report.Dust);
			Game.Works?.Away(report.Minutes, report.Counted.TotalMinutes);
			tally.Add("offline");
			(Game.Save as SaveSystem)?.Request();
		}

		public string SaveKey => "offline";

		public string Save()
		{
			JsonMap map = new() { ["lastSeen"] = lastSeen, ["rate"] = Rate, ["debt"] = debt.TotalMinutes };
			List<object> credits = new();
			foreach ((DateTime end, TimeSpan used) in recent) credits.Add(new JsonMap { ["end"] = end, ["used"] = used.TotalMinutes });
			map["recent"] = credits;
			if (Pending != null)
			{
				map["pending"] = new JsonMap
				{
					["away"] = Pending.Away.TotalMinutes, ["counted"] = Pending.Counted.TotalMinutes, ["gold"] = Pending.Gold, ["dust"] = Pending.Dust, ["minutes"] = Pending.Minutes,
				};
			}
			return Json.Write(map);
		}

		public void Load(string json)
		{
			JsonMap map = Json.ReadMap(json);
			lastSeen = map.Time("lastSeen");
			Rate = map.Big("rate");
			debt = Minutes(map, "debt");
			recent.Clear();
			foreach (object item in map.List("recent")) if (item is JsonMap credit) recent.Add((credit.Time("end"), Minutes(credit, "used")));
			windowStart = default;
			Pending = null;
			if (!map.ContainsKey("pending")) return;
			JsonMap pending = map.Map("pending");
			Pending = new OfflineReport { Away = Minutes(pending, "away"), Counted = Minutes(pending, "counted"), Gold = pending.Big("gold"), Dust = pending.Big("dust"), Minutes = pending.Number("minutes") };
		}

		static TimeSpan Minutes(JsonMap map, string key) => TimeSpan.FromMinutes(Math.Max(0, Math.Min(1e7, map.Number(key))));
	}
}
