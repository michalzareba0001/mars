using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MarsColony.CameraControl
{
    /// <summary>
    /// Zasięg cieni dopasowany do widoku z góry. Kamera ortograficzna stoi daleko od terenu (ok. 60 m),
    /// a cienie liczą się tylko do „Shadow Distance” od kamery – przy stałych 60 m połowa planszy była bez cieni.
    /// Ten skrypt co klatkę liczy, jak daleko od kamery jest najdalszy widoczny kawałek terenu
    /// (zależy od przybliżenia), i ustawia tyle zasięgu cieni, ile trzeba – nie więcej (ostrzejsze cienie).
    /// Skrypt umieść na kamerze gry. Działa też w przeglądarce i na telefonie.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class OrthoShadowFitter : MonoBehaviour
    {
        [Tooltip("Zapas za najdalszym widocznym terenem (m) – na wysokie budynki i wzgórza")]
        [SerializeField, Min(0f)] private float margin = 10f;
        [Tooltip("Najmniejszy i największy zasięg cieni (m)")]
        [SerializeField] private Vector2 range = new Vector2(40f, 160f);

        private Camera cam;
        private UniversalRenderPipelineAsset asset;
        private float originalDistance;

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset != null) originalDistance = asset.shadowDistance;
        }

        private void OnDisable()
        {
            // W edytorze przywracamy wartość z pliku ustawień (żeby nie została zmieniona po wyjściu z Play).
            if (asset != null) asset.shadowDistance = originalDistance;
        }

        private void LateUpdate()
        {
            // Zmiana poziomu jakości (PC / Mobile) podmienia ustawienia renderowania.
            var current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (current != asset)
            {
                if (asset != null) asset.shadowDistance = originalDistance;
                asset = current;
                if (asset != null) originalDistance = asset.shadowDistance;
            }

            if (asset == null || !cam.orthographic) return;

            // Odległość od kamery do punktu terenu na środku ekranu + połowa wysokości kadru „w głąb” terenu.
            Vector3 forward = cam.transform.forward;
            float down = Mathf.Max(0.1f, -forward.y);
            float toGround = cam.transform.position.y / down;
            float depthPerScreenUnit = Mathf.Sqrt(1f - down * down) / down; // ile metrów w głąb na metr kadru w pionie
            float far = toGround + cam.orthographicSize * depthPerScreenUnit + margin;
            asset.shadowDistance = Mathf.Clamp(far, range.x, range.y);
        }
    }
}
