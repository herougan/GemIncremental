// Stand-ins for Unity's audio. A source "plays" for as long as Lengths says its clip lasts, on whatever clock the test sets.
using System; using System.Collections.Generic; using System.Linq;
namespace UnityEngine
{
	public class AudioBehaviour : Behaviour { }

	public class AudioListener : AudioBehaviour { public static float volume = 1; public static bool pause; }

	public class AudioSource : AudioBehaviour
	{
		public static Func<double> Now = () => Time.time;
		public static Dictionary<AudioClip, float> Lengths = new();
		public static Action<AudioSource> Started;
		public static List<AudioSource> All = new();

		public AudioClip clip;
		public bool loop, playOnAwake = true;
		public float pitch = 1, panStereo, spatialBlend;
		public int priority = 128;
		float loudness = 1;
		double startedAt;
		bool playing;

		public AudioSource() => All.Add(this);

		// Unity clamps rather than complains.
		public float volume { get => loudness; set => loudness = Math.Clamp(value, 0, 1); }
		float Length => clip is not null && Lengths.TryGetValue(clip, out float s) ? s : 0;
		public bool isPlaying => playing && clip is not null && (loop || Now() - startedAt < Length / pitch);
		public float time
		{
			get => !isPlaying ? 0 : loop && Length > 0 ? (float)((Now() - startedAt) % Length) : (float)(Now() - startedAt);
			set => startedAt = Now() - value;
		}
		public void Play() { if (clip is null) return; playing = true; startedAt = Now(); Started?.Invoke(this); }
		public void Stop() => playing = false;
	}
}
