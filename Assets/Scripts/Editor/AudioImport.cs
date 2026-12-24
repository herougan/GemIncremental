using System.IO;
using UnityEditor;
using UnityEngine;

namespace GemTD.EditorTools
{
	/// <summary>
	/// Sets how Unity stores everything under Resources/Audio, on every import, so nobody has to click
	/// through 190 files. To change a setting change it here: what's set in the Inspector is overwritten.
	/// </summary>
	public class AudioImport : AssetPostprocessor
	{
		const string Root = "Assets/Resources/Audio/";
		/// <summary>About a second of 16-bit mono at 44.1 kHz.</summary>
		const long LongEffectBytes = 90_000;

		/// <summary>Raise after changing a setting below, and Unity imports the files again.</summary>
		public override uint GetVersion() => 1;

		void OnPreprocessAudio()
		{
			if (!assetPath.StartsWith(Root)) return;
			AudioImporter importer = (AudioImporter)assetImporter;
			AudioImporterSampleSettings settings = importer.defaultSampleSettings;
			settings.compressionFormat = AudioCompressionFormat.Vorbis;
			// Resampling would move the loop points.
			settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
			importer.ambisonic = false;
			// Effects are mono files already. This switch would also normalise them again.
			importer.forceToMono = false;

			if (assetPath.StartsWith(Root + "Music/"))
			{
				// Two minutes of music unpacked is 20 MB of memory; streamed it's a small buffer.
				settings.loadType = AudioClipLoadType.Streaming;
				settings.quality = 0.6f;
				// Ready as soon as it's loaded, because a track may start part way in.
				settings.preloadAudioData = true;
				importer.loadInBackground = false;
			}
			else
			{
				// Short ones start at once and cost nothing to play; the few long ones stay packed.
				bool isLong = new FileInfo(assetPath).Length > LongEffectBytes;
				settings.loadType = isLong ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
				settings.quality = 0.7f;
				settings.preloadAudioData = true;
				importer.loadInBackground = false;
			}
			importer.defaultSampleSettings = settings;
		}
	}
}
