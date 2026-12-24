using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Plays all music and sound. Boot() makes one that outlives scenes and puts it on Game.Audio; from then
	/// on GameSounds turns game events into sounds and the UI calls Music and Sfx by name (Docs/AUDIO.md).
	/// A name with no file is silence, never an error. Everything here runs on real time, so freezing or
	/// speeding up the game changes nothing.
	/// </summary>
	public class AudioDirector : MonoBehaviour, IAudio
	{
		const string MusicFolder = "Audio/Music/", SfxFolder = "Audio/Sfx/";
		const string MusicKey = "audio.music", SfxKey = "audio.sfx", BackgroundKey = "audio.background";
		const int VoiceCount = 18;
		const float CrossfadeSeconds = 2.5f;
		const float StingDuck = 16;
		/// <summary>How far the music steps back while the game is frozen, in dB.</summary>
		const float FrozenDuck = 5;

		/// <summary>Pieces that play once over the music instead of replacing it.</summary>
		static readonly HashSet<string> stings = new() { "victory", "defeat", "zone_unlock" };

		/// <summary>Other names people reach for.</summary>
		static readonly Dictionary<string, string> alias = new()
		{
			["click"] = "tap", ["button"] = "tap", ["deny"] = "refuse", ["denied"] = "refuse", ["place"] = "gem_place", ["pickup"] = "gem_pickup",
			["store"] = "gem_store", ["swap"] = "gem_swap", ["scrap"] = "gem_scrap", ["level"] = "level_up", ["levelup"] = "level_up",
			["fuse"] = "fuse_small", ["purchase"] = "buy", ["reward"] = "claim", ["daily"] = "daily_gem", ["coin"] = "coins", ["back"] = "close",
		};

		public static AudioDirector Instance { get; private set; }

		#region Replaceable in tests

		static readonly Stopwatch watch = Stopwatch.StartNew();
		public static Func<double> Now = () => watch.Elapsed.TotalSeconds;
		public static Func<string, AudioClip> LoadClip = path => Resources.Load<AudioClip>(path);

		#endregion Replaceable in tests

		class Deck
		{
			public AudioSource Source;
			public string Name;
			/// <summary>0 to 1 through the crossfade.</summary>
			public float Level;
		}

		class Voice
		{
			public AudioSource Source;
			public SfxRule Rule;
			public double Started;
		}

		class Later { public string Name; public float Volume; public double At; }

		readonly Deck[] decks = new Deck[2];
		readonly List<Voice> voices = new();
		readonly List<Later> later = new();
		readonly Queue<string> stingQueue = new();
		readonly Dictionary<string, AudioClip[]> takes = new();
		readonly Dictionary<string, int> lastTake = new();
		readonly Dictionary<string, double> lastPlayed = new();
		readonly Dictionary<string, float> leftOffAt = new();
		readonly Dictionary<SfxRule, (float Heat, double At)> crowd = new();
		readonly System.Random random = new();
		AudioSource sting;
		GameSounds sounds;
		string wanted = "";
		int front;
		double last, duckUntil, onSince;
		float duck, duckTo, focus = 1;
		float musicVolume, sfxVolume;
		bool background, away, frozen;

		/// <summary>Call once at start-up, after Game.Reset(). Calling it again only hooks the game's events back up.</summary>
		public static AudioDirector Boot()
		{
			if (Instance == null) new GameObject("Audio").AddComponent<AudioDirector>();
			GemTD.Game.Audio = Instance;
			Instance.sounds.Attach();
			return Instance;
		}

		#region Settings

		/// <summary>0 to 1, as a slider shows it. The ear hears loudness roughly as the square root of gain, so the gain is the square of this.</summary>
		public float MusicVolume
		{
			get => musicVolume;
			set { musicVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, musicVolume); }
		}

		public float SfxVolume
		{
			get => sfxVolume;
			set { sfxVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, sfxVolume); }
		}

		/// <summary>Keep playing while another window is in front. Off unless the player asks for it.</summary>
		public bool PlayInBackground
		{
			get => background;
			set { background = value; PlayerPrefs.SetFloat(BackgroundKey, value ? 1 : 0); }
		}

		#endregion Settings

		#region Life

		void Awake()
		{
			if (Instance != null && Instance != this) { Destroy(gameObject); return; }
			Instance = this;
			if (Application.isPlaying) DontDestroyOnLoad(gameObject);

			musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 0.6f));
			sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 0.8f));
			background = PlayerPrefs.GetFloat(BackgroundKey, 0) > 0.5f;

			for (int i = 0; i < decks.Length; i++) decks[i] = new Deck { Source = NewSource(loop: true, priority: 0) };
			sting = NewSource(loop: false, priority: 0);
			for (int i = 0; i < VoiceCount; i++) voices.Add(new Voice { Source = NewSource(loop: false, priority: 128) });
			last = Now();
			sounds = new GameSounds(this);
		}

		void Start()
		{
			// Without a listener anywhere Unity plays nothing at all. A camera normally carries it.
			if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
		}

		void OnDestroy()
		{
			if (Instance != this) return;
			sounds?.Detach();
			AudioListener.volume = 1;
			if (ReferenceEquals(GemTD.Game.Audio, this)) GemTD.Game.Audio = null;
			Instance = null;
		}

		void OnApplicationFocus(bool focused) => SetAway(!focused);
		void OnApplicationPause(bool paused) => SetAway(paused);

		void SetAway(bool gone)
		{
			away = gone;
			// At once: there may not be another Update until the player is back.
			if (gone && !background) AudioListener.volume = focus = 0;
		}

		AudioSource NewSource(bool loop, int priority)
		{
			AudioSource source = gameObject.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.loop = loop;
			source.spatialBlend = 0;
			source.priority = priority;
			return source;
		}

		void Update()
		{
			double now = Now();
			float dt = (float)Math.Min(0.1, Math.Max(0, now - last));
			last = now;

			sounds.Tick();
			for (int i = later.Count - 1; i >= 0; i--)
			{
				if (later[i].At > now) continue;
				Later due = later[i];
				later.RemoveAt(i);
				Sfx(due.Name, due.Volume);
			}

			NextSting();
			FadeMusic(dt, now);

			// Leaving is instant, coming back is eased.
			bool mute = away && !background;
			focus = mute ? 0 : Mathf.Min(1, focus + dt / 0.4f);
			AudioListener.volume = focus;
		}

		#endregion Life

		#region Music

		/// <summary>Crossfades to a track, or to silence for "" or a name with no file. A sting plays over whatever is on. Asking for the current track does nothing.</summary>
		public void Music(string name)
		{
			name = Tidy(name);
			if (stings.Contains(name)) { Sting(name); return; }
			if (name == wanted) return;
			wanted = name;
			onSince = Now();

			Deck old = decks[front], next = decks[1 - front];
			if (next.Name == name && next.Level > 0) { front = 1 - front; return; } // still fading out: just turn round
			if (old.Name == name && old.Level > 0) return;

			Silence(next);
			front = 1 - front;
			AudioClip clip = name == "" ? null : LoadClip(MusicFolder + name);
			next.Name = name;
			next.Source.clip = clip;
			if (clip == null) return;
			next.Source.volume = 0;
			next.Source.Play();
			// Coming back to a zone after its boss picks the tune up where it was left.
			if (leftOffAt.TryGetValue(name, out float at)) next.Source.time = at;
		}

		public string Playing => wanted;

		/// <summary>Plays a short piece once, the music stepping back for it. Several wait their turn.</summary>
		public void Sting(string name)
		{
			if (stingQueue.Count < 3 && !stingQueue.Contains(name)) stingQueue.Enqueue(name);
			NextSting();
		}

		void NextSting()
		{
			if (sting.isPlaying || stingQueue.Count == 0) return;
			AudioClip clip = LoadClip(MusicFolder + stingQueue.Dequeue());
			if (clip == null) return;
			sting.clip = clip;
			sting.volume = Gain(musicVolume) > 0 ? Mathf.Max(Gain(musicVolume), 0.25f) : 0;
			sting.Play();
		}

		void FadeMusic(float dt, double now)
		{
			float target = now < duckUntil ? duckTo : 0;
			if (sting.isPlaying) target = Mathf.Max(target, StingDuck);
			else if (frozen) target = Mathf.Max(target, FrozenDuck);
			// Down in a tenth of a second, back up over a second or so.
			float speed = target > duck ? 60 : 9;
			duck = target > duck ? Mathf.Min(target, duck + speed * dt) : Mathf.Max(target, duck - speed * dt);

			float gain = Gain(musicVolume) * Decibels(-duck - Tide(now - onSince));
			for (int i = 0; i < decks.Length; i++)
			{
				Deck deck = decks[i];
				deck.Level = Mathf.Clamp01(deck.Level + (i == front ? dt : -dt) / CrossfadeSeconds);
				if (deck.Source.clip == null) continue;
				// Equal power: two unrelated tracks at half way sound as loud as one.
				deck.Source.volume = gain * (float)Math.Sin(deck.Level * Math.PI / 2);
				if (i != front && deck.Level <= 0) Silence(deck);
			}
		}

		/// <summary>
		/// A tune left on for an hour drifts down by up to 6 dB and back every ten minutes, starting after
		/// the fourth: it stays company without asking to be listened to. A new track starts afresh.
		/// </summary>
		static float Tide(double secondsOn) => secondsOn < 240 ? 0 : 3 - 3 * (float)Math.Cos((secondsOn - 240) / 600 * Math.PI * 2);

		void Silence(Deck deck)
		{
			if (deck.Source.clip != null)
			{
				if (deck.Source.isPlaying) leftOffAt[deck.Name] = deck.Source.time;
				deck.Source.Stop();
				deck.Source.clip = null;
			}
			deck.Name = null;
			deck.Level = 0;
		}

		/// <summary>The game is frozen: the music steps back a little, so planning feels different from fighting.</summary>
		public void SetFrozen(bool on) => frozen = on;

		#endregion Music

		#region Effects

		public void Sfx(string name, float volume = 1f) => Play(name, volume, 0);

		/// <summary>Plays after a pause: for one thing that follows from another.</summary>
		public void SfxLater(string name, float seconds, float volume = 1f)
		{
			if (later.Count < 12) later.Add(new Later { Name = name, Volume = volume, At = Now() + seconds });
		}

		/// <summary>True if it was let through. pan runs from -1, left, to 1.</summary>
		public bool Play(string name, float volume, float pan)
		{
			name = Tidy(name);
			if (stings.Contains(name)) { Sting(name); return true; }
			if (sfxVolume <= 0 || volume <= 0 || focus <= 0) return false;

			SfxRule rule = SfxRules.For(name);
			double now = Now();
			if (lastPlayed.TryGetValue(name, out double before) && now - before < rule.Again) return false;
			if (rule.Gap > 0 && lastPlayed.TryGetValue(rule.Prefix, out before) && now - before < rule.Gap) return false;

			AudioClip[] all = Takes(name);
			if (all.Length == 0) return false;
			Voice voice = FreeVoice(rule);
			if (voice == null) return false;

			lastPlayed[name] = now;
			lastPlayed[rule.Prefix] = now;
			// The busier a family is, the softer each of its sounds: a big fight gets fuller, not louder.
			float busy = crowd.TryGetValue(rule, out (float Heat, double At) was) ? was.Heat * (float)Math.Pow(0.5, (now - was.At) / 0.6) : 0;
			crowd[rule] = (busy + 1, now);
			float gain = Decibels(rule.Loudness - SfxLoudness.Of(name)) * (rule.Voices >= 4 ? 1 / (1 + busy * 0.12f) : 1);

			AudioSource source = voice.Source;
			source.Stop();
			source.clip = all[NextTake(name, all.Length)];
			source.volume = Mathf.Clamp01(gain * volume * Gain(sfxVolume));
			source.pitch = 1 + rule.Pitch * (float)(random.NextDouble() * 2 - 1);
			source.panStereo = Mathf.Clamp(pan, -1, 1);
			source.Play();
			voice.Rule = rule;
			voice.Started = now;

			if (rule.Duck > 0 && (now >= duckUntil || rule.Duck >= duckTo)) { duckTo = rule.Duck; duckUntil = now + rule.DuckFor; }
			return true;
		}

		public int VoicesPlaying
		{
			get
			{
				int count = 0;
				foreach (Voice voice in voices) if (voice.Source.isPlaying) count++;
				return count;
			}
		}

		/// <summary>An idle voice, or one taken from something that matters less. Null when the family has its share already.</summary>
		Voice FreeVoice(SfxRule rule)
		{
			Voice idle = null, weakest = null, oldest = null;
			int same = 0;
			foreach (Voice voice in voices)
			{
				if (!voice.Source.isPlaying) { idle ??= voice; continue; }
				if (voice.Rule == rule)
				{
					same++;
					if (oldest == null || voice.Started < oldest.Started) oldest = voice;
				}
				if (weakest == null || voice.Rule.Priority < weakest.Rule.Priority || (voice.Rule.Priority == weakest.Rule.Priority && voice.Started < weakest.Started)) weakest = voice;
			}
			// Frequent sounds wait for room; a deliberate one, such as a second tap, cuts off its own older copy.
			if (same >= rule.Voices) return rule.Priority >= 3 ? oldest : null;
			if (idle != null) return idle;
			return weakest != null && weakest.Rule.Priority < rule.Priority ? weakest : null;
		}

		/// <summary>name, or name_1, name_2, ... Looked up once.</summary>
		AudioClip[] Takes(string name)
		{
			if (takes.TryGetValue(name, out AudioClip[] known)) return known;
			List<AudioClip> clips = new();
			AudioClip clip = SfxLoudness.TakesOf(name) > 1 ? null : LoadClip(SfxFolder + name);
			if (clip != null) clips.Add(clip);
			else
			{
				for (int i = 1; (clip = LoadClip($"{SfxFolder}{name}_{i}")) != null; i++) clips.Add(clip);
			}
			return takes[name] = clips.ToArray();
		}

		/// <summary>Any take but the one just heard.</summary>
		int NextTake(string name, int count)
		{
			if (count == 1) return 0;
			int take = lastTake.TryGetValue(name, out int before) ? (before + 1 + random.Next(count - 1)) % count : random.Next(count);
			return lastTake[name] = take;
		}

		#endregion Effects

		static string Tidy(string name)
		{
			name = (name ?? "").ToLowerInvariant();
			if (name.StartsWith("ui_", StringComparison.Ordinal)) name = name.Substring(3);
			return alias.TryGetValue(name, out string real) ? real : name;
		}

		static float Gain(float slider) => slider * slider;
		static float Decibels(float db) => Mathf.Pow(10, db / 20);
	}
}
