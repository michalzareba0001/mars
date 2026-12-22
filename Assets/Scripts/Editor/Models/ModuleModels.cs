using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Modele wszystkich modułów generowane z kodu (low-poly, ale z detalami).
    /// Menu: Mars Colony → Modele → Wszystkie moduły (najpierw tekstury, potem modele).
    ///
    /// Każdy moduł ma inną sylwetkę, żeby dało się go rozpoznać z daleka:
    ///  - sypialnia: miękki, pikowany moduł mieszkalny z okienkami,
    ///  - prysznice: ośmiokątny zbiornik z bakami wody na dachu (bez okien),
    ///  - kuchnia: dach jednospadowy, komin, wyciąg, skrzynie z żywnością,
    ///  - warsztat (4×8): długa hala z dachem szedowym, brama w pasach ostrzegawczych, żuraw,
    ///    a od strony bazy część biurowa z oknami,
    ///  - pokój relaksu (6×6): duża kopuła z pasem panoramicznych okien i anteną satelitarną,
    ///  - generator tlenu: zbiorniki O₂ i H₂, komin,
    ///  - panele, bateria, ekstraktor wody, kopalnia, lądowisko – instalacje na zewnątrz.
    ///
    /// Układ: środek modelu = środek obszaru budynku, 1 pole = 1 m. Segmenty bazy mają korytarz do złącza
    /// po stronie −Z (tam jest segment-gospodarz), więc detale „od frontu” są na +Z i po bokach.
    /// Wynik: siatki w Assets/Models/Modules/&lt;Nazwa&gt;.asset i materiały w prefabach Assets/Prefabs/Modules.
    /// </summary>
    public static partial class ModuleModels
    {
        private const string MeshFolder = "Assets/Models/Modules";
        private const string PrefabFolder = "Assets/Prefabs/Modules";

        /// <summary>Wysokość osi korytarza między segmentami.</summary>
        private const float CorridorY = 0.62f;

        /// <summary>Tylko budynki poprawione w kroku „śluzy i wieżowce” (bez przebudowy pojazdów i tekstur).</summary>
        [MenuItem("Mars Colony/Modele/Śluzy i wieżowiec")]
        public static void AirlocksAndTower()
        {
            Bedroom();
            Workshop();
            OxygenGenerator();
            Storage();
            WaterRecycler();
            FoodStorage();
            GreenhouseModelSetup.Run();
            LevelVisualsSetup.Run();
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: śluzy wejściowe i sypialnia-wieżowiec gotowe.");
        }

        /// <summary>Krok 3 grafiki – pilotaż detali (ModelDetails) na warsztacie i sypialni.</summary>
        [MenuItem("Mars Colony/Modele/Detale: warsztat i sypialnia")]
        public static void DetailPilot()
        {
            Workshop();
            Bedroom();
            LevelVisualsSetup.RunFor("Workshop", "Bedroom");
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: detale warsztatu i sypialni gotowe.");
        }

        /// <summary>Detale – partia 1: segmenty bazy.</summary>
        [MenuItem("Mars Colony/Modele/Detale: segmenty bazy")]
        public static void DetailBaseSegments()
        {
            Showers();
            Kitchen();
            RelaxRoom();
            Gym();
            MedBay();
            LevelVisualsSetup.RunFor("Showers", "Kitchen", "RelaxRoom", "Gym", "MedBay");
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: detale segmentów bazy gotowe.");
        }

        /// <summary>Detale – wnętrza widoczne przez szkło: szklarnia (uprawy), pokój relaksu, taras widokowy.</summary>
        [MenuItem("Mars Colony/Modele/Detale: wnętrza (szklarnia, relaks, taras)")]
        public static void DetailInteriors()
        {
            GreenhouseModelSetup.Run();
            RelaxRoom();
            ObservationDeck();
            LevelVisualsSetup.RunFor("Greenhouse", "RelaxRoom", "ObservationDeck");
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: wnętrza gotowe.");
        }

        /// <summary>Detale – partia 2: hale i instalacje przemysłowe.</summary>
        [MenuItem("Mars Colony/Modele/Detale: hale przemysłowe")]
        public static void DetailIndustry()
        {
            OxygenGenerator();
            Storage();
            WaterRecycler();
            RoverGarage();
            FoodStorage();
            RobotFactory();
            LevelVisualsSetup.RunFor("OxygenGenerator", "Storage", "WaterRecycler", "RoverGarage", "FoodStorage", "RobotFactory");
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: detale hal przemysłowych gotowe.");
        }

        /// <summary>Tylko ambulatorium (czerwony pas i duże czerwone krzyże).</summary>
        [MenuItem("Mars Colony/Modele/Ambulatorium")]
        public static void MedBayOnly()
        {
            MedBay();
            LevelVisualsSetup.RunFor("MedBay");
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: model ambulatorium gotowy.");
        }

        /// <summary>Detale – partia 3: kino, szkoła, centrum badań, laboratorium, stacja meteo (i nowe okna w całej bazie).</summary>
        [MenuItem("Mars Colony/Modele/Detale: budynki społeczne i nauka")]
        public static void DetailCivic()
        {
            Cinema();
            School();
            ResearchCenter();
            ScienceCenter();
            WeatherStation();
            LevelVisualsSetup.RunFor("Cinema", "School", "ResearchCenter", "ScienceCenter", "WeatherStation");
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: detale budynków społecznych i nauki gotowe.");
        }

        /// <summary>Detale – partia 4: farmy (kompostownik, grzybiarnia, kurnik, hodowla ryb).</summary>
        [MenuItem("Mars Colony/Modele/Detale: farmy")]
        public static void DetailFarms()
        {
            Composter();
            MushroomFarm();
            ChickenCoop();
            FishFarm();
            LevelVisualsSetup.RunFor("Composter", "MushroomFarm", "ChickenCoop", "FishFarm");
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: detale farm gotowe.");
        }

        /// <summary>Detale – partia 5: instalacje na zewnątrz.</summary>
        [MenuItem("Mars Colony/Modele/Detale: instalacje na zewnątrz")]
        public static void DetailOutdoor()
        {
            OxygenTank();
            WaterExtractor();
            Battery();
            WindTurbine();
            Mine();
            LandingPad();
            LevelVisualsSetup.RunFor("OxygenTank", "WaterExtractor", "Battery", "WindTurbine", "Mine", "LandingPad");
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: detale instalacji gotowe.");
        }

        /// <summary>Detale – partia 6: pojazdy i rakieta (prefaby pojazdów aktualizowane w miejscu).</summary>
        [MenuItem("Mars Colony/Modele/Detale: pojazdy i rakieta")]
        public static void DetailVehicles()
        {
            Rover();
            TransportRoverModel();
            Robot();
            RocketModel.Run();
            LevelVisualsSetup.RunFor("Rocket");
            RealisticLookSetup.ApplyEffects();
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: detale pojazdów i rakiety gotowe.");
        }

        [MenuItem("Mars Colony/Modele/Wszystkie moduły")]
        public static void RunAll()
        {
            ModuleTextures.Run();
            Bedroom();
            Showers();
            Kitchen();
            Workshop();
            RelaxRoom();
            OxygenGenerator();
            SolarPanels();
            Battery();
            WaterExtractor();
            Mine();
            LandingPad();
            GreenhouseModelSetup.Run();
            Rover();
            OreDeposit();
            Gym();
            MedBay();
            Storage();
            WaterRecycler();
            WeatherStation();
            RoverGarage();
            FoodStorage();
            OxygenTank();
            RobotFactory();
            Robot();
            FishFarm();
            TransportRoverModel();
            WaterTower();
            WindTurbine();
            Cinema();
            School();
            ResearchCenter();
            ScienceCenter();
            Cemetery();
            Composter();
            MushroomFarm();
            ChickenCoop();
            ObservationDeck();
            RocketModel.Run();
            // Zapis modeli usuwa dodatkowe części prefabów – wygląd poziomów dokładamy na końcu.
            LevelVisualsSetup.Run();
            // Prefaby pojazdów powstały od nowa – podpinamy z powrotem pył spod kół.
            RealisticLookSetup.ApplyEffects();
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: modele modułów gotowe.");
        }

        // =====================================================================
        // Segmenty bazy
        // =====================================================================

        /// <summary>
        /// Sypialnia – marsjański wieżowiec: parter (twardy pierścień, pikowane ściany, okienka kajut, korytarz),
        /// osobne piętro (pas stropu, ściany, okna dookoła) i dach (spłaszczona kopułka, właz, antena).
        /// BedroomTower układa tyle pięter, ile wynosi poziom sypialni (do 10), i przesuwa dach na szczyt.
        /// </summary>
        private static void Bedroom()
        {
            // Sypialnia ma model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasBedroom)
            {
                BlenderModels.Bedroom();
                return;
            }

            const float groundTop = 2.02f, floorHeight = 1.3f;

            // ---------- Parter ----------
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), soft = b.Mat(M.Insulation);
            int accent = b.Mat(M.Load("M_AccentBedroom"));
            const float h = 1.8f;

            Plinth(b, h, h);
            b.ChamferBox(panels, new Vector3(0f, 0.16f + 0.28f, 0f), new Vector3(3.6f, 0.56f, 3.6f), 0.75f);
            b.ChamferBox(accent, new Vector3(0f, 0.74f, 0f), new Vector3(3.64f, 0.08f, 3.64f), 0.76f);
            b.ChamferBox(soft, new Vector3(0f, 0.78f + 0.62f, 0f), new Vector3(3.5f, 1.24f, 3.5f), 0.74f);
            foreach (float z in new[] { -0.75f, 0.05f, 0.85f })
            {
                ModelDetails.RecessedWindow(b, new Vector3(1.75f, 1.45f, z), 90f, 0.38f, 0.38f);
                ModelDetails.RecessedWindow(b, new Vector3(-1.75f, 1.45f, z), -90f, 0.38f, 0.38f);
            }

            ModelDetails.RecessedWindow(b, new Vector3(0f, 1.4f, 1.75f), 0f, 0.95f, 0.45f);
            int dark = b.Mat(M.Dark);
            // Słupki konstrukcji na ściętych narożnikach i obręcz pod stropem.
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    b.Box(dark, new Vector3(x * 1.41f, 1.09f, z * 1.41f), new Vector3(0.09f, 1.86f, 0.09f));
            b.ChamferBox(dark, new Vector3(0f, 1.99f, 0f), new Vector3(3.56f, 0.06f, 3.56f), 0.75f);
            // Pion instalacyjny (ciągnie się przez wszystkie piętra), skrzynka elektryczna, kratka.
            BedroomRiser(b, 0.16f, 2.02f);
            ModelDetails.ElectricalBox(b, new Vector3(-0.8f, 0.44f, 1.8f), 0f, 0.26f, 0.3f, 0.16f);
            ModelDetails.Vent(b, new Vector3(0.75f, 0.44f, 1.8f), 0f, 0.36f, 0.22f);
            Corridor(b, -1.75f);
            Save("Bedroom", b);

            // ---------- Piętro ----------
            var f = new ModelBuilder();
            int fPanels = f.Mat(M.Panels), fSoft = f.Mat(M.Insulation), fAccent = f.Mat(M.Load("M_AccentBedroom")), fDark = f.Mat(M.Dark);
            f.ChamferBox(fPanels, new Vector3(0f, 0.06f, 0f), new Vector3(3.62f, 0.12f, 3.62f), 0.76f);   // strop
            f.ChamferBox(fAccent, new Vector3(0f, 0.14f, 0f), new Vector3(3.6f, 0.05f, 3.6f), 0.75f);     // pas w kolorze sypialni
            f.ChamferBox(fSoft, new Vector3(0f, 0.16f + 0.57f, 0f), new Vector3(3.5f, 1.14f, 3.5f), 0.74f);
            foreach (float x in new[] { -1.2f, 1.2f })
            {
                foreach (float z in new[] { -1.2f, 1.2f })
                {
                    // Słupki konstrukcji na ściętych narożnikach (na zewnątrz ścięcia, żeby było je widać).
                    f.Box(fDark, new Vector3(x * 1.175f, 0.7f, z * 1.175f), new Vector3(0.09f, 1.2f, 0.09f));
                }
            }

            foreach (float t in new[] { -0.75f, 0.05f, 0.85f })
            {
                ModelDetails.RecessedWindow(f, new Vector3(1.75f, 0.72f, t), 90f, 0.38f, 0.38f);
                ModelDetails.RecessedWindow(f, new Vector3(-1.75f, 0.72f, t), -90f, 0.38f, 0.38f);
                ModelDetails.RecessedWindow(f, new Vector3(t, 0.72f, 1.75f), 0f, 0.38f, 0.38f);
                // Od tyłu środkowe okno ustępuje pionowi instalacyjnemu.
                if (t < 0.5f) ModelDetails.RecessedWindow(f, new Vector3(t, 0.72f, -1.75f), 180f, 0.38f, 0.38f);
            }

            BedroomRiser(f, 0f, floorHeight);

            Mesh floorMesh = SaveMesh("BedroomFloor", f, MeshFolder);

            // ---------- Dach ----------
            var r = new ModelBuilder();
            int rSoft = r.Mat(M.Insulation), rDark = r.Mat(M.Dark), rSteel = r.Mat(M.Steel);
            r.Push(Vector3.zero, Quaternion.Euler(0f, 22.5f, 0f), new Vector3(1.62f, 0.5f, 1.62f));
            r.Dome(rSoft, Vector3.zero, 1f, 1f, 8, 3);
            r.Pop();
            r.Cylinder(rDark, new Vector3(0f, 0.43f, 0f), new Vector3(0f, 0.58f, 0f), 0.28f, 8);
            // Właz z obręczą i uchwytem, antena z talerzem.
            r.Cylinder(rSteel, new Vector3(0f, 0.58f, 0f), new Vector3(0f, 0.61f, 0f), 0.31f, 12);
            r.Box(rSteel, new Vector3(0f, 0.64f, 0f), new Vector3(0.2f, 0.03f, 0.03f));
            ModelDetails.Antenna(r, new Vector3(0.8f, 0.16f, -0.6f), 0.85f, 200f);
            // Koniec pionu instalacyjnego: rura wchodzi pod dach z kołnierzem.
            r.Cylinder(rDark, new Vector3(0.85f, -0.02f, -1.84f), new Vector3(0.85f, 0.14f, -1.84f), 0.06f, 8);
            Mesh roofMesh = SaveMesh("BedroomRoof", r, MeshFolder);

            // Dach jako dziecko „Roof” i komponent wieżowca w prefabie.
            const string prefabPath = PrefabFolder + "/Bedroom.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Transform oldRoof = root.transform.Find("Roof");
            if (oldRoof != null) Object.DestroyImmediate(oldRoof.gameObject);
            AddRendererChild(root, "Roof", roofMesh, r);
            root.transform.Find("Roof").localPosition = new Vector3(0f, groundTop, 0f);

            var tower = root.GetComponent<MarsColony.Building.BedroomTower>();
            if (tower == null) tower = root.AddComponent<MarsColony.Building.BedroomTower>();
            var so = new SerializedObject(tower);
            so.FindProperty("floorMesh").objectReferenceValue = floorMesh;
            SerializedProperty materials = so.FindProperty("floorMaterials");
            materials.arraySize = f.Materials.Count;
            for (int i = 0; i < f.Materials.Count; i++) materials.GetArrayElementAtIndex(i).objectReferenceValue = f.Materials[i];
            so.FindProperty("groundHeight").floatValue = groundTop;
            so.FindProperty("floorHeight").floatValue = floorHeight;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>
        /// Pion instalacyjny sypialni na tylnej ścianie (obok korytarza): dwie rury z obejmami. Na każdym piętrze
        /// ten sam odcinek w tym samym miejscu – w wieżowcu składa się w jedną ciągłą instalację.
        /// </summary>
        private static void BedroomRiser(ModelBuilder b, float y0, float y1)
        {
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), accent = b.Mat(M.Load("M_AccentBedroom"));
            b.Cylinder(steel, new Vector3(0.85f, y0, -1.84f), new Vector3(0.85f, y1, -1.84f), 0.045f, 8, false);
            b.Cylinder(accent, new Vector3(1.0f, y0, -1.82f), new Vector3(1.0f, y1, -1.82f), 0.03f, 8, false);
            for (float y = y0 + 0.35f; y < y1 - 0.1f; y += 0.6f)
            {
                b.Cylinder(dark, new Vector3(0.85f, y - 0.02f, -1.84f), new Vector3(0.85f, y + 0.02f, -1.84f), 0.06f, 8);
                ModelDetails.Sharp(b, () => b.Box(dark, new Vector3(0.925f, y, -1.79f), new Vector3(0.24f, 0.04f, 0.08f)));
            }
        }

        private static void Showers()
        {
            // Model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasShowers)
            {
                BlenderModels.Showers();
                return;
            }

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark);
            int accent = b.Mat(M.Load("M_AccentShowers"));
            const float r = 1.72f;
            float apothem = r * Mathf.Cos(Mathf.PI / 8f);

            Plinth(b, 1.8f, 1.8f);
            // Ośmiokątny zbiornik (bez okien – łazienka) ze stożkowym dachem.
            b.Tube(panels, new Vector3(0f, 0.16f, 0f), new Vector3(0f, 1.85f, 0f), r, r, 8, false, false, 22.5f);
            b.Tube(steel, new Vector3(0f, 1.85f, 0f), new Vector3(0f, 2.15f, 0f), r, 1.1f, 8, false, true, 22.5f);
            foreach (float y in new[] { 0.55f, 1.55f })
                b.Tube(accent, new Vector3(0f, y, 0f), new Vector3(0f, y + 0.08f, 0f), r + 0.03f, r + 0.03f, 8, false, false, 22.5f);

            // Dwa poziome baki na wodę na siodłach.
            foreach (float z in new[] { -0.38f, 0.38f })
            {
                b.Cylinder(steel, new Vector3(-0.8f, 2.48f, z), new Vector3(0.8f, 2.48f, z), 0.28f, 10);
                b.Tube(accent, new Vector3(-0.82f, 2.48f, z), new Vector3(-0.72f, 2.48f, z), 0.3f, 0.3f, 10);
                b.Tube(accent, new Vector3(0.72f, 2.48f, z), new Vector3(0.82f, 2.48f, z), 0.3f, 0.3f, 10);
                foreach (float x in new[] { -0.5f, 0.5f })
                    b.Box(dark, new Vector3(x, 2.2f, z), new Vector3(0.1f, 0.14f, 0.42f));
            }

            // Rury z baków w dół, po boku zbiornika – z kolankami i obejmami do ściany.
            float px = apothem + 0.08f;
            ModelDetails.Pipe(b, steel, new[]
            {
                new Vector3(0.82f, 2.48f, 0.38f), new Vector3(px, 2.48f, 0.38f), new Vector3(px, 0.16f, 0.38f)
            }, 0.05f, dark, Vector3.left, 0.05f);
            ModelDetails.Pipe(b, accent, new[]
            {
                new Vector3(0.82f, 2.4f, -0.38f), new Vector3(px, 2.4f, -0.38f), new Vector3(px, 0.16f, -0.38f)
            }, 0.04f, dark, Vector3.left, 0.05f);

            // Słupki konstrukcji na narożach ośmiokąta.
            for (int i = 0; i < 8; i++)
            {
                float a = (22.5f + i * 45f) * Mathf.Deg2Rad;
                var corner = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r + 0.01f);
                b.Box(dark, corner + Vector3.up * 1.0f, new Vector3(0.07f, 1.7f, 0.07f));
            }

            // Kratka wentylacji pary od frontu, skrzynka elektryczna z boku, drabinka na dach od tyłu.
            ModelDetails.Vent(b, new Vector3(0f, 1.05f, apothem), 0f, 0.9f, 0.45f);
            ModelDetails.ElectricalBox(b, new Vector3(-apothem, 1.0f, 0f), -90f, 0.36f, 0.42f, 0.16f);
            var ladderDir = new Vector3(0.7071f, 0f, -0.7071f);
            ModelDetails.Ladder(b, ladderDir * apothem + Vector3.up * 0.16f, ladderDir * apothem + Vector3.up * 1.85f, ladderDir);
            foreach (float x in new[] { -0.55f, 0.55f })
            {
                b.Cylinder(steel, new Vector3(x, 2.0f, 0.9f), new Vector3(x, 2.45f, 0.9f), 0.08f, 6);
                b.Tube(dark, new Vector3(x, 2.45f, 0.9f), new Vector3(x, 2.55f, 0.9f), 0.14f, 0.02f, 6);
            }

            Corridor(b, -apothem);
            Save("Showers", b);
        }

        private static void Kitchen()
        {
            // Model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasKitchen)
            {
                BlenderModels.Kitchen();
                return;
            }

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int accent = b.Mat(M.Load("M_AccentKitchen"));
            const float hx = 1.5f, hz = 1.8f, wallTop = 1.7f, ridge = 2.3f;

            Plinth(b, 1.8f, 1.8f);
            b.ChamferBox(panels, new Vector3(0f, 0.16f + (wallTop - 0.16f) / 2f, 0f), new Vector3(hx * 2f, wallTop - 0.16f, hz * 2f), 0.3f);
            b.ChamferBox(accent, new Vector3(0f, 0.6f, 0f), new Vector3(hx * 2f + 0.04f, 0.09f, hz * 2f + 0.04f), 0.31f);

            // Dach jednospadowy (wyżej od strony bazy), z okapem.
            float ex = hx + 0.12f, ez = hz + 0.12f;
            var fl = new Vector3(-ex, wallTop, ez);
            var fr = new Vector3(ex, wallTop, ez);
            var br = new Vector3(ex, ridge, -ez);
            var bl = new Vector3(-ex, ridge, -ez);
            var blLow = new Vector3(-ex, wallTop, -ez);
            var brLow = new Vector3(ex, wallTop, -ez);
            b.Quad(metal, new Vector3(0f, 1f, 0.3f), fl, fr, br, bl);
            b.Polygon(panels, Vector3.left, fl, blLow, bl);
            b.Polygon(panels, Vector3.right, fr, brLow, br);
            b.Quad(panels, Vector3.back, blLow, brLow, br, bl);
            b.Quad(dark, Vector3.down, fl, fr, brLow, blLow);

            // Komin z daszkiem i okap wyciągu.
            b.Cylinder(steel, new Vector3(1.0f, 1.9f, -1.1f), new Vector3(1.0f, 3.0f, -1.1f), 0.15f, 8);
            b.Tube(dark, new Vector3(1.0f, 3.0f, -1.1f), new Vector3(1.0f, 3.18f, -1.1f), 0.26f, 0.02f, 8);
            b.Box(dark, new Vector3(-0.6f, RoofY(-0.4f, hz, wallTop, ridge) + 0.12f, -0.4f), new Vector3(0.8f, 0.3f, 0.6f));
            b.Cylinder(steel, new Vector3(-0.6f, RoofY(-0.4f, hz, wallTop, ridge) + 0.27f, -0.4f),
                new Vector3(-0.6f, RoofY(-0.4f, hz, wallTop, ridge) + 0.33f, -0.4f), 0.22f, 10);

            // Okno z blatem od frontu i okienko z boku (we wnękach).
            ModelDetails.RecessedWindow(b, new Vector3(0f, 1.15f, hz), 0f, 1.25f, 0.5f);
            b.Box(steel, new Vector3(0f, 0.83f, hz + 0.08f), new Vector3(1.35f, 0.05f, 0.16f));
            ModelDetails.RecessedWindow(b, new Vector3(-hx, 1.2f, 0.45f), -90f, 0.45f, 0.35f);

            // Żebra na bokach, kanał wyciągu po ścianie na dach, kratka, skrzynka elektryczna, lampa nad oknem.
            foreach (float side in new[] { -1f, 1f })
                ModelDetails.WallRibs(b, metal, new Vector3(side * hx, 0.16f, -hz), new Vector3(side * hx, 0.16f, hz),
                    new Vector3(side, 0f, 0f), wallTop - 0.16f, 0.9f, 0.07f, 0.035f, false);
            ModelDetails.Pipe(b, steel, new[]
            {
                new Vector3(-hx - 0.24f, 0.16f, -1.25f), new Vector3(-hx - 0.24f, 2.38f, -1.25f),
                new Vector3(-0.9f, 2.38f, -1.25f)
            }, 0.07f, dark, Vector3.right, 0.17f);
            ModelDetails.Vent(b, new Vector3(-hx, 1.15f, -0.5f), -90f, 0.4f, 0.3f);
            ModelDetails.ElectricalBox(b, new Vector3(hx, 1.05f, -1.15f), 90f, 0.34f, 0.42f, 0.16f);
            ModelDetails.WallLamp(b, new Vector3(1.05f, 1.5f, hz), 0f);

            // Skrzynie z żywnością pod ścianą (pomarańczowe pokrywy, okucia).
            foreach (Vector3 p in new[] { new Vector3(hx + 0.24f, 0.16f, 0.95f), new Vector3(hx + 0.24f, 0.16f, 0.35f), new Vector3(hx + 0.24f, 0.55f, 0.65f) })
            {
                ModelDetails.Crate(b, p, 0f, new Vector3(0.36f, 0.38f, 0.5f), metal);
                b.Box(accent, p + Vector3.up * 0.39f, new Vector3(0.38f, 0.03f, 0.52f));
            }

            Corridor(b, -hz);
            Save("Kitchen", b);
        }

        private static float RoofY(float z, float hz, float low, float high) => Mathf.Lerp(high, low, (z + hz) / (2f * hz));

        private static void Workshop()
        {
            if (BlenderModels.TryModule("Workshop")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int hazard = b.Mat(M.Hazard), accent = b.Mat(M.Load("M_AccentWorkshop"));
            const float hx = 1.5f, hz = 3.8f, wallTop = 1.75f, toothTop = 2.4f;

            Plinth(b, 1.8f, hz);
            // Główna bryła z wyraźniejszą fazką (łapie światło z daleka).
            b.Bevel = 0.06f;
            b.Box(panels, new Vector3(0f, 0.16f + (wallTop - 0.16f) / 2f, 0f), new Vector3(hx * 2f, wallTop - 0.16f, hz * 2f));
            b.Bevel = 0.025f;
            b.Box(accent, new Vector3(0f, 0.45f, 0f), new Vector3(hx * 2f + 0.04f, 0.1f, hz * 2f + 0.04f));

            // Konstrukcja na ścianach: żebra co ok. metr i gzyms pod dachem.
            foreach (float side in new[] { -1f, 1f })
            {
                var a = new Vector3(side * hx, 0.16f, -hz);
                var e = new Vector3(side * hx, 0.16f, hz);
                ModelDetails.WallRibs(b, metal, a, e, new Vector3(side, 0f, 0f), wallTop - 0.16f);
                ModelDetails.WallRail(b, dark, a, e, new Vector3(side, 0f, 0f), wallTop - 0.16f - 0.03f, 0.07f, 0.07f);
                ModelDetails.WallRail(b, dark, new Vector3(-hx, 0.16f, side * hz), new Vector3(hx, 0.16f, side * hz),
                    new Vector3(0f, 0f, side), wallTop - 0.16f - 0.03f, 0.07f, 0.07f);
                ModelDetails.WallRibs(b, metal, new Vector3(-hx, 0.16f, side * hz), new Vector3(hx, 0.16f, side * hz),
                    new Vector3(0f, 0f, side), wallTop - 0.16f, 3f);
            }

            // Dach szedowy: cztery „zęby” – skos z blachy na rąbek, pionowa ściana przeszklona (światło do hali,
            // nocą świeci), kalenica i rynna.
            const int teeth = 4;
            float depth = hz * 2f / teeth;
            int glass = b.Mat(M.Window);
            for (int i = 0; i < teeth; i++)
            {
                float z0 = -hz + i * depth, z1 = z0 + depth;
                var a0 = new Vector3(-hx, wallTop, z0);
                var a1 = new Vector3(hx, wallTop, z0);
                var c0 = new Vector3(-hx, toothTop, z1);
                var c1 = new Vector3(hx, toothTop, z1);
                var d0 = new Vector3(-hx, wallTop, z1);
                var d1 = new Vector3(hx, wallTop, z1);
                b.Quad(metal, new Vector3(0f, 1f, -0.6f), a0, a1, c1, c0);
                b.Quad(dark, Vector3.forward, d0, d1, c1, c0);
                b.Polygon(panels, Vector3.left, a0, d0, c0);
                b.Polygon(panels, Vector3.right, a1, d1, c1);

                // Rąbki blachy wzdłuż spadku.
                for (float x = -hx + 0.3f; x < hx - 0.1f; x += 0.4f)
                    b.Beam(steel, new Vector3(x, wallTop + 0.015f, z0 + 0.02f), new Vector3(x, toothTop + 0.015f, z1 - 0.02f), 0.025f);
                // Kalenica i rynna.
                b.Box(steel, new Vector3(0f, toothTop + 0.01f, z1 - 0.02f), new Vector3(hx * 2f + 0.06f, 0.05f, 0.09f));
                b.Box(dark, new Vector3(0f, wallTop + 0.02f, z0 + 0.04f), new Vector3(hx * 2f + 0.08f, 0.05f, 0.08f));

                // Przeszklenie na pionowej ścianie zęba: szyba lekko cofnięta, słupki co ok. 0,5 m i rama.
                float glassH = toothTop - wallTop - 0.14f;
                b.Box(glass, new Vector3(0f, wallTop + 0.07f + glassH / 2f, z1 + 0.012f), new Vector3(hx * 2f - 0.16f, glassH, 0.02f));
                ModelDetails.Sharp(b, () =>
                {
                    for (float x = -hx + 0.08f; x <= hx - 0.07f; x += (hx * 2f - 0.16f) / 6f)
                        b.Box(steel, new Vector3(x, wallTop + 0.07f + glassH / 2f, z1 + 0.035f), new Vector3(0.035f, glassH, 0.04f));
                    b.Box(steel, new Vector3(0f, wallTop + 0.07f, z1 + 0.035f), new Vector3(hx * 2f - 0.1f, 0.04f, 0.05f));
                    b.Box(steel, new Vector3(0f, wallTop + 0.07f + glassH, z1 + 0.035f), new Vector3(hx * 2f - 0.1f, 0.04f, 0.05f));
                });
            }

            // Brama rolowana od frontu w ramie w pasy ostrzegawcze.
            const float doorW = 1.7f, doorH = 1.3f;
            b.Box(metal, new Vector3(0f, 0.16f + doorH / 2f, hz + 0.02f), new Vector3(doorW, doorH, 0.04f));
            for (int i = 0; i < 9; i++)
                b.Box(dark, new Vector3(0f, 0.26f + i * 0.14f, hz + 0.05f), new Vector3(doorW - 0.04f, 0.025f, 0.02f));
            b.Box(hazard, new Vector3(-doorW / 2f - 0.09f, 0.16f + doorH / 2f + 0.05f, hz + 0.04f), new Vector3(0.16f, doorH + 0.1f, 0.08f));
            b.Box(hazard, new Vector3(doorW / 2f + 0.09f, 0.16f + doorH / 2f + 0.05f, hz + 0.04f), new Vector3(0.16f, doorH + 0.1f, 0.08f));
            b.Box(hazard, new Vector3(0f, 0.16f + doorH + 0.1f, hz + 0.04f), new Vector3(doorW + 0.34f, 0.16f, 0.08f));
            b.Box(M.Light != null ? b.Mat(M.Light) : dark, new Vector3(0f, 1.72f, hz + 0.06f), new Vector3(0.3f, 0.06f, 0.06f));

            // Część biurowa od strony bazy: okna we wnękach po bokach (między żebrami).
            foreach (float z in new[] { -2.375f, -1.425f })
            {
                ModelDetails.RecessedWindow(b, new Vector3(hx, 1.12f, z), 90f, 0.55f, 0.42f);
                ModelDetails.RecessedWindow(b, new Vector3(-hx, 1.12f, z), -90f, 0.55f, 0.42f);
            }

            // Instalacje na ścianach: dwie rury od gruntu pod gzyms (+X), skrzynka elektryczna z kablami (−X),
            // kratki wentylacyjne, lampy, drabinka na dach od tyłu i wymiennik ciepła przy ścianie.
            ModelDetails.Pipe(b, steel, new[]
            {
                new Vector3(hx + 0.4f, 0.16f, -0.62f), new Vector3(hx + 0.12f, 0.16f, -0.62f),
                new Vector3(hx + 0.12f, wallTop - 0.28f, -0.62f), new Vector3(hx + 0.12f, wallTop - 0.28f, 0.6f),
                new Vector3(hx + 0.02f, wallTop - 0.28f, 0.6f)
            }, 0.045f, dark, Vector3.left, 0.07f);
            ModelDetails.Pipe(b, accent, new[]
            {
                new Vector3(hx + 0.1f, 0.16f, -0.3f), new Vector3(hx + 0.1f, wallTop - 0.42f, -0.3f),
                new Vector3(hx + 0.1f, wallTop - 0.42f, 0.25f), new Vector3(hx + 0.02f, wallTop - 0.42f, 0.25f)
            }, 0.028f, dark, Vector3.left, 0.07f);
            ModelDetails.ElectricalBox(b, new Vector3(-hx, 0.95f, -0.45f), -90f, 0.42f, 0.5f, 0.16f);
            ModelDetails.Vent(b, new Vector3(hx, 1.2f, 2.85f), 90f, 0.5f, 0.35f);
            ModelDetails.Vent(b, new Vector3(-hx, 1.2f, 2.85f), -90f, 0.5f, 0.35f);
            ModelDetails.Vent(b, new Vector3(-hx, 1.2f, 0.47f), -90f, 0.35f, 0.25f);
            ModelDetails.WallLamp(b, new Vector3(hx, 1.5f, 1.9f), 90f);
            ModelDetails.WallLamp(b, new Vector3(-hx, 1.5f, -3.3f), -90f);
            ModelDetails.Ladder(b, new Vector3(1.0f, 0.16f, -hz), new Vector3(1.0f, wallTop, -hz), Vector3.back);
            ModelDetails.HeatExchanger(b, new Vector3(-hx - 0.3f, 0.16f, -1.55f), 90f, 0.8f, 0.38f, 0.3f);
            ModelDetails.Pipe(b, dark, new[]
            {
                new Vector3(-hx - 0.3f, 0.4f, -1.12f), new Vector3(-hx - 0.3f, 0.4f, -0.98f),
                new Vector3(-hx - 0.06f, 0.4f, -0.98f), new Vector3(-hx - 0.06f, 0.75f, -0.98f), new Vector3(-hx + 0.01f, 0.75f, -0.98f)
            }, 0.03f);

            // Żuraw na dachu.
            b.Cylinder(steel, new Vector3(1.1f, wallTop, 1.2f), new Vector3(1.1f, 3.1f, 1.2f), 0.07f, 6);
            b.Beam(accent, new Vector3(1.1f, 3.05f, 1.2f), new Vector3(-0.4f, 3.05f, 2.2f), 0.1f);
            b.Beam(steel, new Vector3(1.1f, 2.6f, 1.2f), new Vector3(0.4f, 3.0f, 1.67f), 0.05f);
            b.Cylinder(dark, new Vector3(-0.4f, 3.0f, 2.2f), new Vector3(-0.4f, 2.6f, 2.2f), 0.015f, 4);
            b.Box(hazard, new Vector3(-0.4f, 2.55f, 2.2f), new Vector3(0.12f, 0.1f, 0.12f));

            // Butle gazowe pod ścianą i skrzynie z narzędziami.
            for (int i = 0; i < 3; i++)
            {
                float z = 1.0f + i * 0.3f;
                b.Cylinder(steel, new Vector3(hx + 0.2f, 0.16f, z), new Vector3(hx + 0.2f, 0.95f, z), 0.11f, 8);
                b.Tube(accent, new Vector3(hx + 0.2f, 0.95f, z), new Vector3(hx + 0.2f, 1.07f, z), 0.11f, 0.04f, 8);
            }

            ModelDetails.Crate(b, new Vector3(-hx - 0.24f, 0.16f, 1.7f), 0f, new Vector3(0.38f, 0.42f, 0.7f), dark);
            b.Box(hazard, new Vector3(-hx - 0.24f, 0.6f, 1.7f), new Vector3(0.4f, 0.03f, 0.72f));
            ModelDetails.Crate(b, new Vector3(-hx - 0.24f, 0.16f, 1.0f), 12f, new Vector3(0.36f, 0.3f, 0.4f), metal);
            // Kontener z rudą do przerobu przy drzwiach od strony kopalni.
            b.Box(metal, new Vector3(hx + 0.24f, 0.4f, -0.6f), new Vector3(0.38f, 0.48f, 1.0f));
            b.Dome(b.Mat(M.Rock), new Vector3(hx + 0.24f, 0.64f, -0.6f), 0.18f, 0.1f, 6, 1);

            Airlock(b, -hz);
            Save("Workshop", b);
        }

        private static void RelaxRoom()
        {
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark);
            // Pas panoramicznych szyb jest przezroczysty – przez niego widać wnętrze (sofy, telewizor, rośliny).
            int window = b.Mat(M.Load("M_GreenhouseGlass") ?? M.Window);
            int accent = b.Mat(M.Load("M_AccentRelax")), soft = b.Mat(M.Insulation);
            // 6×6 pól: kopuła o promieniu 2,75 m.
            const float r = 2.75f, ringTop = 0.8f, domeH = 2.1f;

            Plinth(b, 2.8f, 2.8f);
            b.Tube(panels, new Vector3(0f, 0.16f, 0f), new Vector3(0f, ringTop, 0f), r, r, 12, false, false);
            b.Tube(accent, new Vector3(0f, ringTop - 0.04f, 0f), new Vector3(0f, ringTop + 0.05f, 0f), r + 0.03f, r + 0.03f, 12, false, false);
            var domeBase = new Vector3(0f, ringTop, 0f);
            // Kopuła: dolny pas z panoramicznymi szybami, wyżej pikowana izolacja.
            b.DomeBand(steel, domeBase, r, domeH, 12, 0f, 0.1f);
            b.DomeBand(window, domeBase, r, domeH, 12, 0.1f, 0.42f);
            b.DomeBand(steel, domeBase, r, domeH, 12, 0.42f, 0.5f);
            // Górna część kopuły jako osobna, mniejsza kopułka od wysokości pasa 0.5.
            float t = 0.5f * Mathf.PI / 2f;
            float topR = Mathf.Cos(t) * r, topY = ringTop + Mathf.Sin(t) * domeH;
            b.Dome(soft, new Vector3(0f, topY, 0f), topR, domeH - Mathf.Sin(t) * domeH, 12, 3);

            // Słupki okien (żebra) w pasie szyb.
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI * 2f * i / 12f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 low = domeBase + dir * (Mathf.Cos(0.1f * Mathf.PI / 2f) * r + 0.02f) + Vector3.up * Mathf.Sin(0.1f * Mathf.PI / 2f) * domeH;
                Vector3 high = domeBase + dir * (Mathf.Cos(0.42f * Mathf.PI / 2f) * r + 0.02f) + Vector3.up * Mathf.Sin(0.42f * Mathf.PI / 2f) * domeH;
                b.Beam(steel, low, high, 0.05f);
            }

            // Antena satelitarna (telewizja z Ziemi).
            var mast = new Vector3(0.9f, 2.65f, -0.7f);
            b.Cylinder(dark, mast, mast + Vector3.up * 0.55f, 0.04f, 6);
            Vector3 dishDir = new Vector3(0.35f, 0.75f, 0.55f).normalized;
            Vector3 dishBase = mast + Vector3.up * 0.55f;
            b.Tube(steel, dishBase, dishBase + dishDir * 0.2f, 0.06f, 0.48f, 12, true, true);
            b.Beam(dark, dishBase + dishDir * 0.2f, dishBase + dishDir * 0.55f, 0.025f);

            // Na pierścieniu: skrzynki elektryczne, kratki i lampy; wymiennik ciepła w narożniku cokołu.
            float ringR = r * Mathf.Cos(Mathf.PI / 12f);
            void OnRing(float degrees, System.Action<Vector3, float> place)
            {
                float a = degrees * Mathf.Deg2Rad;
                place(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ringR, 90f - degrees);
            }

            OnRing(30f, (p, yaw) => ModelDetails.ElectricalBox(b, p + Vector3.up * 0.5f, yaw, 0.3f, 0.36f, 0.16f));
            OnRing(150f, (p, yaw) => ModelDetails.Vent(b, p + Vector3.up * 0.48f, yaw, 0.45f, 0.3f));
            OnRing(330f, (p, yaw) => ModelDetails.Vent(b, p + Vector3.up * 0.48f, yaw, 0.45f, 0.3f));
            foreach (float deg in new[] { 60f, 120f, 240f, 300f })
                OnRing(deg, (p, yaw) => ModelDetails.WallLamp(b, p + Vector3.up * 0.7f, yaw));
            ModelDetails.HeatExchanger(b, new Vector3(2.32f, 0.16f, 2.32f), 45f, 0.7f, 0.4f, 0.28f);
            RelaxInterior(b, r);

            Corridor(b, -r * Mathf.Cos(Mathf.PI / 12f));
            Save("RelaxRoom", b);
        }

        /// <summary>
        /// Wnętrze pokoju relaksu (widać je przez pas szyb): podłoga z dywanem, wykładzina ścian od środka
        /// (dwustronna – przez szybę nie widać „na wylot”), dwie sofy i fotel wokół stolika, telewizor na szafce,
        /// lampa stojąca i rośliny. Sofa, telewizor i sukulent – modele z Poly Haven (CC0).
        /// </summary>
        private static void RelaxInterior(ModelBuilder b, float r)
        {
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), light = b.Mat(M.Light);
            int accent = b.Mat(M.Load("M_AccentRelax")), lining = b.Mat(ModelDetails.InteriorLining());
            int sofa = b.Mat(ExternalModels.Sofa), tv = b.Mat(ExternalModels.Television), succulent = b.Mat(ExternalModels.Succulent);
            const float floorY = 0.45f;

            b.Cylinder(panels, new Vector3(0f, 0.17f, 0f), new Vector3(0f, floorY, 0f), r - 0.1f, 24);
            b.Cylinder(accent, new Vector3(0f, floorY, 0f), new Vector3(0f, floorY + 0.01f, 0f), 1.15f, 24);
            // Wykładzina tylko na pełnej ścianie pierścienia (wyżej jest szyba – przez nią widać na zewnątrz).
            b.Tube(lining, new Vector3(0f, floorY, 0f), new Vector3(0f, 0.86f, 0f), r - 0.06f, r - 0.06f, 24, false, false);

            // Sofy i fotel wokół stolika, telewizor na szafce naprzeciwko.
            Mesh sofaMesh = ExternalModels.Baked("Sofa_01");
            ExternalModels.Append(b, sofa, sofaMesh, new Vector3(0f, floorY, -0.95f), 0f, 0.95f);
            ExternalModels.Append(b, sofa, sofaMesh, new Vector3(-1.35f, floorY, 0.2f), 90f, 0.95f);
            ExternalModels.Append(b, sofa, sofaMesh, new Vector3(1.35f, floorY, 0.2f), -90f, 0.6f);
            b.Box(dark, new Vector3(0f, floorY + 0.36f, 0.15f), new Vector3(0.9f, 0.04f, 0.55f));
            foreach (float x in new[] { -0.38f, 0.38f })
                foreach (float z in new[] { -0.08f, 0.38f })
                    b.Box(steel, new Vector3(x, floorY + 0.17f, z), new Vector3(0.04f, 0.34f, 0.04f));
            b.Box(dark, new Vector3(0f, floorY + 0.2f, 1.75f), new Vector3(1.2f, 0.4f, 0.4f));
            ExternalModels.Append(b, tv, ExternalModels.Baked("Television_01"), new Vector3(0f, floorY + 0.4f, 1.75f), 180f, 1.1f);

            // Lampa stojąca i rośliny w doniczkach.
            var lamp = new Vector3(-1.6f, floorY, 1.3f);
            b.Cylinder(dark, lamp, lamp + Vector3.up * 0.03f, 0.15f, 12);
            b.Cylinder(steel, lamp, lamp + Vector3.up * 1.15f, 0.02f, 6);
            b.Tube(light, lamp + Vector3.up * 1.15f, lamp + Vector3.up * 1.32f, 0.2f, 0.1f, 12);
            ExternalModels.Append(b, succulent, ExternalModels.Baked("potted_plant_04"), new Vector3(1.75f, floorY, 1.3f), 20f, 2.2f);
        }

        private static void OxygenGenerator()
        {
            if (BlenderModels.TryModule("OxygenGenerator")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), oxygen = b.Mat(M.Oxygen);
            int status = b.Mat(M.StatusGreen);
            const float h = 1.3f;

            Plinth(b, h, h);
            b.ChamferBox(panels, new Vector3(0f, 0.16f + 0.6f, -0.15f), new Vector3(2.5f, 1.2f, 2.2f), 0.3f);
            b.ChamferBox(oxygen, new Vector3(0f, 0.45f, -0.15f), new Vector3(2.54f, 0.08f, 2.24f), 0.31f);

            // Dwa wysokie zbiorniki tlenu od frontu.
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                var bottom = new Vector3(x, 0.16f, 0.85f);
                var top = new Vector3(x, 1.95f, 0.85f);
                b.Cylinder(oxygen, bottom, top, 0.34f, 10, false);
                b.Dome(oxygen, top, 0.34f, 0.22f, 10, 2);
                foreach (float y in new[] { 0.5f, 1.5f })
                    b.Tube(dark, new Vector3(x, y, 0.85f), new Vector3(x, y + 0.06f, 0.85f), 0.36f, 0.36f, 10, false, false);
                b.Cylinder(dark, top + Vector3.up * 0.2f, new Vector3(0f, 2.15f, 0.85f), 0.04f, 6);
            }

            // Zbiornik wodoru na dachu (poziomy), rury i komin.
            b.Cylinder(steel, new Vector3(-0.75f, 1.62f, -0.55f), new Vector3(0.75f, 1.62f, -0.55f), 0.26f, 10);
            foreach (float x in new[] { -0.5f, 0.5f })
                b.Box(dark, new Vector3(x, 1.42f, -0.55f), new Vector3(0.08f, 0.12f, 0.36f));
            b.Cylinder(dark, new Vector3(0f, 2.15f, 0.85f), new Vector3(0f, 1.62f, -0.3f), 0.04f, 6);
            b.Cylinder(steel, new Vector3(-0.85f, 1.36f, -1.0f), new Vector3(-0.85f, 2.5f, -1.0f), 0.09f, 8);
            b.Tube(dark, new Vector3(-0.85f, 2.5f, -1.0f), new Vector3(-0.85f, 2.62f, -1.0f), 0.16f, 0.03f, 8);

            // Kontrolki pracy.
            for (int i = 0; i < 3; i++)
                b.Box(status, new Vector3(-0.15f + i * 0.15f, 1.15f, 0.97f), new Vector3(0.08f, 0.05f, 0.03f));

            // Detale: żebra na bokach, skrzynka elektryczna, kratka, lampa przy śluzie, wymiennik ciepła na dachu.
            foreach (float side in new[] { -1f, 1f })
                ModelDetails.WallRibs(b, dark, new Vector3(side * 1.25f, 0.16f, -1.25f), new Vector3(side * 1.25f, 0.16f, 0.95f),
                    new Vector3(side, 0f, 0f), 1.2f, 0.5f, 0.06f, 0.035f, false);
            ModelDetails.ElectricalBox(b, new Vector3(-1.25f, 0.85f, -0.4f), -90f, 0.34f, 0.42f, 0.16f);
            ModelDetails.Vent(b, new Vector3(1.25f, 0.9f, -0.4f), 90f, 0.36f, 0.26f);
            ModelDetails.WallLamp(b, new Vector3(0.62f, 1.15f, -1.25f), 180f);
            ModelDetails.HeatExchanger(b, new Vector3(0.55f, 1.36f, 0.25f), 0f, 0.65f, 0.34f, 0.24f);
            Airlock(b, -1.25f);
            Save("OxygenGenerator", b);
        }

        // =====================================================================
        // Nowe budynki
        // =====================================================================

        /// <summary>Siłownia: hala z łukowym dachem w poprzek, duże okno od frontu, czerwony akcent, sztanga na szyldzie.</summary>
        private static void Gym()
        {
            if (BlenderModels.TryModule("Gym")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int accent = b.Mat(M.Load("M_AccentGym"));
            const float hx = 1.8f, hz = 1.8f, wall = 1.3f;

            Plinth(b, hx, hz);
            b.Box(panels, new Vector3(0f, 0.16f + (wall - 0.16f) / 2f, 0f), new Vector3(hx * 2f, wall - 0.16f, hz * 2f));
            b.Box(accent, new Vector3(0f, 0.5f, 0f), new Vector3(hx * 2f + 0.04f, 0.1f, hz * 2f + 0.04f));
            // Dach łukowy (oś wzdłuż X) z żebrami.
            const int steps = 8;
            for (int i = 0; i < steps; i++)
            {
                float a0 = Mathf.PI * i / steps, a1 = Mathf.PI * (i + 1) / steps;
                var p0 = new Vector2(-Mathf.Cos(a0) * hz, wall + Mathf.Sin(a0) * 0.9f);
                var p1 = new Vector2(-Mathf.Cos(a1) * hz, wall + Mathf.Sin(a1) * 0.9f);
                b.Quad(metal, new Vector3(0f, (p0.y + p1.y) / 2f - wall, (p0.x + p1.x) / 2f),
                    new Vector3(-hx, p0.y, p0.x), new Vector3(hx, p0.y, p0.x), new Vector3(hx, p1.y, p1.x), new Vector3(-hx, p1.y, p1.x));
                foreach (float x in new[] { -hx, hx })
                    b.Polygon(panels, new Vector3(x, 0f, 0f), new Vector3(x, wall, 0f), new Vector3(x, p0.y, p0.x), new Vector3(x, p1.y, p1.x));
            }

            foreach (float x in new[] { -1.2f, 0f, 1.2f })
                for (int i = 0; i < steps; i++)
                {
                    float a0 = Mathf.PI * i / steps, a1 = Mathf.PI * (i + 1) / steps;
                    b.Beam(steel, new Vector3(x, wall + Mathf.Sin(a0) * 0.92f, -Mathf.Cos(a0) * (hz + 0.02f)),
                        new Vector3(x, wall + Mathf.Sin(a1) * 0.92f, -Mathf.Cos(a1) * (hz + 0.02f)), 0.06f);
                }

            // Szerokie okno od frontu (widok na Marsa przy bieżni) i szyld ze sztangą na szczycie dachu.
            ModelDetails.RecessedWindow(b, new Vector3(0f, 0.85f, hz), 0f, 2.4f, 0.5f);
            // Żebra na szczytowych ścianach, rura, skrzynka, kratka i lampy przy rogach frontu.
            foreach (float side in new[] { -1f, 1f })
                ModelDetails.WallRibs(b, metal, new Vector3(side * hx, 0.16f, -hz), new Vector3(side * hx, 0.16f, hz),
                    new Vector3(side, 0f, 0f), wall - 0.16f, 0.9f, 0.07f, 0.035f, false);
            ModelDetails.ElectricalBox(b, new Vector3(hx, 0.78f, -0.45f), 90f, 0.3f, 0.36f, 0.16f);
            ModelDetails.Vent(b, new Vector3(hx, 0.85f, 0.45f), 90f, 0.4f, 0.28f);
            ModelDetails.Pipe(b, steel, new[]
            {
                new Vector3(-hx - 0.1f, 0.16f, 0.45f), new Vector3(-hx - 0.1f, wall + 0.25f, 0.45f), new Vector3(-hx + 0.05f, wall + 0.25f, 0.45f)
            }, 0.05f, dark, Vector3.right, 0.05f);
            ModelDetails.WallLamp(b, new Vector3(-1.5f, 1.15f, hz), 0f);
            ModelDetails.WallLamp(b, new Vector3(1.5f, 1.15f, hz), 0f);
            const float ridge = wall + 0.92f;
            b.Box(dark, new Vector3(0f, ridge + 0.15f, 0f), new Vector3(1.0f, 0.3f, 0.06f));
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * 0.05f;
                b.Cylinder(steel, new Vector3(-0.35f, ridge + 0.15f, z), new Vector3(0.35f, ridge + 0.15f, z), 0.025f, 6);
                foreach (float x in new[] { -0.3f, 0.3f })
                    b.Cylinder(accent, new Vector3(x - 0.04f, ridge + 0.15f, z), new Vector3(x + 0.04f, ridge + 0.15f, z), 0.1f, 8);
            }

            Corridor(b, -hz);
            Save("Gym", b);
        }

        /// <summary>Ambulatorium: biały moduł z szerokim czerwonym pasem, dużymi czerwonymi krzyżami (front i dach),
        /// kopułką lampy ratunkowej i małymi oknami.</summary>
        private static void MedBay()
        {
            if (BlenderModels.TryModule("MedBay")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), soft = b.Mat(M.Insulation);
            int accent = b.Mat(MedRed()), light = b.Mat(M.Light);
            const float hx = 1.75f, hz = 1.75f;

            Plinth(b, 1.8f, 1.8f);
            b.ChamferBox(panels, new Vector3(0f, 0.16f + 0.85f, 0f), new Vector3(hx * 2f, 1.7f, hz * 2f), 0.5f);
            // Szeroki czerwony pas dookoła (widać go z daleka) i cienki pod dachem.
            b.ChamferBox(accent, new Vector3(0f, 0.42f, 0f), new Vector3(hx * 2f + 0.04f, 0.3f, hz * 2f + 0.04f), 0.51f);
            b.ChamferBox(accent, new Vector3(0f, 1.8f, 0f), new Vector3(hx * 2f + 0.04f, 0.08f, hz * 2f + 0.04f), 0.51f);
            b.ChamferBox(soft, new Vector3(0f, 1.95f, 0f), new Vector3(hx * 2f - 0.6f, 0.2f, hz * 2f - 0.6f), 0.35f);

            // Duże czerwone krzyże na froncie i na dachu (ok. dwa razy większe niż wcześniej).
            foreach ((Vector3 at, Vector3 size1, Vector3 size2) in new[]
            {
                (new Vector3(0f, 1.12f, hz + 0.02f), new Vector3(0.32f, 1.0f, 0.04f), new Vector3(1.0f, 0.32f, 0.04f)),
                (new Vector3(0f, 2.06f, 0f), new Vector3(0.46f, 0.02f, 1.5f), new Vector3(1.5f, 0.02f, 0.46f))
            })
            {
                b.Box(accent, at, size1);
                b.Box(accent, at, size2);
            }

            foreach (float z in new[] { -0.6f, 0.6f })
            {
                ModelDetails.RecessedWindow(b, new Vector3(hx, 1.2f, z), 90f, 0.4f, 0.35f);
                ModelDetails.RecessedWindow(b, new Vector3(-hx, 1.2f, z), -90f, 0.4f, 0.35f);
            }

            // Słupki na ściętych narożnikach, przewód tlenu (w kolorze ambulatorium) od tyłu, skrzynka, kratka,
            // lampa nad krzyżem i wymiennik ciepła na dachu.
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    b.Box(dark, new Vector3(x * 1.52f, 1.01f, z * 1.52f), new Vector3(0.08f, 1.7f, 0.08f));
            ModelDetails.Pipe(b, accent, new[]
            {
                new Vector3(0.9f, 0.16f, -hz - 0.1f), new Vector3(0.9f, 1.75f, -hz - 0.1f), new Vector3(0.9f, 1.75f, -hz + 0.05f)
            }, 0.04f, dark, Vector3.forward, 0.05f);
            ModelDetails.ElectricalBox(b, new Vector3(-hx, 0.9f, 0f), -90f, 0.3f, 0.32f, 0.16f);
            ModelDetails.Vent(b, new Vector3(hx, 0.85f, 0f), 90f, 0.32f, 0.22f);
            ModelDetails.WallLamp(b, new Vector3(0f, 1.72f, hz), 0f);
            ModelDetails.HeatExchanger(b, new Vector3(0.8f, 2.05f, -1.0f), 0f, 0.7f, 0.36f, 0.24f); // obok krzyża na dachu

            // Lampa ratunkowa i wywietrznik.
            b.Cylinder(dark, new Vector3(0.9f, 1.86f, 0.9f), new Vector3(0.9f, 2.0f, 0.9f), 0.12f, 8);
            b.Dome(light, new Vector3(0.9f, 2.0f, 0.9f), 0.12f, 0.12f, 8, 2);
            b.Cylinder(steel, new Vector3(-0.9f, 1.86f, -0.9f), new Vector3(-0.9f, 2.25f, -0.9f), 0.1f, 6);

            Corridor(b, -hz);
            Save("MedBay", b);
        }

        /// <summary>Magazyn: niska, szeroka hala z dużymi drzwiami i kontenerami w kolorach zasobów.</summary>
        private static void Storage()
        {
            if (BlenderModels.TryModule("Storage")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), metal = b.Mat(M.Metal), dark = b.Mat(M.Dark), hazard = b.Mat(M.Hazard);
            int battery = b.Mat(M.Battery), extractor = b.Mat(M.Extractor), accent = b.Mat(M.Load("M_AccentWorkshop"));
            const float hx = 1.8f, hz = 1.8f, top = 1.45f;

            Plinth(b, hx, hz);
            b.Box(metal, new Vector3(0f, 0.16f + (top - 0.16f) / 2f, -0.3f), new Vector3(hx * 2f, top - 0.16f, hz * 2f - 0.6f));
            // Żebrowanie ścian (blacha trapezowa).
            for (int i = 0; i < 9; i++)
            {
                float x = -hx + 0.2f + i * 0.4f;
                b.Box(panels, new Vector3(x, 0.8f, hz - 0.62f), new Vector3(0.06f, 1.2f, 0.04f));
            }

            b.Box(panels, new Vector3(0f, top + 0.05f, -0.3f), new Vector3(hx * 2f + 0.1f, 0.1f, hz * 2f - 0.5f));
            b.Box(hazard, new Vector3(0f, 0.75f, hz - 0.58f), new Vector3(1.5f, 1.0f, 0.03f));
            b.Box(dark, new Vector3(0f, 0.72f, hz - 0.56f), new Vector3(1.3f, 0.9f, 0.03f));

            // Kontenery na placyku przed magazynem.
            (Vector3 pos, int mat)[] crates =
            {
                (new Vector3(-1.2f, 0.36f, 1.5f), battery), (new Vector3(-0.6f, 0.36f, 1.5f), extractor),
                (new Vector3(1.2f, 0.36f, 1.5f), accent), (new Vector3(1.2f, 0.76f, 1.5f), extractor)
            };
            foreach ((Vector3 pos, int mat) in crates)
            {
                b.Box(mat, pos, new Vector3(0.5f, 0.4f, 0.4f));
                b.Box(dark, pos + Vector3.up * 0.21f, new Vector3(0.52f, 0.03f, 0.42f));
            }

            // Detale: żebra i gzyms na bokach, skrzynka elektryczna, lampa nad bramą, drabinka, wymiennik i antena na dachu.
            foreach (float side in new[] { -1f, 1f })
            {
                var a0 = new Vector3(side * hx, 0.16f, -hz);
                var a1 = new Vector3(side * hx, 0.16f, hz - 0.6f);
                ModelDetails.WallRibs(b, dark, a0, a1, new Vector3(side, 0f, 0f), top - 0.16f, 0.75f);
                ModelDetails.WallRail(b, dark, a0, a1, new Vector3(side, 0f, 0f), top - 0.25f, 0.06f, 0.06f);
            }

            ModelDetails.ElectricalBox(b, new Vector3(-hx, 0.85f, -0.75f), -90f, 0.36f, 0.42f, 0.16f);
            ModelDetails.WallLamp(b, new Vector3(0f, 1.33f, hz - 0.6f), 0f);
            ModelDetails.Ladder(b, new Vector3(hx, 0.16f, -1.2f), new Vector3(hx, top, -1.2f), Vector3.right);
            ModelDetails.HeatExchanger(b, new Vector3(0.8f, top + 0.1f, -0.9f), 0f, 0.8f, 0.42f, 0.28f);
            ModelDetails.Antenna(b, new Vector3(-1.3f, top + 0.1f, -1.4f), 0.6f, 0f, false);
            Airlock(b, -hz + 0.6f);
            Save("Storage", b);
        }

        /// <summary>Recykler wody 3×3: trzy zbiorniki filtrów, kolumna oczyszczania, rury.</summary>
        private static void WaterRecycler()
        {
            if (BlenderModels.TryModule("WaterRecycler")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), extractor = b.Mat(M.Extractor);
            int status = b.Mat(M.StatusGreen);
            const float h = 1.3f;

            Plinth(b, h, h);
            b.ChamferBox(panels, new Vector3(0f, 0.16f + 0.45f, -0.5f), new Vector3(2.5f, 0.9f, 1.4f), 0.25f);
            foreach (float x in new[] { -0.8f, 0f, 0.8f })
            {
                var bottom = new Vector3(x, 0.16f, 0.65f);
                b.Cylinder(extractor, bottom, bottom + Vector3.up * 1.1f, 0.33f, 10, false);
                b.Dome(extractor, bottom + Vector3.up * 1.1f, 0.33f, 0.18f, 10, 2);
                b.Tube(dark, bottom + Vector3.up * 0.4f, bottom + Vector3.up * 0.46f, 0.35f, 0.35f, 10, false, false);
                b.Cylinder(steel, bottom + new Vector3(0f, 1.25f, 0f), new Vector3(x, 1.35f, -0.2f), 0.04f, 6);
            }

            b.Cylinder(steel, new Vector3(-0.8f, 1.35f, -0.2f), new Vector3(0.8f, 1.35f, -0.2f), 0.05f, 6);
            b.Cylinder(steel, new Vector3(0.7f, 1.06f, -0.6f), new Vector3(0.7f, 2.1f, -0.6f), 0.14f, 8);
            b.Tube(dark, new Vector3(0.7f, 2.1f, -0.6f), new Vector3(0.7f, 2.22f, -0.6f), 0.2f, 0.04f, 8);
            b.Box(status, new Vector3(-0.6f, 0.85f, 0.21f), new Vector3(0.08f, 0.05f, 0.02f));
            b.Box(status, new Vector3(-0.45f, 0.85f, 0.21f), new Vector3(0.08f, 0.05f, 0.02f));

            // Detale: kolektor rur u stóp zbiorników (do budynku), skrzynka elektryczna, kratka, lampa przy śluzie.
            ModelDetails.Pipe(b, steel, new[]
            {
                new Vector3(-0.8f, 0.3f, 0.3f), new Vector3(0.8f, 0.3f, 0.3f)
            }, 0.045f);
            foreach (float x in new[] { -0.8f, 0f, 0.8f })
                b.Cylinder(steel, new Vector3(x, 0.3f, 0.3f), new Vector3(x, 0.3f, 0.36f), 0.035f, 8);
            ModelDetails.Pipe(b, steel, new[] { new Vector3(0.8f, 0.3f, 0.3f), new Vector3(1.0f, 0.3f, 0.3f), new Vector3(1.0f, 0.3f, 0.18f) }, 0.045f);
            ModelDetails.ElectricalBox(b, new Vector3(-1.25f, 0.62f, -0.55f), -90f, 0.3f, 0.34f, 0.16f);
            ModelDetails.Vent(b, new Vector3(1.25f, 0.62f, -0.55f), 90f, 0.34f, 0.24f);
            ModelDetails.WallLamp(b, new Vector3(0.62f, 0.95f, -1.2f), 180f);
            Airlock(b, -1.2f);
            Save("WaterRecycler", b);
        }

        /// <summary>Stacja meteo 2×2: maszt z anemometrem i chorągiewką, czasza, skrzynka z czujnikami, panel słoneczny.</summary>
        private static void WeatherStation()
        {
            if (BlenderModels.TryModule("WeatherStation")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), solar = b.Mat(M.Solar), light = b.Mat(M.Light);
            int panels = b.Mat(M.Panels), accent = b.Mat(M.PadMarking);

            b.Box(dark, new Vector3(0f, 0.05f, 0f), new Vector3(1.8f, 0.1f, 1.8f));
            // Maszt kratowy z odciągami.
            var mastBase = new Vector3(-0.2f, 0.1f, -0.2f);
            const float mastTop = 2.6f;
            foreach (float x in new[] { -0.12f, 0.12f })
                foreach (float z in new[] { -0.12f, 0.12f })
                    b.Beam(steel, mastBase + new Vector3(x, 0f, z), mastBase + new Vector3(x * 0.4f, mastTop, z * 0.4f), 0.04f);
            for (int i = 1; i < 6; i++)
            {
                float y = mastTop * i / 6f;
                float s = Mathf.Lerp(0.12f, 0.05f, y / mastTop);
                b.Box(steel, mastBase + new Vector3(0f, y, 0f), new Vector3(s * 2f + 0.03f, 0.03f, s * 2f + 0.03f));
            }

            foreach (Vector3 anchor in new[] { new Vector3(0.75f, 0.1f, -0.75f), new Vector3(-0.85f, 0.1f, 0.6f), new Vector3(0.7f, 0.1f, 0.75f) })
                b.Cylinder(dark, mastBase + Vector3.up * 1.8f, anchor, 0.01f, 4);

            // Anemometr (trzy czasze) i chorągiewka.
            Vector3 top = mastBase + Vector3.up * mastTop;
            b.Cylinder(dark, top, top + Vector3.up * 0.25f, 0.025f, 6);
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.PI * 2f * i / 3f;
                Vector3 arm = top + Vector3.up * 0.25f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.22f;
                b.Beam(steel, top + Vector3.up * 0.25f, arm, 0.02f);
                b.Dome(accent, arm, 0.06f, 0.06f, 6, 1);
            }

            b.Beam(steel, top + Vector3.up * 0.12f, top + new Vector3(0.35f, 0.12f, 0f), 0.02f);
            b.Box(accent, top + new Vector3(0.38f, 0.12f, 0f), new Vector3(0.12f, 0.1f, 0.01f));
            b.Box(light, top + Vector3.up * 0.3f, new Vector3(0.05f, 0.05f, 0.05f));

            // Skrzynka czujników, panel słoneczny i czasza łączności.
            b.Box(panels, new Vector3(0.45f, 0.4f, 0.3f), new Vector3(0.5f, 0.6f, 0.4f));
            b.Box(dark, new Vector3(0.45f, 0.72f, 0.3f), new Vector3(0.56f, 0.04f, 0.46f));
            b.Push(new Vector3(0.45f, 0.95f, -0.45f), Quaternion.Euler(-30f, 0f, 0f));
            b.Box(steel, Vector3.zero, new Vector3(0.7f, 0.03f, 0.5f), true);
            b.Box(solar, new Vector3(0f, 0.02f, 0f), new Vector3(0.66f, 0.01f, 0.46f));
            b.Pop();
            b.Beam(steel, new Vector3(0.45f, 0.1f, -0.45f), new Vector3(0.45f, 0.9f, -0.45f), 0.04f);
            Vector3 dishBase = new Vector3(-0.55f, 0.6f, 0.55f);
            b.Cylinder(dark, new Vector3(-0.55f, 0.1f, 0.55f), dishBase, 0.03f, 6);
            b.Tube(steel, dishBase, dishBase + new Vector3(0.1f, 0.18f, 0.1f).normalized * 0.15f, 0.04f, 0.3f, 10);

            Save("WeatherStation", b);
        }

        /// <summary>Garaż łazików 3×3: wiata na słupach, tylna ściana, słupek ładowania z kontrolką, oznaczenie miejsc.</summary>
        private static void RoverGarage()
        {
            if (BlenderModels.TryModule("RoverGarage")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int grating = b.Mat(M.Grating), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int hazard = b.Mat(M.Hazard), status = b.Mat(M.StatusGreen), panels = b.Mat(M.Panels), light = b.Mat(M.Light);
            const float h = 1.4f, roof = 1.6f;

            b.Box(dark, new Vector3(0f, 0.06f, 0f), new Vector3(2.9f, 0.12f, 2.9f));
            b.Box(grating, new Vector3(0f, 0.13f, 0f), new Vector3(2.8f, 0.03f, 2.8f));
            // Słupy, dach (pochylony do tyłu) i tylna ściana.
            foreach (float x in new[] { -h, h })
                foreach (float z in new[] { -h, h })
                    b.Beam(steel, new Vector3(x, 0.12f, z), new Vector3(x, roof + (z < 0f ? 0.2f : 0f), z), 0.1f);
            b.Quad(metal, new Vector3(0f, 1f, 0.15f),
                new Vector3(-h - 0.1f, roof, h + 0.1f), new Vector3(h + 0.1f, roof, h + 0.1f),
                new Vector3(h + 0.1f, roof + 0.2f, -h - 0.1f), new Vector3(-h - 0.1f, roof + 0.2f, -h - 0.1f));
            b.Quad(dark, new Vector3(0f, -1f, 0f),
                new Vector3(-h - 0.1f, roof - 0.02f, h + 0.1f), new Vector3(h + 0.1f, roof - 0.02f, h + 0.1f),
                new Vector3(h + 0.1f, roof + 0.18f, -h - 0.1f), new Vector3(-h - 0.1f, roof + 0.18f, -h - 0.1f));
            b.Box(panels, new Vector3(0f, 0.85f, -h), new Vector3(h * 2f, 1.45f, 0.08f));
            b.Box(hazard, new Vector3(0f, roof - 0.05f, h + 0.08f), new Vector3(h * 2f + 0.2f, 0.12f, 0.04f));

            // Dwa stanowiska: linie na podłodze i słupki ładowania.
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                b.Box(hazard, new Vector3(x - 0.6f, 0.15f, 0.2f), new Vector3(0.06f, 0.01f, 2.0f));
                b.Box(dark, new Vector3(x, 0.45f, -h + 0.2f), new Vector3(0.22f, 0.65f, 0.18f));
                b.Box(status, new Vector3(x, 0.68f, -h + 0.3f), new Vector3(0.08f, 0.05f, 0.02f));
                b.Cylinder(dark, new Vector3(x + 0.1f, 0.5f, -h + 0.3f), new Vector3(x + 0.25f, 0.2f, -h + 0.6f), 0.02f, 4);
            }

            b.Box(hazard, new Vector3(0.7f + 0.6f, 0.15f, 0.2f), new Vector3(0.06f, 0.01f, 2.0f));
            b.Box(light, new Vector3(0f, roof - 0.08f, 0f), new Vector3(0.6f, 0.04f, 0.1f));

            // Detale: skrzynka ładowania na tylnej ścianie, korytko kablowe, lampy na słupach, szafka z narzędziami i opony.
            ModelDetails.ElectricalBox(b, new Vector3(0f, 1.0f, -h + 0.04f), 0f, 0.42f, 0.36f, 0.12f);
            ModelDetails.Pipe(b, dark, new[] { new Vector3(-h + 0.05f, 1.32f, -h + 0.1f), new Vector3(h - 0.05f, 1.32f, -h + 0.1f) },
                0.035f, steel, Vector3.back, 0.03f);
            foreach (float x in new[] { -h, h })
                ModelDetails.WallLamp(b, new Vector3(x, 1.3f, h + 0.05f), 0f);
            ModelDetails.Crate(b, new Vector3(-h + 0.25f, 0.15f, 0.2f), 90f, new Vector3(0.6f, 0.55f, 0.3f), metal);
            foreach (float y in new[] { 0.27f, 0.47f })
                b.Tube(dark, new Vector3(h - 0.3f, y, 0.6f), new Vector3(h - 0.18f, y, 0.6f), 0.18f, 0.18f, 12, true, true);
            Save("RoverGarage", b);
        }

        /// <summary>Magazyn jedzenia: chłodzona spiżarnia (izolowane ściany, agregaty chłodnicze na dachu, zielone skrzynie).</summary>
        private static void FoodStorage()
        {
            if (BlenderModels.TryModule("FoodStorage")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), soft = b.Mat(M.Insulation), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel);
            int plants = b.Mat(M.Plants), status = b.Mat(M.StatusGreen);
            const float hx = 1.75f, hz = 1.75f, top = 1.55f;

            Plinth(b, 1.8f, 1.8f);
            b.ChamferBox(soft, new Vector3(0f, 0.16f + (top - 0.16f) / 2f, 0f), new Vector3(hx * 2f, top - 0.16f, hz * 2f), 0.3f);
            b.ChamferBox(panels, new Vector3(0f, top + 0.05f, 0f), new Vector3(hx * 2f + 0.06f, 0.1f, hz * 2f + 0.06f), 0.32f);
            b.ChamferBox(plants, new Vector3(0f, 0.45f, 0f), new Vector3(hx * 2f + 0.04f, 0.08f, hz * 2f + 0.04f), 0.31f);

            // Agregaty chłodnicze z wentylatorami.
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                b.Box(steel, new Vector3(x, top + 0.3f, -0.6f), new Vector3(0.9f, 0.4f, 0.7f));
                b.Cylinder(dark, new Vector3(x, top + 0.5f, -0.6f), new Vector3(x, top + 0.55f, -0.6f), 0.28f, 10);
                b.Beam(steel, new Vector3(x - 0.26f, top + 0.56f, -0.6f), new Vector3(x + 0.26f, top + 0.56f, -0.6f), 0.03f);
                b.Beam(steel, new Vector3(x, top + 0.56f, -0.86f), new Vector3(x, top + 0.56f, -0.34f), 0.03f);
            }

            b.Cylinder(dark, new Vector3(-0.8f, top + 0.3f, -0.25f), new Vector3(-0.8f, top + 0.1f, 0.6f), 0.04f, 6);
            // Drzwi chłodni z panelem temperatury i skrzynie z żywnością przy wejściu.
            b.Box(dark, new Vector3(0f, 0.75f, hz + 0.01f), new Vector3(0.9f, 1.1f, 0.04f));
            b.Box(steel, new Vector3(0.32f, 0.85f, hz + 0.04f), new Vector3(0.06f, 0.3f, 0.04f));
            b.Box(status, new Vector3(-0.6f, 1.15f, hz + 0.03f), new Vector3(0.12f, 0.06f, 0.02f));
            foreach (Vector3 p in new[] { new Vector3(1.25f, 0.33f, hz + 0.05f), new Vector3(-1.25f, 0.33f, hz + 0.05f), new Vector3(-1.25f, 0.67f, hz + 0.05f) })
            {
                b.Box(plants, p, new Vector3(0.42f, 0.32f, 0.3f));
                b.Box(dark, p + Vector3.up * 0.17f, new Vector3(0.44f, 0.03f, 0.32f));
            }

            // Detale: słupki na ściętych narożnikach, skrzynka elektryczna, kratka, lampa nad drzwiami.
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    b.Box(dark, new Vector3(x * 1.62f, 0.85f, z * 1.62f), new Vector3(0.08f, 1.38f, 0.08f));
            ModelDetails.ElectricalBox(b, new Vector3(hx, 0.95f, 0.5f), 90f, 0.34f, 0.4f, 0.16f);
            ModelDetails.Vent(b, new Vector3(-hx, 1.0f, 0.5f), -90f, 0.4f, 0.28f);
            ModelDetails.WallLamp(b, new Vector3(0f, 1.43f, hz), 0f);
            Airlock(b, -hz);
            Save("FoodStorage", b);
        }

        /// <summary>
        /// Zbiornik tlenu 4×4 (ok. 8 m, podobny rozmiarem do wieży ciśnień): wielka kula ciekłego tlenu na sześciu nogach
        /// z krzyżowymi stężeniami, pas na równiku, pomost z barierką na szczycie, zawory bezpieczeństwa i maszt odpowietrzający
        /// z lampą, rura spustowa do stacji zaworów z kontrolką i przyłącze rury.
        /// </summary>
        private static void OxygenTank()
        {
            if (BlenderModels.TryModule("OxygenTank")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int oxygen = b.Mat(M.Oxygen), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), hazard = b.Mat(M.Hazard);
            int status = b.Mat(M.StatusGreen), light = b.Mat(M.Light), panels = b.Mat(M.Panels), grating = b.Mat(M.Grating);
            const float r = 1.8f, cy = 4.9f;
            var center = new Vector3(0f, cy, 0f);

            // Płyta fundamentowa.
            b.Box(dark, new Vector3(0f, 0.09f, 0f), new Vector3(3.8f, 0.18f, 3.8f));

            // Sześć nóg do równika kuli, stopy i krzyżowe stężenia między sąsiednimi nogami.
            var feet = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / 6f;
                feet[i] = new Vector3(Mathf.Cos(a) * (r - 0.02f), 0.18f, Mathf.Sin(a) * (r - 0.02f));
                b.Cylinder(steel, feet[i], feet[i] + Vector3.up * (cy - 0.18f), 0.11f, 10);
                b.Box(dark, feet[i] + Vector3.up * 0.1f, new Vector3(0.42f, 0.2f, 0.42f));
                b.Box(hazard, feet[i] + Vector3.up * 0.32f, new Vector3(0.26f, 0.14f, 0.26f));
            }

            for (int i = 0; i < 6; i++)
            {
                Vector3 p = feet[i], q = feet[(i + 1) % 6];
                b.Beam(steel, p + Vector3.up * 0.5f, q + Vector3.up * 2.6f, 0.06f);
                b.Beam(steel, q + Vector3.up * 0.5f, p + Vector3.up * 2.6f, 0.06f);
                b.Beam(steel, p + Vector3.up * 2.6f, q + Vector3.up * 2.6f, 0.07f);
            }

            // Kula: dwie półkule, pas na równiku i spawy.
            b.Dome(oxygen, center, r, r, 16, 6);
            b.Push(center, Quaternion.Euler(180f, 0f, 0f));
            b.Dome(oxygen, Vector3.zero, r, r, 16, 6);
            b.Pop();
            b.Tube(dark, center - Vector3.up * 0.09f, center + Vector3.up * 0.09f, r + 0.04f, r + 0.04f, 16, false, false);
            b.Tube(panels, center + Vector3.up * 0.55f, center + Vector3.up * 0.75f, r * 0.93f + 0.012f, r * 0.9f + 0.012f, 16, false, false);

            // Szczyt: pomost z kratą i barierką, zawory bezpieczeństwa, maszt odpowietrzający z lampą.
            float top = cy + r;
            b.Cylinder(dark, new Vector3(0f, top - 0.12f, 0f), new Vector3(0f, top + 0.02f, 0f), 0.75f, 16);
            b.Tube(grating, new Vector3(0f, top + 0.02f, 0f), new Vector3(0f, top + 0.04f, 0f), 0.72f, 0.72f, 16, false, true);
            for (int i = 0; i < 10; i++)
            {
                float a0 = Mathf.PI * 2f * i / 10f, a1 = Mathf.PI * 2f * (i + 1) / 10f;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.7f, top + 0.04f, Mathf.Sin(a0) * 0.7f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.7f, top + 0.04f, Mathf.Sin(a1) * 0.7f);
                b.Beam(steel, p0, p0 + Vector3.up * 0.7f, 0.04f);
                b.Beam(steel, p0 + Vector3.up * 0.7f, p1 + Vector3.up * 0.7f, 0.04f);
            }

            foreach (float x in new[] { -0.3f, 0.3f })
            {
                b.Cylinder(steel, new Vector3(x, top + 0.04f, 0.15f), new Vector3(x, top + 0.4f, 0.15f), 0.07f, 8);
                b.Cylinder(hazard, new Vector3(x, top + 0.4f, 0.15f), new Vector3(x, top + 0.48f, 0.15f), 0.1f, 8);
            }

            b.Cylinder(steel, new Vector3(0.2f, top + 0.04f, -0.35f), new Vector3(0.2f, top + 1.4f, -0.35f), 0.05f, 8);
            b.Box(light, new Vector3(0.2f, top + 1.48f, -0.35f), new Vector3(0.16f, 0.16f, 0.16f));

            // Rura spustowa z dołu kuli do stacji zaworów, przyłącze rury na krawędzi.
            b.Cylinder(steel, new Vector3(0f, cy - r + 0.05f, 0f), new Vector3(0f, 0.9f, 0f), 0.12f, 10);
            b.Cylinder(steel, new Vector3(0f, 0.9f, 0f), new Vector3(1.0f, 0.9f, -1.0f), 0.12f, 10);
            b.ChamferBox(panels, new Vector3(1.25f, 0.62f, -1.25f), new Vector3(0.8f, 0.88f, 0.7f), 0.1f);
            b.Box(dark, new Vector3(1.25f, 1.08f, -1.25f), new Vector3(0.86f, 0.05f, 0.76f));
            b.Box(status, new Vector3(1.25f, 0.85f, -1.61f), new Vector3(0.1f, 0.1f, 0.03f));
            b.Box(hazard, new Vector3(1.25f, 0.24f, -1.25f), new Vector3(0.84f, 0.08f, 0.74f));
            b.Cylinder(dark, new Vector3(1.65f, 0.55f, -1.25f), new Vector3(1.95f, 0.55f, -1.25f), 0.1f, 8);
            b.Tube(steel, new Vector3(1.86f, 0.55f, -1.25f), new Vector3(1.92f, 0.55f, -1.25f), 0.15f, 0.15f, 10);

            // Detale: pomost serwisowy z barierką na równiku kuli (wsporniki do nóg) i drabinka z ziemi na pomost.
            b.Cylinder(grating, new Vector3(0f, cy - 0.05f, 0f), new Vector3(0f, cy, 0f), r + 0.45f, 32);
            var ring = new Vector3[24];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = Mathf.PI * 2f * i / ring.Length;
                ring[i] = new Vector3(Mathf.Cos(a) * (r + 0.42f), cy, Mathf.Sin(a) * (r + 0.42f));
            }

            ModelDetails.Railing(b, ring, 0.45f, true);
            for (int i = 0; i < 6; i++)
                b.Beam(steel, feet[i] + Vector3.up * (cy - 0.6f - 0.18f), new Vector3(feet[i].x * 1.2f, cy - 0.05f, feet[i].z * 1.2f), 0.05f);
            ModelDetails.Ladder(b, new Vector3(r + 0.32f, 0.18f, 0f), new Vector3(r + 0.32f, cy - 0.05f, 0f), Vector3.right);
            Save("OxygenTank", b);
        }

        /// <summary>
        /// Wiatrak 2×2: biała, zwężająca się wieża (ok. 6,5 m) z kołnierzami i drzwiczkami, szafka elektryczna,
        /// gondola z masztem pomiarowym i lampą. Wirnik (piasta, kołpak, trzy łopaty z ostrzegawczymi końcówkami)
        /// to osobna siatka „Rotor” – obraca ją WindTurbineRotor, szybciej w czasie burzy.
        /// Wirnik patrzy w stronę −Z (do kamery), żeby było widać, jak się kręci.
        /// </summary>
        private static void WindTurbine()
        {
            if (BlenderModels.HasWindTurbine)
            {
                BlenderModels.WindTurbine();
                return;
            }

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), hazard = b.Mat(M.Hazard);
            int status = b.Mat(M.StatusGreen), light = b.Mat(M.Light);
            const float hubY = 6.5f;
            var hub = new Vector3(0f, hubY, -0.55f);

            // Fundament i wieża.
            b.ChamferBox(dark, new Vector3(0f, 0.1f, 0f), new Vector3(1.9f, 0.2f, 1.9f), 0.25f);
            b.Box(hazard, new Vector3(0f, 0.22f, 0f), new Vector3(0.9f, 0.05f, 0.9f));
            b.Tube(panels, new Vector3(0f, 0.2f, 0f), new Vector3(0f, hubY - 0.2f, 0f), 0.34f, 0.18f, 16, false, true);
            foreach (float y in new[] { 0.25f, 2.2f, 4.2f })
            {
                float rr = Mathf.Lerp(0.34f, 0.18f, (y - 0.2f) / (hubY - 0.4f)) + 0.03f;
                b.Cylinder(dark, new Vector3(0f, y, 0f), new Vector3(0f, y + 0.08f, 0f), rr, 16, false);
            }

            b.Box(dark, new Vector3(0f, 0.75f, -0.33f), new Vector3(0.3f, 0.65f, 0.06f));      // drzwiczki
            b.Box(panels, new Vector3(0.62f, 0.5f, -0.45f), new Vector3(0.36f, 0.6f, 0.3f));    // szafka elektryczna
            b.Box(status, new Vector3(0.62f, 0.68f, -0.61f), new Vector3(0.07f, 0.07f, 0.02f));
            b.Cylinder(dark, new Vector3(0.62f, 0.2f, -0.45f), new Vector3(0.2f, 0.2f, -0.1f), 0.04f, 6);

            // Gondola na łożysku obrotowym.
            b.Cylinder(dark, new Vector3(0f, hubY - 0.32f, 0f), new Vector3(0f, hubY - 0.2f, 0f), 0.24f, 16);
            b.ChamferBox(panels, new Vector3(0f, hubY, 0.15f), new Vector3(0.52f, 0.46f, 1.25f), 0.12f);
            b.Box(dark, new Vector3(0f, hubY + 0.24f, 0.35f), new Vector3(0.3f, 0.04f, 0.5f));
            b.Cylinder(panels, hub + Vector3.forward * 0.35f, hub + Vector3.forward * 0.12f, 0.2f, 16);
            // Maszt pomiarowy (wiatromierz) i lampa ostrzegawcza z tyłu gondoli.
            b.Cylinder(steel, new Vector3(0f, hubY + 0.23f, 0.65f), new Vector3(0f, hubY + 0.6f, 0.65f), 0.02f, 6);
            b.Cylinder(dark, new Vector3(-0.08f, hubY + 0.6f, 0.65f), new Vector3(0.08f, hubY + 0.6f, 0.65f), 0.015f, 4);
            b.Box(light, new Vector3(0f, hubY + 0.28f, 0.72f), new Vector3(0.1f, 0.08f, 0.1f));

            // Detale: skrzynka transformatora przy wieży i lampa nad drzwiczkami.
            ModelDetails.Crate(b, new Vector3(0.65f, 0.1f, -0.55f), 0f, new Vector3(0.45f, 0.5f, 0.35f), b.Mat(M.Metal));
            b.Box(b.Mat(M.Hazard), new Vector3(0.65f, 0.48f, -0.73f), new Vector3(0.2f, 0.12f, 0.01f));
            ModelDetails.WallLamp(b, new Vector3(0f, 1.2f, -0.36f), 180f);
            Save("WindTurbine", b);

            // Wirnik: osobna siatka z punktem obrotu w środku piasty (oś Z).
            var r = new ModelBuilder();
            int rPanels = r.Mat(M.Panels), rDark = r.Mat(M.Dark), rHazard = r.Mat(M.Hazard);
            r.Cylinder(rDark, new Vector3(0f, 0f, 0.12f), new Vector3(0f, 0f, -0.08f), 0.2f, 16);
            r.Tube(rPanels, new Vector3(0f, 0f, -0.08f), new Vector3(0f, 0f, -0.42f), 0.2f, 0f, 16, false, false);
            for (int i = 0; i < 3; i++)
            {
                // Łopata wzdłuż X (od piasty na zewnątrz), obrócona o 120° i lekko skręcona (kąt natarcia).
                r.Push(Vector3.zero, Quaternion.Euler(0f, 0f, i * 120f) * Quaternion.Euler(12f, 0f, 0f));
                RocketModel.Plate(r, rPanels, new[]
                {
                    new Vector2(0.16f, -0.11f), new Vector2(0.55f, -0.19f), new Vector2(2.05f, -0.07f),
                    new Vector2(2.05f, 0.08f), new Vector2(0.55f, 0.17f), new Vector2(0.16f, 0.11f)
                }, 0.06f);
                RocketModel.Plate(r, rHazard, new[]
                {
                    new Vector2(2.05f, -0.07f), new Vector2(2.45f, -0.04f), new Vector2(2.45f, 0.05f), new Vector2(2.05f, 0.08f)
                }, 0.05f);
                r.Cylinder(rDark, new Vector3(0.1f, 0f, 0f), new Vector3(0.28f, 0f, 0f), 0.09f, 10);
                r.Pop();
            }

            Mesh rotorMesh = SaveMesh("WindTurbine_Rotor", r, MeshFolder);
            const string prefabPath = PrefabFolder + "/WindTurbine.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            var rotor = new GameObject("Rotor", typeof(MeshFilter), typeof(MeshRenderer));
            rotor.transform.SetParent(root.transform, false);
            rotor.transform.localPosition = hub;
            rotor.GetComponent<MeshFilter>().sharedMesh = rotorMesh;
            var rotorMaterials = new Material[r.Materials.Count];
            for (int i = 0; i < rotorMaterials.Length; i++) rotorMaterials[i] = r.Materials[i];
            rotor.GetComponent<MeshRenderer>().sharedMaterials = rotorMaterials;
            if (root.GetComponent<MarsColony.Building.WindTurbineRotor>() == null) root.AddComponent<MarsColony.Building.WindTurbineRotor>();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>
        /// Cmentarz 6×6: żwirowa działka z płotem i bramą (−Z), ścieżka z płyt do pomnika (obelisk z lampkami, +Z),
        /// po lewej 12 miejsc na groby (ukryte „Grave01–12”, odsłaniane przy pochówku), ławka i krzewy.
        /// Prawa strona zostaje na kolejne poziomy (kolumbarium, pawilon pamięci – LevelVisualsSetup).
        /// </summary>
        public static void Cemetery()
        {
            var b = new ModelBuilder();
            int gravel = b.Mat(M.PadSurface), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), rock = b.Mat(M.Rock);
            int light = b.Mat(M.Light), plants = b.Mat(M.Plants);
            const float half = 2.85f, railY = 0.42f;

            b.Box(gravel, new Vector3(0f, 0.02f, 0f), new Vector3(5.8f, 0.04f, 5.8f));
            // Ścieżka z płyt od bramy do pomnika.
            for (float z = -2.6f; z < 1.6f; z += 0.42f)
                b.Box(rock, new Vector3(0f, 0.045f, z), new Vector3(0.5f, 0.02f, 0.36f));

            // Płot: słupki co ok. 0,57 m i poręcz – z przerwą na bramę z przodu.
            for (int i = 0; i <= 10; i++)
            {
                float t = -half + i * (2f * half / 10f);
                foreach (Vector3 p in new[] { new Vector3(t, 0f, half), new Vector3(-half, 0f, t), new Vector3(half, 0f, t), new Vector3(t, 0f, -half) })
                {
                    if (Mathf.Abs(p.z + half) < 0.01f && Mathf.Abs(p.x) < 0.5f) continue; // brama
                    b.Cylinder(steel, p, p + Vector3.up * 0.5f, 0.035f, 6);
                }
            }

            b.Beam(dark, new Vector3(-half, railY, half), new Vector3(half, railY, half), 0.04f);
            b.Beam(dark, new Vector3(-half, railY, -half), new Vector3(-half, railY, half), 0.04f);
            b.Beam(dark, new Vector3(half, railY, -half), new Vector3(half, railY, half), 0.04f);
            b.Beam(dark, new Vector3(-half, railY, -half), new Vector3(-0.5f, railY, -half), 0.04f);
            b.Beam(dark, new Vector3(0.5f, railY, -half), new Vector3(half, railY, -half), 0.04f);

            // Brama: dwa wyższe słupy, poprzeczka i tablica.
            foreach (float x in new[] { -0.5f, 0.5f })
                b.Cylinder(dark, new Vector3(x, 0f, -half), new Vector3(x, 1.25f, -half), 0.06f, 8);
            b.Beam(dark, new Vector3(-0.55f, 1.2f, -half), new Vector3(0.55f, 1.2f, -half), 0.06f);
            b.Box(steel, new Vector3(0f, 1.32f, -half), new Vector3(0.6f, 0.16f, 0.03f));

            // Pomnik: cokół, obelisk, tablica, lampki.
            var monument = new Vector3(0f, 0f, 2.15f);
            b.ChamferBox(rock, monument + new Vector3(0f, 0.12f, 0f), new Vector3(1.0f, 0.24f, 0.6f), 0.04f);
            b.Tube(dark, monument + new Vector3(0f, 0.24f, 0f), monument + new Vector3(0f, 1.75f, 0f), 0.24f, 0.08f, 4, false, true, 45f);
            b.Box(steel, monument + new Vector3(0f, 0.6f, -0.2f), new Vector3(0.3f, 0.36f, 0.03f));
            foreach (float x in new[] { -0.4f, 0.4f })
            {
                b.Cylinder(dark, monument + new Vector3(x, 0.24f, -0.25f), monument + new Vector3(x, 0.34f, -0.25f), 0.05f, 8);
                b.Box(light, monument + new Vector3(x, 0.38f, -0.25f), new Vector3(0.06f, 0.06f, 0.06f));
            }

            // Ławka przy ścieżce i krzewy w donicach z regolitu.
            b.Box(dark, new Vector3(0.55f, 0.12f, 0.6f), new Vector3(0.12f, 0.24f, 0.7f));
            b.Box(steel, new Vector3(0.55f, 0.26f, 0.6f), new Vector3(0.3f, 0.04f, 0.8f));
            foreach (Vector3 p in new[] { new Vector3(-0.55f, 0f, 1.6f), new Vector3(0.55f, 0f, 1.6f), new Vector3(-2.5f, 0f, 2.5f) })
            {
                b.Cylinder(rock, p, p + Vector3.up * 0.18f, 0.16f, 8);
                b.Dome(plants, p + Vector3.up * 0.18f, 0.2f, 0.32f, 8, 2);
            }

            if (!BlenderModels.TryModule("Cemetery")) Save("Cemetery", b); // ogrodzenie i pomnik z Blendera, groby niżej z kodu

            // Grób: kopczyk z regolitu i nagrobek z tabliczką (od strony ścieżki, +X).
            var g = new ModelBuilder();
            int gRock = g.Mat(M.Rock), gSteel = g.Mat(M.Steel), gOre = g.Mat(M.Ore);
            g.ChamferBox(gOre, new Vector3(-0.05f, 0.06f, 0f), new Vector3(0.72f, 0.12f, 0.42f), 0.05f);
            g.ChamferBox(gRock, new Vector3(0.33f, 0.27f, 0f), new Vector3(0.09f, 0.5f, 0.4f), 0.04f);
            g.Box(gSteel, new Vector3(0.28f, 0.32f, 0f), new Vector3(0.01f, 0.12f, 0.22f));
            Mesh graveMesh = SaveMesh("Cemetery_Grave", g, MeshFolder);

            const string prefabPath = PrefabFolder + "/Cemetery.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                if (child.name.StartsWith("Grave")) Object.DestroyImmediate(child.gameObject);
            }

            int index = 1;
            foreach (float z in new[] { -1.95f, -1.2f, -0.45f, 0.3f })
            {
                foreach (float x in new[] { -2.25f, -1.45f, -0.65f })
                {
                    var grave = new GameObject($"Grave{index:00}", typeof(MeshFilter), typeof(MeshRenderer));
                    grave.transform.SetParent(root.transform, false);
                    grave.transform.localPosition = new Vector3(x, 0.04f, z);
                    grave.GetComponent<MeshFilter>().sharedMesh = graveMesh;
                    var materials = new Material[g.Materials.Count];
                    for (int i = 0; i < materials.Length; i++) materials[i] = g.Materials[i];
                    grave.GetComponent<MeshRenderer>().sharedMaterials = materials;
                    grave.SetActive(false);
                    index++;
                }
            }

            if (root.GetComponent<MarsColony.Building.Cemetery>() == null) root.AddComponent<MarsColony.Building.Cemetery>();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>
        /// Taras widokowy 6×6 (segment bazy): podniesiona podłoga na słupach z barierką, nad nią pełna szklana kopuła
        /// (przezroczysta, ze stalowymi żebrami i dwoma pierścieniami), w środku ławki dookoła, donice z roślinami,
        /// teleskop na trójnogu i drzewko w centralnej donicy. Łącznik do bazy od strony −Z.
        /// </summary>
        public static void ObservationDeck()
        {
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark);
            int glass = b.Mat(M.Load("M_GreenhouseGlass") ?? M.Glass), grating = b.Mat(M.Grating), soil = b.Mat(M.Ore);
            int accent = b.Mat(M.Load("M_AccentRelax") ?? M.Metal), light = b.Mat(M.Light);
            const float r = 2.7f, floorY = 0.62f, domeR = 2.45f, domeH = 2.3f;
            const int sides = 16;

            // Podstawa: niski cokół i słupy pod podłogą tarasu.
            Plinth(b, 2.8f, 2.8f);
            b.Tube(dark, new Vector3(0f, 0.16f, 0f), new Vector3(0f, floorY - 0.1f, 0f), 1.4f, 1.4f, sides, false, false);
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                var p = new Vector3(Mathf.Cos(a) * (r - 0.35f), 0.16f, Mathf.Sin(a) * (r - 0.35f));
                b.Cylinder(steel, p, p + Vector3.up * (floorY - 0.26f), 0.07f, 6);
            }

            // Podłoga tarasu (krata) z pierścieniem w kolorze akcentu i barierką na krawędzi.
            b.Cylinder(grating, new Vector3(0f, floorY - 0.1f, 0f), new Vector3(0f, floorY, 0f), r, sides);
            b.Tube(accent, new Vector3(0f, floorY - 0.12f, 0f), new Vector3(0f, floorY - 0.02f, 0f), r + 0.03f, r + 0.03f, sides, false, false);
            for (int i = 0; i < 24; i++)
            {
                float a = Mathf.PI * 2f * i / 24f;
                var p = new Vector3(Mathf.Cos(a) * (r - 0.06f), floorY, Mathf.Sin(a) * (r - 0.06f));
                if (p.z < -r + 0.4f && Mathf.Abs(p.x) < 0.5f) continue; // przejście do łącznika
                b.Cylinder(steel, p, p + Vector3.up * 0.32f, 0.02f, 4);
            }

            b.Tube(steel, new Vector3(0f, floorY + 0.3f, 0f), new Vector3(0f, floorY + 0.34f, 0f), r - 0.04f, r - 0.04f, sides * 2, false, false);

            // Szklana kopuła na niskim pierścieniu.
            var domeBase = new Vector3(0f, floorY + 0.1f, 0f);
            b.Tube(panels, new Vector3(0f, floorY, 0f), domeBase, domeR + 0.05f, domeR + 0.05f, sides, false, false);
            b.Dome(glass, domeBase, domeR, domeH, sides, 6);
            // Żebra (południki) i dwa pierścienie (równoleżniki).
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int k = 0; k < 6; k++)
                {
                    float t0 = Mathf.PI / 2f * k / 6f, t1 = Mathf.PI / 2f * (k + 1) / 6f;
                    Vector3 p0 = domeBase + dir * Mathf.Cos(t0) * (domeR + 0.02f) + Vector3.up * Mathf.Sin(t0) * (domeH + 0.02f);
                    Vector3 p1 = domeBase + dir * Mathf.Cos(t1) * (domeR + 0.02f) + Vector3.up * Mathf.Sin(t1) * (domeH + 0.02f);
                    b.Beam(steel, p0, p1, 0.05f);
                }
            }

            foreach (float t in new[] { 0.35f, 0.7f })
            {
                float a = t * Mathf.PI / 2f;
                float ringR = Mathf.Cos(a) * (domeR + 0.02f), y = domeBase.y + Mathf.Sin(a) * (domeH + 0.02f);
                b.Tube(steel, new Vector3(0f, y - 0.025f, 0f), new Vector3(0f, y + 0.025f, 0f), ringR, ringR, sides * 2, false, false);
            }

            b.Cylinder(dark, domeBase + Vector3.up * (domeH - 0.02f), domeBase + Vector3.up * (domeH + 0.1f), 0.25f, 10);
            b.Box(light, domeBase + Vector3.up * (domeH + 0.13f), new Vector3(0.1f, 0.06f, 0.1f));

            // W środku: ławki i sofy dookoła (zwrócone na zewnątrz – na widok), donice z roślinami, teleskop, drzewko.
            // Rośliny: kępy zdjęciowych liści (jak w szklarni), sofy: model z Poly Haven (CC0).
            int leaf = b.Mat(ExternalModels.Sorrel), sofa = b.Mat(ExternalModels.Sofa);
            Mesh Greens(int i) => AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Models/Modules/GreenhousePlants/Greens{i % 4}.asset");
            for (int i = 0; i < 6; i++)
            {
                float yaw = i * 60f + 30f;
                b.Push(new Vector3(0f, floorY, 0f), yaw);
                if (i == 0 || i == 3)
                {
                    ExternalModels.Append(b, sofa, ExternalModels.Baked("Sofa_01"), new Vector3(0f, 0f, 1.22f), 0f, 0.72f);
                }
                else
                {
                    b.Box(accent, new Vector3(0f, 0.2f, 1.25f), new Vector3(0.8f, 0.06f, 0.28f));
                    b.Box(dark, new Vector3(0f, 0.09f, 1.25f), new Vector3(0.7f, 0.18f, 0.18f));
                    b.Box(accent, new Vector3(0f, 0.36f, 1.12f), new Vector3(0.8f, 0.26f, 0.05f));
                }

                b.Pop();
            }

            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * 2f * i / 6f;
                var pot = new Vector3(Mathf.Cos(a) * 2.0f, floorY, Mathf.Sin(a) * 2.0f);
                if (pot.z < -1.5f) continue;
                b.Cylinder(panels, pot, pot + Vector3.up * 0.22f, 0.16f, 8);
                b.Cylinder(soil, pot + Vector3.up * 0.22f, pot + Vector3.up * 0.23f, 0.14f, 8);
                if (Greens(i) != null) ExternalModels.Append(b, leaf, Greens(i), pot + Vector3.up * 0.22f, i * 70f, 1.3f);
            }

            var planter = new Vector3(0f, floorY, 0f);
            b.Cylinder(panels, planter, planter + Vector3.up * 0.3f, 0.45f, 12);
            b.Cylinder(soil, planter + Vector3.up * 0.3f, planter + Vector3.up * 0.32f, 0.42f, 12);
            b.Cylinder(dark, planter + Vector3.up * 0.3f, planter + Vector3.up * 1.1f, 0.05f, 6);
            // Korona drzewka: kilka kęp liści na różnych wysokościach + roślinki w donicy u stóp pnia.
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Vector3 p = planter + new Vector3(Mathf.Cos(a) * 0.18f, 0.78f + (i % 3) * 0.12f, Mathf.Sin(a) * 0.18f);
                if (Greens(i) != null) ExternalModels.Append(b, leaf, Greens(i), p, i * 53f, 2.4f);
            }

            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 40f) * Mathf.Deg2Rad;
                if (Greens(i + 1) != null)
                    ExternalModels.Append(b, leaf, Greens(i + 1), planter + new Vector3(Mathf.Cos(a) * 0.28f, 0.32f, Mathf.Sin(a) * 0.28f), i * 90f, 1.1f);
            }

            // Teleskop na trójnogu, skierowany w niebo.
            var tripod = new Vector3(1.0f, floorY, 0.9f);
            foreach (float a in new[] { 0f, 120f, 240f })
            {
                Vector3 foot = tripod + Quaternion.Euler(0f, a, 0f) * new Vector3(0.22f, 0f, 0f);
                b.Beam(dark, foot, tripod + Vector3.up * 0.6f, 0.025f);
            }

            Vector3 tube = tripod + Vector3.up * 0.62f;
            Vector3 aim = new Vector3(0.4f, 0.75f, 0.5f).normalized;
            b.Tube(steel, tube - aim * 0.25f, tube + aim * 0.4f, 0.06f, 0.08f, 8);

            Corridor(b, -r * Mathf.Cos(Mathf.PI / sides));
            Save("ObservationDeck", b);
        }

        /// <summary>
        /// Kompostownik 2×2: dwie skrzynie z listew (widać kompost), szczelna pokrywa z zawiasami, rura odpowietrzająca
        /// z filtrem, skrzynka sterowania z kontrolką i worki z gotowym nawozem.
        /// </summary>
        public static void Composter()
        {
            if (BlenderModels.TryModule("Composter")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), metal = b.Mat(M.Metal), plants = b.Mat(M.Plants);
            int status = b.Mat(M.StatusGreen), soil = b.Mat(M.Ore), insulation = b.Mat(M.Insulation);

            b.Box(dark, new Vector3(0f, 0.04f, 0f), new Vector3(1.9f, 0.08f, 1.9f));
            foreach (float x in new[] { -0.45f, 0.45f })
            {
                // Skrzynia z poziomych listew i słupków w narożnikach.
                for (int i = 0; i < 5; i++)
                {
                    float y = 0.14f + i * 0.13f;
                    b.Box(metal, new Vector3(x, y, -0.4f), new Vector3(0.8f, 0.08f, 0.04f));
                    b.Box(metal, new Vector3(x, y, 0.4f), new Vector3(0.8f, 0.08f, 0.04f));
                    b.Box(metal, new Vector3(x - 0.38f, y, 0f), new Vector3(0.04f, 0.08f, 0.8f));
                    b.Box(metal, new Vector3(x + 0.38f, y, 0f), new Vector3(0.04f, 0.08f, 0.8f));
                }

                foreach (float dx in new[] { -0.39f, 0.39f })
                foreach (float dz in new[] { -0.41f, 0.41f })
                    b.Box(dark, new Vector3(x + dx, 0.42f, dz), new Vector3(0.06f, 0.76f, 0.06f));
                b.Box(soil, new Vector3(x, 0.55f, 0f), new Vector3(0.72f, 0.06f, 0.74f));
                b.Dome(soil, new Vector3(x, 0.58f, 0f), 0.3f, 0.12f, 6, 1);
            }

            // Pokrywa (uchylona nad lewą skrzynią) i zawiasy.
            b.Push(new Vector3(-0.45f, 0.82f, -0.42f), Quaternion.Euler(-35f, 0f, 0f));
            b.Box(insulation, new Vector3(0f, 0f, 0.42f), new Vector3(0.84f, 0.04f, 0.86f));
            b.Pop();
            b.Box(insulation, new Vector3(0.45f, 0.82f, 0f), new Vector3(0.84f, 0.04f, 0.86f));

            // Rura odpowietrzająca z filtrem i skrzynka sterowania.
            b.Cylinder(steel, new Vector3(0.75f, 0.84f, 0.3f), new Vector3(0.75f, 1.45f, 0.3f), 0.05f, 8);
            b.Cylinder(dark, new Vector3(0.75f, 1.45f, 0.3f), new Vector3(0.75f, 1.6f, 0.3f), 0.09f, 8);
            b.Box(dark, new Vector3(0f, 0.45f, -0.5f), new Vector3(0.18f, 0.3f, 0.1f));
            b.Box(status, new Vector3(0f, 0.53f, -0.56f), new Vector3(0.06f, 0.04f, 0.02f));

            // Worki z nawozem.
            for (int i = 0; i < 3; i++)
                b.ChamferBox(plants, new Vector3(-0.6f + i * 0.3f, 0.16f, 0.75f), new Vector3(0.26f, 0.16f, 0.2f), 0.05f);

            // Detale: kiełki na kompoście (to żyje!), wąż do zraszania zwinięty na boku.
            foreach (float x in new[] { -0.45f, 0.45f })
                for (int i = 0; i < 3; i++)
                    Greens(b, new Vector3(x - 0.2f + i * 0.2f, 0.62f, -0.15f + (i % 2) * 0.3f), i * 80f, 0.45f, i);
            for (int i = 0; i < 3; i++)
                b.Tube(dark, new Vector3(-0.86f, 0.25f + i * 0.04f, 0.25f), new Vector3(-0.83f, 0.25f + i * 0.04f, 0.25f), 0.16f, 0.16f, 12, false, false);
            ModelDetails.Pipe(b, dark, new[] { new Vector3(-0.85f, 0.37f, 0.25f), new Vector3(-0.85f, 0.37f, 0.6f), new Vector3(-0.85f, 0.08f, 0.75f) }, 0.015f);
            Save("Composter", b);
        }

        /// <summary>
        /// Hodowla grzybów 4×4: niska, ocieplona hala bez okien (grzyby rosną w ciemności) z dachem łukowym,
        /// pasek fioletowego światła do zbioru, nawilżacze i zbiornik wody, skrzynki z grzybami przy bramie.
        /// </summary>
        public static void MushroomFarm()
        {
            if (BlenderModels.TryModule("MushroomFarm")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), insulation = b.Mat(M.Insulation), panels = b.Mat(M.Panels);
            int water = b.Mat(M.Water), light = b.Mat(M.Light), metal = b.Mat(M.Metal), soil = b.Mat(M.Ore);
            int glow = b.Mat(GrowLightMaterial()), cap = b.Mat(M.Load("M_AccentKitchen") ?? M.Panels);
            const float hx = 1.6f, hz = 1.6f, wall = 0.9f;

            Plinth(b, hx + 0.1f, hz + 0.1f);
            b.Box(insulation, new Vector3(0f, 0.16f + wall / 2f, 0f), new Vector3(hx * 2f, wall, hz * 2f));
            // Dach łukowy: pół-walec wzdłuż Z z żebrami.
            // (spłaszczony walec wzdłuż Z – dolna połowa chowa się w ścianach)
            b.Push(new Vector3(0f, 0.16f + wall - 0.02f, 0f), Quaternion.identity, new Vector3(1f, 0.55f, 1f));
            b.Tube(insulation, new Vector3(0f, 0f, -hz), new Vector3(0f, 0f, hz), hx, hx, 16);
            b.Pop();
            for (int i = 0; i < 5; i++)
            {
                float z = -hz + 0.2f + i * (hz * 2f - 0.4f) / 4f;
                b.Push(new Vector3(0f, 0.16f + wall, z), Quaternion.Euler(0f, 0f, 0f));
                for (int k = 0; k < 8; k++)
                {
                    float a0 = Mathf.PI * k / 8f, a1 = Mathf.PI * (k + 1) / 8f;
                    var p0 = new Vector3(Mathf.Cos(a0) * (hx + 0.02f), Mathf.Sin(a0) * (hx + 0.02f) * 0.55f, 0f);
                    var p1 = new Vector3(Mathf.Cos(a1) * (hx + 0.02f), Mathf.Sin(a1) * (hx + 0.02f) * 0.55f, 0f);
                    b.Beam(dark, p0, p1, 0.05f);
                }

                b.Pop();
            }

            // Pas fioletowego światła wzdłuż ściany i brama.
            b.Box(glow, new Vector3(hx + 0.01f, 0.95f, 0f), new Vector3(0.02f, 0.06f, hz * 1.6f));
            b.Box(glow, new Vector3(-hx - 0.01f, 0.95f, 0f), new Vector3(0.02f, 0.06f, hz * 1.6f));
            b.Box(dark, new Vector3(0f, 0.62f, hz + 0.02f), new Vector3(0.9f, 0.9f, 0.04f));
            b.Box(metal, new Vector3(0f, 0.6f, hz + 0.04f), new Vector3(0.8f, 0.8f, 0.02f));
            b.Box(light, new Vector3(0f, 1.12f, hz + 0.05f), new Vector3(0.24f, 0.05f, 0.05f));

            // Zbiornik wody i nawilżacze (rury na dach).
            b.Cylinder(steel, new Vector3(hx + 0.3f, 0.16f, -0.9f), new Vector3(hx + 0.3f, 1.0f, -0.9f), 0.25f, 10);
            b.Cylinder(water, new Vector3(hx + 0.3f, 1.0f, -0.9f), new Vector3(hx + 0.3f, 1.03f, -0.9f), 0.2f, 10);
            foreach (float z in new[] { -0.6f, 0.6f })
            {
                b.Cylinder(panels, new Vector3(0.5f, 1.68f, z), new Vector3(0.5f, 1.95f, z), 0.1f, 8);
                b.Cylinder(dark, new Vector3(0.5f, 1.95f, z), new Vector3(0.5f, 2.0f, z), 0.13f, 8);
            }

            // Skrzynki z grzybami przy bramie (kapelusze na trzonkach).
            for (int i = 0; i < 3; i++)
            {
                var crate = new Vector3(-1.1f + i * 0.45f, 0.2f, hz + 0.35f);
                b.Box(metal, crate, new Vector3(0.38f, 0.14f, 0.3f));
                b.Box(soil, crate + Vector3.up * 0.075f, new Vector3(0.34f, 0.02f, 0.26f));
                for (int m = 0; m < 3; m++)
                {
                    var stem = crate + new Vector3(-0.1f + m * 0.1f, 0.08f, (m % 2) * 0.06f - 0.03f);
                    b.Cylinder(panels, stem, stem + Vector3.up * 0.07f, 0.015f, 6);
                    b.Dome(cap, stem + Vector3.up * 0.07f, 0.045f, 0.035f, 8, 1);
                }
            }

            // Detale: skrzynka elektryczna (sterowanie wilgotnością), kratka wentylacji, lampa przy śluzie.
            ModelDetails.ElectricalBox(b, new Vector3(-hx, 0.65f, -0.6f), -90f, 0.3f, 0.34f, 0.16f);
            ModelDetails.Vent(b, new Vector3(-hx, 0.7f, 0.6f), -90f, 0.4f, 0.26f);
            ModelDetails.WallLamp(b, new Vector3(0.6f, 0.95f, -hz), 180f);
            Airlock(b, -hz);
            Save("MushroomFarm", b);
        }

        /// <summary>
        /// Kurnik 4×4: ciśnieniowa kopuła ze szkła nad wybiegiem z kurami, obok mała obora z dachem dwuspadowym,
        /// grzędy, poidło i karmnik, skrzynka z jajkami.
        /// </summary>
        public static void ChickenCoop()
        {
            if (BlenderModels.TryModule("ChickenCoop")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            // Przezroczyste szkło szklarni – widać kury w środku.
            int dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), panels = b.Mat(M.Panels), glass = b.Mat(M.Load("M_GreenhouseGlass") ?? M.Glass);
            int metal = b.Mat(M.Metal), plants = b.Mat(M.Plants), soil = b.Mat(M.Ore), hazard = b.Mat(M.Hazard);
            int comb = b.Mat(M.Load("M_AccentMed") ?? M.Hazard), roof = b.Mat(M.Load("M_AccentKitchen") ?? M.Metal);
            const float hx = 1.8f, hz = 1.8f;

            Plinth(b, hx, hz);
            // Wybieg: ściółka i szklana kopuła (przód, +Z).
            var run = new Vector3(0.35f, 0.17f, 0.45f);
            b.Cylinder(soil, run, run + Vector3.up * 0.02f, 1.25f, 14);
            b.Tube(dark, run, run + Vector3.up * 0.12f, 1.3f, 1.3f, 14);
            b.Dome(glass, run + Vector3.up * 0.12f, 1.28f, 1.05f, 14, 4);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int k = 0; k < 6; k++)
                {
                    float t0 = Mathf.PI * k / 6f, t1 = Mathf.PI * (k + 1) / 6f;
                    Vector3 p0 = run + Vector3.up * 0.12f + d * Mathf.Cos(t0) * 1.29f + Vector3.up * Mathf.Sin(t0) * 1.06f;
                    Vector3 p1 = run + Vector3.up * 0.12f + d * Mathf.Cos(t1) * 1.29f + Vector3.up * Mathf.Sin(t1) * 1.06f;
                    b.Beam(steel, p0, p1, 0.035f);
                }
            }

            // Kury: korpus, głowa, grzebień, ogon – kilka w różnych miejscach wybiegu.
            Vector3[] hens =
            {
                new Vector3(-0.3f, 0f, 0.2f), new Vector3(0.6f, 0f, 0.9f), new Vector3(0.9f, 0f, 0.1f),
                new Vector3(0.1f, 0f, 1.1f), new Vector3(-0.4f, 0f, 0.95f)
            };
            float yaw = 0f;
            foreach (Vector3 offset in hens)
            {
                b.Push(run + offset + Vector3.up * 0.02f, yaw);
                b.ChamferBox(panels, new Vector3(0f, 0.11f, 0f), new Vector3(0.12f, 0.12f, 0.18f), 0.04f);
                b.ChamferBox(panels, new Vector3(0f, 0.2f, 0.08f), new Vector3(0.07f, 0.08f, 0.07f), 0.02f);
                b.Box(comb, new Vector3(0f, 0.25f, 0.08f), new Vector3(0.02f, 0.04f, 0.05f));
                b.Box(hazard, new Vector3(0f, 0.19f, 0.13f), new Vector3(0.025f, 0.02f, 0.03f));
                b.Box(panels, new Vector3(0f, 0.17f, -0.1f), new Vector3(0.08f, 0.08f, 0.05f));
                b.Box(dark, new Vector3(0.03f, 0.03f, 0f), new Vector3(0.015f, 0.06f, 0.015f));
                b.Box(dark, new Vector3(-0.03f, 0.03f, 0f), new Vector3(0.015f, 0.06f, 0.015f));
                b.Pop();
                yaw += 77f;
            }

            // Poidło i karmnik w wybiegu.
            b.Cylinder(steel, run + new Vector3(-0.7f, 0.02f, -0.3f), run + new Vector3(-0.7f, 0.12f, -0.3f), 0.12f, 10);
            b.Box(metal, run + new Vector3(0.3f, 0.06f, -0.5f), new Vector3(0.5f, 0.08f, 0.12f));
            b.Box(plants, run + new Vector3(0.3f, 0.11f, -0.5f), new Vector3(0.44f, 0.02f, 0.08f));

            // Obora z tyłu (−Z): ściany, dach dwuspadowy, grzędy w okienku, skrzynka z jajkami.
            var barn = new Vector3(-0.9f, 0.16f, -1.1f);
            b.Box(panels, barn + new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 1.2f));
            b.Quad(roof, new Vector3(0f, 1f, -1f), barn + new Vector3(-0.85f, 0.9f, -0.65f), barn + new Vector3(0.85f, 0.9f, -0.65f),
                barn + new Vector3(0.85f, 1.3f, 0f), barn + new Vector3(-0.85f, 1.3f, 0f));
            b.Quad(roof, new Vector3(0f, 1f, 1f), barn + new Vector3(-0.85f, 1.3f, 0f), barn + new Vector3(0.85f, 1.3f, 0f),
                barn + new Vector3(0.85f, 0.9f, 0.65f), barn + new Vector3(-0.85f, 0.9f, 0.65f));
            b.Polygon(panels, Vector3.left, barn + new Vector3(-0.8f, 0.9f, -0.6f), barn + new Vector3(-0.8f, 0.9f, 0.6f), barn + new Vector3(-0.8f, 1.3f, 0f));
            b.Polygon(panels, Vector3.right, barn + new Vector3(0.8f, 0.9f, -0.6f), barn + new Vector3(0.8f, 0.9f, 0.6f), barn + new Vector3(0.8f, 1.3f, 0f));
            Window(b, barn + new Vector3(0.8f, 0.55f, 0.1f), 90f, 0.4f, 0.3f);
            b.Box(dark, barn + new Vector3(0.3f, 0.35f, 0.61f), new Vector3(0.36f, 0.6f, 0.03f));
            var eggs = new Vector3(1.2f, 0.16f, -1.3f);
            b.Box(metal, eggs + Vector3.up * 0.08f, new Vector3(0.36f, 0.16f, 0.26f));
            for (int i = 0; i < 4; i++)
                b.Dome(panels, eggs + new Vector3(-0.11f + i * 0.075f, 0.16f, (i % 2) * 0.06f - 0.03f), 0.03f, 0.05f, 6, 1);

            // Detale: kępy trawy pod kopułą wybiegu (kury mają co skubać), lampa przy kurniku.
            Vector3[] tufts = { new Vector3(-0.6f, 0f, 0.6f), new Vector3(0.3f, 0f, 0.5f), new Vector3(0.95f, 0f, 0.6f),
                new Vector3(0.5f, 0f, 1.25f), new Vector3(-0.1f, 0f, -0.15f), new Vector3(0.95f, 0f, -0.35f) };
            for (int i = 0; i < tufts.Length; i++) Greens(b, run + tufts[i] + Vector3.up * 0.02f, i * 61f, 0.8f, i);
            ModelDetails.WallLamp(b, barn + new Vector3(0.3f, 0.78f, 0.6f), 0f);
            Airlock(b, -hz);
            Save("ChickenCoop", b);
        }

        /// <summary>Fioletowe światło lamp do uprawy (emisja) – tworzone raz w Assets/Materials/Modules.</summary>
        private static Material GrowLightMaterial()
        {
            const string path = "Assets/Materials/Modules/M_GrowLight.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(M.Light) { name = "M_GrowLight" };
            material.SetColor("_BaseColor", new Color(0.75f, 0.35f, 1f));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.7f, 0.25f, 1f) * 2.5f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Fabryka robotów 4×4 (na zewnątrz): hala z bramą, ramię robota na dachu, przenośnik, komin, kontrolki.</summary>
        private static void RobotFactory()
        {
            if (BlenderModels.TryModule("RobotFactory")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), metal = b.Mat(M.Metal), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel);
            int hazard = b.Mat(M.Hazard), accent = b.Mat(M.Load("M_AccentWorkshop")), status = b.Mat(M.StatusGreen);
            int light = b.Mat(M.Light), grating = b.Mat(M.Grating);
            const float hx = 1.7f, hz = 1.5f, top = 1.9f;

            b.Box(dark, new Vector3(0f, 0.06f, 0f), new Vector3(3.9f, 0.12f, 3.9f));
            b.Box(panels, new Vector3(0f, 0.12f + (top - 0.12f) / 2f, -0.3f), new Vector3(hx * 2f, top - 0.12f, hz * 2f));
            b.Box(accent, new Vector3(0f, 0.55f, -0.3f), new Vector3(hx * 2f + 0.04f, 0.1f, hz * 2f + 0.04f));
            b.Box(metal, new Vector3(0f, top + 0.06f, -0.3f), new Vector3(hx * 2f + 0.1f, 0.12f, hz * 2f + 0.1f));

            // Brama od frontu (+Z) w pasy i przenośnik wyjeżdżający przed halę.
            float front = -0.3f + hz;
            b.Box(hazard, new Vector3(0f, 0.8f, front + 0.02f), new Vector3(1.6f, 1.36f, 0.04f));
            b.Box(dark, new Vector3(0f, 0.75f, front + 0.04f), new Vector3(1.4f, 1.2f, 0.03f));
            b.Box(grating, new Vector3(0f, 0.32f, front + 0.55f), new Vector3(1.0f, 0.06f, 1.0f));
            foreach (float x in new[] { -0.45f, 0.45f })
                foreach (float z in new[] { front + 0.15f, front + 0.95f })
                    b.Beam(steel, new Vector3(x, 0.12f, z), new Vector3(x, 0.3f, z), 0.05f);
            b.Box(light, new Vector3(0f, 1.55f, front + 0.04f), new Vector3(0.4f, 0.06f, 0.04f));

            // Ramię robota na dachu (szyld fabryki).
            var armBase = new Vector3(-0.9f, top + 0.12f, -0.8f);
            b.Cylinder(dark, armBase, armBase + Vector3.up * 0.2f, 0.25f, 10);
            Vector3 elbow = armBase + new Vector3(0.3f, 0.9f, 0.2f);
            Vector3 wrist = elbow + new Vector3(0.6f, -0.2f, 0.3f);
            b.Beam(accent, armBase + Vector3.up * 0.2f, elbow, 0.14f);
            b.Beam(accent, elbow, wrist, 0.11f);
            b.Tube(dark, elbow + Vector3.left * 0.1f, elbow + Vector3.right * 0.1f, 0.1f, 0.1f, 8);
            b.Box(steel, wrist + new Vector3(0.05f, -0.08f, 0f), new Vector3(0.16f, 0.16f, 0.16f));

            // Komin, okna kontrolne i kontrolki.
            b.Cylinder(steel, new Vector3(1.2f, top + 0.1f, -1.3f), new Vector3(1.2f, top + 0.9f, -1.3f), 0.13f, 8);
            b.Tube(dark, new Vector3(1.2f, top + 0.9f, -1.3f), new Vector3(1.2f, top + 1.02f, -1.3f), 0.2f, 0.04f, 8);
            ModelDetails.RecessedWindow(b, new Vector3(hx, 1.3f, -0.6f), 90f, 0.7f, 0.35f);
            ModelDetails.RecessedWindow(b, new Vector3(-hx, 1.3f, -0.6f), -90f, 0.7f, 0.35f);
            for (int i = 0; i < 3; i++)
                b.Box(status, new Vector3(1.0f + i * 0.14f, 1.2f, front + 0.03f), new Vector3(0.08f, 0.05f, 0.02f));

            // Detale: żebra na narożnikach, gzyms, barierka dachu, instalacje na tylnej ścianie, drabinka.
            foreach (float side in new[] { -1f, 1f })
            {
                var a0 = new Vector3(side * hx, 0.12f, -0.3f - hz);
                var a1 = new Vector3(side * hx, 0.12f, front);
                ModelDetails.WallRibs(b, dark, a0, a1, new Vector3(side, 0f, 0f), top - 0.12f, 3f);
                ModelDetails.WallRail(b, dark, a0, a1, new Vector3(side, 0f, 0f), top - 0.2f, 0.06f, 0.06f);
            }

            ModelDetails.Railing(b, new[]
            {
                new Vector3(-hx + 0.04f, top + 0.12f, front - 0.04f), new Vector3(hx - 0.04f, top + 0.12f, front - 0.04f),
                new Vector3(hx - 0.04f, top + 0.12f, -0.3f - hz + 0.04f), new Vector3(-hx + 0.04f, top + 0.12f, -0.3f - hz + 0.04f)
            }, 0.32f, true);
            float back = -0.3f - hz;
            ModelDetails.ElectricalBox(b, new Vector3(-0.8f, 0.95f, back), 180f, 0.4f, 0.48f, 0.12f);
            ModelDetails.Vent(b, new Vector3(0.6f, 1.2f, back), 180f, 0.5f, 0.32f);
            ModelDetails.Pipe(b, steel, new[]
            {
                new Vector3(0.1f, 0.12f, back - 0.1f), new Vector3(0.1f, top - 0.1f, back - 0.1f), new Vector3(0.1f, top - 0.1f, back + 0.02f)
            }, 0.05f, dark, Vector3.forward, 0.05f);
            ModelDetails.Ladder(b, new Vector3(1.3f, 0.12f, back), new Vector3(1.3f, top, back), Vector3.back);
            Save("RobotFactory", b);
        }

        /// <summary>
        /// Robot budowlano-naprawczy (ok. 0,9 m): gąsienice, korpus w pasy, głowa ze świecącymi „oczami”,
        /// dwa ramiona (spawarka i chwytak), antena. Prefab: NavMeshAgent + model.
        /// </summary>
        private static void Robot()
        {
            // Robot ma model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasRobot)
            {
                BlenderModels.Robot();
                return;
            }

            var b = new ModelBuilder();
            int dark = b.Mat(M.Dark), panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), hazard = b.Mat(M.Hazard);
            int light = b.Mat(M.Light), accent = b.Mat(M.Load("M_AccentWorkshop"));

            // Gąsienice z kołami.
            foreach (float x in new[] { -0.22f, 0.22f })
            {
                b.Box(dark, new Vector3(x, 0.1f, 0f), new Vector3(0.12f, 0.16f, 0.5f), true);
                foreach (float z in new[] { -0.2f, 0f, 0.2f })
                    b.Tube(steel, new Vector3(x - 0.07f, 0.1f, z), new Vector3(x + 0.07f, 0.1f, z), 0.06f, 0.06f, 8);
            }

            // Korpus i głowa.
            b.Box(dark, new Vector3(0f, 0.22f, 0f), new Vector3(0.36f, 0.08f, 0.4f));
            b.ChamferBox(panels, new Vector3(0f, 0.42f, 0f), new Vector3(0.4f, 0.32f, 0.34f), 0.06f);
            b.Box(hazard, new Vector3(0f, 0.3f, 0.172f), new Vector3(0.36f, 0.06f, 0.01f));
            b.Cylinder(dark, new Vector3(0f, 0.58f, 0f), new Vector3(0f, 0.64f, 0f), 0.06f, 6);
            b.ChamferBox(accent, new Vector3(0f, 0.72f, 0.02f), new Vector3(0.26f, 0.16f, 0.2f), 0.04f);
            foreach (float x in new[] { -0.06f, 0.06f })
                b.Box(light, new Vector3(x, 0.74f, 0.125f), new Vector3(0.05f, 0.04f, 0.01f));
            b.Cylinder(steel, new Vector3(0.08f, 0.8f, -0.04f), new Vector3(0.08f, 1.0f, -0.04f), 0.01f, 4);
            b.Box(light, new Vector3(0.08f, 1.0f, -0.04f), new Vector3(0.025f, 0.025f, 0.025f));

            // Ramiona: lewe ze spawarką, prawe z chwytakiem.
            foreach (float side in new[] { -1f, 1f })
            {
                var shoulder = new Vector3(side * 0.22f, 0.52f, 0.02f);
                var elbow = new Vector3(side * 0.26f, 0.38f, 0.2f);
                var hand = new Vector3(side * 0.2f, 0.42f, 0.36f);
                b.Tube(dark, shoulder - Vector3.right * side * 0.02f, shoulder + Vector3.right * side * 0.04f, 0.05f, 0.05f, 8);
                b.Beam(steel, shoulder, elbow, 0.05f);
                b.Beam(steel, elbow, hand, 0.04f);
                if (side < 0f) b.Tube(accent, hand, hand + new Vector3(0.02f, -0.02f, 0.1f), 0.03f, 0.01f, 6);
                else
                {
                    b.Beam(dark, hand, hand + new Vector3(0.04f, 0.03f, 0.08f), 0.02f);
                    b.Beam(dark, hand, hand + new Vector3(-0.02f, -0.03f, 0.08f), 0.02f);
                }
            }

            // Detale: bieżnik gąsienic, akumulator na plecach z kablem, lampa na ramieniu.
            ModelDetails.Sharp(b, () =>
            {
                foreach (float x in new[] { -0.22f, 0.22f })
                    for (int i = 0; i < 8; i++)
                        b.Box(steel, new Vector3(x, 0.185f, -0.22f + i * 0.063f), new Vector3(0.13f, 0.012f, 0.025f));
                b.Box(dark, new Vector3(0f, 0.45f, -0.2f), new Vector3(0.26f, 0.22f, 0.08f));
                b.Box(hazard, new Vector3(0f, 0.52f, -0.245f), new Vector3(0.2f, 0.03f, 0.01f));
                b.Box(light, new Vector3(-0.2f, 0.6f, 0.05f), new Vector3(0.06f, 0.04f, 0.05f));
            });
            b.Cylinder(dark, new Vector3(0.1f, 0.38f, -0.24f), new Vector3(0.18f, 0.3f, -0.12f), 0.012f, 6);

            Mesh body = SaveMesh("Robot", b, "Assets/Models");
            SaveVehicle("Assets/Prefabs/Robot.prefab", () =>
            {
                var root = new GameObject("Robot");
                var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
                agent.radius = 0.3f;
                agent.height = 1f;
                agent.speed = 3f;
                agent.stoppingDistance = 0.15f;
                agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                AddRendererChild(root, "Model", body, b);
                return root;
            }, ("Model", body, b));
        }

        /// <summary>
        /// Hodowla ryb 6×6 (na zewnątrz): cztery okrągłe baseny z wodą pod przeszklonymi kopułkami,
        /// pompy, rury, zbiornik wody i mała sterownia z oknem.
        /// </summary>
        private static void FishFarm()
        {
            if (BlenderModels.TryModule("FishFarm")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), panels = b.Mat(M.Panels), water = b.Mat(M.Water);
            int extractor = b.Mat(M.Extractor), glass = b.Mat(M.Load("M_GreenhouseGlass")), status = b.Mat(M.StatusGreen);
            int grating = b.Mat(M.Grating);

            b.Box(dark, new Vector3(0f, 0.06f, 0f), new Vector3(5.9f, 0.12f, 5.9f));
            b.Box(grating, new Vector3(0f, 0.13f, 0f), new Vector3(5.7f, 0.03f, 5.7f));

            // Cztery baseny: niebieska ściana, woda, przeszklona kopułka.
            foreach (float x in new[] { -1.35f, 1.35f })
                foreach (float z in new[] { -1.05f, 1.35f })
                {
                    var c = new Vector3(x, 0.15f, z);
                    b.Cylinder(extractor, c, c + Vector3.up * 0.6f, 1.05f, 14, false);
                    b.Tube(dark, c + Vector3.up * 0.58f, c + Vector3.up * 0.66f, 1.09f, 1.09f, 14, false, true);
                    b.Cylinder(water, c + Vector3.up * 0.5f, c + Vector3.up * 0.52f, 0.98f, 14);
                    b.Dome(glass, c + Vector3.up * 0.66f, 1.05f, 0.55f, 14, 3);
                    b.Tube(dark, c + Vector3.up * 0.3f, c + Vector3.up * 0.36f, 1.07f, 1.07f, 14, false, false);
                }

            // Sterownia z oknem (od strony bazy – dół), zbiornik wody i pompy.
            b.ChamferBox(panels, new Vector3(0f, 0.15f + 0.55f, -2.45f), new Vector3(1.6f, 1.1f, 0.9f), 0.15f);
            Window(b, new Vector3(0f, 0.85f, -2.0f), 0f, 0.8f, 0.35f);
            b.Box(status, new Vector3(0.6f, 1.0f, -1.99f), new Vector3(0.08f, 0.05f, 0.02f));
            b.Cylinder(extractor, new Vector3(2.45f, 0.15f, -2.45f), new Vector3(2.45f, 1.5f, -2.45f), 0.35f, 10);
            b.Dome(extractor, new Vector3(2.45f, 1.5f, -2.45f), 0.35f, 0.18f, 10, 2);
            b.Box(dark, new Vector3(-2.4f, 0.4f, -2.4f), new Vector3(0.5f, 0.5f, 0.5f));
            b.Cylinder(steel, new Vector3(-2.4f, 0.65f, -2.4f), new Vector3(-2.4f, 0.75f, -2.4f), 0.15f, 8);

            // Rury między basenami a pompą.
            b.Cylinder(steel, new Vector3(-2.4f, 0.4f, -2.15f), new Vector3(-2.4f, 0.4f, 1.35f), 0.06f, 6);
            b.Cylinder(steel, new Vector3(-2.4f, 0.4f, 0.15f), new Vector3(2.45f, 0.4f, 0.15f), 0.06f, 6);
            b.Cylinder(steel, new Vector3(2.45f, 0.4f, 0.15f), new Vector3(2.45f, 0.4f, -2.1f), 0.06f, 6);

            // Detale: tratwy akwaponiczne z zieleniną na dwóch zbiornikach (woda nawozi rośliny), pompy przy zbiornikach,
            // skrzynka elektryczna i kratka na budynku sterowania.
            foreach (float x in new[] { -1.35f, 1.35f })
            {
                var c = new Vector3(x, 0.15f + 0.52f, 1.35f);
                ModelDetails.Sharp(b, () => b.Box(panels, c + Vector3.up * 0.015f, new Vector3(1.1f, 0.03f, 1.1f)));
                for (int i = 0; i < 4; i++)
                    Greens(b, c + new Vector3(-0.28f + (i % 2) * 0.56f, 0.03f, -0.28f + (i / 2) * 0.56f), i * 90f + x * 20f, 0.75f, i);
            }

            foreach (float x in new[] { -1.35f, 1.35f })
                foreach (float z in new[] { -1.05f, 1.35f })
                {
                    var pump = new Vector3(x + (x < 0f ? 1.0f : -1.0f), 0.15f, z - 0.75f);
                    b.Box(steel, pump + Vector3.up * 0.12f, new Vector3(0.2f, 0.24f, 0.16f));
                    b.Cylinder(dark, pump + new Vector3(0f, 0.24f, 0f), pump + new Vector3(0f, 0.32f, 0f), 0.05f, 8);
                }

            ModelDetails.ElectricalBox(b, new Vector3(-0.8f, 0.7f, -2.0f), 0f, 0.26f, 0.3f, 0.15f);
            ModelDetails.Vent(b, new Vector3(0.8f, 0.55f, -2.0f), 0f, 0.3f, 0.2f);
            Save("FishFarm", b);
        }

        /// <summary>
        /// Łazik transportowy: dłuższy niż łazik do rudy, z przeszkloną kabiną pasażerską (3 miejsca),
        /// 6 kół, bagażnik na dachu, reflektory, pomarańczowy pas. Prefab: NavMeshAgent + model.
        /// </summary>
        private static void TransportRoverModel()
        {
            // Łazik transportowy ma model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasTransportRover)
            {
                BlenderModels.TransportRover();
                return;
            }

            var b = new ModelBuilder();
            int dark = b.Mat(M.Dark), panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), window = b.Mat(M.Window);
            int light = b.Mat(M.Light), accent = b.Mat(M.Load("M_AccentKitchen")), hazard = b.Mat(M.Hazard);

            b.Box(dark, new Vector3(0f, 0.38f, 0f), new Vector3(1.0f, 0.12f, 2.0f), true);
            foreach (float z in new[] { -0.7f, 0f, 0.7f })
                foreach (float side in new[] { -1f, 1f })
                {
                    var c = new Vector3(side * 0.6f, 0.25f, z);
                    b.Tube(dark, c - Vector3.right * 0.09f, c + Vector3.right * 0.09f, 0.25f, 0.25f, 10);
                    b.Tube(steel, c + Vector3.right * side * 0.09f, c + Vector3.right * side * 0.11f, 0.11f, 0.11f, 6);
                    b.Beam(steel, new Vector3(side * 0.48f, 0.36f, z), c, 0.05f);
                }

            // Kabina pasażerska (cała długość) z oknami po bokach i szybą od przodu.
            b.ChamferBox(panels, new Vector3(0f, 0.8f, -0.05f), new Vector3(0.95f, 0.72f, 1.8f), 0.18f);
            b.Box(accent, new Vector3(0f, 0.56f, -0.05f), new Vector3(0.97f, 0.07f, 1.82f));
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { -0.5f, 0.05f, 0.55f })
                {
                    b.Push(new Vector3(side * 0.476f, 0.9f, z), side * 90f);
                    b.Box(window, Vector3.zero, new Vector3(0.36f, 0.24f, 0.02f));
                    b.Pop();
                }

            b.Quad(window, new Vector3(0f, 0.3f, 1f),
                new Vector3(-0.36f, 0.72f, 0.86f), new Vector3(0.36f, 0.72f, 0.86f),
                new Vector3(0.32f, 1.06f, 0.8f), new Vector3(-0.32f, 1.06f, 0.8f));
            foreach (float x in new[] { -0.32f, 0.32f })
                b.Box(light, new Vector3(x, 0.5f, 0.98f), new Vector3(0.12f, 0.07f, 0.03f));
            b.Box(hazard, new Vector3(0f, 0.38f, 1.0f), new Vector3(0.95f, 0.1f, 0.06f));

            // Bagażnik na dachu i antena.
            foreach (float x in new[] { -0.35f, 0.35f })
                b.Box(steel, new Vector3(x, 1.2f, -0.1f), new Vector3(0.04f, 0.04f, 1.3f));
            b.Box(dark, new Vector3(0f, 1.25f, -0.35f), new Vector3(0.5f, 0.12f, 0.5f));
            b.Cylinder(steel, new Vector3(0.38f, 1.16f, -0.8f), new Vector3(0.38f, 1.6f, -0.8f), 0.015f, 4);
            b.Box(light, new Vector3(0.38f, 1.61f, -0.8f), new Vector3(0.04f, 0.04f, 0.04f));

            // Detale: błotniki, poręcze wzdłuż boków, drabinka i drzwi z tyłu, lampy cofania, antena z talerzem.
            foreach (float z in new[] { -0.7f, 0f, 0.7f })
                foreach (float side in new[] { -1f, 1f })
                {
                    b.Push(new Vector3(side * 0.6f, 0.515f, z), Quaternion.identity);
                    ModelDetails.Sharp(b, () => b.Box(dark, Vector3.zero, new Vector3(0.2f, 0.02f, 0.52f)));
                    b.Pop();
                }

            foreach (float side in new[] { -1f, 1f })
                b.Cylinder(steel, new Vector3(side * 0.5f, 1.1f, -0.75f), new Vector3(side * 0.5f, 1.1f, 0.65f), 0.013f, 6);
            ModelDetails.Sharp(b, () =>
            {
                b.Box(dark, new Vector3(0f, 0.82f, -0.96f), new Vector3(0.5f, 0.6f, 0.02f));
                b.Box(steel, new Vector3(0.18f, 0.82f, -0.975f), new Vector3(0.05f, 0.08f, 0.02f));
                foreach (float x in new[] { -0.38f, 0.38f })
                    b.Box(light, new Vector3(x, 0.55f, -0.96f), new Vector3(0.1f, 0.06f, 0.02f));
            });
            ModelDetails.Ladder(b, new Vector3(-0.32f, 0.45f, -0.95f), new Vector3(-0.32f, 1.16f, -0.95f), Vector3.back, 0.2f);
            ModelDetails.Antenna(b, new Vector3(-0.3f, 1.16f, 0.35f), 0.4f, 0f);

            Mesh body = SaveMesh("TransportRover", b, "Assets/Models");
            SaveVehicle("Assets/Prefabs/TransportRover.prefab", () =>
            {
                var root = new GameObject("TransportRover");
                var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
                agent.radius = 0.65f;
                agent.height = 1.6f;
                agent.speed = 7f;
                agent.stoppingDistance = 0.3f;
                agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                AddRendererChild(root, "Model", body, b);
                return root;
            }, ("Model", body, b));
        }

        /// <summary>Wieża ciśnień, zbiornik tlenu i wiatrak (i wyposażenie poziomów, które zapis modelu usuwa z prefabu).</summary>
        [MenuItem("Mars Colony/Modele/Zbiorniki i wiatrak")]
        public static void WaterTowerOnly()
        {
            WaterTower();
            OxygenTank();
            WindTurbine();
            LevelVisualsSetup.Run();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Skala wieży ciśnień względem pierwszej wersji (6×6, 12 m) – teraz 4×4 pola, ok. 8,6 m.</summary>
        private const float WaterTowerScale = 0.7f;

        /// <summary>
        /// Wieża ciśnień 4×4 (ok. 8,6 m – widać ją z daleka; model w skali 0,7 pierwszej wersji 6×6): duży zbiornik wody na kratownicowych nogach z krzyżowymi
        /// stężeniami, pomost z barierką dookoła zbiornika, stożkowy dach z lampą, centralna rura (pion),
        /// drabina, rura zejściowa z pompownią.
        /// </summary>
        private static void WaterTower()
        {
            if (BlenderModels.TryModule("WaterTower")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), extractor = b.Mat(M.Extractor), panels = b.Mat(M.Panels);
            int light = b.Mat(M.Light), hazard = b.Mat(M.Hazard), grating = b.Mat(M.Grating), status = b.Mat(M.StatusGreen);
            const float legTop = 6.6f, tankH = 3.9f, r = 2.4f, foot = 2.1f, lean = 0.75f;
            // Cały model w skali 0,7 – współrzędne poniżej są w „starych” metrach wersji 6×6.
            b.Push(Vector3.zero, Quaternion.identity, Vector3.one * WaterTowerScale);

            // Płyta fundamentowa i nogi.
            b.Box(dark, new Vector3(0f, 0.09f, 0f), new Vector3(5.7f, 0.18f, 5.7f));
            var feet = new Vector3[4];
            var tops = new Vector3[4];
            int k = 0;
            foreach (float x in new[] { -foot, foot })
                foreach (float z in new[] { -foot, foot })
                {
                    feet[k] = new Vector3(x, 0.18f, z);
                    tops[k] = new Vector3(x * lean, legTop, z * lean);
                    b.Beam(steel, feet[k], tops[k], 0.2f);
                    b.Box(dark, feet[k] + Vector3.up * 0.1f, new Vector3(0.55f, 0.2f, 0.55f));
                    k++;
                }

            // Stężenia: poziome pasy i krzyżowe zastrzały między nimi (kratownica).
            int[,] sides = { { 0, 1 }, { 1, 3 }, { 3, 2 }, { 2, 0 } };
            float[] levels = { 0.04f, 0.28f, 0.52f, 0.76f, 0.98f };
            for (int s = 0; s < 4; s++)
            {
                int i0 = sides[s, 0], i1 = sides[s, 1];
                for (int l = 0; l < levels.Length; l++)
                {
                    Vector3 a = Vector3.Lerp(feet[i0], tops[i0], levels[l]);
                    Vector3 c = Vector3.Lerp(feet[i1], tops[i1], levels[l]);
                    if (l > 0 && l < levels.Length - 1) b.Beam(steel, a, c, 0.1f);
                    if (l == levels.Length - 1) continue;
                    Vector3 a2 = Vector3.Lerp(feet[i0], tops[i0], levels[l + 1]);
                    Vector3 c2 = Vector3.Lerp(feet[i1], tops[i1], levels[l + 1]);
                    b.Beam(steel, a, c2, 0.07f);
                    b.Beam(steel, c, a2, 0.07f);
                }
            }

            // Pomost dookoła zbiornika z barierką.
            const float deck = r + 0.75f;
            b.Cylinder(dark, new Vector3(0f, legTop - 0.12f, 0f), new Vector3(0f, legTop + 0.06f, 0f), deck, 16);
            b.Tube(grating, new Vector3(0f, legTop + 0.06f, 0f), new Vector3(0f, legTop + 0.08f, 0f), deck - 0.05f, deck - 0.05f, 16);
            for (int i = 0; i < 16; i++)
            {
                float a0 = Mathf.PI * 2f * i / 16f, a1 = Mathf.PI * 2f * (i + 1) / 16f;
                var p0 = new Vector3(Mathf.Cos(a0) * (deck - 0.08f), legTop + 0.06f, Mathf.Sin(a0) * (deck - 0.08f));
                var p1 = new Vector3(Mathf.Cos(a1) * (deck - 0.08f), legTop + 0.06f, Mathf.Sin(a1) * (deck - 0.08f));
                b.Beam(steel, p0, p0 + Vector3.up * 0.9f, 0.05f);
                b.Beam(steel, p0 + Vector3.up * 0.9f, p1 + Vector3.up * 0.9f, 0.05f);
                b.Beam(steel, p0 + Vector3.up * 0.45f, p1 + Vector3.up * 0.45f, 0.03f);
            }

            // Zbiornik z obręczami, stożkowy dach, lampa ostrzegawcza.
            b.Cylinder(extractor, new Vector3(0f, legTop + 0.06f, 0f), new Vector3(0f, legTop + tankH, 0f), r, 16, false);
            foreach (float y in new[] { 0.5f, 1.35f, 2.2f, 3.05f, 3.8f })
                b.Tube(dark, new Vector3(0f, legTop + y, 0f), new Vector3(0f, legTop + y + 0.12f, 0f), r + 0.04f, r + 0.04f, 16, false, false);
            b.Tube(panels, new Vector3(0f, legTop + tankH, 0f), new Vector3(0f, legTop + tankH + 1.35f, 0f), r + 0.15f, 0.3f, 16, true, true);
            b.Cylinder(dark, new Vector3(0f, legTop + tankH + 1.35f, 0f), new Vector3(0f, legTop + tankH + 1.6f, 0f), 0.18f, 8);
            b.Box(light, new Vector3(0f, legTop + tankH + 1.7f, 0f), new Vector3(0.22f, 0.22f, 0.22f));
            // Wskaźnik poziomu wody na boku zbiornika.
            b.Box(dark, new Vector3(0f, legTop + tankH * 0.5f, r + 0.03f), new Vector3(0.3f, tankH * 0.7f, 0.06f));
            b.Box(status, new Vector3(0f, legTop + tankH * 0.4f, r + 0.07f), new Vector3(0.14f, tankH * 0.45f, 0.03f));

            // Centralny pion (rura do zbiornika) z kołnierzami.
            b.Cylinder(extractor, new Vector3(0f, 0.18f, 0f), new Vector3(0f, legTop - 0.12f, 0f), 0.42f, 10, false);
            foreach (float y in new[] { 0.5f, 2.3f, 4.1f, 5.9f })
                b.Cylinder(dark, new Vector3(0f, y, 0f), new Vector3(0f, y + 0.12f, 0f), 0.5f, 10);
            b.Box(hazard, new Vector3(0f, 0.22f, 0f), new Vector3(1.3f, 0.08f, 1.3f));

            // Drabina (z pomostu na ziemię) po stronie +Z.
            float top = legTop + 0.06f;
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.25f : 0.25f;
                b.Beam(steel, new Vector3(x, 0.18f, 2.6f), new Vector3(x, top + 1f, deck - 0.02f), 0.05f);
            }

            for (float y = 0.5f; y < top; y += 0.38f)
            {
                float z = Mathf.Lerp(2.6f, deck - 0.02f, (y - 0.18f) / (top + 1f - 0.18f));
                b.Beam(steel, new Vector3(-0.25f, y, z), new Vector3(0.25f, y, z), 0.035f);
            }

            // Rura zejściowa i pompownia przy narożniku.
            b.Cylinder(steel, new Vector3(1.3f, legTop - 0.1f, -1.3f), new Vector3(1.3f, 0.75f, -1.3f), 0.16f, 8);
            b.Cylinder(steel, new Vector3(1.3f, 0.75f, -1.3f), new Vector3(2.3f, 0.75f, -1.3f), 0.16f, 8);
            b.ChamferBox(panels, new Vector3(2.25f, 0.18f + 0.55f, -1.3f), new Vector3(0.9f, 1.1f, 1.3f), 0.12f);
            b.Box(dark, new Vector3(2.25f, 1.31f, -1.3f), new Vector3(0.96f, 0.06f, 1.36f));
            b.Box(status, new Vector3(2.71f, 0.95f, -1.0f), new Vector3(0.03f, 0.1f, 0.1f));
            b.Cylinder(steel, new Vector3(2.25f, 0.75f, -1.95f), new Vector3(2.25f, 0.75f, -2.75f), 0.14f, 8);

            b.Pop();
            Save("WaterTower", b);
        }

        /// <summary>Kino: ciemna hala bez okien ze schodkowym dachem, szyld z lampkami, plakaty, wyjście ewakuacyjne.</summary>
        private static void Cinema()
        {
            if (BlenderModels.TryModule("Cinema")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal), light = b.Mat(M.Light);
            int accent = b.Mat(M.Load("M_AccentRelax")), gym = b.Mat(M.Load("M_AccentGym")), status = b.Mat(M.StatusGreen);
            const float hx = 1.75f, hz = 1.75f;

            Plinth(b, 1.8f, 1.8f);
            b.Box(dark, new Vector3(0f, 0.16f + 0.7f, 0f), new Vector3(hx * 2f, 1.4f, hz * 2f));
            // Schodkowy dach (widownia opada w stronę ekranu).
            b.Box(metal, new Vector3(0f, 1.62f, -0.6f), new Vector3(hx * 2f + 0.1f, 0.44f, 2.4f));
            b.Box(metal, new Vector3(0f, 1.9f, -1.1f), new Vector3(hx * 2f - 0.4f, 0.3f, 1.4f));
            b.Box(panels, new Vector3(0f, 1.6f, 1.15f), new Vector3(hx * 2f, 0.1f, 1.3f));

            // Szyld od frontu z rzędem lampek.
            b.Box(accent, new Vector3(0f, 1.32f, hz + 0.08f), new Vector3(2.4f, 0.5f, 0.12f));
            for (int i = 0; i < 9; i++)
                b.Box(light, new Vector3(-1.1f + i * 0.275f, 1.6f, hz + 0.15f), new Vector3(0.08f, 0.06f, 0.04f));
            for (int i = 0; i < 9; i++)
                b.Box(light, new Vector3(-1.1f + i * 0.275f, 1.04f, hz + 0.15f), new Vector3(0.08f, 0.06f, 0.04f));

            // Plakaty po bokach drzwi i drzwi.
            foreach (float x in new[] { -1.15f, 1.15f })
            {
                b.Box(steel(b), new Vector3(x, 0.6f, hz + 0.02f), new Vector3(0.5f, 0.7f, 0.04f));
                b.Box(x < 0f ? gym : accent, new Vector3(x, 0.6f, hz + 0.05f), new Vector3(0.42f, 0.62f, 0.02f));
            }

            b.Box(metal, new Vector3(0f, 0.55f, hz + 0.02f), new Vector3(0.9f, 0.8f, 0.04f));
            b.Box(status, new Vector3(1.6f, 1.0f, -0.5f), new Vector3(0.03f, 0.08f, 0.2f));

            // Detale: wymiennik ciepła na dachu, rura wentylacji po boku, skrzynka elektryczna, kratka, lampy.
            ModelDetails.HeatExchanger(b, new Vector3(1.0f, 1.84f, 0.25f), 0f, 0.7f, 0.36f, 0.26f);
            ModelDetails.Pipe(b, steel(b), new[]
            {
                new Vector3(-hx - 0.1f, 0.16f, -0.3f), new Vector3(-hx - 0.1f, 1.95f, -0.3f), new Vector3(-hx + 0.2f, 1.95f, -0.3f)
            }, 0.06f, dark, Vector3.right, 0.04f);
            ModelDetails.ElectricalBox(b, new Vector3(-hx, 0.75f, 0.6f), -90f, 0.34f, 0.4f, 0.16f);
            ModelDetails.Vent(b, new Vector3(hx, 0.9f, 0.3f), 90f, 0.5f, 0.32f);
            ModelDetails.WallLamp(b, new Vector3(hx, 1.25f, 1.2f), 90f);
            ModelDetails.WallLamp(b, new Vector3(-hx, 1.25f, 1.2f), -90f);
            Corridor(b, -hz);
            Save("Cinema", b);
        }

        private static int steel(ModelBuilder b) => b.Mat(M.Steel);

        /// <summary>Szkoła: jasny budynek z dwoma rzędami okien, żółty dach, maszt z flagą, mały plac zabaw.</summary>
        private static void School()
        {
            if (BlenderModels.TryModule("School")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), st = b.Mat(M.Steel);
            int yellow = b.Mat(M.Load("M_AccentWorkshop")), med = b.Mat(M.Load("M_AccentMed")), gym = b.Mat(M.Load("M_AccentGym"));
            const float hx = 1.5f, hz = 1.75f;

            Plinth(b, 1.8f, 1.8f);
            b.ChamferBox(panels, new Vector3(0f, 0.16f + 0.9f, -0.2f), new Vector3(hx * 2f, 1.8f, 2.9f), 0.2f);
            // Dach dwuspadowy (żółty).
            float roofY = 1.96f, ridgeY = 2.5f, z0 = -1.75f, z1 = 1.35f;
            b.Quad(yellow, new Vector3(-1f, 1f, 0f), new Vector3(-hx - 0.1f, roofY, z0), new Vector3(-hx - 0.1f, roofY, z1),
                new Vector3(0f, ridgeY, z1), new Vector3(0f, ridgeY, z0));
            b.Quad(yellow, new Vector3(1f, 1f, 0f), new Vector3(hx + 0.1f, roofY, z0), new Vector3(0f, ridgeY, z0),
                new Vector3(0f, ridgeY, z1), new Vector3(hx + 0.1f, roofY, z1));
            b.Polygon(panels, Vector3.forward, new Vector3(-hx, roofY, z1), new Vector3(hx, roofY, z1), new Vector3(0f, ridgeY, z1));
            b.Polygon(panels, Vector3.back, new Vector3(-hx, roofY, z0), new Vector3(hx, roofY, z0), new Vector3(0f, ridgeY, z0));

            // Dwa rzędy okien po bokach i od frontu.
            foreach (float y in new[] { 0.7f, 1.45f })
            {
                foreach (float z in new[] { -1.0f, -0.2f, 0.6f })
                {
                    Window(b, new Vector3(hx, y, z), 90f, 0.4f, 0.35f);
                    Window(b, new Vector3(-hx, y, z), -90f, 0.4f, 0.35f);
                }

                Window(b, new Vector3(-0.7f, y, 1.25f), 0f, 0.5f, 0.35f);
                Window(b, new Vector3(0.7f, y, 1.25f), 0f, 0.5f, 0.35f);
            }

            // Maszt z flagą i plac zabaw (zjeżdżalnia, huśtawka) przed wejściem.
            b.Cylinder(st, new Vector3(1.2f, 0.16f, 1.6f), new Vector3(1.2f, 2.6f, 1.6f), 0.025f, 6);
            b.Box(med, new Vector3(1.4f, 2.45f, 1.6f), new Vector3(0.38f, 0.24f, 0.01f));
            b.Beam(gym, new Vector3(-1.2f, 0.16f, 1.45f), new Vector3(-1.2f, 0.7f, 1.45f), 0.05f);
            b.Beam(gym, new Vector3(-1.2f, 0.7f, 1.45f), new Vector3(-0.6f, 0.16f, 1.75f), 0.12f);
            b.Beam(st, new Vector3(-0.3f, 0.16f, 1.45f), new Vector3(-0.3f, 0.75f, 1.6f), 0.03f);
            b.Beam(st, new Vector3(0.2f, 0.16f, 1.45f), new Vector3(0.2f, 0.75f, 1.6f), 0.03f);
            b.Beam(st, new Vector3(-0.3f, 0.75f, 1.6f), new Vector3(0.2f, 0.75f, 1.6f), 0.03f);
            b.Box(dark, new Vector3(-0.05f, 0.35f, 1.6f), new Vector3(0.25f, 0.03f, 0.12f));

            // Detale: antena na kalenicy, skrzynka elektryczna i kratka od tyłu, rura spustowa z dachu.
            ModelDetails.Antenna(b, new Vector3(0f, 2.47f, -1.3f), 0.7f, 30f);
            ModelDetails.ElectricalBox(b, new Vector3(-0.95f, 0.8f, -1.65f), 180f, 0.32f, 0.38f, 0.16f);
            ModelDetails.Vent(b, new Vector3(0.95f, 1.1f, -1.65f), 180f, 0.4f, 0.28f);
            ModelDetails.Pipe(b, st, new[]
            {
                new Vector3(hx + 0.1f, 1.94f, 1.2f), new Vector3(hx + 0.1f, 0.16f, 1.2f)
            }, 0.04f, dark, Vector3.left, 0.06f);
            Corridor(b, -hz);
            Save("School", b);
        }

        // ---------- Wspólne części segmentów ----------

        /// <summary>
        /// Centrum badań 4×4 (na zewnątrz): laboratorium z kopułą obserwatorium i teleskopem, czyste pomieszczenie
        /// z wywietrznikami, zbiornik próbek, fioletowy pas. Menu: Mars Colony → Modele → Centrum badań.
        /// </summary>
        [MenuItem("Mars Colony/Modele/Centrum badań")]
        public static void ResearchCenter()
        {
            if (BlenderModels.TryModule("ResearchCenter")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            Material accentMaterial = M.Load("M_AccentResearch");
            if (accentMaterial == null)
            {
                // Materiał akcentu (gdy tekstury nie były generowane od nowa) – kopia zielonego z ambulatorium.
                accentMaterial = new Material(M.Load("M_AccentMed"));
                accentMaterial.SetColor("_BaseColor", new Color(0.5f, 0.35f, 0.95f));
                AssetDatabase.CreateAsset(accentMaterial, "Assets/Materials/Modules/M_AccentResearch.mat");
            }

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int soft = b.Mat(M.Insulation), accent = b.Mat(accentMaterial), light = b.Mat(M.Light), status = b.Mat(M.StatusGreen);

            Plinth(b, 1.9f, 1.9f);

            // Główne laboratorium (od strony +X), fioletowy pas.
            var lab = new Vector3(0.35f, 0f, 0f);
            const float labX = 1.25f, labZ = 1.7f, labH = 1.7f;
            b.ChamferBox(panels, lab + new Vector3(0f, 0.16f + labH / 2f, 0f), new Vector3(labX * 2f, labH, labZ * 2f), 0.4f);
            b.ChamferBox(accent, lab + new Vector3(0f, 0.6f, 0f), new Vector3(labX * 2f + 0.04f, 0.12f, labZ * 2f + 0.04f), 0.41f);
            b.ChamferBox(dark, lab + new Vector3(0f, 0.16f + labH + 0.03f, 0f), new Vector3(labX * 2f - 0.1f, 0.06f, labZ * 2f - 0.1f), 0.35f);
            foreach (float z in new[] { -0.9f, 0f, 0.9f }) Window(b, lab + new Vector3(labX, 1.25f, z), 90f, 0.42f, 0.32f);
            Window(b, lab + new Vector3(-0.5f, 1.25f, labZ), 0f, 0.5f, 0.32f);
            Window(b, lab + new Vector3(-0.5f, 1.25f, -labZ), 180f, 0.5f, 0.32f);

            // Drzwi ze śluzą i kontrolką.
            b.Box(dark, lab + new Vector3(0.5f, 0.66f, labZ + 0.03f), new Vector3(0.55f, 0.95f, 0.06f));
            b.Box(metal, lab + new Vector3(0.5f, 0.66f, labZ + 0.06f), new Vector3(0.45f, 0.85f, 0.02f));
            b.Box(status, lab + new Vector3(0.85f, 1.05f, labZ + 0.05f), new Vector3(0.07f, 0.07f, 0.03f));

            // Obserwatorium: bęben + kopuła ze szczeliną i teleskop.
            Vector3 drum = lab + new Vector3(0f, 0.16f + labH + 0.06f, 0.2f);
            b.Tube(panels, drum, drum + Vector3.up * 0.3f, 0.82f, 0.82f, 12, false, true);
            b.Dome(metal, drum + Vector3.up * 0.3f, 0.82f, 0.72f, 12, 3);
            b.Box(dark, drum + new Vector3(0f, 0.72f, 0.18f), new Vector3(0.24f, 0.62f, 1.25f));
            b.Cylinder(steel, drum + new Vector3(0f, 0.75f, 0.2f), drum + new Vector3(0f, 1.25f, 0.75f), 0.09f, 8);
            b.Cylinder(dark, drum + new Vector3(0f, 1.2f, 0.69f), drum + new Vector3(0f, 1.27f, 0.77f), 0.11f, 8);
            b.Tube(accent, drum + Vector3.up * 0.28f, drum + Vector3.up * 0.36f, 0.85f, 0.85f, 12);

            // Czyste pomieszczenie (−X): niższy, pikowany moduł z wywietrznikami.
            var clean = new Vector3(-1.3f, 0f, -0.55f);
            b.ChamferBox(soft, clean + new Vector3(0f, 0.16f + 0.55f, 0f), new Vector3(1.1f, 1.1f, 1.9f), 0.2f);
            b.Box(dark, clean + new Vector3(0f, 1.29f, 0f), new Vector3(1.0f, 0.06f, 1.8f));
            foreach (float z in new[] { -0.5f, 0.4f })
            {
                b.Cylinder(steel, clean + new Vector3(0f, 1.3f, z), clean + new Vector3(0f, 1.6f, z), 0.12f, 8);
                b.Cylinder(dark, clean + new Vector3(0f, 1.6f, z), clean + new Vector3(0f, 1.66f, z), 0.16f, 8);
            }

            // Zbiornik próbek z fioletowym pierścieniem i rura do laboratorium.
            var tank = new Vector3(-1.3f, 0.16f, 1.15f);
            b.Cylinder(metal, tank, tank + Vector3.up * 1.1f, 0.38f, 10);
            b.Dome(metal, tank + Vector3.up * 1.1f, 0.38f, 0.22f, 10, 2);
            b.Tube(accent, tank + Vector3.up * 0.55f, tank + Vector3.up * 0.65f, 0.4f, 0.4f, 10);
            b.Cylinder(steel, tank + new Vector3(0.36f, 0.85f, 0f), lab + new Vector3(-labX - 0.02f, 1.0f, 1.15f), 0.05f, 6);
            b.Box(light, tank + Vector3.up * 1.36f, new Vector3(0.08f, 0.08f, 0.08f));

            // Detale: skrzynka elektryczna i kratka na laboratorium, lampa przy wejściu, antena na dachu.
            ModelDetails.ElectricalBox(b, lab + new Vector3(labX, 0.4f, 0.45f), 90f, 0.32f, 0.3f, 0.16f);
            ModelDetails.Vent(b, lab + new Vector3(labX, 0.4f, -0.45f), 90f, 0.36f, 0.22f);
            ModelDetails.WallLamp(b, lab + new Vector3(0.5f, 1.3f, labZ + 0.06f), 0f);
            ModelDetails.Antenna(b, lab + new Vector3(0.85f, 0.16f + labH + 0.06f, -1.25f), 0.65f, 200f);
            Save("ResearchCenter", b);
        }

        // ---------- Centrum badań naukowych (6×6): parter, kolejne piętra to części poziomów ----------

        private const float ScienceGroundH = 2.0f, ScienceFloorH = 1.5f;

        /// <summary>Mocna czerwień ambulatorium (osobny materiał – zielony M_AccentMed zostaje w szkole i kurniku).</summary>
        private static Material MedRed()
        {
            Material red = M.Load("M_MedRed");
            if (red != null) return red;
            red = new Material(M.Load("M_AccentMed"));
            red.SetColor("_BaseColor", new Color(0.82f, 0.08f, 0.08f));
            red.SetColor("_Color", new Color(0.82f, 0.08f, 0.08f));
            AssetDatabase.CreateAsset(red, "Assets/Materials/Modules/M_MedRed.mat");
            return red;
        }

        private static Material ScienceAccent()
        {
            Material accent = M.Load("M_AccentScience");
            if (accent != null) return accent;
            // Turkusowy akcent (kopia zielonego z ambulatorium).
            accent = new Material(M.Load("M_AccentMed"));
            accent.SetColor("_BaseColor", new Color(0.2f, 0.75f, 0.85f));
            AssetDatabase.CreateAsset(accent, "Assets/Materials/Modules/M_AccentScience.mat");
            return accent;
        }

        /// <summary>Parter: duża hala laboratoriów z oknami dookoła, wejście od −Z, maszty z antenami przy narożnikach.</summary>
        public static void ScienceCenter()
        {
            if (BlenderModels.TryModule("ScienceCenter")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), metal = b.Mat(M.Metal);
            int accent = b.Mat(ScienceAccent()), light = b.Mat(M.Light), status = b.Mat(M.StatusGreen);

            Plinth(b, 2.9f, 2.9f);
            const float half = 2.5f;
            float top = 0.16f + ScienceGroundH;
            b.ChamferBox(panels, new Vector3(0f, 0.16f + ScienceGroundH / 2f, 0f), new Vector3(half * 2f, ScienceGroundH, half * 2f), 0.45f);
            b.ChamferBox(accent, new Vector3(0f, 0.7f, 0f), new Vector3(half * 2f + 0.04f, 0.14f, half * 2f + 0.04f), 0.46f);
            b.ChamferBox(dark, new Vector3(0f, top + 0.03f, 0f), new Vector3(half * 2f - 0.1f, 0.06f, half * 2f - 0.1f), 0.4f);
            ScienceWindows(b, half, 1.45f);

            // Wejście: śluza z daszkiem i kontrolką.
            b.Box(dark, new Vector3(0f, 0.7f, -half - 0.03f), new Vector3(0.9f, 1.1f, 0.08f));
            b.Box(metal, new Vector3(0f, 0.7f, -half - 0.07f), new Vector3(0.78f, 1.0f, 0.02f));
            b.Box(steel, new Vector3(0f, 1.32f, -half - 0.3f), new Vector3(1.3f, 0.06f, 0.6f));
            b.Box(status, new Vector3(0.6f, 1.15f, -half - 0.05f), new Vector3(0.08f, 0.08f, 0.03f));

            // Maszty z antenami i lampkami w narożnikach cokołu.
            foreach (float x in new[] { -2.75f, 2.75f })
            {
                b.Cylinder(steel, new Vector3(x, 0.16f, 2.75f), new Vector3(x, 2.6f, 2.75f), 0.05f, 6);
                b.Box(light, new Vector3(x, 2.64f, 2.75f), new Vector3(0.1f, 0.08f, 0.1f));
            }

            // Detale: skrzynki elektryczne i kratki pod oknami parteru, rura z dachu.
            ModelDetails.ElectricalBox(b, new Vector3(-half, 0.4f, 0.8f), -90f, 0.34f, 0.34f, 0.16f);
            ModelDetails.Vent(b, new Vector3(-half, 0.42f, -0.8f), -90f, 0.45f, 0.26f);
            ModelDetails.Vent(b, new Vector3(half, 0.42f, 0.8f), 90f, 0.45f, 0.26f);
            ModelDetails.Pipe(b, steel, new[]
            {
                new Vector3(half + 0.1f, top, -2.05f), new Vector3(half + 0.1f, 0.16f, -2.05f)
            }, 0.05f, dark, Vector3.left, 0.06f);
            Save("ScienceCenter", b);
        }

        /// <summary>
        /// Piętro centrum badań (część poziomu 2 albo 3): węższa kondygnacja na dachu poprzedniej, okna dookoła,
        /// a na najwyższym piętrze kopuła obserwatorium i antena.
        /// </summary>
        internal static void ScienceCenterFloor(ModelBuilder b, int level)
        {
            if (level < 2 || level > 3) return;
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), metal = b.Mat(M.Metal);
            int accent = b.Mat(ScienceAccent()), light = b.Mat(M.Light);

            float half = level == 2 ? 2.2f : 1.9f;
            float bottom = 0.16f + ScienceGroundH + 0.06f + (level - 2) * (ScienceFloorH + 0.06f);
            b.ChamferBox(panels, new Vector3(0f, bottom + ScienceFloorH / 2f, 0f), new Vector3(half * 2f, ScienceFloorH, half * 2f), 0.4f);
            b.ChamferBox(accent, new Vector3(0f, bottom + 0.12f, 0f), new Vector3(half * 2f + 0.04f, 0.1f, half * 2f + 0.04f), 0.41f);
            b.ChamferBox(dark, new Vector3(0f, bottom + ScienceFloorH + 0.03f, 0f), new Vector3(half * 2f - 0.1f, 0.06f, half * 2f - 0.1f), 0.35f);
            ScienceWindows(b, half, bottom + ScienceFloorH * 0.55f);

            if (level == 3)
            {
                Vector3 roof = new Vector3(0.4f, bottom + ScienceFloorH + 0.06f, 0.3f);
                b.Tube(panels, roof, roof + Vector3.up * 0.25f, 0.9f, 0.9f, 12, false, true);
                b.Dome(metal, roof + Vector3.up * 0.25f, 0.9f, 0.8f, 12, 3);
                b.Box(dark, roof + new Vector3(0f, 0.75f, 0.2f), new Vector3(0.26f, 0.6f, 1.3f));
                b.Tube(accent, roof + Vector3.up * 0.22f, roof + Vector3.up * 0.3f, 0.93f, 0.93f, 12);
                var mast = new Vector3(-1.2f, roof.y, -1.1f);
                b.Cylinder(steel, mast, mast + Vector3.up * 1.6f, 0.05f, 6);
                b.Cylinder(steel, mast + new Vector3(-0.3f, 1.2f, 0f), mast + new Vector3(0.3f, 1.2f, 0f), 0.025f, 4);
                b.Box(light, mast + Vector3.up * 1.64f, new Vector3(0.1f, 0.08f, 0.1f));
            }
        }

        /// <summary>Okna na każdej ścianie kondygnacji (po 3 na ścianę, od frontu tylko po bokach wejścia).</summary>
        private static void ScienceWindows(ModelBuilder b, float half, float y)
        {
            float step = half * 0.62f;
            foreach (float t in new[] { -step, 0f, step })
            {
                Window(b, new Vector3(half, y, t), 90f, 0.6f, 0.45f);
                Window(b, new Vector3(-half, y, t), -90f, 0.6f, 0.45f);
                Window(b, new Vector3(t, y, half), 0f, 0.6f, 0.45f);
                if (Mathf.Abs(t) > 0.1f || y > 2f) Window(b, new Vector3(t, y, -half), 180f, 0.6f, 0.45f);
            }
        }

        /// <summary>Kępa zdjęciowych liści (odmiana zieleniny ze szklarni) doklejona do modelu – rośliny poza szklarnią.</summary>
        private static void Greens(ModelBuilder b, Vector3 position, float yaw, float scale, int variant)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/Models/Modules/GreenhousePlants/Greens{variant % 4}.asset");
            if (mesh != null) ExternalModels.Append(b, b.Mat(ExternalModels.Sorrel), mesh, position, yaw, scale);
        }

        /// <summary>Niski cokół z ciemnej stali i stopy w narożnikach.</summary>
        private static void Plinth(ModelBuilder b, float hx, float hz)
        {
            int dark = b.Mat(M.Dark);
            b.Box(dark, new Vector3(0f, 0.08f, 0f), new Vector3(hx * 2f + 0.1f, 0.16f, hz * 2f + 0.1f));
            foreach (float x in new[] { -hx, hx })
                foreach (float z in new[] { -hz, hz })
                    b.Box(dark, new Vector3(x, 0.05f, z), new Vector3(0.3f, 0.1f, 0.3f));
        }

        /// <summary>
        /// Ośmiokątny korytarz od ściany (startZ) w stronę segmentu-gospodarza (−Z), z kołnierzami
        /// i lampką nad wejściem.
        /// </summary>
        private static void Corridor(ModelBuilder b, float startZ)
        {
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), light = b.Mat(M.Light);
            const float length = 1.1f, radius = 0.45f;
            var from = new Vector3(0f, CorridorY, startZ + 0.1f);
            var to = new Vector3(0f, CorridorY, startZ - length);
            b.Tube(panels, from, to, radius, radius, 8, false, true, 22.5f);
            b.Tube(dark, new Vector3(0f, CorridorY, startZ - 0.02f), new Vector3(0f, CorridorY, startZ - 0.12f), radius + 0.07f, radius + 0.07f, 8, true, true, 22.5f);
            b.Tube(dark, new Vector3(0f, CorridorY, startZ - length + 0.25f), new Vector3(0f, CorridorY, startZ - length + 0.15f), radius + 0.07f, radius + 0.07f, 8, true, true, 22.5f);
            b.Box(dark, new Vector3(0f, CorridorY + radius + 0.06f, startZ - 0.5f), new Vector3(0.2f, 0.06f, 0.5f));
            b.Box(light, new Vector3(0f, CorridorY + radius + 0.12f, startZ - 0.1f), new Vector3(0.14f, 0.06f, 0.08f));
        }

        /// <summary>
        /// Śluza wejściowa budynku wolnostojącego (od strony −Z, startZ = ściana): niski przedsionek z drzwiami,
        /// lampką nad wejściem i stopniem w pasy ostrzegawcze. Bez łącznika do bazy – ludzie wchodzą z zewnątrz.
        /// </summary>
        private static void Airlock(ModelBuilder b, float startZ)
        {
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), light = b.Mat(M.Light), hazard = b.Mat(M.Hazard);
            const float depth = 0.34f;
            float front = startZ - depth;
            b.ChamferBox(panels, new Vector3(0f, 0.16f + 0.56f, startZ - depth / 2f + 0.04f), new Vector3(1f, 1.12f, depth + 0.08f), 0.12f);
            b.Box(dark, new Vector3(0f, 0.68f, front - 0.01f), new Vector3(0.64f, 0.9f, 0.04f));   // ościeżnica
            b.Box(steel, new Vector3(0f, 0.66f, front - 0.03f), new Vector3(0.52f, 0.8f, 0.02f));  // drzwi
            b.Box(dark, new Vector3(0.17f, 0.68f, front - 0.05f), new Vector3(0.04f, 0.12f, 0.03f)); // klamka
            b.Box(light, new Vector3(0f, 1.2f, front - 0.02f), new Vector3(0.2f, 0.06f, 0.06f));    // lampka
            b.Box(hazard, new Vector3(0f, 0.12f, front - 0.12f), new Vector3(0.72f, 0.08f, 0.2f));  // stopień
        }

        /// <summary>
        /// Okno zwrócone w kierunku yaw (0 = +Z, 90 = +X) – we wnęce, z ramą, parapetem i daszkiem (ModelDetails).
        /// </summary>
        private static void Window(ModelBuilder b, Vector3 position, float yaw, float width, float height) =>
            ModelDetails.RecessedWindow(b, position, yaw, width, height);

        // =====================================================================
        // Instalacje na zewnątrz
        // =====================================================================

        private static void SolarPanels()
        {
            // Model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasSolarPanels)
            {
                BlenderModels.SolarPanels();
                return;
            }

            var b = new ModelBuilder();
            int steel = b.Mat(M.Steel), solar = b.Mat(M.Solar), dark = b.Mat(M.Dark), status = b.Mat(M.StatusGreen);
            const float tilt = 22f, centerY = 1.0f, panelW = 1.36f, panelD = 1.55f;
            Quaternion rotation = Quaternion.Euler(-tilt, 0f, 0f);

            foreach (float x in new[] { -0.71f, 0.71f })
            {
                var center = new Vector3(x, centerY, 0f);
                b.Push(center, rotation);
                b.Box(steel, Vector3.zero, new Vector3(panelW, 0.05f, panelD), true);
                b.Box(solar, new Vector3(0f, 0.03f, 0f), new Vector3(panelW - 0.06f, 0.02f, panelD - 0.06f));
                // Belki pod panelem.
                b.Box(dark, new Vector3(0f, -0.06f, 0f), new Vector3(0.08f, 0.07f, panelD - 0.1f), true);
                b.Box(dark, new Vector3(0f, -0.06f, -0.4f), new Vector3(panelW - 0.1f, 0.07f, 0.07f), true);
                b.Box(dark, new Vector3(0f, -0.06f, 0.4f), new Vector3(panelW - 0.1f, 0.07f, 0.07f), true);
                b.Pop();

                // Nogi: krótkie z przodu, długie z tyłu (panel pochylony), stopy i zastrzał.
                foreach (float lx in new[] { -0.45f, 0.45f })
                {
                    foreach (float lz in new[] { -0.45f, 0.45f })
                    {
                        Vector3 top = center + rotation * new Vector3(lx, -0.09f, lz);
                        var foot = new Vector3(top.x, 0f, top.z);
                        b.Beam(steel, foot, top, 0.06f);
                        b.Box(dark, foot + Vector3.up * 0.03f, new Vector3(0.18f, 0.06f, 0.18f));
                    }

                    Vector3 backTop = center + rotation * new Vector3(lx, -0.09f, -0.45f);
                    Vector3 frontTop = center + rotation * new Vector3(lx, -0.09f, 0.45f);
                    b.Beam(steel, new Vector3(frontTop.x, 0.05f, frontTop.z), backTop, 0.04f);
                }
            }

            // Falownik z kontrolką i przepust kabla.
            b.Box(dark, new Vector3(0f, 0.28f, -0.7f), new Vector3(0.36f, 0.46f, 0.2f));
            b.Box(status, new Vector3(0f, 0.42f, -0.59f), new Vector3(0.06f, 0.04f, 0.02f));
            b.Cylinder(dark, new Vector3(0f, 0.08f, -0.8f), new Vector3(0f, 0.08f, -0.95f), 0.05f, 6);

            Save("SolarPanels", b);
        }

        private static void Battery()
        {
            if (BlenderModels.HasBattery)
            {
                BlenderModels.Battery();
                return;
            }

            var b = new ModelBuilder();
            int battery = b.Mat(M.Battery), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel);
            int hazard = b.Mat(M.Hazard), status = b.Mat(M.StatusGreen);

            b.Box(dark, new Vector3(0f, 0.05f, 0f), new Vector3(1.9f, 0.1f, 1.9f));
            b.ChamferBox(hazard, new Vector3(0f, 0.16f, -0.05f), new Vector3(1.56f, 0.12f, 1.2f), 0.12f);
            b.ChamferBox(battery, new Vector3(0f, 0.22f + 0.45f, -0.05f), new Vector3(1.5f, 0.9f, 1.14f), 0.1f);
            b.ChamferBox(dark, new Vector3(0f, 1.15f, -0.05f), new Vector3(1.54f, 0.06f, 1.18f), 0.11f);

            // Żebra chłodzące po bokach.
            for (int i = 0; i < 7; i++)
            {
                float z = -0.5f + i * 0.15f;
                b.Box(dark, new Vector3(-0.78f, 0.68f, z), new Vector3(0.08f, 0.75f, 0.05f));
                b.Box(dark, new Vector3(0.78f, 0.68f, z), new Vector3(0.08f, 0.75f, 0.05f));
            }

            // Wentylatory na dachu.
            foreach (float x in new[] { -0.36f, 0.36f })
            {
                b.Cylinder(dark, new Vector3(x, 1.18f, -0.15f), new Vector3(x, 1.28f, -0.15f), 0.24f, 10);
                b.Beam(steel, new Vector3(x - 0.22f, 1.29f, -0.15f), new Vector3(x + 0.22f, 1.29f, -0.15f), 0.03f);
                b.Beam(steel, new Vector3(x, 1.29f, -0.37f), new Vector3(x, 1.29f, 0.07f), 0.03f);
            }

            // Kontrolki naładowania, tabliczka i zaciski z kablem.
            for (int i = 0; i < 5; i++)
                b.Box(status, new Vector3(-0.3f + i * 0.15f, 0.95f, 0.53f), new Vector3(0.09f, 0.05f, 0.02f));
            b.Box(steel, new Vector3(0f, 0.65f, 0.53f), new Vector3(0.6f, 0.25f, 0.02f));
            foreach (float x in new[] { -0.2f, 0.2f })
                b.Cylinder(steel, new Vector3(x, 1.18f, 0.35f), new Vector3(x, 1.3f, 0.35f), 0.05f, 6);
            b.Cylinder(dark, new Vector3(0f, 0.4f, -0.62f), new Vector3(0f, 0.12f, -0.9f), 0.05f, 6);

            // Detale: szafka przyłączeniowa na słupku i kabel w peszlu do gruntu.
            b.Box(steel, new Vector3(-0.62f, 0.4f, 0.75f), new Vector3(0.05f, 0.6f, 0.05f));
            ModelDetails.ElectricalBox(b, new Vector3(-0.62f, 0.55f, 0.78f), 0f, 0.3f, 0.34f, 0.1f);
            Save("Battery", b);
        }

        private static void WaterExtractor()
        {
            if (BlenderModels.TryModule("WaterExtractor")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int grating = b.Mat(M.Grating), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark);
            int extractor = b.Mat(M.Extractor), hazard = b.Mat(M.Hazard), light = b.Mat(M.Light);

            b.Box(dark, new Vector3(0f, 0.06f, 0f), new Vector3(1.9f, 0.12f, 1.9f));
            b.Box(grating, new Vector3(0f, 0.14f, 0f), new Vector3(1.8f, 0.04f, 1.8f));

            // Wieża wiertnicza (kratownica zwężająca się ku górze).
            var tower = new Vector3(-0.3f, 0f, 0.3f);
            const float baseHalf = 0.45f, topHalf = 0.14f, top = 2.45f;
            var feet = new Vector3[4];
            var heads = new Vector3[4];
            int k = 0;
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                {
                    feet[k] = tower + new Vector3(x * baseHalf, 0.16f, z * baseHalf);
                    heads[k] = tower + new Vector3(x * topHalf, top, z * topHalf);
                    b.Beam(steel, feet[k], heads[k], 0.06f);
                    k++;
                }

            int[,] sides = { { 0, 1 }, { 1, 3 }, { 3, 2 }, { 2, 0 } };
            foreach (float t in new[] { 0.35f, 0.7f })
            {
                for (int s = 0; s < 4; s++)
                {
                    Vector3 p0 = Vector3.Lerp(feet[sides[s, 0]], heads[sides[s, 0]], t);
                    Vector3 p1 = Vector3.Lerp(feet[sides[s, 1]], heads[sides[s, 1]], t);
                    Vector3 q0 = Vector3.Lerp(feet[sides[s, 0]], heads[sides[s, 0]], t - 0.33f);
                    Vector3 q1 = Vector3.Lerp(feet[sides[s, 1]], heads[sides[s, 1]], t - 0.33f);
                    b.Beam(steel, p0, p1, 0.035f);
                    b.Beam(steel, q0, p1, 0.03f);
                }
            }

            // Głowica z silnikiem i świder w gruncie.
            b.Box(extractor, tower + new Vector3(0f, top + 0.12f, 0f), new Vector3(0.42f, 0.3f, 0.42f));
            b.Box(hazard, tower + new Vector3(0f, top - 0.05f, 0f), new Vector3(0.46f, 0.06f, 0.46f));
            b.Cylinder(dark, tower + new Vector3(0f, top, 0f), tower + new Vector3(0f, -0.3f, 0f), 0.06f, 6);
            b.Cylinder(dark, tower + new Vector3(0f, 0.16f, 0f), tower + new Vector3(0f, 0.3f, 0f), 0.16f, 8);
            b.Box(light, tower + new Vector3(0f, top + 0.3f, 0f), new Vector3(0.08f, 0.06f, 0.08f));

            // Zbiornik grzewczy (topi lód) i rura wylotowa.
            var tank = new Vector3(0.48f, 0.16f, -0.48f);
            b.Cylinder(extractor, tank, tank + Vector3.up * 1.0f, 0.36f, 10, false);
            b.Dome(extractor, tank + Vector3.up * 1.0f, 0.36f, 0.2f, 10, 2);
            foreach (float y in new[] { 0.35f, 0.85f })
                b.Tube(dark, tank + Vector3.up * y, tank + Vector3.up * (y + 0.05f), 0.38f, 0.38f, 10, false, false);
            b.Cylinder(steel, tower + new Vector3(0.15f, 0.5f, -0.15f), tank + new Vector3(-0.25f, 0.5f, 0.25f), 0.05f, 6);
            b.Cylinder(steel, tank + new Vector3(0.3f, 0.3f, -0.1f), new Vector3(0.95f, 0.3f, -0.6f), 0.05f, 6);

            // Detale: szafka sterowania pompą na słupku z kablem do wieży.
            b.Box(steel, new Vector3(0.75f, 0.45f, 0.5f), new Vector3(0.05f, 0.6f, 0.05f));
            ModelDetails.ElectricalBox(b, new Vector3(0.75f, 0.6f, 0.53f), 0f, 0.26f, 0.3f, 0.16f);
            b.Cylinder(dark, new Vector3(0.75f, 0.17f, 0.45f), tower + new Vector3(0.3f, 0.17f, 0f), 0.02f, 6);
            Save("WaterExtractor", b);
        }

        private static void Mine()
        {
            if (BlenderModels.TryModule("Mine")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int grating = b.Mat(M.Grating), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int hazard = b.Mat(M.Hazard), rock = b.Mat(M.Rock), light = b.Mat(M.Light);
            const float deck = 0.2f;

            b.Box(dark, new Vector3(0f, 0.07f, 0f), new Vector3(2.9f, 0.14f, 2.9f));
            b.Box(grating, new Vector3(0f, 0.17f, 0f), new Vector3(2.75f, 0.06f, 2.75f));
            // Krawężniki w pasy ostrzegawcze.
            b.Box(hazard, new Vector3(0f, deck + 0.04f, 1.4f), new Vector3(2.85f, 0.08f, 0.08f));
            b.Box(hazard, new Vector3(0f, deck + 0.04f, -1.4f), new Vector3(2.85f, 0.08f, 0.08f));
            b.Box(hazard, new Vector3(1.4f, deck + 0.04f, 0f), new Vector3(0.08f, 0.08f, 2.85f));
            b.Box(hazard, new Vector3(-1.4f, deck + 0.04f, 0f), new Vector3(0.08f, 0.08f, 2.85f));

            // Wieża wyciągowa nad szybem.
            var shaft = new Vector3(-0.3f, 0f, -0.3f);
            const float baseHalf = 0.62f, topHalf = 0.3f, top = 3.0f;
            var feet = new Vector3[4];
            var heads = new Vector3[4];
            int k = 0;
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                {
                    feet[k] = shaft + new Vector3(x * baseHalf, deck, z * baseHalf);
                    heads[k] = shaft + new Vector3(x * topHalf, top, z * topHalf);
                    b.Beam(steel, feet[k], heads[k], 0.09f);
                    k++;
                }

            int[,] sides = { { 0, 1 }, { 1, 3 }, { 3, 2 }, { 2, 0 } };
            for (int s = 0; s < 4; s++)
            {
                foreach (float t in new[] { 0.33f, 0.66f, 1f })
                {
                    Vector3 p0 = Vector3.Lerp(feet[sides[s, 0]], heads[sides[s, 0]], t);
                    Vector3 p1 = Vector3.Lerp(feet[sides[s, 1]], heads[sides[s, 1]], t);
                    Vector3 q1 = Vector3.Lerp(feet[sides[s, 1]], heads[sides[s, 1]], t - 0.33f);
                    b.Beam(steel, p0, p1, 0.05f);
                    b.Beam(steel, q1, p0, 0.04f);
                }
            }

            b.Box(metal, shaft + new Vector3(0f, top + 0.04f, 0f), new Vector3(0.8f, 0.08f, 0.8f));
            // Koło linowe (szpula) z piastą i liny w dół szybu.
            var wheelCenter = shaft + new Vector3(0f, top + 0.5f, 0f);
            b.Tube(dark, wheelCenter + Vector3.left * 0.05f, wheelCenter + Vector3.right * 0.05f, 0.45f, 0.45f, 12);
            b.Tube(hazard, wheelCenter + Vector3.left * 0.07f, wheelCenter + Vector3.right * 0.07f, 0.12f, 0.12f, 8);
            foreach (float x in new[] { -0.2f, 0.2f })
                b.Beam(steel, shaft + new Vector3(x, top + 0.08f, 0f), wheelCenter + new Vector3(x * 0.4f, 0f, 0f), 0.05f);
            b.Cylinder(dark, wheelCenter + new Vector3(0f, -0.1f, 0.42f), shaft + new Vector3(0f, deck + 0.3f, 0.12f), 0.015f, 4);
            b.Tube(dark, shaft + new Vector3(0f, deck, 0f), shaft + new Vector3(0f, deck + 0.18f, 0f), 0.4f, 0.4f, 8, false, true);
            b.Box(light, wheelCenter + Vector3.up * 0.55f, new Vector3(0.1f, 0.08f, 0.1f));

            // Kosz zasypowy na nogach, z rudą w środku.
            var hopper = new Vector3(0.8f, 0f, 0.8f);
            foreach (float x in new[] { -0.25f, 0.25f })
                foreach (float z in new[] { -0.25f, 0.25f })
                    b.Beam(steel, hopper + new Vector3(x, deck, z), hopper + new Vector3(x * 0.6f, 0.95f, z * 0.6f), 0.05f);
            b.Tube(metal, hopper + Vector3.up * 0.85f, hopper + Vector3.up * 1.55f, 0.18f, 0.55f, 4, true, false, 45f);
            b.Dome(rock, hopper + Vector3.up * 1.42f, 0.4f, 0.18f, 6, 2);

            // Przenośnik z szybu do kosza.
            b.Beam(dark, shaft + new Vector3(0.45f, 0.9f, 0.45f), hopper + new Vector3(-0.2f, 1.5f, -0.2f), 0.18f);
            b.Beam(grating, shaft + new Vector3(0.45f, 1.0f, 0.45f), hopper + new Vector3(-0.2f, 1.6f, -0.2f), 0.12f);

            // Hałda rudy.
            b.Dome(rock, new Vector3(0.85f, deck, -0.8f), 0.48f, 0.4f, 6, 2);
            b.Dome(rock, new Vector3(1.05f, deck, -0.35f), 0.28f, 0.22f, 5, 2);
            b.Dome(rock, new Vector3(0.45f, deck, -1.05f), 0.25f, 0.18f, 5, 2);

            // Detale: latarnie na pomoście (praca w nocy) i skrzynka sterowania wyciągiem.
            foreach (Vector3 p in new[] { new Vector3(1.3f, deck, -1.3f), new Vector3(-1.3f, deck, 1.3f) })
            {
                b.Cylinder(b.Mat(M.Steel), p, p + Vector3.up * 1.6f, 0.035f, 6);
                b.Box(b.Mat(M.Dark), p + new Vector3(0f, 1.62f, 0f), new Vector3(0.22f, 0.06f, 0.12f));
                b.Box(b.Mat(M.Light), p + new Vector3(0f, 1.585f, 0f), new Vector3(0.18f, 0.02f, 0.09f));
            }

            b.Box(b.Mat(M.Steel), new Vector3(1.2f, deck + 0.3f, 0.2f), new Vector3(0.05f, 0.6f, 0.05f));
            ModelDetails.ElectricalBox(b, new Vector3(1.2f, deck + 0.45f, 0.23f), 0f, 0.28f, 0.32f, deck);
            Save("Mine", b);
        }

        private static void LandingPad()
        {
            if (BlenderModels.TryModule("LandingPad")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int pad = b.Mat(M.PadSurface), hazard = b.Mat(M.Hazard), marking = b.Mat(M.PadMarking);
            int dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), light = b.Mat(M.Light);
            // 10×10 pól: płyta o promieniu 4,9 m.
            const float radius = 4.9f, height = 0.2f;

            // Ośmiokątna płyta ze spiekanego regolitu, boki w pasy ostrzegawcze.
            var outline = new Vector2[8];
            var topPoints = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / 8f;
                outline[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
                topPoints[i] = new Vector3(outline[i].x, height, outline[i].y);
            }

            b.Extrude(hazard, Vector3.zero, outline, height, false);
            b.Polygon(pad, Vector3.up, topPoints);

            // Oznakowanie: okrąg i litera H.
            const int segments = 24;
            const float inner = 2.6f, outer = 2.9f, y = height + 0.005f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.PI * 2f * i / segments, a1 = Mathf.PI * 2f * (i + 1) / segments;
                b.Quad(marking, Vector3.up,
                    new Vector3(Mathf.Cos(a0) * inner, y, Mathf.Sin(a0) * inner), new Vector3(Mathf.Cos(a0) * outer, y, Mathf.Sin(a0) * outer),
                    new Vector3(Mathf.Cos(a1) * outer, y, Mathf.Sin(a1) * outer), new Vector3(Mathf.Cos(a1) * inner, y, Mathf.Sin(a1) * inner));
            }

            b.Box(marking, new Vector3(-0.64f, y, 0f), new Vector3(0.32f, 0.004f, 2.0f));
            b.Box(marking, new Vector3(0.64f, y, 0f), new Vector3(0.32f, 0.004f, 2.0f));
            b.Box(marking, new Vector3(0f, y, 0f), new Vector3(1.0f, 0.004f, 0.32f));

            // Lampy brzegowe w narożnikach ośmiokąta.
            foreach (Vector2 p in outline)
            {
                Vector3 at = new Vector3(p.x, height, p.y) * 0.94f;
                at.y = height;
                b.Box(dark, at + Vector3.up * 0.03f, new Vector3(0.16f, 0.06f, 0.16f));
                b.Box(light, at + Vector3.up * 0.09f, new Vector3(0.1f, 0.06f, 0.1f));
            }

            // Maszt z lampą ostrzegawczą i rękawem wiatrowym w wolnym narożniku pola.
            // Światła krawędziowe dookoła płyty (świecą nocą razem z lampami bazy).
            for (int i = 0; i < 16; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / 16f;
                var p = new Vector3(Mathf.Cos(a) * (radius - 0.25f), height, Mathf.Sin(a) * (radius - 0.25f));
                b.Cylinder(b.Mat(M.Dark), p, p + Vector3.up * 0.05f, 0.07f, 8);
                b.Dome(b.Mat(M.Light), p + Vector3.up * 0.05f, 0.05f, 0.04f, 6, 1);
            }

            var mastBase = new Vector3(4.4f, 0f, 4.4f);
            b.Box(dark, mastBase + Vector3.up * 0.06f, new Vector3(0.3f, 0.12f, 0.3f));
            b.Cylinder(steel, mastBase + Vector3.up * 0.12f, mastBase + Vector3.up * 1.8f, 0.04f, 6);
            b.Box(light, mastBase + Vector3.up * 1.86f, new Vector3(0.12f, 0.12f, 0.12f));
            b.Tube(b.Mat(M.PadMarking), mastBase + new Vector3(0f, 1.6f, 0f), mastBase + new Vector3(-0.45f, 1.5f, -0.1f), 0.1f, 0.05f, 6, true, true);

            Save("LandingPad", b);
        }

        // =====================================================================
        // Łazik i złoże rudy
        // =====================================================================

        /// <summary>
        /// Łazik 6×6: podwozie, kabina z szybą od frontu (+Z), skrzynia ładunkowa z tyłu, reflektory, antena.
        /// Prefab: NavMeshAgent + model + dziecko „Cargo” (ruda na pace, widoczna w czasie kursu).
        /// </summary>
        private static void Rover()
        {
            // Łazik ma model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasRover)
            {
                BlenderModels.Rover();
                return;
            }

            var b = new ModelBuilder();
            int dark = b.Mat(M.Dark), panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), metal = b.Mat(M.Metal);
            int window = b.Mat(M.Window), light = b.Mat(M.Light), hazard = b.Mat(M.Hazard), solar = b.Mat(M.Solar);
            int accent = b.Mat(M.Load("M_AccentWorkshop"));

            // Podwozie i koła.
            b.Box(dark, new Vector3(0f, 0.36f, 0f), new Vector3(0.86f, 0.12f, 1.55f), true);
            foreach (float z in new[] { -0.55f, 0f, 0.55f })
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var c = new Vector3(side * 0.53f, 0.22f, z);
                    b.Tube(dark, c - Vector3.right * 0.08f, c + Vector3.right * 0.08f, 0.22f, 0.22f, 10);
                    b.Tube(steel, c + Vector3.right * side * 0.08f, c + Vector3.right * side * 0.1f, 0.1f, 0.1f, 6);
                    b.Beam(steel, new Vector3(side * 0.43f, 0.34f, z), c, 0.05f);
                }
            }

            // Kabina z szybą i paskiem warsztatu.
            b.ChamferBox(panels, new Vector3(0f, 0.65f, 0.45f), new Vector3(0.82f, 0.46f, 0.62f), 0.12f);
            b.Quad(window, new Vector3(0f, 0.4f, 1f),
                new Vector3(-0.34f, 0.62f, 0.77f), new Vector3(0.34f, 0.62f, 0.77f),
                new Vector3(0.3f, 0.86f, 0.7f), new Vector3(-0.3f, 0.86f, 0.7f));
            b.Box(accent, new Vector3(0f, 0.47f, 0.45f), new Vector3(0.84f, 0.05f, 0.64f));
            b.Box(hazard, new Vector3(0f, 0.36f, 0.8f), new Vector3(0.8f, 0.1f, 0.06f));
            foreach (float x in new[] { -0.28f, 0.28f })
                b.Box(light, new Vector3(x, 0.5f, 0.77f), new Vector3(0.1f, 0.06f, 0.03f));

            // Skrzynia ładunkowa z tyłu.
            b.Box(metal, new Vector3(0f, 0.44f, -0.35f), new Vector3(0.82f, 0.04f, 0.8f));
            b.Box(metal, new Vector3(-0.4f, 0.55f, -0.35f), new Vector3(0.04f, 0.22f, 0.8f));
            b.Box(metal, new Vector3(0.4f, 0.55f, -0.35f), new Vector3(0.04f, 0.22f, 0.8f));
            b.Box(metal, new Vector3(0f, 0.55f, -0.75f), new Vector3(0.82f, 0.22f, 0.04f));
            b.Box(dark, new Vector3(0f, 0.55f, 0.05f), new Vector3(0.82f, 0.22f, 0.04f));

            // Panel słoneczny i antena na dachu kabiny.
            b.Box(steel, new Vector3(0f, 0.9f, 0.4f), new Vector3(0.6f, 0.03f, 0.42f));
            b.Box(solar, new Vector3(0f, 0.92f, 0.4f), new Vector3(0.56f, 0.01f, 0.38f));

            // Detale: błotniki nad kołami, belka świateł na dachu kabiny, poręcze, antena z talerzem, skrzynka narzędziowa.
            foreach (float z in new[] { -0.55f, 0f, 0.55f })
                foreach (float side in new[] { -1f, 1f })
                {
                    b.Push(new Vector3(side * 0.53f, 0.465f, z), Quaternion.identity);
                    ModelDetails.Sharp(b, () => b.Box(dark, Vector3.zero, new Vector3(0.18f, 0.02f, 0.46f)));
                    b.Pop();
                }

            ModelDetails.Sharp(b, () =>
            {
                b.Box(dark, new Vector3(0f, 0.9f, 0.66f), new Vector3(0.62f, 0.05f, 0.06f));
                for (int i = 0; i < 4; i++) b.Box(light, new Vector3(-0.22f + i * 0.147f, 0.9f, 0.695f), new Vector3(0.09f, 0.035f, 0.01f));
                b.Box(metal, new Vector3(0.43f, 0.6f, 0.3f), new Vector3(0.06f, 0.16f, 0.3f));
            });
            foreach (float x in new[] { -0.42f, 0.42f })
                b.Cylinder(steel, new Vector3(x, 0.7f, 0.2f), new Vector3(x, 0.7f, 0.65f), 0.012f, 6);
            ModelDetails.Antenna(b, new Vector3(-0.3f, 0.9f, 0.25f), 0.38f, 160f);

            var cargo = new ModelBuilder();
            int rock = cargo.Mat(M.Rock), ore = cargo.Mat(M.Ore);
            cargo.Dome(rock, new Vector3(-0.12f, 0.46f, -0.4f), 0.28f, 0.2f, 6, 2);
            cargo.Dome(ore, new Vector3(0.16f, 0.46f, -0.3f), 0.2f, 0.18f, 5, 2);
            cargo.Dome(rock, new Vector3(0.05f, 0.46f, -0.6f), 0.16f, 0.12f, 5, 1);

            Mesh body = SaveMesh("Rover", b, "Assets/Models");
            Mesh cargoMesh = SaveMesh("RoverCargo", cargo, "Assets/Models");

            SaveVehicle("Assets/Prefabs/Rover.prefab", () =>
            {
                var root = new GameObject("Rover");
                var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
                agent.radius = 0.55f;
                agent.height = 1.2f;
                agent.speed = 5f;
                agent.stoppingDistance = 0.2f;
                agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                AddRendererChild(root, "Model", body, b);
                AddRendererChild(root, "Cargo", cargoMesh, cargo);
                return root;
            }, ("Model", body, b), ("Cargo", cargoMesh, cargo));
        }

        /// <summary>Złoże rudy 2×2: rumowisko skał z metalicznymi grudkami (dziecko „Model” – maleje z ilością rudy).</summary>
        private static void OreDeposit()
        {
            // Złoże ma model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasOreDeposit)
            {
                BlenderModels.OreDeposit();
                return;
            }

            var b = new ModelBuilder();
            int rock = b.Mat(M.Rock), ore = b.Mat(M.Ore);
            b.Dome(rock, new Vector3(-0.2f, 0f, -0.1f), 0.75f, 0.55f, 7, 2);
            b.Dome(rock, new Vector3(0.45f, 0f, 0.35f), 0.5f, 0.4f, 6, 2);
            b.Dome(rock, new Vector3(0.35f, 0f, -0.5f), 0.4f, 0.3f, 6, 2);
            b.Dome(ore, new Vector3(-0.1f, 0.3f, 0.15f), 0.3f, 0.35f, 5, 2);
            b.Dome(ore, new Vector3(0.5f, 0.2f, 0.2f), 0.22f, 0.25f, 5, 1);
            b.Dome(ore, new Vector3(-0.55f, 0f, 0.5f), 0.28f, 0.22f, 5, 1);
            b.Dome(rock, new Vector3(-0.6f, 0f, -0.6f), 0.25f, 0.18f, 5, 1);

            Mesh mesh = SaveMesh("OreDeposit", b, "Assets/Models");
            var root = new GameObject("OreDeposit");
            AddRendererChild(root, "Model", mesh, b);
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/OreDeposit.prefab");
            Object.DestroyImmediate(root);
        }

        private static Mesh SaveMesh(string name, ModelBuilder b, string folder)
        {
            string path = $"{folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            b.WriteTo(mesh);
            mesh.name = name;
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>
        /// Pojazd: jeśli prefab już jest – podmienia tylko siatki i materiały części (komponenty gry, pył spod kół
        /// i ustawienia zostają). Jeśli go nie ma – tworzy nowy funkcją create.
        /// </summary>
        private static void SaveVehicle(string prefabPath, System.Func<GameObject> create, params (string child, Mesh mesh, ModelBuilder b)[] parts)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                GameObject fresh = create();
                PrefabUtility.SaveAsPrefabAsset(fresh, prefabPath);
                Object.DestroyImmediate(fresh);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            foreach ((string child, Mesh mesh, ModelBuilder b) in parts)
            {
                Transform t = root.transform.Find(child);
                if (t == null)
                {
                    AddRendererChild(root, child, mesh, b);
                    continue;
                }

                t.GetComponent<MeshFilter>().sharedMesh = mesh;
                var materials = new Material[b.Materials.Count];
                for (int i = 0; i < materials.Length; i++) materials[i] = b.Materials[i];
                t.GetComponent<MeshRenderer>().sharedMaterials = materials;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void AddRendererChild(GameObject root, string name, Mesh mesh, ModelBuilder b)
        {
            var child = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(root.transform, false);
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[b.Materials.Count];
            for (int i = 0; i < materials.Length; i++) materials[i] = b.Materials[i];
            child.GetComponent<MeshRenderer>().sharedMaterials = materials;
        }

        // =====================================================================
        // Zapis
        // =====================================================================

        /// <summary>Zapisuje siatkę (ten sam plik, jeśli już jest) i ustawia ją z materiałami w prefabie (dziecko „Model”).</summary>
        private static void Save(string name, ModelBuilder b)
        {
            string meshPath = $"{MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            b.WriteTo(mesh);
            mesh.name = name;
            EditorUtility.SetDirty(mesh);

            string prefabPath = $"{PrefabFolder}/{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                // Nowy budynek – pusty prefab z korzeniem o nazwie modułu.
                var fresh = new GameObject(name);
                PrefabUtility.SaveAsPrefabAsset(fresh, prefabPath);
                Object.DestroyImmediate(fresh);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            // Usuwamy stare części (np. kopalnia z prymitywów) – zostaje jedno dziecko „Model”.
            Transform model = root.transform.Find("Model");
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                if (child != model) Object.DestroyImmediate(child.gameObject);
            }

            if (model == null)
            {
                model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                model.SetParent(root.transform, false);
            }

            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[b.Materials.Count];
            for (int i = 0; i < materials.Length; i++) materials[i] = b.Materials[i];
            model.GetComponent<MeshRenderer>().sharedMaterials = materials;

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"Model {name}: {mesh.vertexCount} wierzchołków, {materials.Length} materiałów.");
        }
    }
}
