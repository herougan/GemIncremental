using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using Util.Debug;

namespace GemTD
{
	/// <summary>
	/// One JSON file holding every registered part's own JSON, as text. Parts are stored as strings rather
	/// than nested objects so that what a part wrote comes back character for character, and so that a part
	/// this version doesn't know can be carried along untouched.
	///
	/// What it promises:
	///  - a crash or a full disk at any moment leaves a readable save (write beside, then rename; the last
	///    good file stays as the backup);
	///  - a damaged file is set aside under its own name, never written over;
	///  - a part that can't read its section keeps that section in the file, exactly as it was, until some
	///    version can. The rest of the game still loads.
	/// </summary>
	public class SaveSystem : ISaveSystem
	{
		public const int Format = 1;
		const string ExportPrefix = "GEMTD1.";
		const int MaxImportBytes = 32 * 1024 * 1024;

		public double AutosaveSeconds = 30;

		readonly string folder, main, backup, temp;
		readonly List<ISaveable> parts = new();
		/// <summary>Sections in the file that no registered part has claimed.</summary>
		Dictionary<string, string> unclaimed = new();
		/// <summary>Sections whose part threw while loading them. Written back as they are.</summary>
		readonly Dictionary<string, string> held = new();
		/// <summary>Each part's last good text, for the save where it can't produce a new one.</summary>
		readonly Dictionary<string, string> lastGood = new();
		bool loaded, blocked, requested;
		double sinceSave;

		/// <summary>In player words, what went wrong with the save this session. Null if nothing did.</summary>
		public string Problem { get; private set; }
		/// <summary>True once Load has run: before that there is nothing worth ticking or saving.</summary>
		public bool IsReady => loaded;

		public SaveSystem(string folder)
		{
			this.folder = folder;
			main = Path.Combine(folder, "save.json");
			backup = Path.Combine(folder, "save.backup.json");
			temp = Path.Combine(folder, "save.writing.json");
		}

		/// <summary>Saves soon after anything a player would hate to lose.</summary>
		public void Listen()
		{
			GameEvents.GemGained += (_, _) => Request();
			GameEvents.GemFused += _ => Request();
			GameEvents.GoalClaimed += _ => Request();
			GameEvents.ForgeBought += (_, node) => { if (node.Currency == CurrencyKind.Prism) Request(); };
		}

		/// <summary>Order matters: parts load in the order they register. One that registers after Load gets its section on the spot.</summary>
		public void Register(ISaveable part)
		{
			parts.RemoveAll(p => p.SaveKey == part.SaveKey);
			parts.Add(part);
			if (!loaded) return;
			unclaimed.TryGetValue(part.SaveKey, out string json);
			unclaimed.Remove(part.SaveKey);
			LoadPart(part, json);
		}

		#region Saving

		/// <summary>Not at once: the event that asked for it is often half way through something (ingredients gone, result not yet placed). The next Tick saves.</summary>
		public void Request() => requested = true;

		public void Tick(double seconds)
		{
			if (!loaded) return;
			sinceSave += seconds;
			// Writing takes a moment that shows in the middle of a fight, so it waits for the pause after the round, within reason.
			double due = Game.Run?.Phase == RunPhase.Fighting ? AutosaveSeconds * 3 : AutosaveSeconds;
			if (requested || sinceSave >= due) SaveNow();
		}

		public void SaveNow()
		{
			requested = false;
			sinceSave = 0;
			// Saving before loading would replace a year of play with an empty game.
			if (blocked || (!loaded && (File.Exists(main) || File.Exists(backup) || File.Exists(temp)))) return;

			string text = Compose();
			try
			{
				Directory.CreateDirectory(folder);
				WriteThrough(temp, text);
				if (File.Exists(main))
				{
					File.Delete(backup);
					File.Move(main, backup);
				}
				File.Move(temp, main);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				// Whatever step failed, main or backup still holds the last save. Try again next time.
				Report("The game couldn't be saved. Is the device out of space?", e);
			}
		}

		static void WriteThrough(string path, string text)
		{
			byte[] bytes = new UTF8Encoding(false).GetBytes(text);
			using FileStream file = new(path, FileMode.Create, FileAccess.Write);
			file.Write(bytes, 0, bytes.Length);
			file.Flush(true); // To the disk itself, or a power cut could leave the rename done and the contents not.
		}

		string Compose()
		{
			JsonMap sections = new();
			foreach (KeyValuePair<string, string> section in unclaimed) sections[section.Key] = section.Value;
			foreach (ISaveable part in parts)
			{
				if (held.TryGetValue(part.SaveKey, out string kept)) { sections[part.SaveKey] = kept; continue; }
				try { lastGood[part.SaveKey] = part.Save(); }
				catch (Exception e) { Report($"Part of the game ({part.SaveKey}) couldn't be saved.", e); }
				if (lastGood.TryGetValue(part.SaveKey, out string json)) sections[part.SaveKey] = json;
			}
			string saved = Clock.UtcNow.ToString("o", CultureInfo.InvariantCulture);
			return Json.Write(new JsonMap { ["format"] = Format, ["saved"] = saved, ["parts"] = sections, ["check"] = Check(sections) });
		}

		/// <summary>FNV-1a over every section, so a file that is still valid JSON but has rotted inside is caught.</summary>
		static string Check(JsonMap sections)
		{
			ulong hash = 14695981039346656037;
			void Mix(string text)
			{
				foreach (char c in text ?? "") hash = (hash ^ c) * 1099511628211;
				hash = (hash ^ 0xffff) * 1099511628211;
			}
			foreach (KeyValuePair<string, object> section in sections) { Mix(section.Key); Mix(section.Value as string); }
			return hash.ToString("x16");
		}

		#endregion Saving

