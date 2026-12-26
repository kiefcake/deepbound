using UnityEditor;

namespace Deepbound.EditorTools
{
    public class BlenderImportSettings : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Art/Blender/")) return;
            var m = (ModelImporter)assetImporter;
            m.globalScale = 1f;
            m.useFileScale = true;
            // tools/blender/figure.py writes the meshes in Unity's axes already.
            m.bakeAxisConversion = false;
            // Part merging, the reduced models and the outlines all read the mesh at runtime.
            m.isReadable = true;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = false;
            m.importBlendShapes = false;
            m.importCameras = false;
            m.importLights = false;
            m.addCollider = false;
        }
    }
}
