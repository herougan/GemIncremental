using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity;
using TowerDefence.Entity.Tower;
using Player;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// What the player has made of the places next door: who has fallen in each, the levels that has earned, and the goals
	/// done there. A place's rule holds while it's beside the map; what its levels give holds everywhere, for good.
	/// </summary>
	public class Places : IPlaces, ISaveable, IGemEnhancement
	{
		/// <summary>The rules ask on every kill, and may be in play without this (a test, or a game that failed to make it).</summary>
		static Places now;

		class State
		{
			public double Fallen;
			public int Level;
			public readonly Dictionary<string, double> Progress = new();
			public readonly HashSet<string> Done = new();
		}

		readonly Dictionary<string, State> states = PlaceTable.All.ToDictionary(p => p.Id, _ => new State());
		Board board;

		public event Action Changed;
		public event Action<PlaceDef> Levelled;
		public event Action<PlaceDef, PlaceGoal, Reward> GoalDone;

		public Places()
		{
			if (now != null) EntityManager.UnregisterEnhancementSystem(now);
			now = this;
			EntityManager.RegisterEnhancementSystem(this);
			GameEvents.EnemyKilled += OnKill;
			GameEvents.GatePassed += _ => through++;
			GameEvents.RoundStarted += OnRound;
			GameEvents.RoundCleared += OnCleared;
		}

		/// <summary>From here on it knows which place is beside the map, and what stands there.</summary>
		public void Attach(Board board)
		{
			this.board = board;
			board.Changed += Look;
			Look();
		}

		#region Asking

		public PlaceDef Here => board?.Marks?.Place;
		public int Level(PlaceDef place) => states[place.Id].Level;
		public double Fallen(PlaceDef place) => states[place.Id].Fallen;
		public static double Needs(int level) => Math.Round(Balance.PlaceFalls * Math.Pow(Balance.PlaceFallsGrowth, level));
		public double NextAt(PlaceDef place) => Needs(states[place.Id].Level);
		public double Progress(PlaceDef place, PlaceGoal goal) => IsDone(place, goal) ? goal.Target : Math.Min(goal.Target, states[place.Id].Progress.GetValueOrDefault(goal.Id));
		public bool IsDone(PlaceDef place, PlaceGoal goal) => states[place.Id].Done.Contains(goal.Id);

		/// <summary>What this place's levels give everywhere, as a share: 0.12 for 12% more.</summary>
		public static double Gift(string place) => now == null ? 0 : now.states[place].Level * PlaceTable.Get(place).PerLevel;

		/// <summary>How many one who falls on this spot counts for in the Machine Hall.</summary>
		public static double CountsFor(Vector3 at) => Underfoot.PlaceAt(at)?.Id == PlaceTable.Clockworks ? Balance.ClockworkCount : 1;

		#endregion Asking

		#region What happens there

		/// <summary>In the round being fought; the last only counts if it was seen from the start.</summary>
		int through, fallenInRound, fallenInStage;
		int stage = -1, round = -1;

		void OnKill(EnemyDef enemy, Vector3 at)
		{
			PlaceDef place = Underfoot.PlaceAt(at);
			if (place == null) return;
			State state = states[place.Id];
			state.Fallen++;
			bool big = enemy.Role is EnemyRole.Elite or EnemyRole.Boss;
			fallenInRound++;
			fallenInStage++;
			switch (place.Id)
			{
				case PlaceTable.Market:
					Game.Wallet?.Add(CurrencyKind.Dust, Balance.DustScale(Game.Run?.GlobalRound ?? 0) * (Util.Maths.ddouble)Balance.MarketDust);
					if (big) Step(place, "market_elites", 1);
					break;
				case PlaceTable.Clockworks: Best(place, "clockworks_shift", fallenInStage); break;
				case PlaceTable.Observatory: if (enemy.Flying) Step(place, "observatory_flyers", 1); break;
			}
			bool levelled = false;
			while (state.Fallen >= Needs(state.Level))
			{
				state.Fallen -= Needs(state.Level++);
				levelled = true;
			}
			if (levelled)
			{
				EntityManager.MarkEnhancementsDirty();
				Best(place, place.Id + "_level", state.Level);
				Levelled?.Invoke(place);
			}
			Changed?.Invoke();
		}

		void OnRound(int g)
		{
			through = fallenInRound = 0;
			round = g;
			if (g / Balance.RoundsPerStage == stage) return;
			stage = g / Balance.RoundsPerStage;
			fallenInStage = 0;
		}

		void OnCleared(int g)
		{
			if (Here == null || g != round) return;
			string shut = Here.Id + "_shut";
			// A round nobody came by in says nothing about the gate.
			if (through == 0 && fallenInRound > 0) Step(Here, shut, 1);
			else if (through > 0 && !states[Here.Id].Done.Contains(shut)) states[Here.Id].Progress[shut] = 0;
			Changed?.Invoke();
		}

		string stood = "";

		/// <summary>Gems and rocks may have moved in or out.</summary>
		void Look()
		{
			List<GemInstance> gems = Here == null || Game.Inventory == null ? new() : Game.Inventory.OnBoard.Where(IsIn).ToList();
			// Only when it's about somebody else than before: every gem on the board is worked out anew for it.
			string who = Here == null ? "" : Here.Id + string.Join(",", gems.Select(g => g.Uid).OrderBy(u => u, StringComparer.Ordinal));
			if (who != stood)
			{
				stood = who;
				EntityManager.MarkEnhancementsDirty();
			}
			if (Here?.Id == PlaceTable.Hothouse) Best(Here, "hothouse_beds", gems.Count);
			if (Here?.Id == PlaceTable.Garden) Best(Here, "garden_rocks", board.Rocks.Count(board.Marks.InPlace));
			Changed?.Invoke();
		}

		void Step(PlaceDef place, string goal, double by) => Best(place, goal, states[place.Id].Progress.GetValueOrDefault(goal) + by);

		void Best(PlaceDef place, string id, double value)
		{
			State state = states[place.Id];
			if (state.Done.Contains(id) || value <= state.Progress.GetValueOrDefault(id)) return;
			state.Progress[id] = value;
			PlaceGoal goal = place.Goals.First(g => g.Id == id);
			if (value < goal.Target) return;
			state.Done.Add(id);
			Reward reward = goal.Reward();
			Rewards.Pay(reward, GrantReason.Quest, id);
			GoalDone?.Invoke(place, goal, reward);
		}

		#endregion What happens there

		#region Bonuses

		bool IsIn(GemInstance gem) => gem.OnBoard && board?.Marks != null && board.Marks.InPlace(gem.Tile);

		public IEnumerable<IStatMod> GetMods(IEntity entity) => entity is Tower { Gem: not null } tower ? GetMods(tower.Gem) : Array.Empty<IStatMod>();

		public IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			double attack = Gift(PlaceTable.Hothouse), critical = Gift(PlaceTable.Observatory);
			if (attack > 0) yield return new StatMod(1 + attack, StatType.Attack, MathOperation.Multiply);
			if (critical > 0) yield return new StatMod(critical, StatType.CritDamage, MathOperation.Add);
			if (Here == null || !IsIn(gem)) yield break;
			if (Here.Id == PlaceTable.Hothouse) yield return new StatMod(1 + Balance.HothouseAttack, StatType.Attack, MathOperation.Multiply);
			if (Here.Id == PlaceTable.Observatory) yield return new StatMod(1 + Balance.ObservatoryRange, StatType.Range, MathOperation.Multiply);
		}

		#endregion Bonuses

		#region Save

		[Serializable]
		class PlaceState { public string Id; public double Fallen; public int Level; public List<string> Goals = new(); public List<double> Progress = new(); public List<string> Done = new(); }
		[Serializable]
		class Saved { public List<PlaceState> Places = new(); }

		public string SaveKey => "places";

		public string Save() => JsonUtility.ToJson(new Saved
		{
			Places = states.Select(s => new PlaceState { Id = s.Key, Fallen = s.Value.Fallen, Level = s.Value.Level, Goals = s.Value.Progress.Keys.ToList(), Progress = s.Value.Progress.Values.ToList(), Done = s.Value.Done.ToList() }).ToList(),
		});

		public void Load(string json)
		{
			Saved saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			foreach ((string id, State state) in states)
			{
				PlaceState was = saved.Places?.FirstOrDefault(p => p.Id == id) ?? new PlaceState();
				state.Fallen = double.IsFinite(was.Fallen) ? Math.Max(0, was.Fallen) : 0;
				state.Level = Math.Max(0, was.Level);
				state.Progress.Clear();
				for (int i = 0; i < (was.Goals?.Count ?? 0) && i < (was.Progress?.Count ?? 0); i++) state.Progress[was.Goals[i]] = was.Progress[i];
				state.Done.Clear();
				foreach (string goal in was.Done ?? new()) state.Done.Add(goal);
			}
			stage = round = -1;
			EntityManager.MarkEnhancementsDirty();
			Changed?.Invoke();
		}

		#endregion Save
	}
}
