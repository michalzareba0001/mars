using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Landing;
using MarsColony.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// „Mars Colony/Efekty: lądowanie rakiet”: materiał ognia (świecący, addytywny), obiekt RocketEffects na scenie
    /// podpięty do dostaw i pierwszego lądowania, dźwięki silników / huku / wybuchu (AudioSetup).
    /// </summary>
    public static class RocketEffectsSetup
    {
        private const string FireMaterialPath = "Assets/Materials/M_EngineFire.mat";
        private const string DustMaterialPath = "Assets/Materials/M_RocketDust.mat";
        private const string PuffTexturePath = "Assets/Textures/T_DustPuff.png";

        [MenuItem("Mars Colony/Efekty: lądowanie rakiet")]
        public static void Run()
        {
            Material fire = CreateParticleMaterial(FireMaterialPath, true, new Color(1.6f, 1.25f, 1f, 1f));
            Material dust = CreateParticleMaterial(DustMaterialPath, false, Color.white);

            var effects = Object.FindAnyObjectByType<RocketEffects>(FindObjectsInactive.Include);
            if (effects == null) effects = new GameObject("RocketEffects").AddComponent<RocketEffects>();
            var so = new SerializedObject(effects);
            so.FindProperty("fireMaterial").objectReferenceValue = fire;
            so.FindProperty("dustMaterial").objectReferenceValue = dust;
            so.FindProperty("dustColor").colorValue = new Color(0.88f, 0.7f, 0.54f, 0.32f);
            so.FindProperty("grid").objectReferenceValue = Object.FindAnyObjectByType<BuildGrid>(FindObjectsInactive.Include);
            so.FindProperty("cameraController").objectReferenceValue =
                Object.FindAnyObjectByType<IsometricCameraController>(FindObjectsInactive.Include);
            so.ApplyModifiedPropertiesWithoutUndo();

            var camera = Object.FindAnyObjectByType<IsometricCameraController>(FindObjectsInactive.Include);
            var deliveries = Object.FindAnyObjectByType<DeliveryManager>(FindObjectsInactive.Include);
            if (deliveries != null)
            {
                so = new SerializedObject(deliveries);
                so.FindProperty("effects").objectReferenceValue = effects;
                so.FindProperty("cameraController").objectReferenceValue = camera;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var landing = Object.FindAnyObjectByType<LandingSequence>(FindObjectsInactive.Include);
            if (landing != null)
            {
                so = new SerializedObject(landing);
                so.FindProperty("effects").objectReferenceValue = effects;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Dłuższe zejście statku (6 → 8 s) – więcej czasu, żeby zobaczyć lądowanie.
            var settings = AssetDatabase.LoadAssetAtPath<DeliverySettings>("Assets/Data/Mission/DeliverySettings.asset");
            if (settings != null)
            {
                so = new SerializedObject(settings);
                SerializedProperty descent = so.FindProperty("descentSeconds");
                if (descent != null && descent.floatValue < 8f) descent.floatValue = 8f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }

            AudioSetup.Run();
            EditorSceneManager.MarkSceneDirty(effects.gameObject.scene);
            EditorSceneManager.SaveScene(effects.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Efekty rakiet gotowe: ogień, pył, wybuch, dźwięki.");
        }

        /// <summary>
        /// Miękka plama (ta sama tekstura co pył spod kół), nieoświetlana – kolor nie zależy od słońca.
        /// Ogień: mieszanie addytywne (dodaje światło, świeci w bloomie). Pył i dym: zwykła przezroczystość.
        /// </summary>
        private static Material CreateParticleMaterial(string path, bool additive, Color color)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PuffTexturePath));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
