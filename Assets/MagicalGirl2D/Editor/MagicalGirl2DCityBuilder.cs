#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MagicalGirl2D.Editor
{
    /// <summary>
    /// Builds a full 2.5D (HD-2D) playable Magical Girl City Street Demo Scene using
    /// KayKit City Builder Bits (CC0) 3D models + crisp 2D street/rooftop BoxCollider2D layers +
    /// smooth 2.5D follow camera + interactive Magic Wire practice dummies + Stage 3 streetlight anchors!
    /// </summary>
    public static class MagicalGirl2DCityBuilder
    {
        private const string RootDir = "Assets/MagicalGirl2D";
        private const string CityModelsDir = RootDir + "/CityKit/Models";
        private const string CityTexPath = RootDir + "/CityKit/Textures/citybits_texture.png";
        private const string CityMatPath = RootDir + "/CityKit/Materials/KayKitCity_URP.mat";
        private const string LampGlowMatPath = RootDir + "/CityKit/Materials/StreetLampGlow_URP.mat";
        private const string LedgeMatPath = RootDir + "/CityKit/Materials/RooftopLedge_URP.mat";
        private const string PlayerPrefabPath = RootDir + "/Prefabs/MagicalGirl2D_Player.prefab";
        private const string DummySpritePath = RootDir + "/Materials/PixelDummyTarget.png";
        private const string CityScenePath = RootDir + "/Scenes/MagicalGirl2D_CityDemo.unity";

        // Uniform world scale matching 192px (1.0-unit tall) Magical Girl!
        // road tile = 5.2u wide, 0.26u thick; streetlight = 2.5u tall; buildings = 4.3~7.9u tall!
        private const float CityScale = 2.6f;
        private const float TileWidth = 2.0f * CityScale;      // 5.20 units
        private const float RoadThickness = 0.10f * CityScale; // 0.26 units (top surface sits at Y = 0.00!)

        [MenuItem("Tools/MagicalGirl2D/Build 2.5D City Demo Scene (KayKit CC0)")]
        public static void BuildCityScene()
        {
            Debug.Log("[MagicalGirl2D] Building 2.5D KayKit City Demo Scene...");

            EnsureMaterialDir();
            var cityMat = CreateOrUpdateCityMaterial();
            var lampMat = CreateLampGlowMaterial();
            var ledgeMat = CreateLedgeMaterial();

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[MagicalGirl2D] Player prefab missing at {PlayerPrefabPath}. Run 'Build All' first!");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting & Skybox
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;

            // 2. Main 2.5D Perspective Follow Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();
            var camCtrl = camGo.AddComponent<MagicalGirl2DCamera>();
            camCtrl.directionalLight = sun;
            camCtrl.skyNight  = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyNight.mat");
            camCtrl.skySunset = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkySunset.mat");
            camCtrl.skyDay    = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyDay.mat");
            camCtrl.ApplyProjectionMode();
            camCtrl.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.MagicalNight);

            // Root folders in Hierarchy
            var envRoot = new GameObject("--- 3D CITY ENVIRONMENT ---");
            var streetRoot = new GameObject("01_PlayableStreet"); streetRoot.transform.SetParent(envRoot.transform);
            var midBuildingsRoot = new GameObject("02_MidgroundBuildings"); midBuildingsRoot.transform.SetParent(envRoot.transform);
            var propsRoot = new GameObject("03_StreetProps_And_Lamps"); propsRoot.transform.SetParent(envRoot.transform);
            var skylineRoot = new GameObject("04_FarSkyline"); skylineRoot.transform.SetParent(envRoot.transform);
            var collidersRoot = new GameObject("--- 2D PLAYABLE COLLIDERS ---");
            var targetsRoot = new GameObject("--- WIRE DUMMY TARGETS ---");

            GameObject SpawnCityMesh(string modelName, Transform parent, Vector3 pos, float rotY, float scaleMul = 1f)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{CityModelsDir}/{modelName}.obj");
                if (asset == null)
                {
                    Debug.LogWarning($"[MagicalGirl2D] City model not found: {modelName}.obj");
                    return null;
                }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                inst.name = modelName;
                inst.transform.SetParent(parent, false);
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                inst.transform.localScale = Vector3.one * (CityScale * scaleMul);
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
                {
                    var mats = new Material[mr.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = cityMat;
                    mr.sharedMaterials = mats;
                }
                return inst;
            }

            // ------------------------------------------------------------------
            // LAYER 1: Playable City Street & Sidewalk Strips (X = -26 .. +26, Y top = 0.00!)
            // ------------------------------------------------------------------
            int halfTiles = 5; // 11 tiles * 5.2 = 57.2 units wide!
            for (int i = -halfTiles; i <= halfTiles; i++)
            {
                float x = i * TileWidth;
                // Center playable road/sidewalk tile (top surface at EXACT Y = 0.00)
                // Tile i=1 (x=5.2) / i=0 (x=0) transitions cleanly into our open 3D Side Alley at X = +3.2!
                string roadType = (i == 0 || i == -3 || i == 3) ? "road_straight_crossing" : "road_straight";
                SpawnCityMesh(roadType, streetRoot.transform, new Vector3(x, -RoadThickness, 0.4f), 90f);

                // Sidewalk base behind road where buildings stand (leave X around +3.2 open for Alley Road!)
                if (i != 1)
                {
                    SpawnCityMesh("base", streetRoot.transform, new Vector3(x, -RoadThickness, 5.2f), 0f);
                }
                // Foreground curb apron so perspective bottom never reveals void
                SpawnCityMesh("base", streetRoot.transform, new Vector3(x, -RoadThickness, -4.4f), 0f);
            }

            // ------------------------------------------------------------------
            // LAYER 1B: 3D SIDE ALLEY CORRIDOR (X = 3.2, Z = 0 -> +15) WITH CAMERA ORBIT ZONE!
            // ------------------------------------------------------------------
            var alleyRoot = new GameObject("01B_3DSideAlley_DepthZone");
            alleyRoot.transform.SetParent(envRoot.transform);
            // Continuous alley road tiles extending deep into +Z!
            SpawnCityMesh("road_straight_crossing", alleyRoot.transform, new Vector3(3.2f, -RoadThickness,  5.2f), 0f);
            SpawnCityMesh("road_straight",          alleyRoot.transform, new Vector3(3.2f, -RoadThickness, 10.4f), 0f);
            SpawnCityMesh("road_straight",          alleyRoot.transform, new Vector3(3.2f, -RoadThickness, 15.6f), 0f);
            // Side bases flanking the alley road
            SpawnCityMesh("base", alleyRoot.transform, new Vector3(-2.0f, -RoadThickness, 10.4f), 0f);
            SpawnCityMesh("base", alleyRoot.transform, new Vector3( 8.4f, -RoadThickness, 10.4f), 0f);
            SpawnCityMesh("base", alleyRoot.transform, new Vector3( 3.2f, -RoadThickness, 20.8f), 0f);

            // Cozy rotated storefronts lining BOTH sides of the 3D Side Alley!
            SpawnCityMesh("building_B", alleyRoot.transform, new Vector3(-1.8f, 0f, 10.2f),  90f);
            SpawnCityMesh("building_E", alleyRoot.transform, new Vector3( 8.2f, 0f, 10.2f), -90f);
            SpawnCityMesh("building_F", alleyRoot.transform, new Vector3( 3.2f, 0f, 17.5f), 180f); // Alley dead-end landmark!
            SpawnCityMesh("bench",      alleyRoot.transform, new Vector3( 1.2f, 0f,  6.8f),  90f);
            SpawnCityMesh("dumpster",   alleyRoot.transform, new Vector3( 5.2f, 0f,  8.6f), -90f);
            SpawnCityMesh("box_A",      alleyRoot.transform, new Vector3( 1.3f, 0f,  9.4f),  15f);
            SpawnCityMesh("bush",       alleyRoot.transform, new Vector3( 5.1f, 0f,  5.6f),   0f);

            // Glowing ground guide marker at alley entrance so the player spots the Depth Turn Zone immediately!
            var guideMarker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            guideMarker.name = "AlleyEntrance_GlowGuide";
            UnityEngine.Object.DestroyImmediate(guideMarker.GetComponent<Collider>());
            guideMarker.transform.SetParent(alleyRoot.transform, false);
            guideMarker.transform.position = new Vector3(3.2f, 0.015f, 1.35f);
            guideMarker.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            guideMarker.transform.localScale = new Vector3(1.1f, 1.4f, 1f);
            var guideMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            guideMat.SetColor("_BaseColor", new Color(0.55f, 0.90f, 1.0f, 0.65f));
            guideMarker.GetComponent<MeshRenderer>().sharedMaterial = guideMat;

            // AlleyDepthZone component triggering Z-axis W/S walking + smooth 3D Camera Orbit!
            var zoneGo = new GameObject("AlleyDepthZone_CenterStreet");
            zoneGo.transform.SetParent(collidersRoot.transform, false);
            var alleyZone = zoneGo.AddComponent<AlleyDepthZone>();
            alleyZone.minX = 1.6f;
            alleyZone.maxX = 4.8f;
            alleyZone.minZ = 0.0f;
            alleyZone.maxZ = 12.8f;
            alleyZone.alleyCameraYawDeg = -9f;
            alleyZone.alleyCameraPitchDeg = 14.5f;
            alleyZone.alleyCameraDistance = 7.0f;
            alleyZone.alleyCameraFov = 36f;

            // Continuous 2D Ground Collider (top edge EXACTLY Y = 0.00!)
            Create2DCollider(collidersRoot.transform, "StreetGround_Collider2D", new Vector2(0f, -0.5f), new Vector2(62f, 1.0f));
            // Left/Right invisible 2D world bounds
            Create2DCollider(collidersRoot.transform, "LeftBoundary_2D",  new Vector2(-26.5f, 6f), new Vector2(1f, 16f));
            Create2DCollider(collidersRoot.transform, "RightBoundary_2D", new Vector2( 26.5f, 6f), new Vector2(1f, 16f));

            // ------------------------------------------------------------------
            // LAYER 2: Mid-Ground Stylized Buildings (Z = +4.6, Open gap at X = 3.2 for Side Alley!)
            // ------------------------------------------------------------------
            (string model, float x, float rotY, float ledgeY, float ledgeW, float rooftopAnchorY)[] buildingRow =
            {
                ("building_G", -24.0f, 180f, 4.30f, 4.4f, 5.8f),
                ("building_A", -18.2f, 180f, 4.25f, 4.5f, 4.6f),
                ("building_E", -12.2f, 180f, 3.10f, 3.8f, 5.6f),
                ("building_B",  -6.4f, 180f, 4.25f, 4.5f, 4.6f),
                ("building_A",  -1.0f, 180f, 4.25f, 4.2f, 4.6f), // Left corner of Side Alley!
                // --- OPEN 3D SIDE ALLEY AT X = +3.2 (Z = 0 -> +15) ---
                ("building_C",   7.8f, 180f, 3.15f, 3.8f, 5.8f), // Right corner of Side Alley!
                ("building_F",  13.4f, 180f, 3.30f, 3.8f, 5.6f),
                ("building_H",  19.0f, 180f, 5.20f, 4.2f, 6.4f),
                ("building_D",  24.6f, 180f, 4.25f, 4.4f, 5.8f),
            };

            var anchorsRoot = new GameObject("--- WIRE SWING ANCHORS ---");

            void CreateWireAnchor(string aname, Vector3 pos, Transform parent)
            {
                var a = new GameObject(aname);
                a.transform.SetParent(parent, false);
                a.transform.position = pos;
                a.AddComponent<WireAnchorPoint>();
            }

            foreach (var b in buildingRow)
            {
                SpawnCityMesh(b.model, midBuildingsRoot.transform, new Vector3(b.x, 0f, 4.6f), b.rotY);

                // Add rooftop watertower on select flat-roof buildings!
                if (b.model == "building_A" || b.model == "building_B")
                {
                    SpawnCityMesh("watertower", midBuildingsRoot.transform, new Vector3(b.x + 1.0f, 4.28f, 4.4f), 15f, 0.85f);
                }

                // Playable 2.5D balcony/fire-escape walkway at Z=0 aligned visually with the building facade!
                CreatePlayableLedge(collidersRoot.transform, $"Balcony_{b.model}_{b.x:F0}",
                    new Vector2(b.x, b.ledgeY), b.ledgeW, ledgeMat);

                // High rooftop Spider-Man swing anchor!
                CreateWireAnchor($"Anchor_Roof_{b.x:F0}", new Vector3(b.x, b.rooftopAnchorY, 0f), anchorsRoot.transform);
            }

            // Extra low-altitude stepping balconies for easy non-flying parkour jumps!
            CreatePlayableLedge(collidersRoot.transform, "Awning_LeftNear",  new Vector2(-4.2f, 1.55f), 2.8f, ledgeMat);
            CreatePlayableLedge(collidersRoot.transform, "Awning_RightMid",  new Vector2( 8.2f, 2.25f), 3.0f, ledgeMat);
            CreatePlayableLedge(collidersRoot.transform, "Awning_LeftMid",   new Vector2(-9.6f, 2.15f), 3.0f, ledgeMat);

            // ------------------------------------------------------------------
            // LAYER 3: Streetlights (with Glow + Active WireAnchorPoint!), Alley Lamps & Props!
            // ------------------------------------------------------------------
            void SpawnGlowingLamp(Vector3 pos, float rotY, Vector3 anchorWorldPos, Transform parent, string tag)
            {
                var lamp = SpawnCityMesh("streetlight", parent, pos, rotY);
                if (lamp == null) return;
                lamp.name = $"Streetlight_{tag}";

                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = "LampBulb";
                UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());
                bulb.transform.SetParent(lamp.transform, false);
                bulb.transform.localPosition = new Vector3(0.205f, 0.875f, 0f);
                bulb.transform.localScale = new Vector3(0.055f, 0.032f, 0.045f);
                bulb.GetComponent<MeshRenderer>().sharedMaterial = lampMat;

                var ptGo = new GameObject("LampLight");
                ptGo.transform.SetParent(lamp.transform, false);
                ptGo.transform.localPosition = new Vector3(0.205f, 0.80f, -0.35f);
                var pl = ptGo.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = new Color(1.0f, 0.84f, 0.56f);
                pl.range = 7.8f;
                pl.intensity = 4.4f;

                CreateWireAnchor($"Anchor_Lamp_{tag}", anchorWorldPos, anchorsRoot.transform);
            }

            // Main street lamps every ~6.5 units (skip X right in the middle of alley opening!)
            float[] streetLampXs = { -21f, -14.5f, -8.0f, -2.2f, 5.6f, 12.2f, 19.0f };
            for (int i = 0; i < streetLampXs.Length; i++)
            {
                float sx = streetLampXs[i];
                SpawnGlowingLamp(new Vector3(sx, 0f, 1.45f), 0f, new Vector3(sx, 2.55f, 0f), propsRoot.transform, $"St_{i}");
            }

            // Glowing Alley Streetlights lining the 3D Side Alley!
            SpawnGlowingLamp(new Vector3(1.1f, 0f,  5.6f),  90f, new Vector3(3.2f, 2.55f,  5.6f), alleyRoot.transform, "Alley_L1");
            SpawnGlowingLamp(new Vector3(5.3f, 0f, 10.6f), -90f, new Vector3(3.2f, 2.55f, 10.6f), alleyRoot.transform, "Alley_R2");

            // Traffic lights at crosswalks
            SpawnCityMesh("trafficlight_A", propsRoot.transform, new Vector3( 1.25f, 0f, 1.65f), 180f);
            SpawnCityMesh("trafficlight_B", propsRoot.transform, new Vector3(-14.2f, 0f, 1.65f), 0f);
            SpawnCityMesh("trafficlight_A", propsRoot.transform, new Vector3( 14.2f, 0f, 1.65f), 180f);

            // Parked Cars, Dumpsters, Benches, Hydrants & Crates (kept clear of Side Alley entrance X = 1.6..4.8!)
            SpawnCityMesh("car_taxi",    propsRoot.transform, new Vector3(-11.2f, 0.08f, 1.95f), 90f);
            SpawnCityMesh("car_sedan",   propsRoot.transform, new Vector3( 10.2f, 0.08f, 1.95f), -90f);
            SpawnCityMesh("car_police",  propsRoot.transform, new Vector3( 18.4f, 0.08f, 1.95f), 90f);
            SpawnCityMesh("dumpster",    propsRoot.transform, new Vector3( -5.2f, 0.00f, 1.75f), 0f);
            SpawnCityMesh("bench",       propsRoot.transform, new Vector3( -2.4f, 0.00f, 1.60f), 0f);
            SpawnCityMesh("bench",       propsRoot.transform, new Vector3(  6.8f, 0.00f, 1.60f), 0f);
            SpawnCityMesh("firehydrant", propsRoot.transform, new Vector3(  5.2f, 0.00f, 1.50f), 0f);
            SpawnCityMesh("firehydrant", propsRoot.transform, new Vector3( -8.5f, 0.00f, 1.50f), 0f);
            SpawnCityMesh("box_A",       propsRoot.transform, new Vector3( -4.3f, 0.00f, 1.65f), 12f);
            SpawnCityMesh("box_B",       propsRoot.transform, new Vector3(  8.4f, 0.00f, 1.65f), -18f);
            SpawnCityMesh("bush",        propsRoot.transform, new Vector3( -1.3f, 0.00f, 1.85f), 0f);
            SpawnCityMesh("bush",        propsRoot.transform, new Vector3(  5.9f, 0.00f, 1.85f), 45f);
            SpawnCityMesh("bush",        propsRoot.transform, new Vector3(-16.2f, 0.00f, 1.85f), 20f);
            SpawnCityMesh("bush",        propsRoot.transform, new Vector3( 13.0f, 0.00f, 1.85f), 70f);

            // ------------------------------------------------------------------
            // LAYER 4: Deep Parallax Skyline (Z = +16 .. +22, spaced so Night/Sunset Sky shines through!)
            // ------------------------------------------------------------------
            string[] skyModels = { "building_H", "building_C", "building_G", "building_D", "building_F", "building_H", "building_G" };
            for (int i = 0; i < skyModels.Length; i++)
            {
                float sx = -27f + i * 9.2f;
                float sz = (i % 2 == 0) ? 16.5f : 21.0f;
                float mul = (i % 3 == 0) ? 1.75f : 1.45f;
                SpawnCityMesh(skyModels[i], skylineRoot.transform, new Vector3(sx, -0.4f, sz), 180f, mul);
            }

            // ------------------------------------------------------------------
            // LAYER 5: MagicalGirl2D_Player + 3 Interactive Magic Wire Dummies!
            // ------------------------------------------------------------------
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = new Vector3(0f, 0.02f, 0f);
            camCtrl.target = player.transform;

            var dummySprite = AssetDatabase.LoadAssetAtPath<Sprite>(DummySpritePath);
            if (dummySprite != null)
            {
                void SpawnDummy(string dname, Vector3 pos)
                {
                    var d = new GameObject(dname);
                    d.transform.SetParent(targetsRoot.transform, false);
                    d.transform.position = pos;
                    var dsr = d.AddComponent<SpriteRenderer>();
                    dsr.sprite = dummySprite;
                    dsr.sortingOrder = 8;
                    d.AddComponent<WireDummyTarget>();
                }
                SpawnDummy("CityDummy_StreetRight",  new Vector3( 6.4f, 0.0f,  0.0f));
                SpawnDummy("CityDummy_StreetLeft",   new Vector3(-3.2f, 0.0f,  0.0f));
                SpawnDummy("CityDummy_BalconyHigh",  new Vector3( 8.2f, 2.25f, 0.0f));
                SpawnDummy("CityDummy_AlleyDeep",    new Vector3( 3.2f, 0.0f,  9.2f));
            }

            EditorSceneManager.SaveScene(scene, CityScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MagicalGirl2D] 2.5D City Demo Scene built! -> {CityScenePath}");
        }

        private static void EnsureMaterialDir()
        {
            string dir = RootDir + "/CityKit/Materials";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }

        private static Material CreateOrUpdateCityMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(CityMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, CityMatPath);
            }
            else
            {
                mat.shader = shader;
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CityTexPath);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.16f); // Soft stylized matte finish matching pixel art!
            mat.SetFloat("_Metallic", 0.0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateLampGlowMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(LampGlowMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, LampGlowMatPath);
            }
            else mat.shader = shader;
            mat.SetColor("_BaseColor", new Color(1.0f, 0.92f, 0.68f, 1f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateLedgeMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(LedgeMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, LedgeMatPath);
            }
            else mat.shader = shader;
            mat.SetColor("_BaseColor", new Color(0.28f, 0.26f, 0.38f, 1f));
            mat.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Create2DCollider(Transform parent, string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreatePlayableLedge(Transform parent, string name, Vector2 topCenter, float width, Material mat)
        {
            const float thickness = 0.18f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(topCenter.x, topCenter.y - thickness * 0.5f, 0f);

            // Clean 2D collider (top surface sits at EXACT topCenter.y!)
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, thickness);

            // Sleek thin 3D balcony/walkway slab bridging from Z=0 back toward the building facade
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "WalkwayMesh";
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0f, 0.85f);
            visual.transform.localScale = new Vector3(width, thickness, 2.2f);
            visual.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
#endif
