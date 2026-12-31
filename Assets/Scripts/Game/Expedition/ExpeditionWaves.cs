using System;
using System.Collections.Generic;
using System.Linq;

namespace GemTD
{
	/// <summary>
	/// Who comes in an expedition's fights. WaveComposer's idea on a smaller scale: a wave is one enemy and
	/// at most one other that goes with it, sized to a budget, with a factor on Health taking up what whole
	/// bodies can't. It only uses that class's yardstick (Toughness) and its pairs, not the main game's
	/// rounds, which are paced for a year. The same run and room always bring the same fight.
	/// </summary>
	public static class ExpeditionWaves
	{
		public static int Count(RoomKind room, OmenDef omen = null, int heat = 0) => (room == RoomKind.Boss ? Balance.BossWaves : room == RoomKind.Elite ? Balance.EliteWaves : Balance.FightWaves) + (omen?.Waves ?? 0) + (heat >= Balance.HeatWaveMore ? 1 : 0);

		public static List<List<WaveSpawn>> Compose(int seed, string zone, int act, int row, int lane, RoomKind room, int heat, OmenDef omen = null)
		{
			int depth = act * Balance.ExpeditionRows + row;
			Random random = new(unchecked(seed * 31 + depth * 1009 + lane * 97 + 5));
			List<EnemyDef> pool = EnemyLibrary.All.Where(e => e.Zone == zone && e.Role <= EnemyRole.Special && e.FirstStage <= row + 1 + act * 2).ToList();
			double size = Balance.ExpeditionWaveFirst + (Balance.ExpeditionWaveLast - Balance.ExpeditionWaveFirst) * row / (Balance.ExpeditionRows - 1.0);
			if (depth == 0) size *= Balance.FirstFight;

			List<List<WaveSpawn>> waves = new();
			int count = Count(room, omen, heat);
			List<EnemyDef> leads = pool.OrderBy(_ => random.Next()).ToList();
			for (int i = 0; i < count; i++)
			{
				bool big = i == count - 1 && room != RoomKind.Fight;
				EnemyDef lead = leads[i % leads.Count];
				List<WaveSpawn> wave = big ? Big(zone, room, lead, size, heat, random) : Ordinary(lead, size, heat, random);
				double budget = size * (!big ? 1 : room == RoomKind.Boss ? Balance.BossWaveSize : Balance.EliteWaveSize);
				Settle(wave, budget, depth, heat, big ? 1 : Balance.CommonAttack);
				foreach (WaveSpawn group in wave)
				{
					group.HealthFactor *= (omen?.Health ?? 1) * Math.Pow(Balance.BeyondHealth, Math.Max(0, act - Balance.ExpeditionActs + 1));
					group.GoldFactor *= omen?.Gold ?? 1;
				}
				waves.Add(wave);
			}
			return waves;
		}

		/// <summary>Toughness, and more for whoever is quick: with a handful of gems, time under fire is what decides.</summary>
		static double Worth(EnemyDef def, List<string> affixes = null) => WaveComposer.Toughness(def, affixes) * Math.Pow(Math.Max(1, def.Speed / Balance.ExpeditionWalk), Balance.ExpeditionHaste);

		static List<WaveSpawn> Ordinary(EnemyDef lead, double size, int heat, Random random)
		{
			List<string> affixes = heat >= Balance.HeatWaves && random.NextDouble() < 0.35 ? Affix(lead, random) : new();
			EnemyDef other = WaveComposer.CompanyOf(lead);
			double each = Worth(lead, affixes);
			if (other == null)
			{
				int count = Math.Clamp((int)Math.Round(size / each), 3, Balance.WaveMaxCount);
				return new() { Group(lead, count, affixes, 0, Span(count)) };
			}
			int leads = Math.Clamp((int)Math.Round(size * 0.4 / each), 1, 3);
			int others = Math.Clamp((int)Math.Round((size - leads * each) / Worth(other)), 2, Balance.WaveMaxCount - leads);
			float span = Span(leads + others);
			return new() { Group(lead, leads, affixes, span * 0.2f, span * 0.7f), Group(other, others, null, 0, span) };
		}

		static List<WaveSpawn> Big(string zone, RoomKind room, EnemyDef escort, double size, int heat, Random random)
		{
			EnemyRole role = room == RoomKind.Boss ? EnemyRole.Boss : EnemyRole.Elite;
			EnemyDef head = EnemyLibrary.All.First(e => e.Zone == zone && e.Role == role);
			List<string> affixes = new();
			if (role == EnemyRole.Elite && heat >= Balance.HeatElites) affixes = Affix(head, random);
			// None of the rolled ones fits a boss; the captain's is made to be given.
			if (role == EnemyRole.Boss && heat >= Balance.HeatBosses) affixes.Add("captain");
			int escorts = Math.Clamp((int)Math.Round(size * 0.5 / Worth(escort)), 2, 10);
			float span = Span(escorts + 1);
			return new() { Group(head, 1, affixes, span * 0.15f, 0), Group(escort, escorts, null, 0, span) };
		}

		static List<string> Affix(EnemyDef def, Random random)
		{
			List<EnemyAffix> fitting = EnemyAffixes.All.Where(a => a.Rolls && a.Fits(def)).ToList();
			return fitting.Count == 0 ? new() : new() { fitting[random.Next(fitting.Count)].Id };
		}

		static void Settle(List<WaveSpawn> wave, double budget, int depth, int heat, double bite)
		{
			double toughness = wave.Sum(g => g.Count * Worth(g.Enemy, g.Affixes)), gold = wave.Sum(g => g.Count * g.Enemy.Gold);
			// The factories scale by the main game's round 0, whatever that comes to; this takes it out again.
			double health = Balance.ExpeditionHealth(depth) * Balance.HeatHealth(heat) / (double)Balance.HealthScale(0);
			double attack = Balance.ExpeditionAttack(depth) / (double)Balance.AttackScale(0), pay = Balance.ExpeditionGoldBase * Balance.ExpeditionGold(depth) / (double)Balance.GoldScale(0);
			foreach (WaveSpawn group in wave)
			{
				group.HealthFactor = health * budget / toughness;
				group.AttackFactor = attack * bite;
				group.GoldFactor = pay * budget / gold;
			}
		}

		static float Span(int count) => 2.5f + 0.42f * count;

		static WaveSpawn Group(EnemyDef def, int count, List<string> affixes, float from, float to) => new()
		{
			Enemy = def, Count = count, Affixes = affixes ?? new List<string>(), Offset = from, Period = count > 1 ? (to - from) / (count - 1) : 1f,
		};
	}
}
