namespace UnityEngine.SceneManagement
{
	public struct Scene { public int buildIndex => 0; }

	/// <summary>No scenes here: tests put their own in GameMode.Reload.</summary>
	public static class SceneManager
	{
		public static Scene GetActiveScene() => default;
		public static void LoadScene(int index) { }
	}
}
