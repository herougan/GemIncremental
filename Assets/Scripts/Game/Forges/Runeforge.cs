using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Forge, reroll and socket runes: strength for one particular gem, with a bit of luck in it.
	///
	/// Who wears a rune is never stored here. The forge owns every rune; a gem lists the ones it wears
	/// (GemInstance.Runes), and that list is the only record. So a gem that's fused, scrapped or lost simply
	/// stops being a wearer and its runes are free again, with nothing to hand back, nothing to forget and
	/// no way to end up with two. If two gems ever claim one rune, the first keeps it.
	/// </summary>
	public class Runeforge : Player.Forge, IRuneforge
	{
		readonly List<Rune> runes = new();
		public System.Random Random = new();

		public Runeforge() : base(ForgeId.Runeforge, "Runeforge", "Strike a rune, set it in a gem", Rows()) { }

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "rune_capacity", Name = "Rune Rack", Description = "Keep more runes.", Currency = CurrencyKind.Dust, MaxLevel = 30,
				Text = "+{0} rune space", Unit = Unit.Count,
				Price = Price.Grow(8, 1.3), Curve = Curve.Linear(5),
			},
			new NodeRow
			{
				Id = "rune_luck", Name = "Keen Eye", Description = "Better odds of a rare rune.", Currency = CurrencyKind.Dust, UnlockRound = 45, MaxLevel = 40,
				Text = "+{0} rarity",
				Price = Price.Grow(20, 1.25), Curve = Curve.Linear(0.025),
			},
			new NodeRow
			{
				Id = "rune_finder", Name = "Runefinder", Description = "Clearing a stage may turn up a rune.", Currency = CurrencyKind.Dust, UnlockRound = 395, MaxLevel = 20,
				Text = "{0} chance",
				Price = Price.Elites(10, 1.3), Curve = Curve.Linear(0.03),
			},
			new NodeRow
			{
				Id = "rune_power", Name = "Deeper Strokes", Description = "Every line on every rune is stronger.", Currency = CurrencyKind.Dust, UnlockRound = 115,
				Text = "+{0} rune strength",
				Price = Price.Elites(12, 1.24), Curve = Curve.Linear(0.03, 10, 0.1),
			},
			new NodeRow
			{
				Id = "thrift", Name = "Clean Strike", Description = "Forging and rerolling cost less.", Currency = CurrencyKind.Dust, UnlockRound = 675, MaxLevel = 20,
				Text = "-{0} rune cost",
				Price = Price.Elites(15, 1.35), Curve = Curve.Linear(0.02),
			},
			new NodeRow
			{
				Id = "careful_hands", Name = "Careful Hands", Description = "A reroll keeps the rune's best line.", Currency = CurrencyKind.Dust, UnlockRound = 450, MaxLevel = 1,
				Text = "{0} line kept", Unit = Unit.Count,
				Price = Price.Elites(150, 2), Curve = Curve.Linear(1),
			},
			new NodeRow
			{
				Id = "extra_line", Name = "Fine Print", Description = "A new rune may carry one more line.", Currency = CurrencyKind.Dust, UnlockRound = 2595, MaxLevel = 25,
				Text = "{0} chance",
				Price = Price.Elites(25, 1.22), Curve = Curve.Linear(0.02),
			},
			new NodeRow
			{
				Id = "ancient", Name = "Ancient Tongue", Description = "Legendary runes are stronger still.", Currency = CurrencyKind.Dust, UnlockRound = 3195,
				Text = "+{0} legendary strength",
				Price = Price.Elites(40, 1.2), Curve = Curve.Linear(0.05, 10, 0.2),
			},
			new NodeRow
			{
				Id = "chorus", Name = "Rune Chorus", Description = "A gem hits harder for every rune it wears.", Currency = CurrencyKind.Dust, UnlockRound = 4410,
				Text = "+{0} attack for each rune worn", Stat = StatType.Attack, Per = gem => Game.Runeforge is Runeforge forge ? forge.WornIn(gem).Count() : 0,
				Price = Price.Elites(60, 1.18), Curve = Curve.Linear(0.03, 10, 0.1),
			},
		};

		#region Making runes

		public IReadOnlyList<Rune> Runes => runes;
		public int RuneCapacity => RuneTable.StartingCapacity + (int)Value("rune_capacity");
		public ddouble CraftCost => Whole(Balance.DustScale(BestRound) * (ddouble)(RuneTable.CraftElites * Economy));

		double Economy => 1 - Value("thrift");
		static ddouble Whole(ddouble dust) => Math.Max(1, Math.Round((double)dust));
		static int CurrentPower => (int)(BestRound / RuneTable.RoundsPerPower);

		/// <summary>Null, and nothing spent, if there's no room or not enough Dust.</summary>
		public Rune Craft()
		{
			if (!IsOpen || runes.Count >= RuneCapacity || Game.Wallet == null || !Game.Wallet.TrySpend(CurrencyKind.Dust, CraftCost)) return null;
			return Gain();
		}

		/// <summary>A new rune, free. A found one is kept even past capacity: the limit only stops forging.</summary>
		public Rune Gain()
		{
			Rune rune = new Rune { Rarity = RollRarity() };
			RollLines(rune, null);
			runes.Add(rune);
			NotifyChanged();
			GameEvents.RaiseRuneCrafted(rune);
			return rune;
		}

		/// <summary>The chance of each rarity as things stand, common first. For the UI, and for the roll itself.</summary>
		public double[] RarityOdds()
		{
			double luck = 1 + Value("rune_luck");
			double[] odds = RuneTable.RarityWeight.Select((weight, rarity) => weight * Math.Pow(luck, rarity)).ToArray();
			double total = odds.Sum();
			return odds.Select(weight => weight / total).ToArray();
		}

		int RollRarity()
		{
			double[] odds = RarityOdds();
			double roll = Random.NextDouble();
			for (int rarity = 0; rarity < odds.Length; rarity++)
			{
				roll -= odds[rarity];
				if (roll < 0) return rarity;
			}
			return 0;
		}

		void RollLines(Rune rune, RuneAffix keep)
		{
			rune.Power = CurrentPower;
			int count = keep != null ? rune.Affixes.Count : RuneTable.AffixCount[rune.Rarity] + (Random.NextDouble() < Value("extra_line") ? 1 : 0);
			// A reroll never leaves a rune with fewer lines than it came with.
			count = Math.Max(count, rune.Affixes.Count);
			rune.Affixes.Clear();
			if (keep != null) rune.Affixes.Add(keep);
			while (rune.Affixes.Count < count) rune.Affixes.Add(RollLine(rune));
			Describe(rune);
		}

		RuneAffix RollLine(Rune rune)
		{
			List<AffixRow> open = RuneTable.Affixes.Where(row => rune.Affixes.All(affix => affix.Key != row.Key)).ToList();
			int roll = Random.Next(open.Sum(row => row.Weight));
			AffixRow picked = open.First(row => (roll -= row.Weight) < 0);
			return new RuneAffix
			{
				Key = picked.Key, Stat = picked.Stat,
				Element = picked.Elemental ? RuneTable.Elements[Random.Next(RuneTable.Elements.Length)] : ElementType.None,
				Value = (picked.Min + (picked.Max - picked.Min) * Random.NextDouble()) * RuneTable.RarityStrength[rune.Rarity] * (1 + picked.Growth * rune.Power),
			};
		}

		public ddouble RerollCost(Rune rune) =>
			Whole(Balance.DustScale(BestRound) * (ddouble)(RuneTable.CraftElites * RuneTable.RerollShare * (1 + RuneTable.RerollPerRarity * rune.Rarity) * Economy));

		/// <summary>New lines at the strength a rune forged now would have, on the same rune.</summary>
		public bool Reroll(Rune rune)
		{
			if (rune == null || rune.Locked || !runes.Contains(rune)) return false;
			if (Game.Wallet == null || !Game.Wallet.TrySpend(CurrencyKind.Dust, RerollCost(rune))) return false;
			RollLines(rune, Value("careful_hands") > 0 ? BestLine(rune) : null);
			NotifyChanged();
			return true;
		}

		/// <summary>The line that came out strongest for its kind and is worth keeping.</summary>
		static RuneAffix BestLine(Rune rune) => rune.Affixes.OrderByDescending(Quality).FirstOrDefault();
		static double Quality(RuneAffix affix) => RuneTable.Get(affix.Key) is { } row ? affix.Value / row.Max : 0;

		public ddouble MeltValue(Rune rune) =>
			Whole(Balance.DustScale(rune.Power * RuneTable.RoundsPerPower) * (ddouble)(RuneTable.CraftElites * RuneTable.MeltShare[rune.Rarity]) * (ddouble)Economy);

		/// <summary>Refused while the rune is locked or in a gem.</summary>
		public bool Melt(Rune rune)
		{
			if (rune == null || rune.Locked || WornBy(rune) != null || !runes.Remove(rune)) return false;
			Game.Wallet?.Add(CurrencyKind.Dust, MeltValue(rune));
			NotifyChanged();
			return true;
		}

		void Describe(Rune rune)
		{
			double strength = Strength(rune);
			foreach (RuneAffix affix in rune.Affixes)
			{
				if (RuneTable.Get(affix.Key) is { } row) affix.Text = string.Format(row.Text, Units.Show(Unit.Percent, affix.Value * strength), affix.Element);
			}
			List<AffixRow> named = rune.Affixes.OrderByDescending(Quality).Select(affix => RuneTable.Get(affix.Key)).Where(row => row != null).Take(2).ToList();
			rune.Name = named.Count == 0 ? "Blank Rune" : $"{named[0].First} Rune" + (named.Count > 1 ? $" of {named[1].Last}" : "");
		}

		#endregion Making runes

		#region Wearing runes

		static IEnumerable<GemInstance> Owned => Game.Inventory == null ? Array.Empty<GemInstance>() : Game.Inventory.All.Union(Game.Inventory.Overflow ?? Array.Empty<GemInstance>());

		public int SocketsOf(GemInstance gem)
		{
			int tier = Math.Clamp(gem.Def.Tier, 1, RuneTable.SocketsByTier.Length);
			return RuneTable.SocketsByTier[tier - 1] + (gem.Level >= RuneTable.SocketLevel ? 1 : 0) + (int)Game.NodeValue(ForgeId.Architect, "sockets");
		}

		public GemInstance WornBy(Rune rune) => rune == null ? null : Owned.FirstOrDefault(gem => Claims(gem, rune.Uid));

		/// <summary>Runes past a gem's last socket (it lost a level in a fusion, say) don't count as worn.</summary>
		bool Claims(GemInstance gem, string uid)
		{
			int place = gem.Runes.IndexOf(uid);
			return place >= 0 && place < SocketsOf(gem);
		}

		/// <summary>The runes this gem really wears, in socket order.</summary>
		public IEnumerable<Rune> WornIn(GemInstance gem) =>
			gem.Runes.Distinct().Select(uid => runes.Find(rune => rune.Uid == uid)).Where(rune => rune != null && WornBy(rune) == gem);

		/// <summary>Drops whatever the gem lists but doesn't wear, so a stale entry never holds a socket.</summary>
		void Tidy(GemInstance gem)
		{
			List<string> worn = WornIn(gem).Select(rune => rune.Uid).ToList();
			gem.Runes.Clear();
			gem.Runes.AddRange(worn);
		}

		/// <summary>Sets the rune in a free socket, taking it out of any other gem first.</summary>
		public bool Socket(GemInstance gem, Rune rune)
		{
			if (gem == null || rune == null || !runes.Contains(rune) || !Owned.Contains(gem)) return false;
			GemInstance wearer = WornBy(rune);
			if (wearer == gem) return false;
			Tidy(gem);
			if (gem.Runes.Count >= SocketsOf(gem)) return false;
			wearer?.Runes.Remove(rune.Uid);
			gem.Runes.Add(rune.Uid);
			NotifyChanged();
			return true;
		}

		public bool Unsocket(GemInstance gem, Rune rune)
		{
			if (gem == null || rune == null || !gem.Runes.Remove(rune.Uid)) return false;
			NotifyChanged();
			return true;
		}

		double Strength(Rune rune) => (1 + Value("rune_power")) * (rune.Rarity == RuneTable.RarityNames.Length - 1 ? 1 + Value("ancient") : 1);

		/// <summary>Every line that works in this gem right now, with its full amount.</summary>
		IEnumerable<(AffixRow row, double value)> Lines(GemInstance gem)
		{
			if (gem.Runes.Count == 0) yield break;
			foreach (Rune rune in WornIn(gem))
			{
				double strength = Strength(rune);
				foreach (RuneAffix affix in rune.Affixes)
				{
					AffixRow row = RuneTable.Get(affix.Key);
					if (row == null || (affix.Element != ElementType.None && !Share.IsOf(gem.Def, affix.Element))) continue;
					yield return (row, affix.Value * strength);
				}
			}
		}

		// The When lines of each gem, kept from the last refresh: a hit has no time to look through every
		// gem and rune, and GetMods runs for every gem on the field whenever any of this can have changed.
		readonly Dictionary<GemInstance, List<(AffixRow row, double value)>> hitLines = new();

		// Lines on the same stat add up across a gem's runes before they multiply it, so a second rune is
		// worth about as much as the first instead of compounding.
		public override IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (IStatMod mod in base.GetMods(gem)) yield return mod;

			Dictionary<StatType, double> totals = new();
			List<(AffixRow, double)> onHit = new();
			foreach ((AffixRow row, double value) in Lines(gem))
			{
				if (row.When != null) onHit.Add((row, value));
				else totals[row.Stat] = totals.GetValueOrDefault(row.Stat) + value * (row.Per?.Invoke(gem) ?? 1);
			}
			if (onHit.Count > 0) hitLines[gem] = onHit; else hitLines.Remove(gem);
			foreach (KeyValuePair<StatType, double> total in totals) if (total.Value != 0) yield return Mod(total.Key, total.Value);
		}

		protected override double HitMultiplier(GemInstance gem, Damage damage)
		{
			double bonus = 0;
			if (hitLines.TryGetValue(gem, out List<(AffixRow row, double value)> lines))
			{
				foreach ((AffixRow row, double value) in lines) bonus += value * row.When(gem, damage);
			}
			return base.HitMultiplier(gem, damage) * (1 + bonus);
		}

		#endregion Wearing runes

		#region Lifecycle

		public override bool Buy(ForgeNode node, int levels = 1)
		{
			if (!base.Buy(node, levels)) return false;
			foreach (Rune rune in runes) Describe(rune); // Deeper Strokes changes the numbers on all of them
			return true;
		}

		public override void Listen(bool on)
		{
			GameEvents.GemFused -= OnGemFused;
			GameEvents.GemScrapped -= OnGemScrapped;
			GameEvents.StageCleared -= OnStage;
			if (!on) return;
			GameEvents.GemFused += OnGemFused;
			GameEvents.GemScrapped += OnGemScrapped;
			GameEvents.StageCleared += OnStage;
		}

		// The ingredients are gone, so what they wore is already free: this only cleans the result's own list and tells the UI.
		void OnGemFused(GemInstance result)
		{
			Tidy(result);
			hitLines.Clear();
			NotifyChanged();
		}

		void OnGemScrapped(GemInstance gem)
		{
			gem.Runes.Clear();
			hitLines.Remove(gem);
			NotifyChanged();
		}

		void OnStage(int stage)
		{
			double chance = Value("rune_finder");
			if (chance > 0 && Random.NextDouble() < chance) Gain();
		}

		[Serializable]
		class AffixState { public string Key, Element; public double Value; }
		[Serializable]
		class RuneState { public string Uid; public int Rarity, Power; public bool Locked; public List<AffixState> Affixes = new(); }
		[Serializable]
		class RuneforgeState : ForgeState { public List<RuneState> Runes = new(); }

		// Lines are saved by table key and element name rather than as they are, so adding a stat or an
		// element to an enum can't turn an old rune into something else.
		public override string Save() => JsonUtility.ToJson(WriteLevels(new RuneforgeState
		{
			Runes = runes.Select(rune => new RuneState
			{
				Uid = rune.Uid, Rarity = rune.Rarity, Power = rune.Power, Locked = rune.Locked,
				Affixes = rune.Affixes.Select(affix => new AffixState { Key = affix.Key, Element = affix.Element.ToString(), Value = affix.Value }).ToList(),
			}).ToList(),
		}));

		public override void Load(string json)
		{
			RuneforgeState state = string.IsNullOrEmpty(json) ? new RuneforgeState() : JsonUtility.FromJson<RuneforgeState>(json);
			runes.Clear();
			foreach (RuneState saved in state.Runes)
			{
				Rune rune = new Rune { Uid = saved.Uid, Rarity = Math.Clamp(saved.Rarity, 0, RuneTable.RarityNames.Length - 1), Power = saved.Power, Locked = saved.Locked };
				foreach (AffixState line in saved.Affixes)
				{
					AffixRow row = RuneTable.Get(line.Key);
					if (row == null) continue;
					Enum.TryParse(line.Element, out ElementType element);
					rune.Affixes.Add(new RuneAffix { Key = row.Key, Stat = row.Stat, Element = element, Value = line.Value });
				}
				runes.Add(rune);
			}
			ReadLevels(state);
			foreach (Rune rune in runes) Describe(rune);
		}

		#endregion Lifecycle
	}
}
