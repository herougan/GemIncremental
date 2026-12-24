// What the board's view, camera and boot need from Unity. Test-only.
namespace UnityEngine
{
	public partial class Transform { public Quaternion localRotation; public Vector3 localPosition { get => parent is null ? position : position - parent.position; set => position = parent is null ? value : parent.position + value; } }
	public partial class GameObject { public string tag; public bool activeSelf = true; public void SetActive(bool on) => activeSelf = on; }
	public partial class Camera { public float fieldOfView; }
	public static partial class Mathf { public static float Exp(float a) => (float)System.Math.Exp(a); }
	public static partial class Time { public static float unscaledDeltaTime = 0.02f, maximumDeltaTime = 0.33f; }
	public static partial class Input { public static bool held, released; public static bool GetMouseButton(int i) => held; public static bool GetMouseButtonUp(int i) => released; }
	public static partial class Application { public static int targetFrameRate = -1; }
}
