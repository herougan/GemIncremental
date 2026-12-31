using TowerDefence.Context;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Stats;
using Util.Events;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// What fighting pays. Gold comes from the dead Monster's own Reward stat, so splits, affixes and
	/// gold-making gems are all in it already, times the Treasury. Dust comes from elites and bosses.
	/// Prisms come from the first clear of each stage.
	/// </summary>
	public class Bounties : ISaveable
	{
		readonly IWallet wallet;
		int stagesPaid;

		public Bounties(IWallet wallet) => this.wallet = wallet;

		public void Listen()
		{
			EntityEventBus.Unsubscribe(TriggerType.OnDeath, PayGold);
			EntityEventBus.Subscribe(TriggerType.OnDeath, PayGold);
			GameEvents.EnemyKilled += (def, _) => PayDust(def);
			GameEvents.StageCleared += PayFirstClear;
		}

		/// <summary>The entity bus is static and outlives a scene; GameEvents clears itself.</summary>
		public void Stop() => EntityEventBus.Unsubscribe(TriggerType.OnDeath, PayGold);

		void PayGold(TriggerContext ctx)
		{
			if (ctx.Entity is not Monster) return;
			ddouble reward = ctx.Entity.GetStat(StatType.Reward);
			if (reward > 0) wallet.Add(CurrencyKind.Gold, reward * (Balance.GoldGain * Underfoot.GoldFactor(ctx.Entity) * Teams.GoldFactor(ctx.Entity)));
		}

		void PayDust(EnemyDef def)
		{
			int round = Game.Run?.GlobalRound ?? 0;
			// The elite that closes a stage is its captain.
			bool captain = round % Balance.RoundsPerStage == Balance.RoundsPerStage - 1;
			double worth = def.Role == EnemyRole.Boss ? Balance.BossDust : def.Role != EnemyRole.Elite ? 0 : captain ? Balance.CaptainDust : Balance.EliteDust;
			if (worth <= 0) return;
			wallet.Add(CurrencyKind.Dust, Balance.DustScale(round) * (ddouble)(worth * (1 + Game.NodeValue(ForgeId.Treasury, "boss_dust")) * (1 + Places.Gift(PlaceTable.Market))));
		}

		void PayFirstClear(int globalStage)
		{
			// Stages are only ever opened in order, so one number remembers them all, and farming one again pays nothing.
			if (globalStage < stagesPaid) return;
			for (; stagesPaid <= globalStage; stagesPaid++)
			{
				wallet.Add(CurrencyKind.Prism, stagesPaid % Balance.StagesPerZone == Balance.StagesPerZone - 1 ? Balance.ZonePrisms : stagesPaid % Balance.StagesPerPrism == 0 ? Balance.StagePrisms : 0);
			}
		}

		public string SaveKey => "bounties";
		public string Save() => Json.Write(new JsonMap { ["stagesPaid"] = stagesPaid });
		public void Load(string json) => stagesPaid = Json.ReadMap(json).Int("stagesPaid");
	}
}
