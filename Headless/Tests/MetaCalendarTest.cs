using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using MetaTests;
using Util.Maths;

/// <summary>Days, clocks and what can be had from them: the daily gem and offline earnings.</summary>
static class MetaCalendarTest
{
	static readonly Checks t = new();
	static double Prisms => (double)Game.Wallet.Get(CurrencyKind.Prism);
	static int Dailies(Pretend p) => p.Granted.GetValueOrDefault(GrantReason.Daily);

	static int Main()
	{
		FourHundredDays();
		Missing();
		ClockBack();
		ClockForward();
		WrongClock();
		Places();
		Away();
		AwayTricks();
		return t.Failed;
	}

	static void FourHundredDays()
	{
		Pretend p = new Pretend("year").Boot();
		int fresh = 0, lastFresh = 0, longest = 0, early = 0, trophies = 0, tooHigh = 0, birthstones = 0, complete = -1;
		double sevenths = 0;
		HashSet<string> stones = new(DailyTable.Birthstones.SelectMany(s => s));
		List<int> freshByQuarter = new() { 0, 0, 0, 0 };
		Dictionary<int, int> moons = new();
		for (int day = 0; day < 400; day++)
		{
			p.Best = p.Round = (int)Balance.TargetRound(day);
			// Fusing finds types too, about when an average player would get to them.
			foreach (GemDef def in GemLibrary.All.Where(d => d.Source == GemSource.Fusion && d.Tier <= Balance.GiftTier(p.Best)).Skip(day / 4).Take(day % 9 == 8 ? 1 : 0)) if (!p.Found.Contains(def.Id)) p.Grant(def.Id, GrantReason.Fusion);

			HashSet<string> known = new(p.Found);
			double before = Prisms;
			string promised = Game.Daily.Calendar[0].Text;
			if (!Game.Daily.IsReady || Game.Daily.TimeLeft != TimeSpan.Zero) early++;
			GemInstance gem = Game.Daily.Claim();
			if (Game.Daily.Claim() != null || Game.Daily.IsReady) early++; // Never two.
			if (!known.Contains(gem.DefId))
			{
				fresh++;
				if (day < 360) freshByQuarter[day / 90]++;
				longest = Math.Max(longest, day - lastFresh);
				lastFresh = day;
			}
			// The last one or none left: waiting for that is what a collection is.
			if (GemLibrary.All.Count(d => d.Source != GemSource.Trophy && !p.Found.Contains(d.Id)) <= 1)
			{
				lastFresh = day;
				if (complete < 0) complete = day;
			}
			if (gem.Def.Source == GemSource.Trophy) trophies++;
			if (gem.Def.Tier > Balance.GiftTier(p.Best) + 1) tooHigh++;
			if (promised.Contains("birthstone")) { birthstones++; if (!stones.Contains(gem.DefId)) tooHigh++; }
			if (day % 28 == 27) moons[day / 28] = (int)(Prisms - before);
			if (day % 7 == 6) sevenths += Prisms - before;

			if (day % 50 == 49) p.Boot();
			p.Now = new DateTime(2026, 12, 25, 9, 0, 0, DateTimeKind.Utc).AddDays(day + 1).AddHours(day % 11); // Turns up at different hours.
			p.Tick();
		}
		t.That("400 days, 400 gems, never two and never none", Dailies(p) == 400 && early == 0, $"{Dailies(p)} {early}");
		t.That("the streak counts them all", Game.Daily.Streak == 400, Game.Daily.Streak);
		t.That("no trophies, nothing out of reach", trophies == 0 && tooHigh == 0, $"{trophies} {tooHigh}");
		t.That("new types right through the year", freshByQuarter.All(n => n >= 2) && longest <= 30 && (complete < 0 || complete >= 300), $"{string.Join(" ", freshByQuarter)}, longest wait {longest}, all but one found on day {complete}");
		t.That("a birthstone nearly every month", birthstones >= 9, birthstones);
		t.That("a moon every 28 days, worth more than twice a seventh day", moons.Count == 14 && moons.Values.All(m => m >= 3), string.Join(" ", moons.Values));
		Console.WriteLine($"  {fresh} of 400 were new types ({string.Join("/", freshByQuarter)} a quarter), {birthstones} birthstones, {sevenths} Prisms from seventh days");
	}

	static void Missing()
	{
		Pretend p = new Pretend("missing").Boot();
		for (int i = 0; i < 20; i++) { Game.Daily.Claim(); p.Wait(24); }
		t.That("twenty days in a row", Game.Daily.Streak == 20);
		p.Wait(24);
		t.That("one missed day costs one step", Game.Daily.Streak == 19, Game.Daily.Streak);
		p.Wait(24 * 30);
		t.That("a month away costs no more than the week in hand", Game.Daily.Streak == 14, Game.Daily.Streak);
		Game.Daily.Claim();
		t.That("and it goes on from there", Game.Daily.Streak == 15 && !Game.Daily.IsReady && Game.Daily.TimeLeft > TimeSpan.Zero);
	}

