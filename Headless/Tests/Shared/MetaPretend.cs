using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using GemTD;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace MetaTests
{
	/// <summary>Stands in for any interface: what isn't answered gives a default. New members on a contract don't break it.</summary>
	public class Fake : DispatchProxy
	{
		public Dictionary<string, Func<object[], object>> Answers;

		public static T Of<T>(Dictionary<string, Func<object[], object>> answers) where T : class
		{
			T made = Create<T, Fake>();
			((Fake)(object)made).Answers = answers;
			return made;
		}

		protected override object Invoke(MethodInfo method, object[] args)
		{
			string name = method.Name.StartsWith("get_") ? method.Name.Substring(4) : method.Name;
			if (Answers.TryGetValue(name, out var answer)) return answer(args);
			return method.ReturnType == typeof(void) || !method.ReturnType.IsValueType ? null : Activator.CreateInstance(method.ReturnType);
		}
	}

	public static class Content
	{
		/// <summary>The real tables if this branch has them, else rows made from Docs/content.</summary>
		public static void Fill()
		{
			string docs = AppContext.BaseDirectory;
			while (docs != null && !Directory.Exists(Path.Combine(docs, "Docs", "content"))) docs = Path.GetDirectoryName(docs);
			docs = Path.Combine(docs, "Docs", "content");

			if (GemLibrary.All.Count == 0)
			{
				List<GemDef> rows = new();
				foreach (JsonElement e in JsonDocument.Parse(File.ReadAllText(Path.Combine(docs, "gems.json"))).RootElement.EnumerateArray())
				{
					rows.Add(new GemDef
					{
						Id = Text(e, "id"), Name = Text(e, "name"), Tier = e.GetProperty("tier").GetInt32(), Element = Enum.Parse<ElementType>(Text(e, "element")),
						Source = Enum.Parse<GemSource>(Text(e, "source"), true),
					});
				}
				// The recipes are the gems area's to write. Any that climb one tier at a time will do here.
				for (int tier = 2; tier <= Balance.MaxTier; tier++)
				{
					List<GemDef> below = rows.Where(r => r.Tier == tier - 1 && r.Source != GemSource.Trophy).ToList(), here = rows.Where(r => r.Tier == tier && r.Source == GemSource.Fusion).ToList();
					int n = 0;
					for (int a = 0; a < below.Count && n < here.Count; a++) for (int b = a; b < below.Count && n < here.Count; b++) here[n++].Recipe = new[] { below[a].Id, below[b].Id };
				}
				Set(typeof(GemLibrary), rows, r => r.Id);
			}
			if (EnemyLibrary.All.Count == 0)
			{
				List<EnemyDef> rows = new();
				foreach (JsonElement e in JsonDocument.Parse(File.ReadAllText(Path.Combine(docs, "enemies.json"))).RootElement.GetProperty("enemies").EnumerateArray())
				{
					rows.Add(new EnemyDef { Id = Text(e, "id"), Name = Text(e, "name"), Zone = Text(e, "zone"), Role = Enum.Parse<EnemyRole>(Text(e, "role"), true), Flying = Text(e, "body") == "flyer" });
				}
				Set(typeof(EnemyLibrary), rows, r => r.Id);
			}
			if (ZoneLibrary.All.Count == 0)
			{
				List<ZoneDef> rows = (List<ZoneDef>)ZoneLibrary.All;
				foreach (JsonElement e in JsonDocument.Parse(File.ReadAllText(Path.Combine(docs, "enemies.json"))).RootElement.GetProperty("zones").EnumerateArray())
				{
					rows.Add(new ZoneDef { Index = rows.Count, Id = Text(e, "id"), Name = Text(e, "name") });
				}
			}
		}

		static string Text(JsonElement e, string key) => e.GetProperty(key).GetString();

		static void Set<T>(Type library, List<T> rows, Func<T, string> id)
		{
			library.GetField("all", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, rows);
			library.GetField("byId", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, rows.ToDictionary(id));
		}
	}

	/// <summary>
	/// A pretend player with pretend systems around the real meta side: enough of an inventory, run and
	/// forges to do everything a player does, raising the same events the real ones raise.
	/// </summary>
	public class Pretend : ISaveable
	{
		public DateTime Now = new(2026, 12, 25, 9, 0, 0, DateTimeKind.Utc);
		public Func<DateTime, TimeSpan> Offset = _ => TimeSpan.Zero;
		public readonly string Folder;

		public int Best, Round, Speed = 1, MaxSpeed = 3, Slots = 4, Rocks, LevelCap = 1000;
		public bool Farming, Frozen;
		public double Core = 20;
		public ddouble GoldRate = 0;
		public List<GemInstance> Gems = new();
		public HashSet<string> Found = new();
		public List<Rune> RuneBag = new();
		public List<ResearchProject> Projects = new();
		public Dictionary<ForgeId, List<ForgeNode>> Nodes = new();
		public Dictionary<GrantReason, int> Granted = new();

		public Pretend(string name)
		{
			Folder = Path.Combine(Path.GetTempPath(), "gemtd-meta", name);
			if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
			Content.Fill();
		}

		bool running;

		/// <summary>Starts the game. If it was running it's quit first, saving as it goes, and everything that isn't in the save is gone.</summary>
		public Pretend Boot(bool load = true)
		{
			if (running) MetaSystems.SaveNow();
			running = true;
			Game.Reset();
			Clock.Source = () => Now;
			Clock.Offset = utc => Offset(utc);
			MetaSystems.Install(Folder);
			Farming = Frozen = false;
			Fill();
			Game.Save.Register(this);
			if (load) { Game.Save.Load(); Tick(); }
			return this;
		}

		public void Tick(double seconds = 0.25) => MetaSystems.Tick(seconds);
		public void Wait(double hours) { Now = Now.AddHours(hours); Tick(); }

		void Fill()
		{
			Game.Inventory = Fake.Of<IInventory>(new()
			{
				["All"] = _ => Gems, ["OnBoard"] = _ => Gems.Where(g => g.OnBoard), ["Stored"] = _ => Gems.Where(g => !g.OnBoard),
				["BoardSlots"] = _ => Slots, ["StorageSlots"] = _ => 100, ["Overflow"] = _ => new List<GemInstance>(),
				["Grant"] = a => Grant((string)a[0], (GrantReason)a[1], (int)a[2]),
				["HasDiscovered"] = a => Found.Contains((string)a[0]), ["DiscoveredCount"] = _ => Found.Count,
			});
			Game.Run = Fake.Of<IRunLoop>(new()
			{
				["GlobalRound"] = _ => Round, ["BestRound"] = _ => Best, ["Zone"] = _ => ZoneLibrary.ForRound(Round), ["Speed"] = _ => Speed, ["MaxSpeed"] = _ => MaxSpeed,
				["Farming"] = _ => Farming, ["Frozen"] = _ => Frozen, ["GoldPerMinute"] = _ => GoldRate, ["CoreHealth"] = _ => Core, ["CoreMaxHealth"] = _ => 20.0,
			});
			Game.Board = Fake.Of<IBoard>(new() { ["RocksPlaced"] = _ => Rocks, ["RockLimit"] = _ => 3 });
			Game.Mulligan = Fake.Of<IMulligan>(new());
			Game.Teams = Fake.Of<ITeams>(new() { ["Best"] = a => Array.IndexOf(TeamTable.All, (TeamDef)a[0]) < TeamsMade ? 1 : 0, ["Live"] = _ => new List<Team>() });
			Game.Levels = Fake.Of<IGemLevels>(new() { ["MaxLevel"] = _ => LevelCap, ["Cost"] = _ => (ddouble)1 });
			Game.Fusion = Fake.Of<IFusion>(new() { ["Available"] = _ => Fusable() });
			foreach (ForgeId id in Enum.GetValues<ForgeId>())
			{
				if (!Nodes.ContainsKey(id))
				{
					CurrencyKind currency = id == ForgeId.Architect ? CurrencyKind.Prism : CurrencyKind.Gold;
					Nodes[id] = new() { new ForgeNode { Id = id + "_1", Currency = currency, ValueAt = _ => 0 }, new ForgeNode { Id = id + "_2", Currency = currency, ValueAt = _ => 0 } };
				}
				Dictionary<string, Func<object[], object>> answers = new()
				{
					["Id"] = _ => id, ["IsOpen"] = _ => Best >= Balance.ForgeOpens(id), ["OpensAt"] = _ => Balance.ForgeOpens(id), ["Nodes"] = _ => Nodes[id], ["IsUnlocked"] = _ => true, ["Cost"] = _ => (ddouble)1, ["Affordable"] = _ => 1,
					["QueueSlots"] = _ => 3, ["Running"] = _ => Projects, ["Duration"] = _ => TimeSpan.FromHours(4),
					["Runes"] = _ => RuneBag, ["RuneCapacity"] = _ => 40, ["CraftCost"] = _ => (ddouble)1,
				};
				if (id == ForgeId.Research) Game.Forges[id] = Game.Research = Fake.Of<IResearchLab>(answers);
				else if (id == ForgeId.Runeforge) Game.Forges[id] = Game.Runeforge = Fake.Of<IRuneforge>(answers);
				else Game.Forges[id] = Fake.Of<IForge>(answers);
			}
		}

		public int TeamsMade;
		#region Things a player does

		public GemInstance Grant(string id, GrantReason reason, int level = 1)
		{
			GemInstance gem = new() { DefId = id, Level = level };
			Gems.Add(gem);
			Granted[reason] = Granted.GetValueOrDefault(reason) + 1;
			GameEvents.RaiseGemGained(gem, reason);
			if (Found.Add(id)) GameEvents.RaiseGemDiscovered(id);
			return gem;
		}

		public static IEnumerable<EnemyDef> Of(int round) => EnemyLibrary.All.Where(e => e.Zone == ZoneLibrary.ForRound(round).Id);

		/// <summary>Plays a round to the end: some of everybody in the zone, an elite, and the boss when it's due.</summary>
		public void Play(int round, int kills = 90, int leaks = 0, bool hits = true)
		{
			Round = round;
			GameEvents.RaiseRoundStarted(round);
			List<EnemyDef> small = Of(round).Where(e => e.Role == EnemyRole.Common || e.Role == EnemyRole.Special).ToList();
			GemInstance shooter = Gems.FirstOrDefault(g => g.OnBoard);
			for (int i = 0; i < kills; i++)
			{
				EnemyDef enemy = small[(i + round) % small.Count];
				if (hits) for (int h = 0; h < 4; h++) GameEvents.RaiseHitLanded(shooter, enemy, 5, h == 0 && i % 2 == 0, default);
				Kill(enemy);
			}
			bool boss = round % Balance.RoundsPerZone == Balance.RoundsPerZone - 1;
			Kill(Of(round).First(e => e.Role == (boss ? EnemyRole.Boss : EnemyRole.Elite)));
			for (int i = 0; i < leaks; i++) GameEvents.RaiseEnemyLeaked(small[0], default);

			Best = Math.Max(Best, round + 1);
			GameEvents.RaiseRoundCleared(round);
			if (round % Balance.RoundsPerStage == Balance.RoundsPerStage - 1) GameEvents.RaiseStageCleared(round / Balance.RoundsPerStage);
			if (boss) GameEvents.RaiseZoneCleared(round / Balance.RoundsPerZone);
		}

		void Kill(EnemyDef enemy)
		{
			Game.Wallet.Add(CurrencyKind.Gold, Balance.GoldScale(Round)); // The real thing comes from the Monster itself, see MetaMoneyTest.
			GameEvents.RaiseEnemyKilled(enemy, default);
		}

		public void Place(GemInstance gem)
		{
			if (!gem.OnBoard && Gems.Count(g => g.OnBoard) >= Slots) Gems.First(g => g.OnBoard).OnBoard = false;
			gem.OnBoard = true;
			GameEvents.RaiseGemPlaced(gem);
		}

		public List<FusionOption> Fusable()
		{
			Dictionary<string, int> have = Gems.GroupBy(g => g.DefId).ToDictionary(g => g.Key, g => g.Count());
			return GemLibrary.All.Where(d => d.Recipe.Length > 0 && d.Recipe.GroupBy(r => r).All(n => have.GetValueOrDefault(n.Key) >= n.Count())).Select(d => new FusionOption { Result = d }).ToList();
		}

		public bool Fuse(GemDef result = null)
		{
			result ??= Fusable().Select(o => o.Result).OrderByDescending(d => !Found.Contains(d.Id)).ThenByDescending(d => d.Tier).FirstOrDefault();
			if (result == null) return false;
			int level = 1;
			foreach (string id in result.Recipe)
			{
				GemInstance used = Gems.Where(g => g.DefId == id).OrderBy(g => g.Level).First();
				level = Math.Max(level, used.Level);
				Gems.Remove(used);
			}
			GameEvents.RaiseGemFused(Grant(result.Id, GrantReason.Fusion, level));
			return true;
		}

		public void Level(GemInstance gem, int levels = 1) { gem.Level += levels; GameEvents.RaiseGemLevelled(gem); }

		public void Scrap(GemInstance gem) { Gems.Remove(gem); GameEvents.RaiseGemScrapped(gem); }

		public void Buy(ForgeId id)
		{
			if (id == ForgeId.Research) { Projects.Clear(); Projects.Add(new ResearchProject { Node = Nodes[id][0] }); }
			ForgeNode node = Nodes[id].OrderBy(n => n.Level).First();
			node.Level++;
			GameEvents.RaiseForgeBought(Game.Forges[id], node);
		}

		public Rune Craft(int rarity = 0)
		{
			Rune rune = new() { Rarity = rarity };
			RuneBag.Add(rune);
			GameEvents.RaiseRuneCrafted(rune);
			return rune;
		}

		public void Freeze(bool on) { Frozen = on; GameEvents.RaiseFrozenChanged(on); }
		public void Rock() { Rocks = Math.Min(3, Rocks + 1); GameEvents.RaiseRockPlaced(default); }
		public void Lose() { GameEvents.RaiseRoundStarted(Round); GameEvents.RaiseDefeated(); }

		#endregion Things a player does

		public string SaveKey => "inventory";
		public string Save() => JsonSerializer.Serialize(Gems.Select(g => new[] { g.DefId, g.Uid, g.Level.ToString(), g.OnBoard ? "1" : "" })) + "|" + string.Join(",", Found);

		public void Load(string json)
		{
			Gems.Clear();
			Found.Clear();
			if (json == null)
			{
				foreach (string id in new[] { "ruby", "sapphire" }) { Gems.Add(new GemInstance { DefId = id }); Found.Add(id); }
				return;
			}
			string[] halves = json.Split('|');
			foreach (string[] g in JsonSerializer.Deserialize<string[][]>(halves[0])) Gems.Add(new GemInstance { DefId = GemLibrary.Get(g[0]).Id, Uid = g[1], Level = int.Parse(g[2]), OnBoard = g[3] == "1" });
			foreach (string id in halves[1].Split(',', StringSplitOptions.RemoveEmptyEntries)) Found.Add(id);
		}
	}

	public class Checks
	{
		public int Failed;
		public void That(string name, bool ok, object detail = null)
		{
			Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(ok || detail == null ? "" : $": {detail}")}");
			if (!ok) Failed++;
		}
	}
}
