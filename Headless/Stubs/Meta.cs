// What the save system needs from Unity.
namespace UnityEngine
{
	public static partial class Application
	{
		public static string persistentDataPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gemtd-headless");
	}
}
