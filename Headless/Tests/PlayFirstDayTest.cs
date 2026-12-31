// The first session of someone new, by the screen alone. With `diary` it prints what they saw and did.
using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using static Play;

static class PlayFirstDayTest
{
	static int Main(string[] args)
	{
		bool diary = args.Contains("diary");
		Shows = false;
		Guided(diary);
		if (diary) { Forget(); return 0; }
		Forget();
		return Bad;
	}

	static void Guided(bool diary)
	{
		Diary = new List<string>();
		NewDevice();
		Beginner player = new();
		for (int i = 0; i < (Environment.GetEnvironmentVariable("HOUR") != null ? 900 : 60); i++) { player.Play(10); Look(); Read(); if (Environment.GetEnvironmentVariable("HOUR") != null && i % 6 == 5) Console.Write($" {(i + 1) / 6}m:{Run.BestRound}.{Run.WaveInRound}"); }
		if (diary) foreach (string line in Diary) Console.WriteLine(line);
		Console.WriteLine($"  round {Run.BestRound}, {Game.Inventory.All.Count} gems, step {Game.Quests.Journey?.Title}, longest idle {player.LongestIdle:0} s");
		T("ten minutes by the guide, nothing wrong", Faults.Count == 0, FaultList);
	}
}