		#region Loading

		public bool Load()
		{
			Problem = null;
			// Newest first. The half-written file only exists if the game died mid-save; if it's whole, it's the latest.
			foreach (string path in new[] { main, temp, backup })
			{
				if (!File.Exists(path)) continue;
				JsonMap sections;
				try { sections = Parse(File.ReadAllText(path)); }
				catch (Exception e)
				{
					if (path != temp) SetAside(path, "damaged", e);
					continue;
				}
				// Finish the rename the crash interrupted, or the next save would write over the only good copy.
				if (path == temp && !File.Exists(main)) File.Move(temp, main);
				Apply(sections);
				return true;
			}
			Apply(new JsonMap());
			return false;
		}

		/// <summary>The sections of a whole, undamaged save. Throws otherwise.</summary>
		static JsonMap Parse(string text)
		{
			JsonMap file = Json.ReadMap(text);
			if (!(file.TryGetValue("parts", out object p) && p is JsonMap sections)) throw new FormatException("No parts");
			// A newer format may count its check differently, but its sections are still worth carrying.
			if (file.Int("format") <= Format && file.Text("check") != Check(sections)) throw new FormatException("Contents don't match their check");
			return sections;
		}

		void Apply(JsonMap sections)
		{
			held.Clear();
			lastGood.Clear();
			unclaimed = new Dictionary<string, string>();
			foreach (KeyValuePair<string, object> section in sections)
			{
				if (section.Value is string json) unclaimed[section.Key] = json;
			}
			loaded = true;
			foreach (ISaveable part in parts.ToArray())
			{
				unclaimed.TryGetValue(part.SaveKey, out string json);
				unclaimed.Remove(part.SaveKey);
				LoadPart(part, json);
			}
		}

		void LoadPart(ISaveable part, string json)
		{
			try
			{
				part.Load(json);
				if (json != null) lastGood[part.SaveKey] = json;
				return;
			}
			catch (Exception e)
			{
				Report($"Part of the save ({part.SaveKey}) couldn't be read. It's kept as it is; a newer version of the game may read it.", e);
			}
			if (json != null) held[part.SaveKey] = json;
			try { part.Load(null); } // Leave the part in a clean new-game state, not half way through the bad one.
			catch (Exception e) { LogManager.Instance.LogError($"{part.SaveKey} can't start fresh: {e}"); }
		}

		void SetAside(string path, string why, Exception reason)
		{
			Report("The save was damaged. The latest backup was used if there was one.", reason);
			string stamp = Clock.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
			string name = Path.Combine(folder, $"save.{why}-{stamp}");
			string target = name + ".json";
			for (int i = 2; File.Exists(target); i++) target = $"{name}-{i}.json";
			try { File.Move(path, target); }
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				// It can't be read and can't be moved: then nothing may be written over it either.
				blocked = true;
				Report("The save can't be opened, so this session won't be saved.", e);
			}
		}

		void Report(string problem, Exception e)
		{
			Problem = problem;
			LogManager.Instance.LogWarning($"{problem} {e.GetType().Name}: {e.Message}");
		}

		#endregion Loading

		#region Moving house

		public void Wipe()
		{
			try
			{
				string last = Path.Combine(folder, "save.wiped.json"); // One regret is allowed.
				if (File.Exists(main))
				{
					File.Delete(last);
					File.Move(main, last);
				}
				File.Delete(backup);
				File.Delete(temp);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Report("The old save couldn't be removed.", e); }
			Apply(new JsonMap());
			SaveNow();
		}

		/// <summary>The whole save as one line of plain letters, to paste into the game on another device.</summary>
		public string Export()
		{
			byte[] bytes = Encoding.UTF8.GetBytes(Compose());
			using MemoryStream packed = new();
			using (DeflateStream deflate = new(packed, CompressionLevel.Optimal, true)) deflate.Write(bytes, 0, bytes.Length);
			return ExportPrefix + Convert.ToBase64String(packed.ToArray());
		}

		/// <summary>All or nothing: a text that isn't a whole save changes nothing. The save it replaces stays beside it as save.before-import-*.json.</summary>
		public bool Import(string text)
		{
			JsonMap sections;
			try
			{
				StringBuilder clean = new(); // Chat apps wrap long lines and add spaces.
				foreach (char c in text ?? "") if (!char.IsWhiteSpace(c)) clean.Append(c);
				string body = clean.ToString();
				if (!body.StartsWith(ExportPrefix, StringComparison.Ordinal)) return false;
				sections = Parse(Unpack(Convert.FromBase64String(body.Substring(ExportPrefix.Length))));
			}
			catch (Exception e) when (e is FormatException or InvalidDataException or IOException) { return false; }

			if (loaded)
			{
				SaveNow();
				string stamp = Clock.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
				try { if (File.Exists(main)) File.Copy(main, Path.Combine(folder, $"save.before-import-{stamp}.json"), true); }
				catch (Exception e) when (e is IOException or UnauthorizedAccessException)
				{
					Report("Nothing was imported: the present save couldn't be put somewhere safe first.", e);
					return false;
				}
			}
			Problem = null;
			Apply(sections);
			SaveNow();
			return true;
		}

		static string Unpack(byte[] packed)
		{
			using DeflateStream inflate = new(new MemoryStream(packed), CompressionMode.Decompress);
			using MemoryStream bytes = new();
			byte[] buffer = new byte[16384];
			int read;
			while ((read = inflate.Read(buffer, 0, buffer.Length)) > 0)
			{
				bytes.Write(buffer, 0, read);
				if (bytes.Length > MaxImportBytes) throw new FormatException("Too big to be a save");
			}
			return Encoding.UTF8.GetString(bytes.ToArray());
		}

		#endregion Moving house
	}
}
