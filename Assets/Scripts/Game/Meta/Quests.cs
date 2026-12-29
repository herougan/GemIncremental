using System;
using System.Collections.Generic;
using System.Linq;
using Util.Debug;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// The Journey, three daily quests and three weekly ones. The rows are in JourneyTable and QuestTable;
	/// this picks, counts, pays and remembers. Counting is reading the Tally: a quest notes where its number
	/// stood when it was picked, and its progress is what has been added since.
	/// </summary>
	public class Quests : IQuests, ISaveable
	{
		class Slot
		{
			public Goal Goal;
			public string Key;
			public double From;
		}

		readonly GameCalendar calendar;
		readonly Tally tally;
		readonly DayLedger days = new(), weeks = new();
		readonly List<Slot> daily = new(), weekly = new();
		List<Goal> dailyGoals = new(), weeklyGoals = new();
		readonly HashSet<string> walked = new();
		JourneyStep step;
		bool dirty;

		public IReadOnlyList<Goal> Daily => dailyGoals;
		public IReadOnlyList<Goal> Weekly => weeklyGoals;
		/// <summary>Null once the whole Journey is done.</summary>
		public Goal Journey { get; private set; }
		public DateTime DailyResetUtc => GameCalendar.StartOf(Math.Max(calendar.Day, days.Last) + 1);
		public DateTime WeeklyResetUtc => GameCalendar.StartOf(GameCalendar.WeekStart(Math.Max(calendar.Week, weeks.Last) + 1));
		public event Action Changed;

		public Quests(GameCalendar calendar, Tally tally)
		{
			this.calendar = calendar;
			this.tally = tally;
			tally.Changed += Count;
			calendar.Rewound += now =>
			{
				days.Rewind(GameCalendar.DayOf(now));
				weeks.Rewind(GameCalendar.WeekOf(GameCalendar.DayOf(now)));
			};
		}

		/// <summary>Swaps in new quests when the day or week turns, and passes on progress. Everything else in the game has to be loaded first: what fits depends on it.</summary>
		public void Tick()
		{
			int day = calendar.Day, week = calendar.Week;
			// Everything owed is paid before anything new is picked: a week's gem must not be the one today's quest asks for.
			if (days.IsFree(day)) PayFinished(daily);
			if (weeks.IsFree(week)) PayFinished(weekly);
			if (days.IsFree(day))
			{
				tally.Add("days");
				Pick(daily, QuestTable.Daily, $"day {day}", 1, kind => QuestTable.DailyRewards(kind, day), day);
				dailyGoals = daily.ConvertAll(s => s.Goal);
				days.Take(day);
				dirty = true;
			}
			if (weeks.IsFree(week))
			{
				int left = 7 - calendar.DayOfWeek;
				// Whoever starts on a Saturday gets a weekend's worth, not a week's.
				Pick(weekly, QuestTable.Weekly, $"week {week}", Math.Max(0.3, left / 7.0), QuestTable.WeeklyRewards, left);
				weeklyGoals = weekly.ConvertAll(s => s.Goal);
				weeks.Take(week);
				dirty = true;
			}
			if (Journey == null || !step.Possible() || (step.Waits && !Journey.IsDone)) NextStep();

			if (!dirty) return;
			dirty = false;
			Changed?.Invoke();
		}

		#region Picking

		void Pick(List<Slot> slots, QuestDef[] pool, string seed, double size, Func<QuestKind, List<Reward>> rewards, int daysLeft)
		{
			HashSet<string> last = new(slots.Select(s => s.Goal.Id));
			slots.Clear();
			QuestTable.Tally = tally;
			QuestTable.DaysLeft = pool == QuestTable.Daily ? 1 : daysLeft;
			Random random = Seed.Random($"{seed} {walked.Count}");
			foreach (QuestKind kind in new[] { QuestKind.Fight, QuestKind.Build, QuestKind.Wild })
			{
				List<QuestDef> fits = pool.Where(q => q.Kind == kind && Fits(q)).ToList();
				List<QuestDef> fresh = fits.Where(q => !last.Contains(q.Id)).ToList();
				// Early on there may be nothing yet to build with: then it's something else to do, never something that can't be done.
				QuestDef def = random.Pick(fresh.Count > 0 ? fresh : fits)
					?? random.Pick(pool.Where(q => q.Kind != QuestKind.Build && Fits(q) && slots.All(s => s.Goal.Id != q.Id && s.Key != KeyOf(q))).ToList());
				if (def != null) slots.Add(Make(def, size, rewards(kind)));
			}
		}

		static bool Fits(QuestDef def)
		{
			try { return def.Can(); }
			catch (Exception e)
			{
				LogManager.Instance.LogWarning($"Quest {def.Id} can't tell whether it fits: {e.Message}");
				return false;
			}
		}

		static string KeyOf(QuestDef def) => string.Format(def.Key, Game.Run?.Zone?.Id);

		Slot Make(QuestDef def, double size, List<Reward> rewards)
		{
			double target = def.Count > 0 ? Math.Ceiling(def.Count * size)
				: def.GoldMinutes > 0 ? Round((double)(Rewards.GoldPerMinute * (ddouble)(def.GoldMinutes * size)))
				: Round(tally.PerRound(def.PaceKey, def.Typical) * def.Rounds * size);
			string key = KeyOf(def);
			return new Slot
			{
				Key = key,
				From = tally[key],
				Goal = new Goal
				{
					Id = def.Id, Title = def.Title, Icon = def.Icon, Target = target, Rewards = rewards,
					Description = string.Format(def.Text, ((ddouble)target).PrettyPrint(), Game.Run?.Zone?.Name),
				},
			};
		}

		/// <summary>To two figures: 240 enemies, not 237.</summary>
		static double Round(double n)
		{
			if (n <= 10) return Math.Max(1, Math.Ceiling(n));
			double unit = Math.Pow(10, Math.Floor(Math.Log10(n)) - 1);
			return Math.Round(n / unit) * unit;
		}

		#endregion Picking

		#region Counting and paying

		void Count(string key)
		{
			CountIn(daily, key);
			CountIn(weekly, key);
			if (Journey == null || Journey.Claimed || (key != null && key != step.Key)) return;
			Move(Journey, tally[step.Key]);
		}

		void CountIn(List<Slot> slots, string key)
		{
			for (int i = 0; i < slots.Count; i++)
			{
				if (slots[i].Key == key) Move(slots[i].Goal, tally[key] - slots[i].From);
			}
		}

		void Move(Goal goal, double progress)
		{
			if (goal.IsDone) return;
			goal.Progress = Math.Min(goal.Target, Math.Max(goal.Progress, progress));
			dirty = true; // The next Tick tells the UI: hits alone would do it a hundred times a second.
			if (goal.IsDone) GameEvents.RaiseGoalDone(goal);
		}

		public bool Claim(Goal goal)
		{
			if (goal == null || !goal.IsDone || goal.Claimed) return false;
			bool isJourney = goal == Journey;
			if (!isJourney && !dailyGoals.Contains(goal) && !weeklyGoals.Contains(goal)) return false;

			goal.Claimed = true;
			if (isJourney) walked.Add(goal.Id);
			for (int i = 0; i < goal.Rewards.Count; i++) Rewards.Pay(goal.Rewards[i], GrantReason.Quest, $"{goal.Id} {i} {tally["days"]}");
			tally.Add(isJourney ? "goals:journey" : weeklyGoals.Contains(goal) ? "goals:week" : "goals:day");
			GameEvents.RaiseGoalClaimed(goal);
			if (isJourney) NextStep();
			Changed?.Invoke();
			return true;
		}

		/// <summary>Done but forgotten at midnight still counts.</summary>
		void PayFinished(List<Slot> slots)
		{
			foreach (Slot slot in slots.ToArray()) Claim(slot.Goal);
		}

		void NextStep()
		{
			JourneyStep next = JourneyTable.Steps.FirstOrDefault(s => !walked.Contains(s.Id) && s.Possible());
			if (next != null && next == step && Journey != null) return;
			step = next;
			Journey = null;
			dirty = true;
			if (step == null) return;
			Journey = new Goal { Id = step.Id, Title = step.Title, Description = step.Text, Icon = step.Icon, Target = step.Target, Rewards = step.Rewards() };
			Move(Journey, tally[step.Key]);
		}

		#endregion Counting and paying

		#region Save

		public string SaveKey => "quests";

		public string Save() => Json.Write(new JsonMap
		{
			["days"] = days.Save(), ["weeks"] = weeks.Save(), ["daily"] = daily.ConvertAll(Save), ["weekly"] = weekly.ConvertAll(Save), ["journey"] = walked.ToList(),
		});

		// Whole, words and all: a quest in progress survives its row being changed or dropped by an update.
		static JsonMap Save(Slot slot) => new()
		{
			["id"] = slot.Goal.Id, ["title"] = slot.Goal.Title, ["text"] = slot.Goal.Description, ["icon"] = slot.Goal.Icon, ["key"] = slot.Key, ["from"] = slot.From,
			["target"] = slot.Goal.Target, ["progress"] = slot.Goal.Progress, ["claimed"] = slot.Goal.Claimed, ["rewards"] = slot.Goal.Rewards.ConvertAll(Rewards.Save),
		};

		static List<Slot> Load(List<object> saved)
		{
			List<Slot> slots = new();
			foreach (JsonMap map in saved.OfType<JsonMap>())
			{
				slots.Add(new Slot
				{
					Key = map.Text("key", ""), From = map.Number("from"),
					Goal = new Goal
					{
						Id = map.Text("id", ""), Title = map.Text("title"), Description = map.Text("text"), Icon = map.Text("icon"),
						Target = map.Number("target", 1), Progress = map.Number("progress"), Claimed = map.Flag("claimed"),
						Rewards = map.List("rewards").OfType<JsonMap>().Select(Rewards.Load).ToList(),
					},
				});
			}
			return slots;
		}

		public void Load(string json)
		{
			JsonMap map = Json.ReadMap(json);
			days.Load(map.List("days"));
			weeks.Load(map.List("weeks"));
			daily.Clear();
			daily.AddRange(Load(map.List("daily")));
			weekly.Clear();
			weekly.AddRange(Load(map.List("weekly")));
			dailyGoals = daily.ConvertAll(s => s.Goal);
			weeklyGoals = weekly.ConvertAll(s => s.Goal);
			walked.Clear();
			foreach (string id in map.List("journey").OfType<string>()) walked.Add(id);
			step = null;
			Journey = null; // Chosen by the first Tick, once the rest of the game is there to ask.
			dirty = true;
		}

		#endregion Save
	}
}
