using UnityEditor;
using UnityEngine;

/// <summary>How the sounds are packed for each platform. Set here instead of by hand, so a new file is right from the start.</summary>
public sealed class Imports : AssetPostprocessor
{
    public override uint GetVersion() => 5;

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
        var i = (AudioImporter)assetImporter; bool music = assetPath.Contains("/Music/"); i.loadInBackground = false; i.forceToMono = false;

        // The default is what a browser needs, because this Unity accepts no settings of its own for the web. It can only start and loop a sound to the
        // exact sample when the sound is unpacked: otherwise Safari and Firefox play long ones through <audio>, and the layers of the tune drift apart.
        var s = i.defaultSampleSettings; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.compressionFormat = AudioCompressionFormat.Vorbis;     // becomes AAC there
        s.loadType = AudioClipLoadType.DecompressOnLoad; s.quality = music ? .36f : .7f; s.preloadAudioData = !music; i.defaultSampleSettings = s;

        // Everywhere else music stays packed in memory. It is loaded when a lane needs it; everything else is ready at once
        s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.quality = music ? .62f : .9f;
        foreach (var platform in new[] { "Standalone", "Android", "iOS" }) if (!i.SetOverrideSampleSettings(platform, s)) context.LogImportWarning($"{platform} does not take its own sound settings");
    }
}
