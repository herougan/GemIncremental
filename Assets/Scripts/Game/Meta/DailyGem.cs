using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>One gem a day. What comes with it, and when the special ones fall, is in DailyTable.</summary>
	public class DailyGem : IDailyGem, ISaveable
	{
		readonly GameCalendar calendar;
		readonly Tally tally;
		readonly DayLedger days = new();
		int streak, claims, birthstoneMonth;

		public event Action Changed;

		public DailyGem(GameCalendar calendar, Tally tally)
		{
			this.calendar = calendar;
			this.tally = tally;
			calendar.DayStarted += _ => Changed?.Invoke();
			calendar.Rewound += now =>
			{
				days.Rewind(GameCalendar.DayOf(now));
				Changed?.Invoke();
			};
		}

		public bool IsReady => days.IsFree(calendar.Day) && GemLibrary.All.Count > 0;

		public TimeSpan TimeLeft
		{
			get
			{
				if (IsReady) return TimeSpan.Zero;
				TimeSpan left = GameCalendar.StartOf(Math.Max(calendar.Day, days.Last) + 1) - calendar.Now;
				return left > TimeSpan.Zero ? left : TimeSpan.Zero;
			}
		}

		/// <summary>
		/// Days claimed, less one for each day missed, but never back past the last whole week. A weekend off
		/// costs two steps; a month off costs the same as six days.
		/// </summary>
		public int Streak
		{
			get
			{
				if (claims == 0) return 0;
				int missed = Math.Max(0, calendar.Day - days.Last - 1);
				return Math.Max(streak / 7 * 7, streak - missed);
			}
		}

		/// <summary>The element this week leans towards.</summary>
		public ElementType Theme => DailyTable.ElementOf(calendar.Week);

		public IReadOnlyList<Reward> Calendar
		{
			get
			{
				bool ready = IsReady;
				int first = ready ? Streak + 1 : Math.Max(1, Streak);
				List<Reward> week = new();
				for (int i = 0; i < 7; i++) week.Add(Describe(first + i, i == 0 && ready && IsBirthstoneDay));
				return week;
			}
		}

		bool IsBirthstoneDay => calendar.MonthNumber != birthstoneMonth;

		Reward Describe(int streakDay, bool birthstone)
		{
			DailyTable.Step step = DailyTable.ForStreak(streakDay);
			Reward extra = Extra(step);
			int tier = Balance.GiftTier(Rewards.BestRound) + step.Above;
			extra.RandomGemTier = Math.Min(Balance.MaxTier, tier);
			string gem = $"A gem, up to tier {extra.RandomGemTier}";
			if (birthstone && Birthstone() is GemDef stone)
			{
				extra.GemId = stone.Id;
				gem = $"{stone.Name}, this month's birthstone";
			}
			extra.Text = (step.Name != null ? $"{step.Name}: " : "") + $"{gem} + {extra.Text}";
			return extra;
		}

		static Reward Extra(DailyTable.Step step) =>
			step.Prisms > 0 ? Rewards.Prisms(step.Prisms) : step.DustRounds > 0 ? Rewards.DustRounds(step.DustRounds) : Rewards.GoldMinutes(step.GoldMinutes);

		public GemInstance Claim()
		{
			if (!IsReady || Game.Inventory == null) return null;
			int today = calendar.Day;
			int next = Streak + 1;
			DailyTable.Step step = DailyTable.ForStreak(next);
			Random random = Seed.Random($"daily {today} {claims}");
			bool birthstone = IsBirthstoneDay;
			GemDef def = (birthstone ? Birthstone() : null) ?? Choose(step, random);
			if (def == null) return null;

			// The day is used up before anything is handed over: a crash in between can't pay twice.
			days.Take(today);
			streak = next;
			claims++;
			birthstoneMonth = calendar.MonthNumber;

			Rewards.Pay(Extra(step), GrantReason.Daily, "");
			if (birthstone) Rewards.Pay(Rewards.Prisms(DailyTable.BirthstonePrisms), GrantReason.Daily, "");
			GemInstance gem = Game.Inventory.Grant(def.Id, GrantReason.Daily, Rewards.GiftLevel(step.Big || birthstone ? Balance.BigGiftLevelShare : Balance.GiftLevelShare));
			tally.Add("daily");
			tally.Best("streak", streak);
			Changed?.Invoke();
			return gem;
		}

		/// <summary>The best cut of the month's stone that isn't out of reach. Null when it would be a letdown: far below what the player uses, and nothing new.</summary>
		GemDef Birthstone()
		{
			int usable = Balance.GiftTier(Rewards.BestRound);
			GemDef best = null;
			foreach (string id in DailyTable.Birthstones[calendar.Month - 1])
			{
				if (GemLibrary.TryGet(id, out GemDef def) && def.Tier <= usable + 1 && GemLibrary.IsOpen(def)) best = def;
			}
			if (best == null) return null;
			return best.Tier >= usable - 1 || GemPicker.IsNew(best) ? best : null;
		}

		GemDef Choose(DailyTable.Step step, Random random)
		{
			int best = Rewards.BestRound;
			int usable = Math.Min(Balance.MaxTier, Balance.GiftTier(best) + step.Above);
			List<GemDef> ladder = GemLibrary.All.Where(d => d.Source != GemSource.Trophy && GemLibrary.IsOpen(d)).ToList();

			List<GemDef> unseen = step.Above > 0 ? ladder.Where(d => d.Tier == usable && GemPicker.IsNew(d)).ToList() : GemPicker.Unseen(best);
			if (step.Big && unseen.Count > 0)
			{
				int finest = unseen.Max(d => d.Tier);
				unseen.RemoveAll(d => d.Tier < finest);
			}
			if (unseen.Count > 0)
			{
				List<GemDef> themed = unseen.Where(d => d.Element == Theme || d.Secondary == Theme).ToList();
				return random.Pick(themed.Count > 0 ? themed : unseen);
			}

			// Nothing new to show today, so bring what helps: usually of the best tier, the piece that finishes a recipe.
			// Only among types already met, though: the ones still to come keep their day.
			int tier = step.Big || random.Next(3) > 0 ? usable : Math.Max(1, usable - 1);
			List<GemDef> met = ladder.Where(d => d.Tier <= tier && !GemPicker.IsNew(d)).ToList();
			if (met.Count == 0) met = ladder.Where(d => d.Tier <= usable).ToList();
			int top = met.Count == 0 ? 0 : met.Max(d => d.Tier);
			return GemPicker.MostUseful(met.Where(d => d.Tier == top).ToList(), random, Theme);
		}

		public string SaveKey => "daily";

		public string Save() => Json.Write(new JsonMap
		{
			["days"] = days.Save(), ["streak"] = streak, ["claims"] = claims, ["birthstoneMonth"] = birthstoneMonth,
		});

		public void Load(string json)
		{
			JsonMap map = Json.ReadMap(json);
			days.Load(map.List("days"));
			streak = map.Int("streak");
			claims = map.Int("claims");
			birthstoneMonth = map.Int("birthstoneMonth");
			Changed?.Invoke();
		}
	}
}