	static void ClockBack()
	{
		Pretend p = new Pretend("back").Boot();
		for (int i = 0; i < 10; i++) { if (i != 4) Game.Daily.Claim(); p.Wait(24); }
		Game.Daily.Claim();
		int had = Dailies(p);
		DateTime real = p.Now;
		int extra = 0;
		for (int back = 1; back <= 40; back++)
		{
			p.Now = real.AddDays(-back * 0.7);
			if (back % 9 == 0) p.Boot(); else p.Tick();
			if (Game.Daily.Claim() != null) extra++;
		}
		for (int i = 0; i < 12; i++) { p.Now = real.AddDays(-12 + i); p.Tick(); if (Game.Daily.Claim() != null) extra++; }
		t.That("turning the clock back gives nothing, missed days included", extra == 0 && Dailies(p) == had, extra);
		p.Now = real.AddDays(1);
		p.Tick();
		t.That("and tomorrow's gem comes tomorrow", Game.Daily.Claim() != null);
	}

	static void ClockForward()
	{
		Pretend p = new Pretend("forward").Boot();
		Game.Daily.Claim();
		DateTime real = p.Now;
		int taken = 0;
		for (int i = 1; i <= 60; i++) { p.Now = real.AddDays(i); p.Tick(); if (Game.Daily.Claim() != null) taken++; }
		p.Now = real;
		p.Tick();
		int honest = 0;
		for (int i = 1; i <= 100; i++) { p.Now = real.AddDays(i); if (i % 13 == 0) p.Boot(); else p.Tick(); if (Game.Daily.Claim() != null) honest++; }
		t.That("60 days taken early are 60 days without", taken == 60 && honest == 40, $"{taken} {honest}");

		// Jumping there and back again, over and over.
		p = new Pretend("jumps").Boot();
		Game.Daily.Claim();
		taken = honest = 0;
		for (int i = 0; i < 25; i++)
		{
			p.Now = real.AddDays(5 + i * 2); p.Tick(); if (Game.Daily.Claim() != null) taken++;
			p.Now = real.AddMinutes(i); if (i % 5 == 0) p.Boot(); else p.Tick(); if (Game.Daily.Claim() != null) honest++;
		}
		int after = 0;
		for (int i = 1; i <= 60; i++) { p.Now = real.AddDays(i); p.Tick(); if (Game.Daily.Claim() != null) after++; }
		t.That("there and back 25 times: never more than one gem a real day", taken + honest + after <= 60, $"{taken} + {honest} + {after}");
	}

	static void WrongClock()
	{
		Pretend p = new Pretend("wrong").Boot();
		for (int i = 0; i < 9; i++) { Game.Daily.Claim(); p.Wait(24); }
		DateTime real = p.Now;
		p.Now = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		p.Boot();
		bool gotOne = Game.Daily.Claim() != null;
		p.Wait(24 * 5);
		p.Now = real;
		p.Boot();
		t.That("a clock that woke up in 2099 and was put right: today is used up", gotOne && !Game.Daily.IsReady && Game.Daily.TimeLeft < TimeSpan.FromHours(25), Game.Daily.TimeLeft);
		p.Wait(24);
		t.That("and tomorrow is normal again", Game.Daily.Claim() != null && Game.Quests.DailyResetUtc < real.AddDays(3));

		p = new Pretend("first") { Now = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc) }.Boot();
		Game.Daily.Claim();
		p.Now = real;
		p.Tick();
		p.Wait(24);
		t.That("the same when the very first launch had it wrong", Game.Daily.Claim() != null);

