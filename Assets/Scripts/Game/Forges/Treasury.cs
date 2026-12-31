using System;
using System.Collections.Generic;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Income. The board, offline and drop rules read gold_gain, offline_rate, offline_cap and boss_dust by
	/// id; the rest pay out from here, by listening to what happens on the field.
	/// </summary>
	public class Treasury : Player.Forge
	{
		/// <summary>What a lucky kill pays, in ordinary kills, before Royal Mint.</summary>
		public const double LuckyPays = 10;

		public System.Random Random = new();

		public Treasury() : base(ForgeId.Treasury, "Treasury", "Gold makes gold", Rows()) { }

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "gold_gain", Name = "Gilded Purse", Description = "Every kill pays more Gold.",
				Text = "+{0} gold",
				Price = Price.Grow(25, 1.6), Curve = Curve.Growing(0.05, 25, 1.15),
			},
			new NodeRow
			{
				Id = "offline_rate", Name = "Night Watch", Description = "Earn more while you're away.", Currency = CurrencyKind.Dust, MaxLevel = 10,
				Text = "+{0} offline earnings",
				Price = Price.Grow(10, 1.9), Curve = Curve.Linear(0.05),
			},
			new NodeRow
			{
				Id = "offline_cap", Name = "Deeper Vault", Description = "Keep earning for longer while you're away.", Currency = CurrencyKind.Dust, MaxLevel = 16,
				Text = "+{0} of offline earnings", Unit = Unit.Hours,
				Price = Price.Grow(12, 1.6), Curve = Curve.Linear(1),
			},
			new NodeRow
			{
				Id = "boss_dust", Name = "Fine Sieve", Description = "Elites and bosses leave more Dust.", UnlockRound = 25, MaxLevel = 60,
				Text = "+{0} dust from elites and bosses",
				Price = Price.Rounds(5, 2.4), Curve = Curve.Linear(0.03, 10, 0.1),
			},
			new NodeRow
			{
				Id = "stage_purse", Name = "Stage Purse", Description = "Clearing a stage pays out minutes of income at once.", UnlockRound = 99, MaxLevel = 40,
				Text = "{0} minutes of income per stage", Unit = Unit.Count,
				Price = Price.Rounds(5, 2.6), Curve = Curve.Linear(0.25, 10, 1),
			},
			new NodeRow
			{
				Id = "lucky_kills", Name = "Lucky Coin", Description = $"A kill may pay {LuckyPays:0} times over.", Currency = CurrencyKind.Dust, UnlockRound = 995, MaxLevel = 40,
				Text = "{0} chance",
				Price = Price.Elites(15, 1.2), Curve = Curve.Linear(0.0025),
			},
			new NodeRow
			{
				Id = "prospecting", Name = "Prospecting", Description = "Every round cleared turns up a little Dust.", UnlockRound = 2270, MaxLevel = 60,
				Text = "+{0} elites' worth of dust per round", Unit = Unit.Count,
				Price = Price.Rounds(5, 2.6), Curve = Curve.Linear(0.02, 10, 0.05),
			},
			new NodeRow
			{
				Id = "mint", Name = "Royal Mint", Description = "Lucky kills pay even more.", Currency = CurrencyKind.Dust, UnlockRound = 3070, MaxLevel = 40,
				Text = "+{0} kills' worth per lucky kill", Unit = Unit.Count,
				Price = Price.Elites(30, 1.15), Curve = Curve.Linear(1, 10, 5),
			},
			new NodeRow
			{
				Id = "bounty", Name = "Bounty", Description = "Elites and bosses pay more Gold.", UnlockRound = 4320, MaxLevel = 60,
				Text = "+{0} gold from elites and bosses",
				Price = Price.Rounds(5, 2), Curve = Curve.Linear(0.1, 10, 0.5),
			},
		};

		public override void Listen(bool on)
		{
			GameEvents.EnemyKilled -= OnKill;
			GameEvents.StageCleared -= OnStage;
			GameEvents.RoundCleared -= OnRound;
			if (!on) return;
			GameEvents.EnemyKilled += OnKill;
			GameEvents.StageCleared += OnStage;
			GameEvents.RoundCleared += OnRound;
		}

		void OnKill(EnemyDef enemy, Vector3 at)
		{
			// The kill itself has been paid already, so this is only what comes on top, counted in kills.
			double extra = enemy.Role == EnemyRole.Elite || enemy.Role == EnemyRole.Boss ? Value("bounty") : 0;
			double chance = Value("lucky_kills");
			if (chance > 0 && Random.NextDouble() < chance) extra += LuckyPays - 1 + Value("mint");
			if (extra <= 0) return;
			Game.Wallet?.Add(CurrencyKind.Gold, Balance.GoldScale(Game.Run?.GlobalRound ?? 0) * (ddouble)(extra * enemy.Gold * Balance.BaseGold * (1 + Value("gold_gain"))));
		}

		void OnStage(int stage)
		{
			double minutes = Value("stage_purse");
			if (minutes > 0 && Game.Run != null) Game.Wallet?.Add(CurrencyKind.Gold, Game.Run.GoldPerMinute * (ddouble)minutes);
		}

		void OnRound(int round)
		{
			double elites = Value("prospecting");
			if (elites > 0) Game.Wallet?.Add(CurrencyKind.Dust, Balance.DustScale(round) * (ddouble)(elites * Balance.EliteDust));
		}
	}
}
