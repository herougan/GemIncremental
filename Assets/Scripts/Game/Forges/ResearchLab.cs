using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Projects that take real time: minutes on the first day, days by the end of the year. Every project
	/// gets its start and finish time the moment it's queued, including one still waiting for a desk, so
	/// nothing has to be running for the queue to move: whenever the lab is next looked at it finishes
	/// whatever is due, in order, at the moment it was due.
	/// </summary>
	public class ResearchLab : Player.Forge, IResearchLab
	{
		/// <summary>No project takes longer than this, however high its level.</summary>
		public const double MostMinutes = 4 * 24 * 60;
		/// <summary>Places behind the desks before Bookshelf.</summary>
		public const int StartingLine = 1;

		readonly List<ResearchProject> projects = new();
		bool settling;
		public System.Random Random = new();

		public ResearchLab() : base(ForgeId.Research, "Research Lab", "Good things take time", Rows()) { }

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "executioner", Name = "Executioner", Description = "Finish off enemies that are nearly dead.", Currency = CurrencyKind.Dust,
				Text = "+{0} damage to enemies below 30% health", When = Share.IsWounded,
				Price = Price.Grow(10, 1.2), Curve = Curve.Linear(0.05, 10, 0.2), Minutes = 5,
			},
			new NodeRow
			{
				Id = "curator", Name = "Curator", Description = "Every gem type you've ever found makes all gems stronger.", Currency = CurrencyKind.Dust,
				Text = "+{0} attack per type found", Stat = StatType.Attack, Per = Share.PerTypeFound,
				Price = Price.Grow(10, 1.2), Curve = Curve.Linear(0.0005), Minutes = 8,
			},
			new NodeRow
			{
				Id = "swift_study", Name = "Swift Study", Description = "Projects take less time.", Currency = CurrencyKind.Dust, MaxLevel = 25,
				Text = "-{0} research time",
				Price = Price.Grow(12, 1.28), Curve = Curve.Linear(0.02), Minutes = 10, TimeGrowth = 1.4,
			},
			new NodeRow
			{
				Id = "shelf", Name = "Bookshelf", Description = "Line up one more project.", Currency = CurrencyKind.Dust, UnlockRound = 20, MaxLevel = 4,
				Text = "+{0} places in line", Unit = Unit.Count,
				Price = Price.Grow(30, 5), Curve = Curve.Linear(1), Minutes = 30, TimeGrowth = 6,
			},
			new NodeRow
			{
				Id = "open_wounds", Name = "Open Wounds", Description = "Slowed, burning, poisoned or stunned enemies take more damage.", Currency = CurrencyKind.Dust, UnlockRound = 52,
				Text = "+{0} damage to afflicted enemies", When = Share.IsAfflicted,
				Price = Price.Elites(10, 1.2), Curve = Curve.Linear(0.03, 10, 0.1), Minutes = 10,
			},
			new NodeRow
			{
				Id = "desk", Name = "Second Desk", Description = "Work on one more project at the same time.", Currency = CurrencyKind.Dust, UnlockRound = 58, MaxLevel = 2,
				Text = "+{0} projects at once", Unit = Unit.Count,
				Price = Price.Grow(120, 30), Curve = Curve.Linear(1), Minutes = 4 * 60, TimeGrowth = 18,
			},
			new NodeRow
			{
				Id = "kinship", Name = "Kinship", Description = "A gem touching one that shares its element hits harder.", Currency = CurrencyKind.Dust, UnlockRound = 138,
				Text = "+{0} attack beside kin", Stat = StatType.Attack, Per = Share.BesideKin,
				Price = Price.Elites(12, 1.2), Curve = Curve.Linear(0.03, 10, 0.1), Minutes = 30,
			},
			new NodeRow
			{
				Id = "cartography", Name = "Cartography", Description = "Every zone you've cleared makes all gems stronger.", Currency = CurrencyKind.Dust, UnlockRound = 106,
				Text = "+{0} attack per zone cleared", Stat = StatType.Attack, Per = Share.PerZoneCleared,
				Price = Price.Elites(12, 1.2), Curve = Curve.Linear(0.01), Minutes = 45,
			},
			new NodeRow
			{
				Id = "expedition", Name = "Expedition", Description = "Comes back with a gem, one tier below the best you've found. Can be sent again and again.", Currency = CurrencyKind.Dust, UnlockRound = 240,
				Text = "{0} gems brought back", Unit = Unit.Count,
				Price = Price.Elites(25, 1.06), Curve = Curve.Linear(1), Minutes = 8 * 60, TimeGrowth = 1.1,
			},
			new NodeRow
			{
				Id = "skyward", Name = "Skyward Lenses", Description = "Flying enemies take more damage.", Currency = CurrencyKind.Dust, UnlockRound = 1475,
				Text = "+{0} damage to flyers", When = Share.IsFlying,
				Price = Price.Elites(12, 1.2), Curve = Curve.Linear(0.08, 10, 0.3), Minutes = 60,
			},
			new NodeRow
			{
				Id = "theory", Name = "Grand Theory", Description = "The deep work: all gems hit harder, without end.", Currency = CurrencyKind.Dust, UnlockRound = 1345,
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.Elites(30, 1.13), Curve = Curve.Growing(0.05, 10, 1.25), Minutes = 12 * 60, TimeGrowth = 1.15,
			},
			new NodeRow
			{
				Id = "royalties", Name = "Royalties", Description = "Finishing any project pays minutes of income.", Currency = CurrencyKind.Dust, UnlockRound = 2845, MaxLevel = 30,
				Text = "{0} minutes of income per project", Unit = Unit.Count,
				Price = Price.Elites(30, 1.2), Curve = Curve.Linear(5, 10, 20), Minutes = 12 * 60, TimeGrowth = 1.15,
			},
			new NodeRow
			{
				Id = "solitude", Name = "Solitude", Description = "A gem with nothing beside it hits harder.", Currency = CurrencyKind.Dust, UnlockRound = 2720,
				Text = "+{0} attack standing alone", Stat = StatType.Attack, Per = Share.Alone,
				Price = Price.Elites(30, 1.18), Curve = Curve.Linear(0.08, 10, 0.4), Minutes = 12 * 60, TimeGrowth = 1.2,
			},
			new NodeRow
			{
				Id = "last_fire", Name = "The Last Fire", Description = "What the final zone teaches: elites and bosses fear your gems.", Currency = CurrencyKind.Dust, UnlockRound = 4145,
				Text = "+{0} damage to elites and bosses", When = Share.IsBig,
				Price = Price.Elites(50, 1.15), Curve = Curve.Linear(0.1, 10, 0.5), Minutes = 24 * 60, TimeGrowth = 1.2,
			},
		};

		#region The queue

		public int Desks => 1 + (int)Value("desk");
		public int QueueSlots => Desks + StartingLine + (int)Value("shelf");

		public IReadOnlyList<ResearchProject> Running
		{
			get
			{
				Settle();
				return projects;
			}
		}

		public TimeSpan TimeLeft(ResearchProject project)
		{
			TimeSpan left = project.DoneUtc - Clock.UtcNow;
			return left > TimeSpan.Zero ? left : TimeSpan.Zero;
		}

		/// <summary>How long the next level would take. Fixed once it's queued.</summary>
		public TimeSpan Duration(ForgeNode node) => TimeAt(node, LevelAhead(node));

		TimeSpan TimeAt(ForgeNode node, int level)
		{
			NodeRow row = ((RowNode)node).Row;
			double minutes = Math.Min(MostMinutes, row.Minutes * Math.Pow(row.TimeGrowth, Math.Min(level, 500)));
			return TimeSpan.FromMinutes(minutes * (1 - Value("swift_study")));
		}

		// The next level of a node starts from what's already queued, so the same project can be lined up twice at the right prices.
		protected override int LevelAhead(ForgeNode node) => node.Level + projects.Count(project => project.Node == node);

		public override int Affordable(ForgeNode node)
		{
			Settle();
			return Math.Min(base.Affordable(node), Math.Max(0, QueueSlots - projects.Count));
		}

		public bool Start(ForgeNode node) => Buy(node, 1);

		/// <summary>Pays now; the level arrives when the project is done.</summary>
		public override bool Buy(ForgeNode node, int levels = 1)
		{
			Settle();
			if (levels < 1 || levels > QueueSlots - projects.Count || levels > LevelsLeft(node) || !IsUnlocked(node)) return false;
			if (Game.Wallet == null || !Game.Wallet.TrySpend(node.Currency, Cost(node, levels))) return false;
			for (int i = 0; i < levels; i++) Enqueue(new ResearchProject { Node = node }, Clock.UtcNow, Duration(node));
			NotifyChanged();
			return true;
		}

		void Enqueue(ResearchProject project, DateTime now, TimeSpan duration)
		{
			project.StartedUtc = FirstFreeDesk(now);
			project.DoneUtc = project.StartedUtc + duration;
			projects.Add(project);
			projects.Sort((a, b) => a.DoneUtc.CompareTo(b.DoneUtc));
		}

		/// <summary>When the next project could begin, given everything queued: each one takes whichever desk is free first.</summary>
		DateTime FirstFreeDesk(DateTime now)
		{
			DateTime[] free = Enumerable.Repeat(now, Desks).ToArray();
			foreach (ResearchProject project in projects.OrderBy(p => p.StartedUtc))
			{
				int desk = Array.IndexOf(free, free.Min());
				free[desk] = project.DoneUtc > free[desk] ? project.DoneUtc : free[desk];
			}
			return free.Min();
		}

		/// <summary>Finishes everything that's due, oldest first. Cheap when nothing is; ForgeSet calls it every tick.</summary>
		public void Settle()
		{
			if (settling) return; // finishing a project raises events, and a listener may well look at the queue
			settling = true;
			try
			{
				DateTime now = Clock.UtcNow;
				Realign(now);
				while (projects.Count > 0 && projects[0].DoneUtc <= now)
				{
					ResearchProject done = projects[0];
					projects.RemoveAt(0);
					Finish(done);
				}
			}
			finally { settling = false; }
		}

		/// <summary>
		/// Someone is at work from the moment the first project is queued, so if even that one has yet to begin, the
		/// clock was ahead when they were queued and has been put right since. The whole plan starts now instead of
		/// waiting for a day that may be years off.
		/// </summary>
		void Realign(DateTime now)
		{
			if (projects.Count == 0) return;
			DateTime first = projects[0].StartedUtc;
			foreach (ResearchProject project in projects) if (project.StartedUtc < first) first = project.StartedUtc;
			if (first <= now) return;
			TimeSpan ahead = first - now;
			foreach (ResearchProject project in projects)
			{
				project.StartedUtc -= ahead;
				project.DoneUtc -= ahead;
			}
		}

		void Finish(ResearchProject project)
		{
			Raise(project.Node, 1);
			if (project.Node.Id == "desk") Replan(project.DoneUtc);
			if (project.Node.Id == "expedition") BringGem();
			double minutes = Value("royalties");
			if (minutes > 0 && Game.Run != null) Game.Wallet?.Add(CurrencyKind.Gold, Game.Run.GoldPerMinute * (ddouble)minutes);
		}

		/// <summary>A new desk takes the next project in line at once, from the moment it arrived.</summary>
		void Replan(DateTime at)
		{
			List<ResearchProject> waiting = projects.Where(project => project.StartedUtc > at).OrderBy(project => project.StartedUtc).ToList();
			foreach (ResearchProject project in waiting) projects.Remove(project);
			foreach (ResearchProject project in waiting) Enqueue(project, at, project.DoneUtc - project.StartedUtc);
		}

		void BringGem()
		{
			if (Game.Inventory == null) return;
			int best = GemLibrary.All.Where(gem => Game.Inventory.HasDiscovered(gem.Id)).Select(gem => gem.Tier).DefaultIfEmpty(1).Max();
			List<GemDef> finds = GemLibrary.All.Where(gem => gem.Source != GemSource.Trophy && gem.Tier == Math.Max(1, best - 1) && GemLibrary.IsOpen(gem)).ToList();
			if (finds.Count > 0) Game.Inventory.Grant(finds[Random.Next(finds.Count)].Id, GrantReason.Other);
		}

		#endregion The queue

		#region Saving

		[Serializable]
		class ProjectState { public string Id; public long Started, Done; }
		[Serializable]
		class LabState : ForgeState { public List<ProjectState> Projects = new(); }

		public override string Save() => JsonUtility.ToJson(WriteLevels(new LabState
		{
			Projects = projects.Select(project => new ProjectState { Id = project.Node.Id, Started = project.StartedUtc.Ticks, Done = project.DoneUtc.Ticks }).ToList(),
		}));

		/// <summary>Only restores. What finished while the game was closed is settled on the first tick, once the wallet and inventory it pays into are loaded too.</summary>
		public override void Load(string json)
		{
			LabState state = string.IsNullOrEmpty(json) ? new LabState() : JsonUtility.FromJson<LabState>(json);
			projects.Clear();
			ReadLevels(state);
			foreach (ProjectState saved in state.Projects)
			{
				ForgeNode node = Node(saved.Id);
				if (node != null) projects.Add(new ResearchProject { Node = node, StartedUtc = new DateTime(saved.Started, DateTimeKind.Utc), DoneUtc = new DateTime(saved.Done, DateTimeKind.Utc) });
			}
			projects.Sort((a, b) => a.DoneUtc.CompareTo(b.DoneUtc));
		}

		#endregion Saving
	}
}
