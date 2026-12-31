using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The two notes that pass between the main game and the Arena, which are never in memory together: the pass, saying
	/// what has been found out there, and the standing, saying what has been won in here. Each side writes one and only
	/// reads the other.
	/// </summary>
	static class ArenaPost
	{
		public static string Folder => Path.Combine(Application.persistentDataPath, "arena");

		public static void Write(string name, JsonMap note)
		{
			try
			{
				Directory.CreateDirectory(Folder);
				string path = Path.Combine(Folder, name), beside = path + ".writing";
				File.WriteAllText(beside, Json.Write(note));
				if (File.Exists(path)) File.Delete(path);
				File.Move(beside, path);
			}
			// It's written again next time, and nothing is lost by its being late.
			catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogWarning($"Couldn't write {name}: {e.Message}"); }
		}

		public static JsonMap Read(string name)
		{
			try
			{
				string path = Path.Combine(Folder, name);
				return File.Exists(path) ? Json.ReadMap(File.ReadAllText(path)) : new JsonMap();
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException) { return new JsonMap(); }
		}
	}

	/// <summary>What the player brings along from the main game: which gems and enemies they know. Nothing about how strong they are.</summary>
	public class ArenaPass
	{
		const string File = "pass.json";
		public readonly HashSet<string> Gems = new(), Enemies = new();

		/// <summary>In the main game, on the way to the Arena.</summary>
		public static void Hand()
		{
			ArenaPost.Write(File, new JsonMap
			{
				["gems"] = GemLibrary.All.Where(g => Game.Inventory?.HasDiscovered(g.Id) == true).Select(g => g.Id).ToList(),
				["enemies"] = EnemyLibrary.All.Where(e => Game.Compendium?.IsSeen(e.Id) == true).Select(e => e.Id).ToList(),
			});
		}

		public static ArenaPass Read()
		{
			JsonMap map = ArenaPost.Read(File);
			ArenaPass pass = new();
			pass.Gems.UnionWith(map.List("gems").OfType<string>());
			pass.Enemies.UnionWith(map.List("enemies").OfType<string>());
			return pass;
		}
	}

	/// <summary>
	/// The main game's side: pays for what was won in the Arena since it last looked. The Arena only counts up, and this keeps
	/// how much of that has been paid in the main game's own save, so nothing is paid twice however either of them is closed.
	/// </summary>
	public class ArenaRewards : ISaveable
	{
		const string File = "standing.json";

		/// <summary>In the Arena, whenever it saves.</summary>
		public static void Tell(ArenaBook book) => ArenaPost.Write(File, new JsonMap { ["wins"] = book.PaidWins, ["league"] = book.League });

		int wins, league;

		/// <summary>What the last visit brought, in player words, until somebody has shown it.</summary>
		public string News;

		/// <summary>After loading. Also when nothing is new, which is nearly always.</summary>
		public void Collect()
		{
			JsonMap standing = ArenaPost.Read(File);
			int won = standing.Int("wins") - wins, risen = Math.Min(standing.Int("league"), Balance.LeagueFrom.Length - 1) - league;
			List<string> got = new();
			void Pay(Reward reward)
			{
				Rewards.Pay(reward, GrantReason.Other, "arena");
				got.Add(reward.Text);
			}
			if (won > 0) Pay(Rewards.DustRounds(won * Balance.ArenaWinDust));
			if (risen > 0) Pay(Rewards.Prisms(risen * Balance.ArenaLeaguePrisms));
			wins += Math.Max(0, won);
			league += Math.Max(0, risen);
			if (got.Count > 0) News = "From the Arena: " + string.Join(" and ", got);
		}

		public string SaveKey => "arena_rewards";
		public string Save() => Json.Write(new JsonMap { ["wins"] = wins, ["league"] = league });

		public void Load(string json)
		{
			// A game started over begins with what's already on the board there: those wins were paid to the one before it.
			JsonMap map = string.IsNullOrEmpty(json) ? ArenaPost.Read(File) : Json.ReadMap(json);
			wins = map.Int("wins");
			league = map.Int("league");
		}
	}
}
