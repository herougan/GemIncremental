using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Manager;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using static BoardFakes;

/// <summary>Gems of one element that touch: who counts as a team, and what each of the eleven does.</summary>
static class BoardTeamsTest
{
	static GemInstance Of(ElementType element) => new() { DefId = GemLibrary.All.First(d => d.Tier == 1 && d.Element == element || d.Element == element && d.Shape != AttackShape.Support && d.OnHits.Count == 0 && d.Special == null || d.Element == element && d.Shape != AttackShape.Support).Id };
	static List<Team> Found(params (GemInstance, int, int)[] gems) => TeamTable.Find(gems.Select(g => (g.Item1, new Vector2Int(g.Item2, g.Item3))));

	/// <summary>A bag of its own on the bare field: count gems of an element in a block at 0,0.</summary>
	static (Teams Teams, List<GemInstance> Gems) Stand(ElementType element, int count)
	{
		GemsRig.Clear();
		NewGame();
		RealTables();
		Game.Forges[ForgeId.Architect] = new Forge(ForgeId.Architect, ("slots", 20));
		Teams teams = new();
		TheBoard.EnterStage(10);
		Game.Teams = teams;
		teams.Attach(TheBoard);
		// The largest block of plots there is on this map.
		List<Vector2Int> plots = Tiles(TileType.Buildable).ToList(), block = new();
		foreach (Vector2Int from in plots)
		{
			List<Vector2Int> group = new() { from };
			for (int i = 0; i < group.Count && group.Count < count; i++) foreach (Vector2Int next in plots) if (group.Count < count && !group.Contains(next) && TeamTable.Touch(group[i], next)) group.Add(next);
			if (group.Count > block.Count) block = group;
			if (block.Count == count) break;
		}
		if (block.Count < count) throw new Exception($"no room for {count}");
		List<GemInstance> gems = new();
		foreach (Vector2Int tile in block)
		{
			GemInstance gem = Of(element);
			Bag.Gems.Add(gem);
			if (!TheBoard.Place(gem, tile)) throw new Exception(TheBoard.WhyNotPlace(gem, tile));
			gems.Add(gem);
		}
		return (teams, gems);
	}

	static double Stat(GemInstance gem, StatType stat) => (double)GemFactory.TowerOf(gem).GetStat(stat);

	static Monster Beside(GemInstance gem) => GemsRig.Dummy(gem.X, gem.Y, health: 1e6, armour: 100, ahead: 3);

