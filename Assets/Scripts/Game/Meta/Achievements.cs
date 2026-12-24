using System;
using System.Collections.Generic;
using System.Linq;

namespace GemTD
{
	/// <summary>Reads the Tally against AchievementTable. The only thing to remember is which ones were collected.</summary>
	public class Achievements : IAchievements, ISaveable
	{
		readonly Tally tally;
		readonly List<Goal> all = new();
		/// <summary>The ones still open, by the number they wait for.</summary>
		readonly Dictionary<string, List<Goal>> open = new();
		/// <summary>Collected, unknown ids from a newer version included.</summary>
		readonly HashSet<string> claimed = new();
		readonly Dictionary<string, string> keys = new();
		bool dirty;

		public IReadOnlyList<Goal> All => all;
		public int Unclaimed { get; private set; }
		public event Action Changed;

		public Achievements(Tally tally)
		{
			this.tally = tally;
			foreach (AchievementDef def in AchievementTable.All)
			{
				Goal goal = new() { Id = def.Id, Title = def.Title, Description = def.Text, Icon = def.Icon, Target = def.Target };
				if (def.Prisms > 0) goal.Rewards.Add(Rewards.Prisms(def.Prisms));
				if (def.GemTier > 0) goal.Rewards.Add(Rewards.RandomGem(def.GemTier));
				all.Add(goal);
				keys[def.Id] = def.Key;
			}
			Reopen();
			tally.Changed += Count;
		}

		/// <summary>Everything from scratch, quietly: what was done before a save isn't news after it.</summary>
		void Reopen()
		{
			open.Clear();
			Unclaimed = 0;
			foreach (Goal goal in all)
			{
				string key = keys[goal.Id];
				goal.Claimed = claimed.Contains(goal.Id);
				goal.Progress = goal.Claimed ? goal.Target : Math.Min(goal.Target, tally[key]);
				if (goal.IsDone)
				{
					if (!goal.Claimed) Unclaimed++;
					continue;
				}
				if (!open.TryGetValue(key, out List<Goal> list)) open[key] = list = new List<Goal>();
				list.Add(goal);
			}
			dirty = true;
		}

		void Count(string key)
		{
			if (key == null) { Reopen(); return; }
			if (!open.TryGetValue(key, out List<Goal> waiting)) return;
			double now = tally[key];
			List<Goal> done = null;
			foreach (Goal goal in waiting)
			{
				goal.Progress = Math.Min(goal.Target, now);
				if (goal.IsDone) (done ??= new List<Goal>()).Add(goal);
			}
			dirty = true;
			if (done == null) return;
			waiting.RemoveAll(done.Contains);
			if (waiting.Count == 0) open.Remove(key);
			Unclaimed += done.Count;
			foreach (Goal goal in done) GameEvents.RaiseGoalDone(goal);
		}

		/// <summary>Passes progress on to the UI, a few times a second at most.</summary>
		public void Tick()
		{
			if (!dirty) return;
			dirty = false;
			Changed?.Invoke();
		}

		public bool Claim(Goal goal)
		{
			if (goal == null || !goal.IsDone || goal.Claimed || !all.Contains(goal)) return false;
			goal.Claimed = true;
			claimed.Add(goal.Id);
			Unclaimed--;
			foreach (Reward reward in goal.Rewards) Rewards.Pay(reward, GrantReason.Achievement, goal.Id);
			tally.Add("goals:achievement");
			GameEvents.RaiseGoalClaimed(goal);
			Changed?.Invoke();
			return true;
		}

		public string SaveKey => "achievements";
		public string Save() => Json.Write(new JsonMap { ["claimed"] = claimed.ToList() });

		public void Load(string json)
		{
			JsonMap map = Json.ReadMap(json);
			claimed.Clear();
			foreach (string id in map.List("claimed").OfType<string>()) claimed.Add(id);
			Reopen();
		}
	}
}
