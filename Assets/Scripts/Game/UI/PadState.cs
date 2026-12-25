using UnityEngine;
using UnityEngine.InputSystem;

namespace GemTD.UI
{
	/// <summary>What a controller is doing this frame, by what it means in the game and not by where the button is.</summary>
	public struct PadState
	{
		/// <summary>Stick or cross; up is positive. Scroll is the other stick.</summary>
		public Vector2 Move, Scroll;
		public bool Confirm, Back, Grab, Rocks, Earlier, Later, Freeze, Speed, Menu, Gems;
		public bool Any => Move.x != 0 || Move.y != 0 || Scroll.y != 0 || Confirm || Back || Grab || Rocks || Earlier || Later || Freeze || Speed || Menu || Gems;

		/// <summary>
		/// Any controller Unity knows: Xbox, PlayStation, Switch Pro, and on the Switch itself the two Joy-Cons, held apart or
		/// on the console, which it hands over as one. Two Joy-Cons paired to a PC are two halves to Windows; Steam joins them.
		/// </summary>
		public static PadState Read()
		{
			PadState now = default;
			Gamepad pad = Gamepad.current;
			if (pad == null) return now;
			const float Rest = 0.4f;
			Vector2 stick = pad.leftStick.ReadValue(), cross = pad.dpad.ReadValue(), other = pad.rightStick.ReadValue();
			now.Move = stick.magnitude > Rest ? stick : cross;
			if (Mathf.Abs(other.y) > Rest) now.Scroll = other;
			// Nintendo says yes with the right button and no with the lower one; everyone else the other way round.
			bool swapped = IsNintendo(pad);
			now.Confirm = (swapped ? pad.buttonEast : pad.buttonSouth).isPressed;
			now.Back = (swapped ? pad.buttonSouth : pad.buttonEast).isPressed;
			now.Grab = (swapped ? pad.buttonNorth : pad.buttonWest).isPressed;
			now.Rocks = (swapped ? pad.buttonWest : pad.buttonNorth).isPressed;
			now.Earlier = pad.leftShoulder.isPressed;
			now.Later = pad.rightShoulder.isPressed;
			now.Freeze = pad.leftTrigger.isPressed;
			now.Speed = pad.rightTrigger.isPressed;
			now.Menu = pad.startButton.isPressed;
			now.Gems = pad.selectButton.isPressed;
			return now;
		}

		static bool IsNintendo(Gamepad pad) => Application.platform == RuntimePlatform.Switch || pad.layout.Contains("Switch") || pad.layout.Contains("NPad");

		/// <summary>The four face buttons as this controller prints them: yes, no, grab, rocks.</summary>
		public static (string Confirm, string Back, string Grab, string Rocks) Names()
		{
			Gamepad pad = Gamepad.current;
			// By place, X is on top on a Nintendo controller and at the left on an Xbox one: either way the letters come out the same.
			if (pad == null || IsNintendo(pad)) return ("A", "B", "X", "Y");
			return pad.layout.Contains("Dual") ? ("Cross", "Circle", "Square", "Triangle") : ("A", "B", "X", "Y");
		}
	}
}