	static int Main()
	{
		T("there are eleven, one for every element gems have", TeamTable.All.Length == 11 && GemLibrary.All.SelectMany(g => new[] { g.Element, g.Secondary }).Where(e => e != ElementType.None).Distinct().All(e => TeamTable.For(e) != null));
		T("each says what it does in one sentence, at both steps", TeamTable.All.All(t => !t.Says(1).Contains("{") && t.Says(1) != t.Says(2) && t.Says(1).Count(c => c == '.') <= 2), string.Join(" | ", TeamTable.All.Select(t => t.Says(2))));

		GemInstance a = Of(ElementType.Fire), b = Of(ElementType.Fire), c = Of(ElementType.Fire), ice = Of(ElementType.Ice);
		T("two are only a start", Found((a, 0, 0), (b, 1, 0)).Single() is { Step: 0, Next: 3 });
		T("three in a row are a team", Found((a, 0, 0), (b, 1, 0), (c, 2, 0)).Single() is { Step: 1, Next: 6 });
		T("corners touch", Found((a, 0, 0), (b, 1, 1), (c, 2, 2)).Single().Step == 1);
		T("a gap doesn't", Found((a, 0, 0), (b, 1, 0), (c, 3, 0)).Single().Gems.Count == 2);
		T("another element doesn't count, but may stand in between", Found((a, 0, 0), (ice, 1, 0), (b, 0, 1), (c, 1, 1)).Single().Gems.Count == 3);
		GemInstance both = new() { DefId = GemLibrary.All.First(d => d.Element == ElementType.Fire && d.Secondary == ElementType.Ice || d.Element == ElementType.Ice && d.Secondary == ElementType.Fire).Id };
		T("a gem of two elements is in two teams", Found((a, 0, 0), (b, 1, 0), (both, 2, 0), (ice, 3, 0), (Of(ElementType.Ice), 4, 0)).Count(t => t.Step == 1) == 2);

		(Teams teams, List<GemInstance> gems) = Stand(ElementType.Nature, 3);
		T("it lights on the board", teams.Live.First(t => t.Def.Element == ElementType.Nature).Step == 1 && teams.Of(gems[0]).Any(t => t.Def.Element == ElementType.Nature));
		double with = Stat(gems[0], StatType.Attack);
		TheBoard.Store(gems[2]);
		double without = Stat(gems[0], StatType.Attack);
		T("and goes out when one leaves, with what it gave", Math.Abs(with / without - 1.2) < 1e-6 && teams.Live.First(t => t.Def.Element == ElementType.Nature).Step == 0, $"{with / without}");
		T("it says beforehand what a gem would make there", teams.With(gems[2], gems[2].Tile).First(t => t.Def.Element == ElementType.Nature).Step == 1 && teams.Best(TeamTable.For(ElementType.Nature)) == 1);
		Teams again = new();
		again.Load(teams.Save());
		T("having made it once is remembered", again.Best(TeamTable.For(ElementType.Nature)) == 1 && again.Best(TeamTable.For(ElementType.Fire)) == 0);

		(teams, gems) = Stand(ElementType.Nature, 6);
		with = Stat(gems[0], StatType.Attack);
		TheBoard.Store(gems[5]);
		T("six double it", Math.Abs(with / Stat(gems[0], StatType.Attack) - 1.4 / 1.2) < 1e-6);

		foreach ((ElementType element, StatType stat, double more) in new[] { (ElementType.Light, StatType.CritChance, 0.1), (ElementType.Metal, StatType.CritDamage, 0.5) })
		{
			(teams, gems) = Stand(element, 3);
			with = Stat(gems[0], stat);
			TheBoard.Store(gems[2]);
			T($"{TeamTable.For(element).Name} raises {stat}", Math.Abs(with - Stat(gems[0], stat) - more) < 1e-6, $"{with}");
		}
		(teams, gems) = Stand(ElementType.Electric, 3);
		with = Stat(gems[0], StatType.AttackSpeed);
		TheBoard.Store(gems[2]);
		T("Live Wire speeds them up", with > Stat(gems[0], StatType.AttackSpeed) * 1.1);

		foreach (ElementType element in new[] { ElementType.Fire, ElementType.Poison })
		{
			(teams, gems) = Stand(element, 3);
			Monster near = Beside(gems[0]), far = GemsRig.Dummy(gems[0].X + 40, gems[0].Y, health: 1e6, ahead: 3);
			foreach (GemInstance gem in gems) CombatLoop.Remove(EntityManagerController(gem)); // Only the team works.
			GemsRig.Dealt.Clear();
			GemsRig.Run(4);
			double all = gems.Sum(g => Stat(g, StatType.Attack)), dealt = GemsRig.Dealt.Values.Sum();
			T($"{TeamTable.For(element).Name} hurts whoever is near", dealt > 0 && dealt <= all * TeamTable.For(element).Value * 4.6, $"{dealt} of {all}");
			T("and nobody else", far.StatBlock.Health.Current == far.StatBlock.Health.Value && near.StatBlock.Health.Current < near.StatBlock.Health.Value);
		}
		foreach ((ElementType element, StatusType status) in new[] { (ElementType.Ice, StatusType.Slow), (ElementType.Earth, StatusType.Weak), (ElementType.Dark, StatusType.Curse) })
		{
			(teams, gems) = Stand(element, 6);
			foreach (GemInstance gem in gems) CombatLoop.Remove(EntityManagerController(gem));
			Monster near = Beside(gems[0]), far = GemsRig.Dummy(gems[0].X + 40, gems[0].Y, health: 1e6, ahead: 3);
			bool held = true;
			GemsRig.Run(1);
			for (int i = 0; i < 100; i++) { GemsRig.Step(); held &= Math.Abs(near.StatusStrength(status) - TeamTable.For(element).Value * 2) < 1e-6; }
			T($"{TeamTable.For(element).Name}: {status} holds as long as they're near", held && far.StatusStrength(status) == 0, $"{near.StatusStrength(status)}");
		}
		{
			(teams, gems) = Stand(ElementType.Water, 3);
			foreach (GemInstance gem in gems) CombatLoop.Remove(EntityManagerController(gem));
			Monster near = GemsRig.Walker(new Vector3(gems[0].X - 1, 0, gems[0].Y), new Vector3(gems[0].X + 30, 0, gems[0].Y), speed: 0.1);
			float left = near.StatBlock == null ? 0 : GemsRig.Where(near).x, back = 0;
			for (int i = 0; i < 700; i++) { GemsRig.Step(); float x = GemsRig.Where(near).x; back = Math.Max(back, left - x); left = x; }
			T("Undertow pushes them back", back > 0.3f, back.ToString());
		}
		(teams, gems) = Stand(ElementType.Gold, 3);
		T("a Treasury stands", teams.Live.Any(t => t.Def.Element == ElementType.Gold && t.Step == 1));
		return Bad;
	}

	static TowerDefence.Entity.Tower.TowerController EntityManagerController(GemInstance gem) => TowerDefence.Entity.EntityManager.GetTransform(GemFactory.TowerOf(gem)).GetComponent<TowerDefence.Entity.Tower.TowerController>();
}
