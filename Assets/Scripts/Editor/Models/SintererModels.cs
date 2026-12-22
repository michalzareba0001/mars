using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>Spiekarka regolitu (3×3): model z Blendera (~/blender/mcb_scripts/sinterer.py).</summary>
    public static partial class ModuleModels
    {
        public static void Sinterer()
        {
            // Nowy budynek nie ma jeszcze prefabu – najpierw prosta bryła z kodu (tworzy prefab z dzieckiem „Model”),
            // potem podmieniamy ją na model z Blendera.
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Sinterer.prefab") == null)
            {
                var b = new ModelBuilder();
                int dark = b.Mat(M.Dark), panels = b.Mat(M.Panels);
                b.Box(dark, new Vector3(0f, 0.1f, 0f), new Vector3(2.9f, 0.2f, 2.9f));
                b.Box(panels, new Vector3(0f, 0.8f, 0f), new Vector3(2f, 1.2f, 1f));
                Save("Sinterer", b);
            }

            BlenderModels.TryModule("Sinterer");
        }
    }
}
