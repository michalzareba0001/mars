using MarsColony.Building;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Podgląd wyglądu bez trybu Play: tymczasowa baza przy rakiecie (budynki, łazik, robot, astronauci)
    /// i zrzut z kamery gry do pliku PNG. Nic nie zapisuje się w scenie (obiekty mają HideFlags.DontSave).
    /// Menu: Mars Colony → Grafika: podgląd bazy / usuń podgląd.
    /// </summary>
    public static class LookPreview
    {
        private const string RootName = "TEMP_LookPreview";

        [MenuItem("Mars Colony/Grafika: podgląd bazy")]
        public static void Show()
        {
            Clear();
            var root = new GameObject(RootName);
            var rocket = Object.FindAnyObjectByType<Rocket>(FindObjectsInactive.Include);
            Vector3 c = rocket != null ? rocket.transform.position : Vector3.zero;

            if (rocket != null && !rocket.gameObject.activeInHierarchy)
            {
                var copy = Object.Instantiate(rocket.gameObject, c, rocket.transform.rotation, root.transform);
                copy.SetActive(true);
            }

            (string file, Vector3 offset, float yaw)[] modules =
            {
                ("Bedroom", new Vector3(-7f, 0f, 0f), 0f), ("Greenhouse", new Vector3(8f, 0f, -6f), 0f),
                ("SolarPanels", new Vector3(8f, 0f, 4f), 0f), ("SolarPanels", new Vector3(11f, 0f, 4f), 0f),
                ("Battery", new Vector3(8f, 0f, 8f), 0f), ("Workshop", new Vector3(-8f, 0f, -9f), 0f),
                ("WaterTower", new Vector3(2f, 0f, 9f), 0f), ("ResearchCenter", new Vector3(-3f, 0f, 9f), 0f)
            };
            foreach ((string file, Vector3 offset, float yaw) in modules)
            {
                var def = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"Assets/Data/Modules/{file}.asset");
                if (def == null || def.Prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(def.Prefab, root.transform);
                go.transform.SetPositionAndRotation(c + offset, Quaternion.Euler(0f, yaw, 0f));
            }

            Place("Assets/Prefabs/Rover.prefab", root, c + new Vector3(3f, 0f, -6f), 30f);
            Place("Assets/Prefabs/Robot.prefab", root, c + new Vector3(0.5f, 0f, -5.5f), 200f);
            Place("Assets/Prefabs/Astronaut.prefab", root, c + new Vector3(-2.5f, 0f, -4f), 150f);
            Place("Assets/Prefabs/Astronaut.prefab", root, c + new Vector3(-1.6f, 0f, -4.6f), 210f);

            // Komponenty gry (AI, nawigacja) są niepotrzebne w podglądzie – wyłączamy je.
            foreach (Behaviour behaviour in root.GetComponentsInChildren<Behaviour>(true))
            {
                if (!(behaviour is Light)) behaviour.enabled = false;
            }

            // DontSave tylko w trybie edycji (żeby podgląd nie zapisał się w scenie). W trybie Play obiekt
            // z DontSave przetrwałby wyjście z Play i został w edytorze – a potem pojawiał się w każdej grze.
            if (!Application.isPlaying)
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            }
        }

        [MenuItem("Mars Colony/Grafika: usuń podgląd")]
        public static void Clear()
        {
            // Wszystkie kopie podglądu (także ukryte i te, które zostały po trybie Play).
            foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go != null && go.name == RootName && go.transform.parent == null && !EditorUtility.IsPersistent(go))
                    Object.DestroyImmediate(go);
            }
        }

        /// <summary>Zrzut z kamery gry (z wygładzaniem krawędzi) do pliku PNG.</summary>
        public static void Capture(string path, int width = 1600, int height = 900)
        {
            var probe = Object.FindAnyObjectByType<ReflectionProbe>();
            if (probe != null)
            {
                probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                probe.RenderProbe();
            }

            Camera cam = Camera.main;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            var resolved = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(rt, resolved);
            RenderTexture.active = resolved;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            rt.Release();
            resolved.Release();
        }

        /// <summary>
        /// Zrzut pojedynczego budynku (prefab z Assets/Prefabs/Modules) postawionego na chwilę na płaskim terenie
        /// przy lądowisku – do porównań „przed/po” przy pracy nad modelami. Tylko w trybie edycji.
        /// </summary>
        public static void CaptureBuilding(string module, string path, float size, float yaw, float focusHeight = 1.2f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Modules/{module}.prefab")
                         ?? AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{module}.prefab"); // pojazdy, rakieta
            if (prefab == null || Application.isPlaying) return;
            var at = new Vector3(6f, 0f, -6f);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.hideFlags = HideFlags.DontSave;
            go.transform.position = at;
            foreach (Behaviour behaviour in go.GetComponentsInChildren<Behaviour>(true))
            {
                if (!(behaviour is Light)) behaviour.enabled = false;
            }

            Camera cam = Camera.main;
            Vector3 position = cam.transform.position;
            Quaternion rotation = cam.transform.rotation;
            float oldSize = cam.orthographicSize;
            cam.transform.rotation = Quaternion.Euler(30f, yaw, 0f);
            cam.transform.position = at + Vector3.up * focusHeight - cam.transform.forward * 60f;
            cam.orthographicSize = size;
            try
            {
                Capture(path, 1200, 900);
            }
            finally
            {
                cam.transform.SetPositionAndRotation(position, rotation);
                cam.orthographicSize = oldSize;
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>Zbliżenie: kamera gry na chwilę patrzy na punkt z mniejszym kadrem (orthographicSize), potem wraca.</summary>
        public static void CaptureCloseup(string path, Vector3 target, float size)
        {
            Camera cam = Camera.main;
            Vector3 position = cam.transform.position;
            float oldSize = cam.orthographicSize;
            Vector3 offset = position - cam.transform.forward * 0f;
            // Przesuwamy kamerę równolegle tak, żeby środek kadru wypadł na target.
            Plane ground = new Plane(Vector3.up, new Vector3(0f, target.y, 0f));
            var ray = new Ray(position, cam.transform.forward);
            ground.Raycast(ray, out float distance);
            Vector3 center = ray.GetPoint(distance);
            cam.transform.position = position + (target - center);
            cam.orthographicSize = size;
            Capture(path);
            cam.transform.position = position;
            cam.orthographicSize = oldSize;
        }

        private static void Place(string path, GameObject root, Vector3 position, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }
    }
}
