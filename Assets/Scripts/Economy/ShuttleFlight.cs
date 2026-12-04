using System;
using MarsColony.Landing;
using UnityEngine;

namespace MarsColony.Economy
{
    /// <summary>
    /// Lot małego pojazdu (kapsuła eksportowa, prom z turystami): start z płyty w górę albo lądowanie z góry na płytę,
    /// z płomieniem silnika. Po zakończeniu wywołuje onDone i (przy starcie) znika.
    /// </summary>
    public class ShuttleFlight : MonoBehaviour
    {
        private Vector3 from, to;
        private float seconds, elapsed;
        private bool ascending;
        private Action onDone;
        private ParticleSystem flame;

        public static ShuttleFlight Launch(GameObject prefab, Vector3 pad, bool ascend, float height, float seconds, Action onDone)
        {
            GameObject go = prefab != null ? Instantiate(prefab) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            var flight = go.AddComponent<ShuttleFlight>();
            flight.ascending = ascend;
            flight.from = ascend ? pad : pad + Vector3.up * height;
            flight.to = ascend ? pad + Vector3.up * height : pad;
            flight.seconds = Mathf.Max(0.5f, seconds);
            flight.onDone = onDone;
            go.transform.position = flight.from;

            var effects = FindAnyObjectByType<RocketEffects>(FindObjectsInactive.Include);
            if (effects != null)
            {
                flight.flame = RocketEffects.CreateSystem("Silnik", go.transform, effects.FireMaterial, false, 120);
                flight.flame.transform.localPosition = Vector3.down * 0.4f;
                var main = flight.flame.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 8f);
                main.startColor = new Color(1f, 0.7f, 0.35f, 1f);
                var shape = flight.flame.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 8f;
                shape.radius = 0.15f;
                shape.rotation = new Vector3(90f, 0f, 0f);
                var emission = flight.flame.emission;
                emission.rateOverTime = 90f;
                flight.flame.Play();
            }

            return flight;
        }

        private void Update()
        {
            // Czas rzeczywisty – krótka scenka, także przy przyspieszonej grze.
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            // Start: powoli, potem coraz szybciej; lądowanie: szybko, przy płycie wolno.
            float eased = ascending ? t * t : 1f - (1f - t) * (1f - t);
            transform.position = Vector3.Lerp(from, to, eased);
            if (t < 1f) return;

            onDone?.Invoke();
            onDone = null;
            if (ascending) Destroy(gameObject);
            else
            {
                if (flame != null) flame.Stop();
                Destroy(this);
            }
        }
    }
}
