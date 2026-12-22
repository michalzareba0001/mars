using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Budowanie gry jednym kliknięciem (krok 10):
    ///  - Mars Colony → Build → Android APK  → Builds/Android/MarsColony.apk
    ///  - Mars Colony → Build → PC (Linux)    → Builds/Linux/MarsColony.x86_64
    ///  - Mars Colony → Build → PC (Windows)  → Builds/Windows/MarsColony.exe
    /// Ustawia też wspólne opcje gracza (nazwa, identyfikator, tylko poziomo) i zapisuje otwarte sceny.
    /// Wynik (sukces/błąd, rozmiar, czas) trafia do konsoli i do Builds/build_result.txt.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class BuildTools
    {
        private const string ProductName = "Mars Colony";
        private const string AppId = "com.marscolony.prototype";
        private const string ResultFile = "Builds/build_result.txt";

        [MenuItem("Mars Colony/Build/Android APK")]
        public static void BuildAndroid()
        {
            ApplyCommonSettings();

            // Telefony: kod natywny IL2CPP dla 64-bitowego ARM (wymagane na współczesnych telefonach),
            // Android 8.0+, zwykły plik APK (nie paczka do sklepu).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.buildAppBundle = false;

            Build(BuildTarget.Android, "Builds/Android/MarsColony.apk");
        }

        [MenuItem("Mars Colony/Build/PC (Linux)")]
        public static void BuildLinux()
        {
            ApplyCommonSettings();
            Build(BuildTarget.StandaloneLinux64, "Builds/Linux/MarsColony.x86_64");
        }

        [MenuItem("Mars Colony/Build/PC (Windows)")]
        public static void BuildWindows()
        {
            ApplyCommonSettings();
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/MarsColony.exe");
        }

        private static void ApplyCommonSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, AppId);

            // Gra tylko w poziomie (16:9), obrót telefonu między dwiema stronami poziomu.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        private static void Build(BuildTarget target, string path)
        {
            // URP dobiera shadery i zasoby według AKTYWNEJ platformy edytora, a nie tej z opcji builda.
            // Build na inną platformę dostałby zasoby od niewłaściwego renderera (czarny obraz w grze).
            // Po przełączeniu edytor przeładowuje skrypty, dlatego sam build trzeba uruchomić ponownie.
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                string message = $"BŁĄD {target}: aktywna platforma to {EditorUserBuildSettings.activeBuildTarget}. " +
                                 "Przełączam platformę – po zakończeniu uruchom build jeszcze raz.";
                File.WriteAllText(ResultFile, message + "\n");
                Debug.LogError("Mars Colony: " + message);
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target);
                return;
            }

            // Zapisujemy otwarte sceny – inaczej Unity pyta o zapis w okienku i build czeka.
            EditorSceneManager.SaveOpenScenes();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = path,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            string text = summary.result == BuildResult.Succeeded
                ? $"OK {target}: {path} ({FileSizeMb(path):0.0} MB, {summary.totalTime.TotalMinutes:0.0} min)"
                : $"BŁĄD {target}: {summary.result}, błędów: {summary.totalErrors}";

            File.WriteAllText(ResultFile, text + "\n");
            if (summary.result == BuildResult.Succeeded) Debug.Log("Mars Colony: " + text);
            else Debug.LogError("Mars Colony: " + text);
        }

        /// <summary>Rozmiar pliku gry (raport Unity podaje sumę wszystkich danych, nie rozmiar APK).</summary>
        private static float FileSizeMb(string path) =>
            File.Exists(path) ? new FileInfo(path).Length / (1024f * 1024f) : 0f;
    }
}
