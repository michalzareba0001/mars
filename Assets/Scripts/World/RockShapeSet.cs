using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Kształty kamieni z Blendera dla RockScatter: 6 głazów (zaokrąglony, kanciasty, warstwowy, pęknięty, płyta, graniak)
    /// i 6 drobnych kamyków. Umowa: ok. 1 m średnicy, środek w 0, płaski spód na −0,22 (gra skaluje każdy kamień).
    /// Plik leży w Assets/Resources/RockShapes.asset – RockScatter wczytuje go sam (Resources działa też w przeglądarce).
    /// Brak pliku albo pusta lista = kamienie generowane w kodzie jak dotąd.
    /// </summary>
    [CreateAssetMenu(menuName = "Mars Colony/Kształty kamieni", fileName = "RockShapes")]
    public class RockShapeSet : ScriptableObject
    {
        public const string ResourceName = "RockShapes";

        [SerializeField] private Mesh[] boulders = new Mesh[6];
        [SerializeField] private Mesh[] pebbles = new Mesh[6];

        public Mesh[] Boulders => boulders;
        public Mesh[] Pebbles => pebbles;

        public bool IsComplete
        {
            get
            {
                if (boulders == null || pebbles == null || boulders.Length < 6 || pebbles.Length < 6) return false;
                for (int i = 0; i < 6; i++)
                {
                    if (boulders[i] == null || pebbles[i] == null) return false;
                }

                return true;
            }
        }

#if UNITY_EDITOR
        public void Set(Mesh[] newBoulders, Mesh[] newPebbles)
        {
            boulders = newBoulders;
            pebbles = newPebbles;
        }
#endif
    }
}
