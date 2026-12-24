using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Hit flash and status tint for one model, without giving it materials of its own. Both travel in the
	/// renderer's shader user value, one number per object that the SRP Batcher carries along, where a
	/// MaterialPropertyBlock would take the object out of its batch. GemTD.hlsl unpacks it.
	/// </summary>
	public static class ModelTint
	{
		/// <summary>Bits 0-4 flash, 5-9 tint strength, 10-21 tint colour at 4 bits a channel. Bit 30 keeps the word a normal float: the GPU sees it as one, and may flush very small ones to 0.</summary>
		public static uint Pack(float flash, Color tint, float strength)
		{
			uint word = Steps(flash, 31), tinted = Steps(strength, 31);
			// A tint too faint to count is left out whole, so that an untouched model really is 0.
			if (tinted > 0) word |= tinted << 5 | Steps(tint.r, 15) << 10 | Steps(tint.g, 15) << 14 | Steps(tint.b, 15) << 18;
			return word == 0 ? 0 : word | 0x40000000u;
		}

		static uint Steps(float value, int most) => (uint)Mathf.RoundToInt(Mathf.Clamp01(value) * most);

		public static void Set(Renderer renderer, uint word)
		{
			if (renderer is MeshRenderer still) still.SetShaderUserValue(word);
			else if (renderer is SkinnedMeshRenderer skinned) skinned.SetShaderUserValue(word);
		}

		public static void Set(Renderer[] renderers, uint word)
		{
			foreach (Renderer renderer in renderers) if (renderer != null) Set(renderer, word);
		}
	}
}
