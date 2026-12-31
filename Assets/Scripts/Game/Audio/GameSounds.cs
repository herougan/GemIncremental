using System;
using System.Collections.Generic;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Listens to the game and says what should be heard. It only ever reads: nothing in the game waits for
	/// a sound or knows this exists. Things with no event of their own (a gem put away, a rock taken up, the
	/// speed, the boss wave) are noticed by comparing with the last frame.
	/// </summary>
	public class GameSounds
	{
		/// <summary>Nothing is announced this soon after starting: a save loading looks just like a hundred things happening.</summary>
		const double SettleSeconds = 1;

		readonly AudioDirector audio;
		double attachedAt;
		bool attached, fighting;

		// The biggest of round, stage and zone cleared in one frame is the only one heard.
		int fanfare;
		bool firstClear;
		readonly HashSet<int> celebrated = new();
		bool fused, scrapped, placed;
		/// <summary>How long a new type's own sound waits for the one before it to finish.</summary>
		float discoverAfter;
		string unlocked;

		int boardGems, rocks, speed;
		string zone;
		bool boss;
		ddouble prisms;
		double nextCount;

		public GameSounds(AudioDirector audio) => this.audio = audio;

		#region Hooks

		public void Attach()
		{
			Detach();
			attached = true;
			attachedAt = AudioDirector.Now();
			GameEvents.ShotFired += OnShot;
			GameEvents.HitLanded += OnHit;
			GameEvents.EnemyKilled += OnKill;
			GameEvents.EnemyLeaked += OnLeak;
			GameEvents.EnemySignal += OnSignal;
			GameEvents.Defeated += OnDefeat;
			GameEvents.RoundStarted += OnRoundStart;
			GameEvents.RoundCleared += OnRoundClear;
			GameEvents.StageCleared += OnStageClear;
			GameEvents.ZoneCleared += OnZoneClear;
			GameEvents.GemGained += OnGain;
			GameEvents.GemFused += OnFuse;
			GameEvents.GemLevelled += OnLevel;
			GameEvents.GemPlaced += OnPlace;
			GameEvents.GemScrapped += OnScrap;
			GameEvents.GemDiscovered += OnDiscover;
			GameEvents.ForgeBought += OnBuy;
			GameEvents.RuneCrafted += OnRune;
			GameEvents.RockPlaced += OnRock;
			GameEvents.FrozenChanged += OnFreeze;
			GameEvents.GoalDone += OnGoal;
			GameEvents.GoalClaimed += OnClaim;
			Look();
			if (audio.Playing == "") audio.Music("menu");
		}

		public void Detach()
		{
			attached = false;
			GameEvents.ShotFired -= OnShot;
			GameEvents.HitLanded -= OnHit;
			GameEvents.EnemyKilled -= OnKill;
			GameEvents.EnemyLeaked -= OnLeak;
			GameEvents.EnemySignal -= OnSignal;
			GameEvents.Defeated -= OnDefeat;
			GameEvents.RoundStarted -= OnRoundStart;
			GameEvents.RoundCleared -= OnRoundClear;
			GameEvents.StageCleared -= OnStageClear;
			GameEvents.ZoneCleared -= OnZoneClear;
			GameEvents.GemGained -= OnGain;
			GameEvents.GemFused -= OnFuse;
			GameEvents.GemLevelled -= OnLevel;
			GameEvents.GemPlaced -= OnPlace;
			GameEvents.GemScrapped -= OnScrap;
			GameEvents.GemDiscovered -= OnDiscover;
			GameEvents.ForgeBought -= OnBuy;
			GameEvents.RuneCrafted -= OnRune;
			GameEvents.RockPlaced -= OnRock;
			GameEvents.FrozenChanged -= OnFreeze;
			GameEvents.GoalDone -= OnGoal;
			GameEvents.GoalClaimed -= OnClaim;
		}

		bool Settling => AudioDirector.Now() - attachedAt < SettleSeconds;

		void Say(string name, float volume = 1, float after = 0)
		{
			if (Settling) return;
			if (after > 0) audio.SfxLater(name, after, volume);
			else audio.Sfx(name, volume);
		}

		#endregion Hooks

		#region Fighting

		void OnShot(GemInstance gem, Vector3 at)
		{
			if (!Settling) audio.Play("shot_" + Material(gem), 1, PanOf(at));
		}

		void OnHit(GemInstance gem, EnemyDef def, ddouble amount, bool crit, Vector3 at)
		{
			if (Settling) return;
			float pan = PanOf(at);
			if (crit) audio.Play("crit", 1, pan);
			audio.Play("hit_" + Material(gem), 1, pan);
		}

		void OnKill(EnemyDef def, Vector3 at)
		{
			if (Settling || def == null) return;
			if (def.Role == EnemyRole.Boss) { audio.Play("boss_death", 1, 0); return; }
			audio.Play("death_" + (string.IsNullOrEmpty(def.Body) ? "blob" : def.Body), def.Role == EnemyRole.Elite ? 1.5f : 1, PanOf(at));
		}

		void OnLeak(EnemyDef def, Vector3 at) => Say("core_hit", def != null && def.Role == EnemyRole.Boss ? 1.4f : 1);

		void OnSignal(EnemyDef def, string signal, Vector3 at, float seconds)
		{
			string name = signal switch
			{
				EnemySignals.Windup or EnemySignals.Charge or EnemySignals.Leap => "signal_warn",
				EnemySignals.Summon or EnemySignals.Hatch or EnemySignals.Revive => "signal_summon",
				EnemySignals.Shield or EnemySignals.Block => "signal_shield",
				EnemySignals.Heal => "signal_heal",
				EnemySignals.Rage or EnemySignals.Phase => "signal_rage",
				EnemySignals.Disable or EnemySignals.Steal => "signal_disable",
				EnemySignals.Vanish or EnemySignals.Burrow or EnemySignals.Surface or EnemySignals.Smoke or EnemySignals.Cloud => "signal_vanish",
				_ => null,
			};
			// A boss's own tricks are worth hearing over its escort's.
			if (name != null && !Settling) audio.Play(name, def != null && def.Role == EnemyRole.Boss ? 1.6f : 1, PanOf(at));
		}

		void OnDefeat()
		{
			fighting = false;
			Say("core_break");
			if (!Settling) audio.Sting("defeat");
		}

		/// <summary>The sound family of a gem's element. Elements no gem uses borrow the nearest.</summary>
		public static string Material(GemInstance gem)
		{
			if (gem == null || !GemLibrary.TryGet(gem.DefId, out GemDef def)) return "none";
			return Material(def.Element);
		}

		public static string Material(ElementType element) => element switch
		{
			ElementType.Wind or ElementType.Air => "nature",
			ElementType.Toxic => "poison",
			_ => element.ToString().ToLowerInvariant(),
		};

		/// <summary>A little to the side it happens on. Never far: on a phone in one hand, hard left is just quiet.</summary>
		static float PanOf(Vector3 at)
		{
			Camera camera = Camera.main;
			if (camera == null || Screen.width <= 0) return 0;
			return Mathf.Clamp((camera.WorldToScreenPoint(at).x / Screen.width * 2 - 1) * 0.35f, -0.35f, 0.35f);
		}

		#endregion Fighting

		#region Progress

		void OnRoundStart(int round)
		{
			fighting = true;
			Say("wave_start");
		}

		void OnRoundClear(int round) => fanfare = Math.Max(fanfare, 1);
		void OnStageClear(int stage) => fanfare = Math.Max(fanfare, 2);

		void OnZoneClear(int globalZone)
		{
			fanfare = 3;
			// Farming the last stage clears its zone again and again; the big moment is only for the first time.
			firstClear = GemTD.Game.Expedition != null || (GemTD.Game.Run == null || GemTD.Game.Run.BestRound <= (globalZone + 1) * Balance.RoundsPerZone) && celebrated.Add(globalZone);
		}

		void PlayFanfare()
		{
			if (fanfare == 1) Say("round_clear");
			else if (fanfare == 2 || (fanfare == 3 && !firstClear)) Say("stage_clear");
			else if (fanfare == 3 && !Settling)
			{
				audio.Sting("victory");
				audio.Sting("zone_unlock");
			}
			fanfare = 0;
		}

		void OnGoal(Goal goal) => Say("goal_done");

		void OnClaim(Goal goal)
		{
			Say("claim");
			foreach (Reward reward in goal?.Rewards ?? new List<Reward>())
			{
				if (reward.Currency == CurrencyKind.Gold) Say("coins", 1, 0.25f);
			}
		}

		#endregion Progress

		#region Gems, rocks and forges

		void OnGain(GemInstance gem, GrantReason reason)
		{
			switch (reason)
			{
				case GrantReason.Daily: Say("daily_gem"); discoverAfter = 1.2f; break;
				case GrantReason.Mulligan: Say("gem_pickup"); break;
				case GrantReason.Trophy: Say("fuse_big", 1, 0.4f); break;
			}
		}

		void OnFuse(GemInstance gem)
		{
			fused = true;
			int tier = gem != null && GemLibrary.TryGet(gem.DefId, out GemDef def) ? def.Tier : 1;
			Say(tier >= 6 ? "fuse_grand" : tier >= 4 ? "fuse_big" : "fuse_small");
			discoverAfter = tier >= 6 ? 2.6f : tier >= 4 ? 1.3f : 0.7f;
		}

		void OnDiscover(string defId) => unlocked = defId;
		void OnLevel(GemInstance gem) => Say("level_up");

		void OnPlace(GemInstance gem)
		{
			placed = true;
			if (!fused) Say("gem_place");
		}

		void OnScrap(GemInstance gem)
		{
			scrapped = true;
			Say("gem_scrap");
		}

		void OnRock(Vector2Int tile) => Say("rock_place");

		/// <summary>The lab reports a project when it's finished, not when it's started.</summary>
		void OnBuy(IForge forge, ForgeNode node) => Say(forge != null && forge.Id == ForgeId.Research ? "research_done" : "buy");

		static readonly string[] rarities = { "rune_common", "rune_uncommon", "rune_rare", "rune_epic", "rune_legendary" };

		void OnRune(Rune rune)
		{
			Say("rune_craft");
			Say(rarities[Math.Clamp(rune?.Rarity ?? 0, 0, rarities.Length - 1)], 1, 0.5f);
		}

		void OnFreeze(bool frozen)
		{
			Say(frozen ? "freeze_on" : "freeze_off");
			audio.SetFrozen(frozen);
		}

		#endregion Gems, rocks and forges

		#region Once a frame

		public void Tick()
		{
			if (!attached) return;
			if (fanfare > 0) PlayFanfare();
			if (unlocked != null)
			{
				Say("discover", 1, Mathf.Max(discoverAfter, 0.35f));
				unlocked = null;
			}
			discoverAfter = 0;
			CompareBoard();
			CompareRun();
			ComparePrisms();
		}

		/// <summary>Takes stock without a sound.</summary>
		void Look()
		{
			boardGems = CountBoard();
			rocks = GemTD.Game.Board?.RocksPlaced ?? 0;
			speed = GemTD.Game.Run?.Speed ?? 1;
			zone = GemTD.Game.Run?.Zone?.Id;
			prisms = GemTD.Game.Wallet?.Get(CurrencyKind.Prism) ?? default;
		}

		static int CountBoard()
		{
			if (GemTD.Game.Inventory == null) return 0;
			int count = 0;
			foreach (GemInstance gem in GemTD.Game.Inventory.OnBoard) count++;
			return count;
		}

		void CompareBoard()
		{
			// Exactly one fewer is a hand at work; more at once, or another zone, is a new map being laid out.
			bool sameZone = zone == GemTD.Game.Run?.Zone?.Id;
			int stones = GemTD.Game.Board?.RocksPlaced ?? 0;
			if (sameZone && stones == rocks - 1) Say("rock_remove");
			rocks = stones;

			// Counting gems walks the whole collection, so not every frame.
			double now = AudioDirector.Now();
			if (now < nextCount) return;
			nextCount = now + 0.05;
			int gems = CountBoard();
			if (sameZone && gems == boardGems - 1 && !fused && !scrapped && !placed) Say("gem_store");
			boardGems = gems;
			fused = scrapped = placed = false;
		}

		void CompareRun()
		{
			IRunLoop run = GemTD.Game.Run;
			if (run == null) return;
			if (run.Speed != speed)
			{
				speed = run.Speed;
				Say(speed <= 1 ? "speed_slow" : speed == 2 ? "speed_mid" : "speed_fast");
			}

			if (run.Phase == RunPhase.Fighting) fighting = true;
			string now = run.Zone?.Id;
			zone = now;
			if (!fighting || now == null) return;

			// The last wave of a stage brings its captain, and of a zone its boss.
			bool lastWave = run.Phase == RunPhase.Fighting && run.RoundInStage == Balance.RoundsPerStage - 1 && run.WaveInRound >= Balance.WavesPerRound - 1;
			bool bossNow = lastWave && run.StageInZone == Balance.StagesPerZone - 1;
			if (lastWave && !boss) Say("boss_arrive", bossNow ? 1 : 0.6f);
			boss = lastWave;
			audio.Music(bossNow ? "boss" : "zone_" + now);
		}

		void ComparePrisms()
		{
			if (GemTD.Game.Wallet == null) return;
			ddouble now = GemTD.Game.Wallet.Get(CurrencyKind.Prism);
			if (now > prisms) Say("prism", 1, 0.2f);
			prisms = now;
		}

		#endregion Once a frame
	}
}
