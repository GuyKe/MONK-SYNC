using UnityEditor;

namespace Monk.EditorTools
{
    /// <summary>The player model's mesh must be readable at run time (ApeSkin splits the head off it), and it needs no cameras, lights or blend shapes.</summary>
    public class PlayerModelImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        private void OnPreprocessModel()
        {
            if (!assetPath.Contains("Resources/PlayerModel/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.isReadable = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
        }
    }
}
