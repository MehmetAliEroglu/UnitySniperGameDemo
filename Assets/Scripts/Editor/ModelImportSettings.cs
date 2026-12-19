#if UNITY_EDITOR
using UnityEditor;

/// <summary>
/// Assets/Resources/Models altındaki hazır modellerin içe aktarma ayarları.
/// Mesh'ler okunabilir olur: çalışma anında eklenen MeshCollider'lar (gerçek şekle oturan isabet kutuları)
/// build alınmış oyunda da çalışsın diye. Gereksiz kamera/ışık içe aktarılmaz.
/// </summary>
public class ModelImportSettings : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Models/";

    // Sürüm değişince Unity bu klasördeki modelleri yeni ayarlarla yeniden içe aktarır
    public override uint GetVersion() => 2;

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var importer = (ModelImporter)assetImporter;
        importer.isReadable = true;
        importer.importCameras = false;
        importer.importLights = false;
    }
}
#endif
