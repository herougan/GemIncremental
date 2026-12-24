using System;
using System.Collections.Generic;

namespace GemTD
{
	/// <summary>
	/// The days (or weeks) something was handed out for: each one once, never an earlier one than the last.
	/// After a false future, what was taken there is owed: it uses up the next days instead.
	/// </summary>
	public class DayLedger
	{
		const int Keep = 500;
		readonly List<int> taken = new(); // Ascending.

		public int Last => taken.Count == 0 ? int.MinValue : taken[^1];
		public bool IsFree(int day) => day > Last;

		public void Take(int day)
		{
			taken.Add(day);
			if (taken.Count > Keep) taken.RemoveAt(0);
		}

		public void Rewind(int day)
		{
			int owed = taken.RemoveAll(d => d > day);
			int next = Math.Max(Last, day - 1);
			for (; owed > 0; owed--) taken.Add(++next);
		}

		public List<int> Save() => new(taken);

		public void Load(List<object> days)
		{
			taken.Clear();
			foreach (object day in days) if (day is double d) taken.Add((int)d);
			taken.Sort();
		}
	}

	/// <summary>
	/// The date as the game sees it: the device's clock, but never running backwards. Daily gems, quest
	/// resets and offline earnings all read this one, so there's one set of rules about odd clocks:
	///
	///  - Clock turned back: the game's time stands still until the real one catches up. Nothing extra to win.
	///  - Clock turned forward: the future arrives early, and that's all. Whatever was taken there is used up
	///    when the real day comes.
	///  - Clock wrong by a lot, then put right (a flat battery that woke up in 2099): the leap is taken back
	///    instead of freezing the player out until 2099, and Rewound tells each system to count what it gave
	///    away in the false future against the days to come.
	///
	/// Days begin at the player's own midnight. Crossing time zones or a daylight saving change makes one day
	/// longer or shorter; it can't make one happen twice.
	/// </summary>
	public class GameCalendar : ISaveable
	{
		static readonly DateTime Epoch = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		/// <summary>A jump longer than this is either a holiday or a wrong clock, and only time will tell which.</summary>
		static readonly TimeSpan Leap = TimeSpan.FromDays(3);
		/// <summary>Playing on for this long after a jump shows it was a holiday...</summary>
		static readonly TimeSpan Settled = TimeSpan.FromDays(2);
		/// <summary>...unless it was longer than anyone's holiday.</summary>
		static readonly TimeSpan Absurd = TimeSpan.FromDays(400);
		/// <summary>Nobody has played before this, so a first launch far past it is a wrong clock too.</summary>
		static readonly DateTime Release = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

		DateTime latest;
		DateTime? beforeLeap;
		DateTime landed;
		int latestDay = int.MinValue;

		/// <summary>The clock turned out to have been wrong; the argument is the time it really is.</summary>
		public event Action<DateTime> Rewound;
		public event Action<int> DayStarted;

		/// <summary>The latest believable time.</summary>
		public DateTime Now { get { Observe(); return latest; } }
		/// <summary>Whole days since 1970 at the player's midnight.</summary>
		public int Day { get { Observe(); return latestDay; } }
		/// <summary>Weeks run Monday to Sunday.</summary>
		public int Week => WeekOf(Day);
		public static int WeekOf(int day) => FloorDiv(day + 3, 7); // 1 Jan 1970 was a Thursday.
		/// <summary>0 on Monday to 6 on Sunday.</summary>
		public int DayOfWeek => Day + 3 - Week * 7;
		/// <summary>1 to 12.</summary>
		public int Month => Epoch.AddDays(Day).Month;
		/// <summary>Months since year 0, to tell one January from the next.</summary>
		public int MonthNumber => Epoch.AddDays(Day).Year * 12 + Month;

		static int FloorDiv(int a, int b) => (int)Math.Floor(a / (double)b);

		static DateTime DeviceNow => DateTime.SpecifyKind(Clock.UtcNow, DateTimeKind.Utc);

		static TimeSpan OffsetAt(DateTime utc)
		{
			try { return Clock.Offset(utc); }
			catch (Exception) { return TimeSpan.Zero; } // Some devices carry a zone the runtime doesn't know.
		}

		public static int DayOf(DateTime utc) => (int)Math.Floor((utc + OffsetAt(utc) - Epoch).TotalDays);
		public static int WeekStart(int week) => week * 7 - 3;

		/// <summary>When a day begins, in UTC, with the offset that will hold then.</summary>
		public static DateTime StartOf(int day)
		{
			DateTime local = Epoch.AddDays(day);
			return local - OffsetAt(local - OffsetAt(local));
		}

		public void Observe()
		{
			DateTime now = DeviceNow;
			if (latestDay == int.MinValue)
			{
				latest = now;
				latestDay = DayOf(now);
				if (now > Release.AddYears(10)) { beforeLeap = Release; landed = now; }
				return;
			}
			if (now < latest)
			{
				if (beforeLeap == null || now < beforeLeap.Value) return; // Turned back: wait for it to catch up.
				beforeLeap = null;
				latest = now;
				latestDay = DayOf(now);
				Rewound?.Invoke(now);
				return;
			}

			if (now - latest > Leap)
			{
				beforeLeap ??= latest;
				landed = now;
			}
			else if (beforeLeap != null && now - landed > Settled && landed - beforeLeap.Value < Absurd) beforeLeap = null;

			latest = now;
			int day = DayOf(now);
			if (day <= latestDay) return; // The same day, or a flight west has put the local date back by one.
			latestDay = day;
			DayStarted?.Invoke(day);
		}

		public string SaveKey => "calendar";

		public string Save()
		{
			JsonMap map = new() { ["latest"] = latest, ["day"] = latestDay };
			if (beforeLeap != null) { map["beforeLeap"] = beforeLeap.Value; map["landed"] = landed; }
			return Json.Write(map);
		}

		public void Load(string json)
		{
			JsonMap map = Json.ReadMap(json);
			beforeLeap = null;
			latestDay = int.MinValue;
			latest = map.Time("latest");
			if (latest == default) return;
			latestDay = map.Int("day", DayOf(latest));
			DateTime before = map.Time("beforeLeap");
			if (before == default) return;
			beforeLeap = before;
			landed = map.Time("landed", latest);
		}
	}
}
