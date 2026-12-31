using System.Diagnostics;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Builds the meta side of the game and keeps it ticking. Boot order: Install, then every other system
	/// (each registering what it wants kept with Game.Save), then Game.Save.Load(). Nothing here ticks or
	/// saves before that Load.
	/// </summary>
	public static class MetaSystems
	{
		public static GameCalendar Calendar { get; private set; }
		public static Tally Tally { get; private set; }

		static SaveSystem save;
		static Bounties bounties;
		static Offline offline;
		static Quests quests;
		static Achievements achievements;
		static Compendium compendium;
		static Errands errands;

		/// <summary>Fills Game's meta slots. The folder is only given by tests.</summary>
		public static void Install(string folder = null)
		{
			bounties?.Stop();
			Calendar = new GameCalendar();
			Tally = new Tally();
			Wallet wallet = new();
			Game.Wallet = wallet;
			Game.Save = save = new SaveSystem(folder ?? Application.persistentDataPath);
			Game.Compendium = compendium = new Compendium(Tally);
			Game.Offline = offline = new Offline(Calendar, Tally);
			DailyGem daily = new(Calendar, Tally);
			Game.Daily = daily;
			Game.Achievements = achievements = new Achievements(Tally);
			Game.Quests = quests = new Quests(Calendar, Tally);
			Game.Errands = errands = new Errands(Calendar, Tally);
			bounties = new Bounties(wallet);

			Tally.Listen(); // First, so whoever else hears of an event finds it already counted.
			bounties.Listen();
			save.Listen();
			wallet.Earned += _ => Tally.Best("gold_earned", (double)wallet.GoldEarned);

			foreach (ISaveable part in new ISaveable[] { Calendar, Tally, wallet, bounties, offline, daily, achievements, quests, errands }) save.Register(part);
		}

		/// <summary>For a mode with a save of its own: nothing here listens, ticks or saves until the next Install.</summary>
		public static void Uninstall()
		{
			bounties?.Stop();
			bounties = null;
			save = null;
		}

		/// <summary>A few times a second, frozen or not: none of this is part of the simulation.</summary>
		public static void Tick(double seconds)
		{
			if (save == null || !save.IsReady) return;
			offline.Tick();
			Game.Works?.Minutes(seconds / 60);
			Tally.Look();
			quests.Tick();
			errands.Tick();
			achievements.Tick();
			compendium.Tick();
			save.Tick(seconds);
		}

		public static void SaveNow()
		{
			if (save == null) return;
			if (save.IsReady) Tally.Look(); // Whatever happened since the last tick.
			save.SaveNow();
		}
	}

	/// <summary>The one component the meta side needs in the scene.</summary>
	public class MetaRunner : MonoBehaviour
	{
		const double Interval = 0.25;
		// Its own watch: the game's clocks stop when frozen and race at 3x.
		readonly Stopwatch watch = Stopwatch.StartNew();

		// Added once the save is loaded: today's quests and last night's earnings are there before the first frame.
		void Awake() => MetaSystems.Tick(0);

		void Update()
		{
			double seconds = watch.Elapsed.TotalSeconds;
			if (seconds < Interval) return;
			watch.Restart();
			MetaSystems.Tick(seconds);
		}

		// On a phone this is often the last thing the game ever hears.
		void OnApplicationPause(bool paused)
		{
			if (paused) MetaSystems.SaveNow();
		}

		void OnApplicationQuit() => MetaSystems.SaveNow();
	}
}
