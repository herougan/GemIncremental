// The controller half of Unity's Input System. Nobody is holding one here: tests hand Pad.Read their own presses.
namespace UnityEngine
{
	public enum RuntimePlatform { LinuxPlayer, Switch }
	public static partial class Application { public static RuntimePlatform platform = RuntimePlatform.LinuxPlayer; }
}
namespace UnityEngine.InputSystem
{
	public class ButtonControl { public bool isPressed; }
	public class Vector2Control { public Vector2 Value; public Vector2 ReadValue() => Value; }
	public class Gamepad
	{
		public static Gamepad current;
		public string layout = "Gamepad";
		public readonly Vector2Control leftStick = new(), rightStick = new(), dpad = new();
		public readonly ButtonControl buttonEast = new(), buttonSouth = new(), buttonNorth = new(), buttonWest = new(), leftShoulder = new(), rightShoulder = new(), leftTrigger = new(), rightTrigger = new(), startButton = new(), selectButton = new();
	}
}
