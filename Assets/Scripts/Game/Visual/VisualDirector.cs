using System.Collections.Generic;
using TowerDefence.Context;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Stats;
using UnityEngine;
using Util.Events;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Everything the game shows beyond its models: listens to what happens, asks Effects for it, and keeps
	/// the light and sky of the zone. GameBootstrap starts it once there's a board. The game never waits for
	/// it, reads it or needs it.
	/// </summary>
	public class VisualDirector : MonoBehaviour
	{
		public static VisualDirector Live { get; private set; }

		const int HitsPerFrame = 7;
		const float LevelEverySeconds = 0.12f;

		public FxParticles Particles { get; private set; }
		public FxLines Lines { get; private set; }
		public BoardMarks Marks { get; private set; }
		public CameraShake Shake { get; private set; }
		public ScreenWash Wash { get; private set; }
		public SceneMood Mood { get; private set; }
		public bool WorldStopped { get; private set; }

		IBoard board;
		int hitsLeft;
		float sinceLevel = 1;
		bool pathsDue;
		string zone;

		/// <summary>Safe to call more than once.</summary>
		public static void Boot()
		{
			if (Live == null) new GameObject("Visuals").AddComponent<VisualDirector>();
		}

		void Awake()
		{
			if (Live != null && Live != this)
			{
				Destroy(gameObject);
				return;
			}
			Particles = new FxParticles(transform);
			Lines = new FxLines(transform);
			Marks = new BoardMarks(transform);
			Shake = new CameraShake();
			Wash = new ScreenWash(transform);
			Mood = new SceneMood(transform);
			Live = this;
		}

		void OnEnable()
		{
			if (Live != this) return;
			Shake.Listen();
			VisualSettings.Changed += OnSettings;
			EntityEventBus.Subscribe(TriggerType.OnHit, OnEntityHit);
			GameEvents.HitLanded += OnHitLanded;
			GameEvents.LineFired += OnLineFired;
			GameEvents.AreaStruck += Effects.Burst;
			GameEvents.StatusChanged += OnStatusChanged;
			GameEvents.StatusHurt += OnStatusHurt;
			GameEvents.EnemyKilled += Effects.Death;
			GameEvents.EnemyLeaked += Effects.CoreHit;
			GameEvents.GemPlaced += OnGemPlaced;
			GameEvents.GemFused += OnGemFused;
			GameEvents.GemLevelled += OnGemLevelled;
			GameEvents.RockPlaced += OnRockPlaced;
			GameEvents.StageCleared += OnStageCleared;
			GameEvents.ZoneCleared += OnZoneCleared;
			GameEvents.Defeated += OnDefeated;
		}

		void OnDisable()
		{
			if (Live != this) return;
			Shake.Unlisten();
			VisualSettings.Changed -= OnSettings;
			EntityEventBus.Unsubscribe(TriggerType.OnHit, OnEntityHit);
			GameEvents.HitLanded -= OnHitLanded;
			GameEvents.LineFired -= OnLineFired;
			GameEvents.AreaStruck -= Effects.Burst;
			GameEvents.StatusChanged -= OnStatusChanged;
			GameEvents.StatusHurt -= OnStatusHurt;
			GameEvents.EnemyKilled -= Effects.Death;
			GameEvents.EnemyLeaked -= Effects.CoreHit;
			GameEvents.GemPlaced -= OnGemPlaced;
			GameEvents.GemFused -= OnGemFused;
			GameEvents.GemLevelled -= OnGemLevelled;
			GameEvents.RockPlaced -= OnRockPlaced;
			GameEvents.StageCleared -= OnStageCleared;
			GameEvents.ZoneCleared -= OnZoneCleared;
			GameEvents.Defeated -= OnDefeated;
			Let(null);
		}

		void OnDestroy()
		{
			if (Live == this) Live = null;
		}

		#region Events

		void OnEntityHit(TriggerContext ctx) => EnemyLook.Of(ctx.Entity)?.Flinch();

		void OnHitLanded(GemInstance gem, EnemyDef def, ddouble amount, bool crit, Vector3 at)
		{
			// Late boards land hundreds of hits a second. Past a few a frame nobody can tell them apart.
			if (hitsLeft <= 0) return;
			hitsLeft--;
			Effects.Impact(gem?.Def.Element ?? ElementType.None, at + new Vector3(0, 0.4f, 0), crit);
		}

		// Told where on the ground; drawn at about the height shots fly.
		void OnLineFired(ElementType element, Vector3 from, Vector3 to) => Effects.Line(element, from + chest, to + chest);
		static readonly Vector3 chest = new Vector3(0, 0.4f, 0);

		void OnStatusChanged(IEntity entity, StatusType status, bool on) => EnemyLook.Of(entity)?.Suffer(status, on);

		void OnStatusHurt(GemInstance gem, EnemyDef def, StatusType status, ddouble amount, Vector3 at)
		{
			if (hitsLeft <= 0) return;
			hitsLeft--;
			Effects.StatusHurt(status, at);
		}

		void OnGemPlaced(GemInstance gem)
		{
			if (Where(gem) is Vector3 at) Effects.GemPlaced(gem, at);
		}

		void OnGemFused(GemInstance gem)
		{
			if (Where(gem) is Vector3 at) Effects.GemFused(gem, at);
		}

		void OnGemLevelled(GemInstance gem)
		{
			// Holding the button levels many times a second.
			if (sinceLevel < LevelEverySeconds || !(Where(gem) is Vector3 at)) return;
			sinceLevel = 0;
			Effects.GemLevelled(gem, at);
		}

		void OnRockPlaced(Vector2Int tile)
		{
			if (board != null) Effects.RockPlaced(board.TileToWorld(tile));
			pathsDue = true;
		}

		void OnStageCleared(int stage) => Effects.StageCleared(Core());
		void OnZoneCleared(int zone) => Effects.ZoneUnlocked(Core());
		void OnDefeated() => Effects.Defeated(Core());

		/// <summary>The top of the plot a gem stands on, or null if it isn't on the board.</summary>
		Vector3? Where(GemInstance gem) => gem != null && gem.OnBoard && board != null ? board.TileToWorld(gem.Tile) + new Vector3(0, ZonePalette.BuildableTop, 0) : null;

		/// <summary>Where every route ends.</summary>
		Vector3 Core()
		{
			if (board?.Routes != null)
			{
				foreach (IReadOnlyList<Vector2Int> route in board.Routes)
				{
					if (route != null && route.Count > 0) return board.TileToWorld(route[route.Count - 1]);
				}
			}
			return Vector3.zero;
		}

		void OnSettings()
		{
			Particles.Resize();
			if (VisualSettings.Quality == VisualQuality.Low) Lines.Clear();
			Mood.ApplyQuality();
		}

		void OnBoardChanged() => pathsDue = true;

		#endregion Events

		void Let(IBoard next)
		{
			if (board != null) board.Changed -= OnBoardChanged;
			board = next;
			if (board != null) board.Changed += OnBoardChanged;
			pathsDue = true;
		}

		void Update()
		{
			if (!ReferenceEquals(board, Game.Board)) Let(Game.Board);
			hitsLeft = HitsPerFrame;
			float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
			sinceLevel += dt;

			IRunLoop run = Game.Run;
			bool stopped = run != null && run.Frozen;
			if (stopped != WorldStopped) pathsDue = true;
			WorldStopped = stopped;
			Particles.NewFrame();
			Particles.SetWorldTime(stopped, run != null ? Mathf.Max(1, run.Speed) : 1);
			if (!stopped) Lines.Tick(dt);
			Wash.Freeze(stopped);
			Wash.Tick(dt);
			Shake.Tick(dt);

			ShowPaths(run, stopped);
			ShowTeams();
			// Without a game in this scene, its sky and light are somebody else's.
			if (run?.Zone != null) Follow(run.Zone.Id);
			Mood.Tick(dt, stopped);
		}

		bool pathsShown;

		/// <summary>The way they'll come, whenever the player is planning rather than watching.</summary>
		void ShowPaths(IRunLoop run, bool stopped)
		{
			bool wanted = board != null && run != null && (stopped || run.Phase == RunPhase.Idle);
			if (wanted == pathsShown && !pathsDue) return;
			pathsDue = false;
			pathsShown = wanted;
			if (wanted)
			{
				Marks.ShowPaths(board, board.Routes);
				Marks.ShowSky(board.SkyRoads);
			}
			else Marks.HidePaths();
		}

		IReadOnlyList<Team> teams;

		/// <summary>The list is a new one whenever anybody moved.</summary>
		void ShowTeams()
		{
			IReadOnlyList<Team> live = board == null ? null : Game.Teams?.Live;
			if (ReferenceEquals(live, teams)) return;
			teams = live;
			Marks.ShowTeams(board, live ?? System.Array.Empty<Team>());
		}

		void Follow(string id)
		{
			if (zone == id) return;
			Mood.Enter(id, instantly: zone == null);
			zone = id;
		}
	}
}
