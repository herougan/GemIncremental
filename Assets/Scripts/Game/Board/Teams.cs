using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Manager;
using TowerDefence.Stats;
using Player;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// The teams standing on the board and what they do: three gems of an element that touch make one, six double it. What a
	/// team gives its own gems goes in as stats; what it does to enemies happens here, twice a second.
	/// </summary>
	public class Teams : ITeams, ISaveable, IGemEnhancement
	{
		static Teams now;

		Board board;
		List<Team> live = new();
		readonly Dictionary<GemInstance, List<Team>> of = new();
		/// <summary>The furthest step each has ever been brought to.</summary>
		readonly Dictionary<ElementType, int> best = new();

		public IReadOnlyList<Team> Live => live;
		public int Best(TeamDef team) => best.GetValueOrDefault(team.Element);
		public event Action Changed;
		public event Action<Team, bool> Lit;

		public Teams()
		{
			if (now != null)
			{
				EntityManager.UnregisterEnhancementSystem(now);
				TickManager.OnTick -= now.Step;
			}
			now = this;
			EntityManager.RegisterEnhancementSystem(this);
			TickManager.OnTick += Step;
		}

		/// <summary>For the other modes, which pay nothing for a first time.</summary>
		public Teams MeetAll()
		{
			foreach (TeamDef team in TeamTable.All) best[team.Element] = 2;
			return this;
		}

		public void Attach(Board board)
		{
			this.board = board;
			board.Changed += Look;
			Look();
		}

		#region Who stands together

		static IEnumerable<GemInstance> Placed => Game.Inventory?.OnBoard ?? Enumerable.Empty<GemInstance>();

		string stood = "";
		readonly List<(ElementType, int)> were = new();

		void Look()
		{
			// Only when somebody moved: every gem on the board is worked out anew for it.
			string who = string.Join(",", Placed.Select(g => $"{g.Uid}{g.DefId}{g.X}.{g.Y}").OrderBy(u => u, StringComparer.Ordinal));
			if (who == stood) return;
			stood = who;
			were.Clear();
			were.AddRange(live.Where(t => t.Step > 0).Select(t => (t.Def.Element, t.Step)));
			live = TeamTable.Find(Placed.Select(g => (g, g.Tile)));
			of.Clear();
			foreach (Team team in live)
			{
				foreach (GemInstance gem in team.Gems)
				{
					if (!of.TryGetValue(gem, out List<Team> mine)) of[gem] = mine = new List<Team>();
					mine.Add(team);
				}
			}
			EntityManager.MarkEnhancementsDirty();
			foreach (Team team in live)
			{
				if (team.Step == 0 || were.Any(w => w.Item1 == team.Def.Element && w.Item2 >= team.Step)) continue;
				bool first = team.Step > Best(team.Def);
				if (first)
				{
					for (int step = Best(team.Def) + 1; step <= team.Step; step++) Rewards.Pay(FirstTime(step), GrantReason.Quest, "team_" + team.Def.Element);
					best[team.Def.Element] = team.Step;
				}
				Lit?.Invoke(team, first);
			}
			Changed?.Invoke();
		}

		/// <summary>For making a team of an element for the first time, and for doubling it.</summary>
		public static Reward FirstTime(int step) => new() { Currency = CurrencyKind.Prism, Amount = step == 1 ? Balance.TeamPrisms : Balance.TeamDoublePrisms };

		public IEnumerable<Team> Of(GemInstance gem) => gem != null && of.TryGetValue(gem, out List<Team> mine) ? mine : Enumerable.Empty<Team>();

		public List<Team> With(GemInstance gem, Vector2Int tile)
		{
			if (gem == null) return new();
			GemInstance there = Placed.FirstOrDefault(g => g != gem && g.Tile == tile);
			IEnumerable<(GemInstance, Vector2Int)> then = Placed.Where(g => g != gem && g != there).Select(g => (g, g.Tile)).Append((gem, tile));
			if (there != null && gem.OnBoard) then = then.Append((there, gem.Tile)); // The two swap.
			return TeamTable.Find(then).Where(t => t.Gems.Contains(gem)).ToList();
		}

		#endregion Who stands together

		#region What they do

		public IEnumerable<IStatMod> GetMods(IEntity entity) => entity is Tower { Gem: not null } tower ? GetMods(tower.Gem) : Array.Empty<IStatMod>();

		public IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			if (!of.TryGetValue(gem, out List<Team> mine)) yield break;
			foreach (Team team in mine)
			{
				if (team.Step == 0) continue;
				double value = team.Def.Value * team.Step;
				switch (team.Def.Element)
				{
					case ElementType.Nature: yield return new StatMod(1 + value, StatType.Attack, MathOperation.Multiply); break;
					case ElementType.Electric: yield return new StatMod(value, StatType.AttackSpeed, MathOperation.Percent); break;
					case ElementType.Light: yield return new StatMod(value, StatType.CritChance, MathOperation.Add); break;
					case ElementType.Metal: yield return new StatMod(value, StatType.CritDamage, MathOperation.Add); break;
				}
			}
		}

		float owed;
		int turn;

		void Step(float dt)
		{
			owed += dt;
			if (owed < Balance.StatusTick - 0.001f) return;
			float seconds = owed;
			owed = 0;
			turn++;
			foreach (Team team in live) if (team.Step > 0 && team.Def.Around) Reach(team, seconds);
			// The rounds a team's blow ended may have changed who stands where; the next turn sees to it.
		}

		static bool Near(Team team, Vector3 at)
		{
			foreach (GemInstance gem in team.Gems)
			{
				float x = gem.X - at.x, z = gem.Y - at.z;
				if (x * x + z * z <= Balance.TeamReach * Balance.TeamReach) return true;
			}
			return false;
		}

		void Reach(Team team, float seconds)
		{
			ElementType element = team.Def.Element;
			if (element == ElementType.Gold || (element == ElementType.Water && turn % Balance.UndertowTurns != 0)) return;
			double value = team.Def.Value * team.Step;

			Tower lead = null;
			ddouble attack = 0, most = -1;
			foreach (GemInstance gem in team.Gems)
			{
				if (GemFactory.TowerOf(gem) is not Tower tower || tower.HasLeftField) continue;
				ddouble its = tower.GetStat(StatType.Attack);
				attack += its;
				if (its > most) { most = its; lead = tower; }
			}
			if (lead == null) return;

			List<Battlefield.Walker> near = Battlefield.Borrow();
			IReadOnlyList<Battlefield.Walker> walkers = Battlefield.Walkers;
			for (int i = 0; i < walkers.Count; i++) if (walkers[i].CanBeHit && walkers[i].Transform != null && Near(team, walkers[i].Position)) near.Add(walkers[i]);
			foreach (Battlefield.Walker walker in near)
			{
				if (!walker.CanBeHit) continue;
				switch (element)
				{
					case ElementType.Fire: Hurt(walker, lead, attack * (ddouble)(value * seconds), StatusType.Burn, element); break;
					case ElementType.Poison: Hurt(walker, lead, attack * (ddouble)(value * seconds), StatusType.Poison, element); break;
					// A little longer than until the next turn, so it holds for as long as they're near.
					case ElementType.Ice: walker.Monster.ApplyStatus(StatusType.Slow, value, 0.8f, lead, element); break;
					case ElementType.Earth: walker.Monster.ApplyStatus(StatusType.Weak, value, 0.8f, lead, element); break;
					case ElementType.Dark: walker.Monster.ApplyStatus(StatusType.Curse, value, 0.8f, lead, element); break;
					case ElementType.Water: walker.Monster.ApplyStatus(StatusType.Knockback, value, 0, lead, element); break;
				}
			}
			Battlefield.Return(near);
		}

		/// <summary>Dealt outright rather than left on them as a status, so it never mixes with the burn or poison its own gems give.</summary>
		static void Hurt(Battlefield.Walker walker, Tower lead, ddouble amount, StatusType like, ElementType element)
		{
			double taken = 1 - Math.Clamp(walker.Monster.StatusResist(like), 0, 1);
			if (taken <= 0) return;
			Damage damage = new(StatType.Health, amount * (ddouble)taken, lead);
			damage.SetTarget(walker.Monster);
			damage.SetElement(element);
			damage.AddTag(Tag.OverTime);
			damage.AddTag(like == StatusType.Poison ? Tag.ArmorPiercing : Tag.Magic);
			walker.Monster.ApplyDamage(damage);
			walker.Monster.RaiseEvent(TriggerType.OnDOT, new TowerDefence.Context.TriggerContext { Entity = walker.Monster, Target = lead, Damage = damage });
			GameEvents.RaiseStatusHurt(lead, walker.Monster, like, damage.FinalValue);
		}

		/// <summary>What whoever falls here pays extra.</summary>
		public static double GoldFactor(IEntity fallen)
		{
			if (now == null) return 1;
			double most = 0;
			foreach (Team team in now.live)
			{
				if (team.Step == 0 || team.Def.Element != ElementType.Gold || team.Def.Value * team.Step <= most) continue;
				if (EnemyFactory.UnitOf(fallen) is EnemyUnit unit && unit.Body != null && Near(team, unit.Position)) most = team.Def.Value * team.Step;
			}
			return 1 + most;
		}

		#endregion What they do

		#region Save

		[Serializable]
		class Saved { public List<string> Teams = new(); public List<int> Steps = new(); }

		public string SaveKey => "teams";
		public string Save() => JsonUtility.ToJson(new Saved { Teams = best.Keys.Select(e => e.ToString()).ToList(), Steps = best.Values.ToList() });

		public void Load(string json)
		{
			Saved saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			best.Clear();
			for (int i = 0; i < Math.Min(saved.Teams?.Count ?? 0, saved.Steps?.Count ?? 0); i++)
				if (Enum.TryParse(saved.Teams[i], out ElementType element)) best[element] = Math.Clamp(saved.Steps[i], 0, 2);
			Changed?.Invoke();
		}

		#endregion Save
	}
}
