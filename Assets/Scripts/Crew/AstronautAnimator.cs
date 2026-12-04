using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Crew
{
    /// <summary>
    /// Proste animacje astronauty liczone w kodzie (bez Animatora i plików animacji):
    ///  - chodzenie: nogi i ręce na zmianę, lekkie kołysanie tułowia; tempo kroków rośnie z prędkością,
    ///  - majsterkowanie (budowa, naprawa, ulepszanie, uprawa): pochylenie, prawa ręka z kluczem
    ///    uderza/kręci, lewa przytrzymuje,
    ///  - spoczynek: swobodna postawa z delikatnym oddechem.
    /// Szuka w modelu stawów po nazwach (LegL, KneeL, ArmL, ElbowL… – tworzy je AstronautModelSetup).
    /// Czas gry (Time.deltaTime), więc pauza zatrzymuje też animację, a ×3 ją przyspiesza.
    /// </summary>
    public class AstronautAnimator : MonoBehaviour
    {
        [Tooltip("Długość kroku (m) – im krótszy, tym szybciej przebierają nogi")]
        [SerializeField, Min(0.1f)] private float strideLength = 0.9f;
        [SerializeField, Range(0f, 60f)] private float legSwing = 32f;
        [SerializeField, Range(0f, 60f)] private float armSwing = 26f;
        [Tooltip("Ile uderzeń kluczem na sekundę (przy ×1)")]
        [SerializeField, Min(0.1f)] private float workRate = 2.2f;
        [Tooltip("Jak szybko postawa przechodzi między chodzeniem, pracą i spoczynkiem")]
        [SerializeField, Min(0.1f)] private float blendSpeed = 6f;

        private Astronaut astronaut;
        private NavMeshAgent agent;
        private Transform body, torso, legL, legR, kneeL, kneeR, armL, armR, elbowL, elbowR, tool;
        private Vector3 bodyRest;
        private float walkPhase, workPhase, breathPhase;
        private float walkWeight, workWeight;

        private void Awake()
        {
            astronaut = GetComponent<Astronaut>();
            agent = GetComponent<NavMeshAgent>();
            body = Find("Model");
            torso = Find("Torso");
            legL = Find("LegL");
            legR = Find("LegR");
            kneeL = Find("KneeL");
            kneeR = Find("KneeR");
            armL = Find("ArmL");
            armR = Find("ArmR");
            elbowL = Find("ElbowL");
            elbowR = Find("ElbowR");
            tool = Find("Tool");
            if (body != null) bodyRest = body.localPosition;
        }

        private Transform Find(string partName)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == partName) return t;
            }

            return null;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            // Bez Astronaut (np. turysta) – tylko chód.
            if (dt <= 0f || (astronaut != null && (astronaut.IsDead || astronaut.IsInside))) return;

            float speed = agent != null && agent.enabled ? agent.velocity.magnitude : 0f;
            bool working = astronaut != null && astronaut.IsWorkingWithHands;
            float blend = 1f - Mathf.Exp(-blendSpeed * dt);
            walkWeight = Mathf.Lerp(walkWeight, working ? 0f : Mathf.Clamp01(speed / 0.6f), blend);
            workWeight = Mathf.Lerp(workWeight, working ? 1f : 0f, blend);

            walkPhase += speed / strideLength * Mathf.PI * dt;
            workPhase += workRate * 2f * Mathf.PI * dt;
            breathPhase += 1.6f * dt;

            float s = Mathf.Sin(walkPhase);
            float c = Mathf.Cos(walkPhase);
            float hit = Mathf.Sin(workPhase);
            // Uderzenie: szybko w dół, wolniej w górę.
            float strike = hit > 0f ? Mathf.Pow(hit, 0.6f) : hit * 0.5f;

            // Nogi: wymach w przód/tył, kolano zgięte w fazie przenoszenia; przy pracy lekki przysiad.
            float crouch = workWeight * 18f;
            SetX(legL, s * legSwing * walkWeight - crouch);
            SetX(legR, -s * legSwing * walkWeight - crouch);
            SetX(kneeL, Mathf.Max(0f, c) * 45f * walkWeight + crouch * 1.6f);
            SetX(kneeR, Mathf.Max(0f, -c) * 45f * walkWeight + crouch * 1.6f);

            // Ręce: przy chodzeniu przeciwnie do nóg; przy pracy prawa uderza kluczem, lewa przytrzymuje.
            float idleArm = Mathf.Sin(breathPhase) * 2f;
            float armLWalk = -s * armSwing;
            float armRWalk = s * armSwing;
            SetX(armL, Mix(idleArm, armLWalk, -55f));
            SetX(elbowL, Mix(-8f, -18f, -50f));
            SetX(armR, Mix(-idleArm, armRWalk, -75f + strike * 28f));
            SetX(elbowR, Mix(-8f, -18f, -45f - strike * 25f));

            // Tułów: kołysanie przy chodzeniu, pochylenie przy pracy, oddech w spoczynku.
            if (torso != null) torso.localRotation = Quaternion.Euler(Mix(Mathf.Sin(breathPhase) * 1f, 4f, 18f), 0f, c * 3f * walkWeight);
            if (body != null)
            {
                float bob = Mathf.Abs(s) * 0.05f * walkWeight - workWeight * 0.08f;
                body.localPosition = bodyRest + Vector3.up * bob;
            }

            if (tool != null) tool.gameObject.SetActive(workWeight > 0.4f);
        }

        /// <summary>Mieszanka trzech póz: spoczynek, chodzenie, praca – według bieżących wag.</summary>
        private float Mix(float idle, float walk, float work)
        {
            float value = Mathf.Lerp(idle, walk, walkWeight);
            return Mathf.Lerp(value, work, workWeight);
        }

        private static void SetX(Transform joint, float degrees)
        {
            if (joint != null) joint.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }
    }
}
