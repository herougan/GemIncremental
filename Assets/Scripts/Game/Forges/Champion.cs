using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// One gem the player believes in. Whatever falls within its reach teaches it something; each level makes it stronger and
	/// brings a Valor to spend on what kind of champion it is: a fighter, or one who makes the others better. The levels
	/// belong to the title, not the gem, so naming another costs nothing, and a champion that's fused passes it on.
	/// </summary>
	public class Champion : Player.Forge, IChampion
	{
		static Champion now;
		string uid;
		GemInstance gem;
		public int Level { get; private set; }
		public double Learned { get; private set; }
		public event Action<int> Levelled;

		public Champion() : base(ForgeId.Champion, "Hall of Champions", "One gem to look up to", Rows()) { }

		public static double Needs(int level) => Balance.ChampionFirst + Balance.ChampionMore * level * level;
		public double NextAt => Needs(Level);

		public GemInstance Gem
		{
			get
			{
				if (uid == null || Game.Inventory == null) return null;
				if (gem == null || gem.Uid != uid) gem = Game.Inventory.All.FirstOrDefault(g => g.Uid == uid);
				return gem;
			}
		}

		public bool Name(GemInstance chosen)
		{
			if (!IsOpen || chosen == null || chosen == Gem) return false;
			uid = chosen.Uid;
			gem = chosen;
			NotifyChanged();
			return true;
		}

		static double IsIt(GemInstance gem) => now?.Gem != null && now.Gem == gem ? 1 : 0;
		static double BesideIt(GemInstance gem) => now?.Gem is { OnBoard: true } it && gem.OnBoard && TeamTable.Touch(it.Tile, gem.Tile) ? 1 : 0;
		static double BehindIt(GemInstance gem) => now?.Gem is { OnBoard: true } it && it != gem ? 1 : 0;

		static IEnumerable<NodeRow> Rows()
		{
			NodeRow Talent(string id, string name, string description, string text, double step, int every, double lump, int most = 0, string icon = null) => new()
			{
				Id = id, Name = name, Description = description, Text = text, Icon = icon, Currency = CurrencyKind.Valor, MaxLevel = most,
				Price = Price.List(1, 2), Curve = Curve.Linear(step, every, lump),
			};
			NodeRow With(NodeRow row, StatType stat, Func<GemInstance, double> per) { row.Stat = stat; row.Per = per; return row; }
			NodeRow edge = Talent("champ_slayer", "Giant's Bane", "The champion goes for the big ones.", "+{0} champion damage to elites and bosses", 0.3, 5, 0.5, icon: "giant_slayer");
			edge.When = (gem, hit) => IsIt(gem) * Share.IsBig(gem, hit);
			return new[]
			{
				With(Talent("champ_might", "Might", "The champion hits harder.", "+{0} champion attack", 0.4, 5, 1, icon: "attack"), StatType.Attack, IsIt),
				With(Talent("champ_haste", "Quick Wrist", "The champion attacks faster.", "+{0} champion attack speed", 0.04, 0, 0, 10, icon: "attack_speed"), StatType.AttackSpeed, IsIt),
				With(Talent("champ_critical", "Killer Instinct", "The champion's critical hits do more.", "+{0} champion critical damage", 0.5, 5, 1, icon: "crit_damage"), StatType.CritDamage, IsIt),
				edge,
				With(Talent("champ_banner", "Battle Cry", "Gems that touch the champion hit harder.", "+{0} attack beside the champion", 0.25, 5, 0.5, icon: "kinship"), StatType.Attack, BesideIt),
				With(Talent("champ_inspire", "Living Legend", "Every other gem looks up to it.", "+{0} attack for the others", 0.1, 5, 0.2, icon: "chorus"), StatType.Attack, BehindIt),
				Talent("captain", "Team Captain", "Gem teams do more, as long as there's a champion.", "+{0} team effects", 0.04, 0, 0, 15, icon: "medley"),
				Talent("champ_study", "Quick Study", "The champion learns more from everyone who falls.", "+{0} learned", 0.1, 0, 0, 20, icon: "swift_study"),
			};
		}

		/// <summary>Gives all Valor back, to spend differently.</summary>
		public void Forget()
		{
			foreach (ForgeNode node in AllNodes) node.Level = 0;
			if (Game.Wallet != null)
			{
				Game.Wallet.TrySpend(CurrencyKind.Valor, Game.Wallet.Get(CurrencyKind.Valor));
				Game.Wallet.Add(CurrencyKind.Valor, Level);
			}
			NotifyChanged();
		}

		public override IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (IStatMod mod in base.GetMods(gem)) yield return mod;
			if (Level > 0 && IsIt(gem) > 0) yield return Mod(StatType.Attack, Level * Balance.ChampionPerLevel);
		}

		public override void Listen(bool on)
		{
			if (on)
			{
				now = this;
				Game.Champion = this;
				GameEvents.EnemyKilled += OnKill;
				GameEvents.GemFused += OnFused;
				return;
			}
			if (now == this) now = null;
			if (ReferenceEquals(Game.Champion, this)) Game.Champion = null;
			GameEvents.EnemyKilled -= OnKill;
			GameEvents.GemFused -= OnFused;
		}

		/// <summary>The one made of the champion is the champion.</summary>
		void OnFused(GemInstance made)
		{
			if (uid == null || Game.Inventory == null || Game.Inventory.All.Any(g => g.Uid == uid)) return;
			uid = made.Uid;
			gem = made;
			NotifyChanged();
		}

		void OnKill(EnemyDef enemy, Vector3 at)
		{
			if (!IsOpen || Gem is not { OnBoard: true } it) return;
			double reach = it.Def.Shape == AttackShape.Support ? it.Def.Auras.Select(a => (double)a.Radius).DefaultIfEmpty(2).Max()
				: GemFactory.TowerOf(it) is Tower tower ? (double)tower.GetStat(StatType.Range) : it.Def.Range;
			double x = at.x - it.X, z = at.z - it.Y;
			if (x * x + z * z > reach * reach) return;
			Learned += (enemy.Role switch { EnemyRole.Boss => 100, EnemyRole.Elite => 10, _ => 1 }) * (1 + Value("champ_study")) * (1 + Game.NodeValue(ForgeId.Dawn, "dawn_legend"));
			if (Learned < NextAt) return;
			while (Learned >= NextAt)
			{
				Learned -= NextAt;
				Level++;
				Game.Wallet?.Add(CurrencyKind.Valor, 1);
			}
			NotifyChanged();
			Levelled?.Invoke(Level);
		}

		[Serializable]
		class ChampionState : ForgeState { public string Uid; public int Level; public double Learned; }

		public override string Save() => JsonUtility.ToJson(WriteLevels(new ChampionState { Uid = uid, Level = Level, Learned = Learned }));

		public override void Load(string json)
		{
			ChampionState state = string.IsNullOrEmpty(json) ? new ChampionState() : JsonUtility.FromJson<ChampionState>(json) ?? new ChampionState();
			uid = string.IsNullOrEmpty(state.Uid) ? null : state.Uid;
			gem = null;
			Level = Math.Max(0, state.Level);
			Learned = double.IsFinite(state.Learned) ? Math.Max(0, state.Learned) : 0;
			ReadLevels(state);
		}
	}
}
