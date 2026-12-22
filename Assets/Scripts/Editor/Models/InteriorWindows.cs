using System.IO;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Materiały szyb z widocznym wnętrzem (shader MarsColony/Interior Window).
    /// Blender renderuje pokoje do Assets/Textures/Interiors/&lt;Nazwa&gt;.png i zapisuje ich wymiary
    /// w rooms.json; tu z tego powstają materiały M_Int_&lt;Nazwa&gt; w Assets/Materials/Modules
    /// (tam, gdzie szuka ich podpinanie modeli z Blendera).
    /// </summary>
    public static class InteriorWindows
    {
        private const string TextureFolder = "Assets/Textures/Interiors";
        private const string MaterialFolder = "Assets/Materials/Modules";

        [System.Serializable]
        private class Room
        {
            public string name;
            public float w, h, d, c, o; // o = środek okna względem środka pokoju (pion)
        }

        [System.Serializable]
        private class RoomList
        {
            public Room[] rooms;
        }

        [MenuItem("Mars Colony/Modele/Wnętrza za oknami (materiały)")]
        public static void Run()
        {
            string json = Path.Combine(TextureFolder, "rooms.json");
            if (!File.Exists(json))
            {
                Debug.LogError($"Brak {json} – najpierw wyrenderuj wnętrza w Blenderze.");
                return;
            }

            Shader shader = Shader.Find("MarsColony/Interior Window");
            RoomList list = JsonUtility.FromJson<RoomList>(File.ReadAllText(json));
            foreach (Room room in list.rooms)
            {
                string texPath = $"{TextureFolder}/{room.name}.png";
                if (AssetImporter.GetAtPath(texPath) is TextureImporter importer)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = true;
                    importer.maxTextureSize = 1024; // lekko – także pod przeglądarkę
                    importer.SaveAndReimport();
                }

                string matPath = $"{MaterialFolder}/M_Int_{room.name}.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, matPath);
                }

                material.shader = shader;
                material.SetTexture("_RoomTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
                material.SetVector("_Room", new Vector4(room.w, room.h, room.d, room.c));
                material.SetFloat("_WindowHeight", room.o);
                material.SetFloat("_Reflection", 0.15f);
                material.SetColor("_GlassColor", new Color(0.42f, 0.38f, 0.36f));
                EditorUtility.SetDirty(material);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Wnętrza za oknami: {list.rooms.Length} materiałów.");
        }
    }
}
