using System;
using System.Collections.Generic;
using TowerDefence.Stats;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Decides who turns up. One wave is one idea ("in every wave you are battling a concept"): a lead
	/// enemy, and at most one other kind that makes the lead's trick matter. The first group is always the
	/// lead's.
	///
	/// Who comes is worked out from the round alone, with no state and no chance, so a retry is the same
	/// fight and the balance simulator sees what the player sees. How strong they are is worked backwards:
	/// every wave has a budget (Balance.RoundSize and the shares), the count is whatever spends it best, and
	/// a factor on Health takes up the rest. So a round's total is a plain curve in g whoever happens to be
	/// in it, which is what makes the economy tunable.
	/// </summary>
	public static class WaveComposer
	{
		#region Who comes with whom

		/// <summary>For enemies whose trick needs company: who that is, and how many leads there are among them.</summary>
		static readonly Dictionary<string, (string with, int leads)> company = new()
		{
			["mushroom_hopper"] = ("thornling", 3), ["weird_shaman"] = ("jungle_spearman", 2),
			["petal_sprite"] = ("tomato_trooper", 4), ["pea_podder"] = ("tomato_trooper", 4), ["corn_cannoneer"] = ("carrot_charger", 3),
			["dust_djinn"] = ("sand_scarab", 4), ["tomb_raider"] = ("mummy", 3),
			["glow_moth"] = ("spitter_mantis", 3), ["bombardier_bug"] = ("worker_ant", 4), ["royal_centipede"] = ("worker_ant", 2),
			["siren"] = ("puffer", 3), ["drowned_sailor"] = ("moray_eel", 4), ["octo_brawler"] = ("reef_crab", 4),
			["coin_mimic"] = ("gilded_statue", 3), ["cherub"] = ("marble_hound", 3), ["column_crawler"] = ("gilded_statue", 4), ["midas_priest"] = ("marble_hound", 3),
			["glacial_snail"] = ("frostling", 2), ["aurora_wisp"] = ("snow_hare", 4),
			["candle_wisp"] = ("attic_rat", 4), ["jack_in_box"] = ("creepy_doll", 4), ["closet_monster"] = ("dust_bunny", 2),
			["smoke_bomber"] = ("security_guard", 3), ["flash_grenadier"] = ("riot_shield", 3), ["sniper"] = ("security_guard", 2), ["the_vip"] = ("security_guard", 2),
			["mineral_miner"] = ("robot_walker", 2), ["missile_bush"] = ("saw_roller", 3), ["shield_projector"] = ("nano_swarm", 2),
			["amalgamate"] = ("homunculus", 3), ["faceless"] = ("amorph", 4), ["stitched_angel"] = ("amalgamate", 3),
			["ember_witch"] = ("brute_demon", 2), ["bone_serpent"] = ("hellhound", 4),
		};

		/// <summary>Who an enemy brings along, or null if it comes on its own.</summary>
		public static EnemyDef CompanyOf(EnemyDef lead) => company.TryGetValue(lead.Id, out var with) ? EnemyLibrary.Get(with.with) : null;

		#endregion Who comes with whom

		#region Rounds

		public enum RoundKind { Ordinary, Captain, Boss }

		public static RoundKind KindOf(int globalRound)
		{
			if ((globalRound + 1) % Balance.RoundsPerZone == 0) return RoundKind.Boss;
			return (globalRound + 1) % Balance.RoundsPerStage == 0 ? RoundKind.Captain : RoundKind.Ordinary;
		}

		public static int ZoneOf(int globalRound) => globalRound / Balance.RoundsPerZone % Balance.ZoneCount;
		public static int WorldOf(int globalRound) => globalRound / Balance.RoundsPerWorld;
		/// <summary>0 the first time through the biomes, when their enemies are still being introduced.</summary>
		public static int LapOf(int globalRound) => globalRound / Balance.RoundsPerLap;
		/// <summary>The stage an enemy is first met in. The table counts in tenths of a biome; the first biome shows its own twice as fast, so there's something new every day from the start.</summary>
		public static int FirstStageOf(EnemyDef def) => IndexOf(def.Zone) == 0 ? def.FirstStage : def.FirstStage * Balance.StagesPerZone / 10;
		public static int StageOf(int globalRound) => globalRound / Balance.RoundsPerStage % Balance.StagesPerZone;

		/// <summary>A round's size in average commons: RoundSize, and a known bit more with a captain or a boss at the end.</summary>
		public static double SizeOf(int globalRound) => Balance.RoundSize(globalRound) * ((Balance.WavesPerRound - 1) * Balance.WaveShare + LastShare(KindOf(globalRound)));

		static double LastShare(RoundKind kind) =>
			kind == RoundKind.Boss ? Balance.BossWaveShare : kind == RoundKind.Captain ? Balance.CaptainWaveShare : Balance.EliteWaveShare;

		static double WaveSize(int globalRound, int wave) =>
			Balance.RoundSize(globalRound) * (wave < Balance.WavesPerRound - 1 ? Balance.WaveShare : LastShare(KindOf(globalRound)));

		/// <summary>
		/// The damage it takes to clear a round for a defence with no particular strengths: every body,
		/// shield, second life and split-off piece, with armour counted for a half physical, half magic
		/// defence and dodging counted in. Regeneration and healing are only estimated. A smooth curve, with
		/// the same step up on every tenth and every hundredth round.
		/// </summary>
		public static ddouble TotalHealth(int globalRound) => Balance.HealthScale(globalRound) * (Balance.BaseHealth * SizeOf(globalRound));

		/// <summary>Gold for clearing a round without a leak, before any bonus.</summary>
		public static ddouble TotalGold(int globalRound) => Balance.GoldScale(globalRound) * (Balance.BaseGold * SizeOf(globalRound));

		#endregion Rounds

		#region Toughness

		/// <summary>
		/// What one of these takes to put down, next to an average common: its Health with everything that
		/// stands in the way of getting through it. The yardstick waves are measured by.
		/// </summary>
		public static double Toughness(EnemyDef def, IReadOnlyList<string> affixes = null)
		{
			double health = def.Health, armour = def.Armour, magic = def.MagicResist, dodge = def.Dodge, shield = def.Shield, regen = def.Regen, extra = 0;
			foreach (string trick in def.Behaviours)
			{
				armour *= EnemyBehaviours.ArmourKept(trick);
				magic *= EnemyBehaviours.ArmourKept(trick);
			}
			if (affixes != null)
			{
				foreach (string id in affixes)
				{
					EnemyAffix affix = EnemyAffixes.Get(id);
					health *= affix.Health;
					armour += affix.Armour;
					magic += affix.MagicResist;
					dodge += affix.Dodge;
					shield += affix.Shield;
					regen += affix.Regen;
				}
				foreach (string id in affixes) foreach (string trick in EnemyAffixes.Get(id).Behaviours) extra += EnemyBehaviours.ExtraHealth(trick, health);
			}
			foreach (string trick in def.Behaviours) extra += EnemyBehaviours.ExtraHealth(trick, health);

			const double secondsUnderFire = 6;
			// Half the hits meet the armour and half the magic resistance: what gets through is the average.
			double through = (Balance.ArmourHalf / (Balance.ArmourHalf + armour) + Balance.ArmourHalf / (Balance.ArmourHalf + magic)) / 2;
			return (health * (1 + shield + regen * secondsUnderFire) + extra) / through / (1 - dodge);
		}

		/// <summary>What one counts for when a wave is filled: how tough it is, and how little time there is to shoot it.</summary>
		static double Trouble(EnemyDef def, IReadOnlyList<string> affixes = null) => Toughness(def, affixes) * (def.Flying ? Balance.FlightToughness : 1);

		#endregion Toughness

		#region Composing

		/// <summary>The groups in one wave (0 to 4). The same round and wave always give the same answer.</summary>
		public static List<WaveSpawn> Compose(int globalRound, int wave)
		{
			globalRound = Math.Max(0, globalRound);
			Dice dice = new Dice(globalRound, wave + 1);
			double size = WaveSize(globalRound, wave);

			List<WaveSpawn> groups = wave == Balance.WavesPerRound - 1
				? LastWave(globalRound, size, ref dice)
				: OrdinaryWave(globalRound, wave, size, ref dice);

			Settle(groups, size);
			return groups;
		}

		/// <summary>Whose idea this wave is: for the "next wave" line in the UI.</summary>
		public static EnemyDef LeadOf(int globalRound, int wave) => wave == Balance.WavesPerRound - 1 ? Compose(globalRound, wave)[0].Enemy : Leads(globalRound)[wave];

		static List<WaveSpawn> OrdinaryWave(int globalRound, int wave, double size, ref Dice dice)
		{
			EnemyDef lead = Leads(globalRound)[wave];
			return Around(lead, RollAffixes(lead, globalRound, ref dice), size, Balance.WaveMinCount);
		}

		/// <summary>A wave with this lead at the head of it, and whoever it brings along, adding up to a size in average commons. For who picks waves by hand.</summary>
		public static List<WaveSpawn> Band(EnemyDef lead, List<string> affixes, double size)
		{
			List<WaveSpawn> groups = Around(lead, affixes, size, 1);
			Settle(groups, size);
			return groups;
		}

		static List<WaveSpawn> Around(EnemyDef lead, List<string> affixes, double size, int least)
		{
			double each = Trouble(lead, affixes);

			if (!company.TryGetValue(lead.Id, out var with))
			{
				int count = Clamp((int)Math.Round(size / each), least, Balance.WaveMaxCount);
				return Arrive(lead, count, affixes, Bunched(lead), 0f);
			}

			// The lead walks in the middle of its company, where its trick does the most.
			EnemyDef other = EnemyLibrary.Get(with.with);
			int leads = Clamp((int)Math.Round(with.leads * Math.Min(1, size / 10)), 1, Math.Max(1, (int)(size * 0.6 / each)));
			double left = Math.Max(size - leads * each, size * 0.35);
			int others = Clamp((int)Math.Round(left / Trouble(other)), Math.Max(2, Balance.WaveMinCount - leads), Balance.WaveMaxCount - leads);
			float span = Span(leads + others);
			List<WaveSpawn> groups = new() { Group(lead, leads, affixes, span * 0.2f, span * 0.7f) };
			groups.Add(Group(other, others, null, 0f, span));
			return groups;
		}

		static List<WaveSpawn> LastWave(int globalRound, double size, ref Dice dice)
		{
			int zone = ZoneOf(globalRound), stage = StageOf(globalRound), lap = LapOf(globalRound);
			RoundKind kind = KindOf(globalRound);
			EnemyDef escort = Leads(globalRound)[0];
			if (company.ContainsKey(escort.Id)) escort = CompanyOf(escort);

			EnemyDef head;
			List<string> affixes = new();
			if (kind == RoundKind.Boss) head = InZone(zone, EnemyRole.Boss);
			else
			{
				head = InZone(zone, EnemyRole.Elite);
				if (lap == 0 && stage < FirstStageOf(head))
				{
					// Not introduced yet: the last zone's elite sees you in. The very first stage of the
					// game hasn't got one, so there the biggest of the pack leads it.
					if (zone > 0) head = InZone(zone - 1, EnemyRole.Elite);
					else
					{
						head = escort;
						affixes.Add("leader");
					}
				}
				if (kind == RoundKind.Captain) affixes.Add("captain");
				// One at most: a giant, shielded elite would leave nothing of the budget for anyone else.
				List<string> rolled = RollAffixes(head, globalRound, ref dice);
				if (rolled.Count > 0) affixes.Add(rolled[0]);
			}

			double left = Math.Max(size - Trouble(head, affixes), size * 0.12);
			int escorts = Clamp((int)Math.Round(left / Trouble(escort)), Balance.WaveMinCount - 1, Balance.WaveMaxCount - 1);
			float span = Span(escorts + 1);
			// Third in line rather than first, so its company is around it from the start.
			return new List<WaveSpawn> { Group(head, 1, affixes, span * 0.15f, 0f), Group(escort, escorts, null, 0f, span) };
		}

		/// <summary>Spends the budget exactly. The counts are whole numbers and got close; this is the rest.</summary>
		static void Settle(List<WaveSpawn> groups, double size)
		{
			double toughness = 0, gold = 0;
			foreach (WaveSpawn group in groups)
			{
				toughness += group.Count * Trouble(group.Enemy, group.Affixes);
				gold += group.Count * group.Enemy.Gold;
			}
			foreach (WaveSpawn group in groups)
			{
				group.HealthFactor = size / toughness;
				group.GoldFactor = size / gold;
			}
		}

		#endregion Composing

		#region Leads

		/// <summary>
		/// The leads of waves 1 to 4, all different once there are enough to choose from. A stage's first
		/// round opens with whoever is new in it, so a trick is met on its own terms before it's one of many.
		/// </summary>
		static EnemyDef[] Leads(int globalRound)
		{
			if (globalRound == leadsFor) return leads;
			int zone = ZoneOf(globalRound), stage = StageOf(globalRound), lap = LapOf(globalRound);
			Dice dice = new Dice(globalRound, 0);

			pool.Clear();
			newcomers.Clear();
			foreach (EnemyDef def in EnemyLibrary.All)
			{
				if (def.Role > EnemyRole.Special || IndexOf(def.Zone) != zone) continue;
				if (lap == 0 && FirstStageOf(def) > stage) continue;
				pool.Add(def);
				if (lap == 0 && stage > 0 && FirstStageOf(def) == stage) newcomers.Add(def);
			}
			// The first stage of the game only knows two enemies; later zones fill up with old acquaintances.
			int returning = Math.Max(0, 4 - pool.Count);
			if (returning == 0 && dice.Chance(Balance.ReturningChance)) returning = 1;
			if (zone == 0 && lap == 0) returning = 0;

			EnemyDef[] result = new EnemyDef[Balance.WavesPerRound - 1];
			for (int i = pool.Count - 1; i > 0; i--)
			{
				int other = dice.Below(i + 1);
				(pool[i], pool[other]) = (pool[other], pool[i]);
			}
			// Every newcomer to the front in that first round, and often enough for the rest of the stage.
			for (int i = newcomers.Count - 1; i >= 0; i--)
			{
				if (globalRound % Balance.RoundsPerStage != 0 && !dice.Chance(0.5)) continue;
				pool.Remove(newcomers[i]);
				pool.Insert(0, newcomers[i]);
			}
			for (int i = 0; i < result.Length; i++) result[i] = pool[i % pool.Count];
			for (int i = 0; i < returning; i++) result[result.Length - 1 - i] = Returning(zone, lap, result, ref dice);

			leadsFor = globalRound;
			return leads = result;
		}

		// The last answer: the four waves of a round, and the UI, all ask for the same one.
		static int leadsFor = -1;
		static EnemyDef[] leads;
		static readonly List<EnemyDef> pool = new(), newcomers = new();

		/// <summary>A common from an earlier zone, or in later Worlds from any other.</summary>
		static EnemyDef Returning(int zone, int lap, EnemyDef[] taken, ref Dice dice)
		{
			int zones = lap > 0 ? Balance.ZoneCount - 1 : zone;
			while (true)
			{
				int from = dice.Below(zones);
				if (from >= zone) from++;
				int skip = dice.Below(5);
				foreach (EnemyDef def in EnemyLibrary.All)
				{
					if (def.Role != EnemyRole.Common || IndexOf(def.Zone) != from || skip-- > 0) continue;
					if (Array.IndexOf(taken, def) < 0) return def;
					break;
				}
			}
		}

		static readonly Dictionary<string, int> zoneIndex = new()
		{
			["forest"] = 0, ["orchard"] = 1, ["desert"] = 2, ["hive"] = 3, ["ocean"] = 4, ["marble"] = 5,
			["ice"] = 6, ["haunted"] = 7, ["security"] = 8, ["techno"] = 9, ["false_beings"] = 10, ["hell"] = 11,
		};
		static int IndexOf(string zone) => zoneIndex[zone];

		static EnemyDef InZone(int zone, EnemyRole role)
		{
			foreach (EnemyDef def in EnemyLibrary.All) if (def.Role == role && IndexOf(def.Zone) == zone) return def;
			throw new KeyNotFoundException($"Zone {zone} has no {role}");
		}

		#endregion Leads

		#region Affixes

		static List<string> RollAffixes(EnemyDef def, int globalRound, ref Dice dice)
		{
			List<string> rolled = new();
			int world = WorldOf(globalRound);
			if (world == 0) return rolled;
			double chance = Balance.AffixChance + Balance.AffixChancePerWorld * (world - 1);
			for (int i = 0; i < 2; i++, chance /= 2)
			{
				if (!dice.Chance(chance)) continue;
				EnemyAffix affix = EnemyAffixes.All[dice.Below(EnemyAffixes.All.Count)];
				if (!affix.Rolls || !affix.Fits(def) || rolled.Contains(affix.Id)) continue;
				rolled.Add(affix.Id);
				// Two that both pile on health would leave a wave of six too tough for its budget.
				if (rolled.Count == 2 && Toughness(def, rolled) > 2.2 * Toughness(def)) rolled.RemoveAt(1);
			}
			return rolled;
		}

		#endregion Affixes

		#region Arriving

		static float Span(int count)
		{
			float t = (count - Balance.WaveMinCount) / (float)(Balance.WaveMaxCount - Balance.WaveMinCount);
			return Balance.WaveSecondsSmall + (Balance.WaveSecondsLarge - Balance.WaveSecondsSmall) * Math.Max(0f, Math.Min(1f, t));
		}

		static WaveSpawn Group(EnemyDef def, int count, List<string> affixes, float from, float to) => new WaveSpawn
		{
			Enemy = def, Count = count, Affixes = affixes ?? new List<string>(), Offset = from,
			Period = count > 1 ? (to - from) / (count - 1) : 1f,
		};

		/// <summary>Packs and swarms come in bunches; everyone else in an even line.</summary>
		static bool Bunched(EnemyDef def)
		{
			if (def.Body == "quadruped" || def.Health < 0.5) return true;
			foreach (string trick in def.Behaviours)
			{
				string key = BehaviourSpec.Of(trick).Key;
				if (key == "pack" || key == "merge" || key == "grief") return true;
			}
			return false;
		}

		const int BunchSize = 4;
		const float WithinBunch = 0.3f;

		static List<WaveSpawn> Arrive(EnemyDef def, int count, List<string> affixes, bool bunched, float from)
		{
			float span = Span(count);
			if (!bunched) return new List<WaveSpawn> { Group(def, count, affixes, from, from + span) };

			int bunches = (count + BunchSize - 1) / BunchSize;
			float between = (span - (BunchSize - 1) * WithinBunch) / Math.Max(1, bunches - 1);
			List<WaveSpawn> groups = new();
			for (int i = 0; i < bunches; i++)
			{
				int size = count / bunches + (i < count % bunches ? 1 : 0);
				groups.Add(new WaveSpawn { Enemy = def, Count = size, Affixes = affixes, Offset = from + i * between, Period = WithinBunch });
			}
			return groups;
		}

		#endregion Arriving

		#region For the simulator

		/// <summary>One group as it will actually be on the field.</summary>
		public class GroupFacts
		{
			public EnemyDef Enemy;
			public int Wave, Count;
			public IReadOnlyList<string> Affixes;
			/// <summary>Per body, scaled to the round. Health is the plain pool, without shields or what splits off.</summary>
			public ddouble Health, Gold, CoreDamage;
			/// <summary>Everything that has to be done to one body, counted as in TotalHealth.</summary>
			public ddouble DamageNeeded;
			public double Speed, Armour, MagicResist, Dodge, ShieldShare, RegenShare;
			public bool Flying;
			/// <summary>When the first and last of them set out, in seconds from the start of the wave.</summary>
			public float First, Last;
		}

		/// <summary>Every group of every wave in a round, with the numbers it will spawn with.</summary>
		public static List<GroupFacts> Breakdown(int globalRound)
		{
			List<GroupFacts> facts = new();
			ddouble health = Balance.HealthScale(globalRound) * Balance.BaseHealth, gold = Balance.GoldScale(globalRound) * Balance.BaseGold,
				attack = Balance.AttackScale(globalRound) * Balance.BaseAttack;
			for (int wave = 0; wave < Balance.WavesPerRound; wave++)
			{
				foreach (WaveSpawn group in Compose(globalRound, wave))
				{
					EnemyDef def = group.Enemy;
					GroupFacts fact = new GroupFacts
					{
						Enemy = def, Wave = wave, Count = group.Count, Affixes = group.Affixes,
						Speed = def.Speed, Armour = def.Armour, MagicResist = def.MagicResist, Dodge = def.Dodge, ShieldShare = def.Shield, RegenShare = def.Regen,
						Flying = def.Flying, First = group.Offset, Last = group.Offset + (group.Count - 1) * group.Period,
						Gold = gold * (def.Gold * group.GoldFactor),
						DamageNeeded = health * (Toughness(def, group.Affixes) * group.HealthFactor),
					};
					double pool = def.Health * group.HealthFactor, bite = def.Attack;
					foreach (string id in group.Affixes)
					{
						EnemyAffix affix = EnemyAffixes.Get(id);
						pool *= affix.Health;
						bite *= affix.Attack;
						fact.Speed *= affix.Speed;
						fact.Armour += affix.Armour;
						fact.MagicResist += affix.MagicResist;
						fact.Dodge += affix.Dodge;
						fact.ShieldShare += affix.Shield;
						fact.RegenShare += affix.Regen;
					}
					fact.Health = health * pool;
					fact.CoreDamage = attack * bite;
					facts.Add(fact);
				}
			}
			return facts;
		}

		#endregion For the simulator

		/// <summary>SplitMix64: the same numbers on every machine and in every version of Unity, which UnityEngine.Random and System.Random don't promise.</summary>
		struct Dice
		{
			ulong state;
			public Dice(int round, int salt) => state = (ulong)(uint)round * 0x9E3779B97F4A7C15UL ^ (ulong)(uint)salt * 0xD1B54A32D192ED03UL;

			ulong Next()
			{
				ulong z = state += 0x9E3779B97F4A7C15UL;
				z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
				z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
				return z ^ (z >> 31);
			}

			public int Below(int n) => (int)(Next() % (ulong)n);
			public bool Chance(double p) => (Next() >> 11) * (1.0 / (1UL << 53)) < p;
		}

		static int Clamp(int value, int low, int high) => Math.Max(low, Math.Min(high, value));
	}
}