		p = new Pretend("1970") { Now = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc) }.Boot();
		bool worked = Game.Daily.Claim() != null;
		p.Now = real;
		p.Tick();
		t.That("and with a clock stuck in 1970", worked && Game.Daily.Claim() != null);
	}

	static void Places()
	{
		// Los Angeles, whose midnight is 8:00 UTC in winter and 7:00 in summer.
		Pretend p = new Pretend("dst") { Now = new DateTime(2027, 3, 1, 20, 0, 0, DateTimeKind.Utc) };
		DateTime spring = new(2027, 3, 14, 10, 0, 0, DateTimeKind.Utc), autumn = new(2027, 11, 7, 9, 0, 0, DateTimeKind.Utc);
		p.Offset = utc => TimeSpan.FromHours(utc >= spring && utc < autumn ? -7 : -8);
		p.Boot();
		int claims = 0;
		bool resets = true;
		DateTime end = p.Now.AddDays(270);
		while (p.Now < end)
		{
			if (Game.Daily.Claim() != null) claims++;
			DateTime reset = p.Now + Game.Daily.TimeLeft;
			resets &= (reset + p.Offset(reset)).TimeOfDay == TimeSpan.Zero && Game.Quests.DailyResetUtc == reset;
			p.Wait(1);
		}
		t.That("daylight saving: still one a day, always at the player's midnight", claims == 271 && resets, $"{claims} {resets}");

		p = new Pretend("travel") { Now = new DateTime(2027, 6, 1, 12, 0, 0, DateTimeKind.Utc) };
		double offset = 0;
		p.Offset = _ => TimeSpan.FromHours(offset);
		p.Boot();
		Random random = new(5);
		claims = 0;
		for (int hour = 0; hour < 24 * 100; hour++)
		{
			if (hour % 37 == 0) offset = random.Next(-12, 15);
			if (Game.Daily.Claim() != null) claims++;
			p.Wait(1);
		}
		t.That("a hundred days of flying about: no more gems than days", claims >= 98 && claims <= 102, claims);

		p = new Pretend("hopping") { Now = new DateTime(2027, 6, 1, 12, 0, 0, DateTimeKind.Utc) };
		p.Offset = _ => TimeSpan.FromHours(offset);
		p.Boot();
		claims = 0;
		for (int i = 0; i < 200; i++) { offset = i % 2 == 0 ? 14 : -12; p.Wait(0.01); if (Game.Daily.Claim() != null) claims++; }
		t.That("hopping zones by hand is worth one early gem at most", claims <= 2, claims);
	}

	static void Away()
	{
		Pretend p = new Pretend("away").Boot();
		double Gold() => (double)Game.Wallet.Get(CurrencyKind.Gold);
		p.GoldRate = 100;
		for (int i = 0; i < 300; i++) p.Wait(0.5 / 60);
		t.That("playing isn't being away", Game.Offline.Pending == null);
		p.GoldRate = 5000;
		p.Wait(0.01);
		p.GoldRate = 40;
		p.Wait(2);
		OfflineReport report = Game.Offline.Pending;
		t.That("two hours at half the kept-up rate, not the spike's", Math.Abs((double)report.Gold - 100 * 120 * 0.5) < 200 && report.Away == report.Counted && report.Dust > 0, (double)report.Gold);
		double had = Gold();
		Game.Offline.Collect();
		Game.Offline.Collect();
		t.That("collected once", Math.Abs(Gold() - had - (double)report.Gold) < 1e-6 && Game.Offline.Pending == null);

		p.Boot(); // Closed, and opened again a day and a half later.
		p.Wait(36);
		t.That("capped at 8 hours", Game.Offline.Pending.Counted == TimeSpan.FromHours(8) && Game.Offline.Pending.Away > TimeSpan.FromHours(35.9));
		p.Boot();
		p.Wait(30);
		t.That("not collecting doesn't get round the cap", Game.Offline.Pending.Counted == TimeSpan.FromHours(8));
		double before = (double)Game.Offline.Pending.Gold;
		Game.Offline.Collect();

		Game.Forges[ForgeId.Treasury] = Fake.Of<IForge>(new() { ["Nodes"] = _ => new List<ForgeNode> { new() { Id = "offline_rate", ValueAt = _ => 0.25 }, new() { Id = "offline_cap", ValueAt = _ => 4 } } });
		p.Wait(30);
		t.That("the Treasury raises both", Game.Offline.Pending.Counted == TimeSpan.FromHours(12) && Math.Abs((double)Game.Offline.Pending.Gold / before - 12 * 0.75 / (8 * 0.5)) < 1e-6);

		p = new Pretend("away2").Boot();
		p.Wait(20);
		t.That("nothing farmed yet, nothing to collect", Game.Offline.Pending == null);
	}

	static void AwayTricks()
	{
		Pretend p = new Pretend("tricks") { GoldRate = 100 }.Boot();
		for (int i = 0; i < 300; i++) p.Wait(0.5 / 60);
		DateTime real = p.Now;
		double hours = 0;
		void Collect() { hours += Game.Offline.Pending?.Counted.TotalHours ?? 0; Game.Offline.Collect(); }
		for (int i = 1; i <= 30; i++) { p.Now = real.AddHours(-i); p.Tick(); Collect(); }
		t.That("clock back: nothing", hours == 0);
		p.Now = real;
		for (int i = 0; i < 30; i++) // Eight hours on, collect, and back.
		{
			p.Now = real.AddHours(8); p.Tick(); Collect();
			p.Now = real.AddMinutes(1); p.Tick(); Collect();
		}
		t.That("eight hours forward and back, thirty times: paid once", Math.Abs(hours - 8) < 0.1, hours);
		p.Now = real.AddHours(8);
		p.Tick();
		hours = 0;
		for (int i = 0; i < 30; i++) // Far enough that the game takes it for a wrong clock.
		{
			p.Now = real.AddDays(5); p.Tick(); Collect();
			p.Now = real.AddHours(9); if (i % 4 == 0) p.Boot(); else p.Tick(); Collect();
		}
		double borrowed = hours;
		hours = 0;
		for (int i = 1; i <= 90; i++) { p.Now = real.AddHours(9 + i * 8); p.Tick(); Collect(); }
		t.That("five days forward and back: every hour taken is an hour owed", borrowed + hours <= 90 * 8 + 9, $"{borrowed} then {hours}");
	}
}
