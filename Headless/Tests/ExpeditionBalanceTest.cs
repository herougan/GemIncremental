using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Manager;
using UnityEngine;

/// <summary>
/// Whole expeditions played by a bot, to hold the difficulty where it's meant to be: a sensible first run
/// usually ends in the second or third act, a full Hall wins more often than not, a careless one hardly ever wins.
/// Arguments: runs per line, "tell" for what happened fight by fight, and Name=value to try a Balance field on another value.
/// </summary>
static class ExpeditionBalanceTest
{
	const float Step = 0.02f;

	/// <summary>The simulation alone: the interface is there but never drawn.</summary>
	static void Pass(double seconds)
	{
		for (int i = (int)(seconds / Step); i > 0; i--)
		{
			TickManager.Step(Step);
			if (World.Doomed.Count > 0)
			{
				foreach (UnityEngine.Object gone in World.Doomed.ToArray()) World.Kill(gone);
				World.Doomed.Clear();
			}
			Time.time += Step;
		}
	}

	class Result { public double Wins, Rooms, Minutes; public int[] EndAct = new int[4]; public List<(int depth, RoomKind room, double lost, double seconds, string what)> Fights = new(); }

	static Result Many(int runs, int heat, bool hall, bool careless)
	{
		Result result = new();
		Expedition e = Game.Expedition;
		for (int i = 0; i < runs; i++)
		{
			e.Hall.Load(hall ? "{\"Echoes\":99999,\"OpenHeat\":10}" : "{\"OpenHeat\":10}");
			if (hall) foreach (HallRow row in ExpeditionHall.Rows) while (e.Hall.Buy(row)) { }
			List<Satchel> open = e.Hall.OpenSatchels.ToList();
			if (!e.SetOut(open[i % open.Count].Id, heat, 1000 + i)) throw new Exception("couldn't set out");
			ExpeditionBot bot = new() { Pass = Pass, Careless = careless, Dice = new System.Random(i) };
			bot.PlayRun();
			if (e.Won) result.Wins++;
			result.EndAct[e.Won ? 3 : e.Act]++;
			result.Rooms += e.RoomsCleared;
			result.Minutes += bot.Fought / 60;
			result.Fights.AddRange(bot.Fights);
			e.GoHome();
		}
		result.Wins /= runs; result.Rooms /= runs; result.Minutes /= runs;
		return result;
	}

	static int Main(string[] args)
	{
		int runs = args.Length > 0 ? int.Parse(args[0]) : 20;
		bool tell = args.Contains("tell");
		foreach (string[] set in args.Where(a => a.Contains('=')).Select(a => a.Split('='))) typeof(Balance).GetField(set[0]).SetValue(null, double.Parse(set[1], System.Globalization.CultureInfo.InvariantCulture));
		Play.Shows = false;
		GameMode.Reload = () => { };
		GameMode.Go(Mode.Expedition);
		Play.NewDevice();
		Play.Open();

		Result Line(string name, int heat, bool hall, bool careless, double least, double most)
		{
			Result r = Many(runs, heat, hall, careless);
			Console.WriteLine($"{name}: wins {r.Wins:P0}, rooms {r.Rooms:0.0} of 27, fighting {r.Minutes:0.0} min at 1x, ended in act 1/2/3/won {string.Join("/", r.EndAct)}");
			if (tell) foreach (var group in r.Fights.GroupBy(f => f.depth).OrderBy(g => g.Key)) Console.WriteLine($"   depth {group.Key,2} {string.Join(" ", group.GroupBy(f => f.room).Select(g => $"{g.Key} x{g.Count()} lost {g.Average(f => f.lost):0.0} in {g.Average(f => f.seconds):0}s"))}");
			if (tell) foreach (var f in r.Fights.Where(f => f.room == RoomKind.Fight && f.lost > 4).GroupBy(f => f.what).OrderByDescending(g => g.Sum(f => f.lost)).Take(14)) Console.WriteLine($"   hurt x{f.Count()} by {f.Average(x => x.lost):0} at depth {string.Join(",", f.Select(x => x.depth))}: {f.Key}");
			Play.T($"{name} wins between {least:P0} and {most:P0}", r.Wins >= least && r.Wins <= most, $"{r.Wins:P0}");
			return r;
		}

		Line("first runs", 0, false, false, 0.10, 0.45);
		Line("full Hall", 0, true, false, 0.50, 0.95);
		Line("full Hall, heat 5", 5, true, false, 0.05, 0.60);
		Line("careless", 0, false, true, 0, 0.12);
		Play.T("nothing went wrong", Play.Faults.Count == 0, Play.FaultList);
		Play.Forget();
		return Play.Bad;
	}
}
