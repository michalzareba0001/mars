using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Pomocnicy do szybkich testów w trybie Play (wywoływani z konsoli edytora / Unity MCP): nowa gra, lądowanie,
    /// zamknięcie transmisji, postawienie gotowego budynku, dodanie zasobów. Nie trafiają do gry (skrypt edytora).
    /// </summary>
    public static class PlayTestHelpers
    {
        public static bool StartNewGame()
        {
            foreach (UIDocument doc in Object.FindObjectsByType<UIDocument>())
            {
                Button b = doc.rootVisualElement?.Q<Button>("menu-new");
                if (b == null) continue;
                using (NavigationSubmitEvent e = NavigationSubmitEvent.GetPooled())
                {
                    e.target = b;
                    b.SendEvent(e);
                }

                return true;
            }

            return false;
        }

        /// <summary>Zatwierdza lądowanie, gdy wybór miejsca jest gotowy. Zwraca stan: „ląduje”, „gotowe”, „czeka”.</summary>
        public static string Land()
        {
            var land = Object.FindAnyObjectByType<LandingSequence>();
            if (land.IsFinished) return "gotowe";
            if (land.IsChoosingSite && !land.CanLandHere)
            {
                Vector2Int c = land.ZoneCenter;
                for (int r = 0; r < 8 && !land.CanLandHere; r++)
                    for (int dx = -r; dx <= r && !land.CanLandHere; dx++)
                        for (int dz = -r; dz <= r && !land.CanLandHere; dz++)
                            land.AimAt(new Vector2Int(c.x + dx, c.y + dz));
            }

            if (land.CanLandHere)
            {
                land.ConfirmLanding();
                return "ląduje";
            }

            return "czeka";
        }

        public static int CloseStory()
        {
            var story = Object.FindAnyObjectByType<StoryManager>();
            int n = 0;
            while (story.IsShowing && n++ < 30)
            {
                if (story.AwaitingDecision) story.Choose(0);
                else story.Advance();
            }

            return n;
        }

        public static void AddResources(float amount, params string[] names)
        {
            var res = Object.FindAnyObjectByType<ResourceManager>();
            foreach (ResourceDefinition r in res.Resources)
                if (r != null && System.Array.IndexOf(names, r.name) >= 0) res.Add(r, amount);
        }

        /// <summary>Stawia gotowy budynek wolnostojący obok rakiety (szuka wolnego miejsca po spirali).</summary>
        public static ModuleRuntime PlaceNearRocket(string module, int startOffset = 3)
        {
            var def = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"Assets/Data/Modules/{module}.asset");
            var rocket = Object.FindAnyObjectByType<Rocket>();
            var placer = Object.FindAnyObjectByType<BuildingPlacer>();
            var grid = Object.FindAnyObjectByType<BuildGrid>();
            Vector2Int size = def.Footprint;
            Vector2Int c = Vector2Int.RoundToInt(rocket.Footprint.center);
            for (int r = startOffset; r < 60; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue;
                        var area = new RectInt(c.x + dx, c.y + dz, size.x, size.y);
                        if (!grid.CanPlace(area)) continue;
                        GameObject go = placer.RestoreBuilding(def, area, Quaternion.identity, null, def.BuildHours);
                        return go.GetComponent<ModuleRuntime>();
                    }
            }

            return null;
        }

        /// <summary>Gotowe połączenie (Cable / Pipe / Rail) budynku z rakietą – jak przy wczytaniu zapisu.</summary>
        public static bool ConnectToRocket(ModuleRuntime module, string link)
        {
            var def = AssetDatabase.LoadAssetAtPath<MarsColony.Networks.LinkDefinition>($"Assets/Data/Networks/{link}.asset");
            var rocket = Object.FindAnyObjectByType<Rocket>();
            var grid = Object.FindAnyObjectByType<BuildGrid>();
            var networks = Object.FindAnyObjectByType<MarsColony.Networks.NetworkManager>();
            var path = new System.Collections.Generic.List<Vector2Int>();
            RectInt area = module.GetComponent<PlacedBuilding>() != null ? module.GetComponent<PlacedBuilding>().Area : module.Area;
            if (!MarsColony.Networks.GridPathfinder.TryFindPath(grid, area, rocket.Footprint, 1f, path)) return false;
            return networks.RestoreLink(def, module.gameObject, rocket.gameObject, path, 0f, 9999f, false) != null;
        }

        /// <summary>Stawia gotowy segment bazy przy pierwszym wolnym złączu.</summary>
        public static ModuleRuntime DockAnywhere(string module)
        {
            var def = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"Assets/Data/Modules/{module}.asset");
            var placer = Object.FindAnyObjectByType<BuildingPlacer>();
            var grid = Object.FindAnyObjectByType<BuildGrid>();
            foreach (BaseSegment segment in BaseSegment.All)
            {
                foreach (BaseSegment.Connector c in segment.Connectors)
                {
                    if (!c.IsFree) continue;
                    RectInt area = c.GetAttachedArea(def.Footprint);
                    if (!grid.CanPlace(area)) continue;
                    float yaw = Mathf.Atan2(c.Direction.x, c.Direction.y) * Mathf.Rad2Deg;
                    GameObject go = placer.RestoreBuilding(def, area, Quaternion.Euler(0f, yaw, 0f), c, def.BuildHours);
                    return go.GetComponent<ModuleRuntime>();
                }
            }

            return null;
        }
    }
}
