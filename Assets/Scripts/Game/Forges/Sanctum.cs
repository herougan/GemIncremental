using System.Collections.Generic;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// The Core: surviving a leak, and turning its state into strength. The run loop reads core_health,
	/// core_regen, thorn_pulse and second_chance by id.
	/// </summary>
	public class Sanctum : Player.Forge
	{
		bool leaked;

		public Sanctum() : base(ForgeId.Sanctum, "Core Sanctum", "Hold the line", Rows()) { }

		static IEnumerable<NodeRow> Rows() => new[]
		{
			// Enemy attack climbs 1.1x per 10 rounds, slowly enough that this keeps up with a small share of the Gold.
			new NodeRow
			{
				Id = "core_health", Name = "Thicker Walls", Description = "The Core can take more, though every leak still costs it a small share.",
				Text = "+{0} Core health",
				Price = Price.Grow(10, 1.22), Curve = Curve.Growing(0.1, 25, 1.3),
			},
			new NodeRow
			{
				Id = "core_regen", Name = "Slow Mending", Description = "The Core heals while it stands.", Currency = CurrencyKind.Dust, UnlockRound = 10, MaxLevel = 40,
				Text = "{0} of its health back each second",
				Price = Price.Grow(8, 1.25), Curve = Curve.Linear(0.0002, 10, 0.0005),
			},
			new NodeRow
			{
				Id = "thorn_pulse", Name = "Thorn Pulse", Description = "An enemy reaching the Core sets off a blast that hurts all the others.", Currency = CurrencyKind.Dust, UnlockRound = 91, MaxLevel = 30,
				Text = "{0} of each enemy's health",
				Price = Price.Elites(10, 1.25), Curve = Curve.Linear(0.004, 10, 0.01),
			},
			new NodeRow
			{
				Id = "second_chance", Name = "Second Chance", Description = "Once a stage, the Core comes back instead of breaking.", Currency = CurrencyKind.Dust, UnlockRound = 210, MaxLevel = 10,
				Text = "back with {0} health",
				Price = Price.Elites(40, 1.6), Curve = Curve.Linear(0.1),
			},
			new NodeRow
			{
				Id = "last_stand", Name = "Last Stand", Description = "The more hurt the Core is, the harder every gem fights.", Currency = CurrencyKind.Dust, UnlockRound = 870, MaxLevel = 40,
				Text = "up to +{0} damage", When = Share.CoreLost,
				Price = Price.Elites(20, 1.2), Curve = Curve.Linear(0.05, 10, 0.25),
			},
			new NodeRow
			{
				Id = "hallowed_ground", Name = "Hallowed Ground", Description = "Gems close to the Core hit harder.", UnlockRound = 1605, MaxLevel = 100,
				Text = "+{0} attack near the Core", Stat = StatType.Attack, Per = Share.NearCore,
				Price = Price.Rounds(5, 2.2), Curve = Curve.Linear(0.02, 10, 0.1),
			},
			new NodeRow
			{
				Id = "flawless", Name = "Flawless", Description = "A round with no leaks pays extra.", UnlockRound = 2065, MaxLevel = 50,
				Text = "+{0} of a minute's income per round",
				Price = Price.Rounds(5, 2.4), Curve = Curve.Linear(0.01, 10, 0.05),
			},
			new NodeRow
			{
				Id = "vigil", Name = "Vigil", Description = "While the Core is unhurt, every gem hits harder.", Currency = CurrencyKind.Dust, UnlockRound = 3460,
				Text = "+{0} damage while the Core is whole", When = Share.CoreWhole,
				Price = Price.Elites(40, 1.17), Curve = Curve.Linear(0.03, 10, 0.1),
			},
			new NodeRow
			{
				Id = "beacon", Name = "Beacon", Description = "Gems close to the Core attack faster.", Currency = CurrencyKind.Dust, UnlockRound = 3855, MaxLevel = 40,
				Text = "+{0} attack speed near the Core", Stat = StatType.AttackSpeed, Per = Share.NearCore,
				Price = Price.Elites(60, 1.15), Curve = Curve.Linear(0.005, 10, 0.02),
			},
		};

		public override void Listen(bool on)
		{
			GameEvents.RoundStarted -= OnRoundStarted;
			GameEvents.EnemyLeaked -= OnLeak;
			GameEvents.RoundCleared -= OnRoundCleared;
			if (!on) return;
			GameEvents.RoundStarted += OnRoundStarted;
			GameEvents.EnemyLeaked += OnLeak;
			GameEvents.RoundCleared += OnRoundCleared;
		}

		void OnRoundStarted(int round) => leaked = false;
		void OnLeak(EnemyDef enemy, Vector3 at) => leaked = true;

		void OnRoundCleared(int round)
		{
			double minutes = Value("flawless");
			if (minutes > 0 && !leaked && Game.Run != null) Game.Wallet?.Add(CurrencyKind.Gold, Game.Run.GoldPerMinute * (ddouble)minutes);
			leaked = false;
		}
	}
}
