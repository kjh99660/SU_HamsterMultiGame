using UnityEditor;
using UnityEngine;

// Resources/Sounds의 소리를 가져올 때의 설정. 음악은 재생하면서 읽고, 효과음은 메모리에 풀어 둔다. 효과음 파일은 이미 한 채널이다.
public sealed class HamsterAudioImport : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Sounds/")) return;
        var importer = (AudioImporter)assetImporter;
        bool music = assetPath.Contains("/Music_");
        var settings = importer.defaultSampleSettings;
        settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
    }
}
