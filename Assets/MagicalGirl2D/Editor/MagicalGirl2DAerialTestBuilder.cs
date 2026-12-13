#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MagicalGirl2D.Editor
{
    /// <summary>
    /// Builds the HD-2D Modern Tokyo/Seoul Night City Aerial Wire Combat Scene:
    /// Assets/MagicalGirl2D/Scenes/MagicalGirl2D_AerialCombatTest.unity
    /// Features:
    /// - High-detail Tokyo/Seoul night commercial/apartment/office buildings with lit amber/blue windows,
    ///   balconies, fire-escape stairs, AC units, vertical neon signs, utility poles + sagging power lines,
    ///   glowing street vending machines, wet asphalt reflections, distant skyline & giant full moon!
    /// - URP Post-Processing (Bloom + ACES Tonemapping + Vignette) + warm streetlamp Point Lights
    /// - 20 building swing anchors + 8 animated 192px Nightmare Phantoms (Light Wisps & Heavy Masks)
    /// </summary>
    public static class MagicalGirl2DAerialTestBuilder
    {
        private const string RootDir = "Assets/MagicalGirl2D";
        private const string TokyoRoot = RootDir + "/TokyoNightKit";
        private const string TokyoModelsDir = TokyoRoot + "/Models";
        private const string TokyoTexDir = TokyoRoot + "/Textures";
        private const string TokyoMatDir = TokyoRoot + "/Materials";
        private const string PlayerPrefabPath = RootDir + "/Prefabs/MagicalGirl2D_Player.prefab";
        private const string AerialScenePath = RootDir + "/Scenes/MagicalGirl2D_AerialCombatTest.unity";

        [MenuItem("Tools/MagicalGirl2D/Build Aerial Wire Combat Test Scene")]
        public static void BuildAerialCombatScene()
        {
            Debug.Log("[MagicalGirl2D] Building HD-2D Tokyo/Seoul Night City Aerial Wire Combat Scene...");
            AssetDatabase.Refresh();

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError("[MagicalGirl2D] Player prefab missing! Run 'Build All' first.");
                return;
            }

            // 1. Build / Load HD-2D Pixel-Lit Tokyo Night Material Library + Lit Sprite Material for Characters!
            var matLib = BuildTokyoNightMaterialLibrary();
            Material litSpriteMat = BuildLitPixelSpriteMaterial();

            // 2. Import & slice Blender-rendered 192px Nightmare Phantom animated sprite strips (PPU=192 1:1 with player!)
            string enemyDir = RootDir + "/Sprites/Enemies";
            Sprite[] wispIdle = ImportAndSliceEnemyStrip($"{enemyDir}/enemy_wisp_idle.png", "wisp_idle", 6, 192);
            Sprite[] wispTele = ImportAndSliceEnemyStrip($"{enemyDir}/enemy_wisp_telegraph.png", "wisp_tele", 4, 192);
            Sprite[] wispHurt = ImportAndSliceEnemyStrip($"{enemyDir}/enemy_wisp_hurt.png", "wisp_hurt", 2, 192);
            Sprite[] maskIdle = ImportAndSliceEnemyStrip($"{enemyDir}/enemy_mask_idle.png", "mask_idle", 6, 320);
            Sprite[] maskTele = ImportAndSliceEnemyStrip($"{enemyDir}/enemy_mask_telegraph.png", "mask_tele", 4, 320);
            Sprite[] maskHurt = ImportAndSliceEnemyStrip($"{enemyDir}/enemy_mask_hurt.png", "mask_hurt", 2, 320);

            Sprite lightDroneSprite = (wispIdle != null && wispIdle.Length > 0) ? wispIdle[0] : null;
            Sprite heavyCoreSprite = (maskIdle != null && maskIdle.Length > 0) ? maskIdle[0] : null;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 3. Moonlight Directional Light & Night Atmosphere Volume
            var sunGo = new GameObject("Moonlight Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.45f;

            var atmosGo = new GameObject("--- URP HD-2D NIGHT ATMOSPHERE ---");
            atmosGo.AddComponent<NightCityAtmosphere>();

            // 4. Wide Cinematic Aerial 2.5D Follow Camera (with URP Post-Processing Enabled!)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 180f;
            var uac = camGo.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            var camCtrl = camGo.AddComponent<MagicalGirl2DCamera>();
            camCtrl.directionalLight = sun;
            camCtrl.skyNight  = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyNight.mat");
            camCtrl.skySunset = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkySunset.mat");
            camCtrl.skyDay    = AssetDatabase.LoadAssetAtPath<Material>("Assets/Skyboxes/SkyDay.mat");
            camCtrl.ConfigureFraming(dist: 14.2f, hOffset: 1.45f, minCamX: -27f, maxCamX: 27f, minCamY: 2.8f, maxCamY: 11.5f);
            camCtrl.ApplyProjectionMode();
            camCtrl.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.MagicalNight);

            var envRoot = new GameObject("--- HD-2D TOKYO/SEOUL NIGHT CITY ---");
            var lightsRoot = new GameObject("--- STREET & NEON POINT LIGHTS ---");
            var collidersRoot = new GameObject("--- 2D LAUNCH ROOFTOPS & FLOOR ---");
            var anchorsRoot = new GameObject("--- BUILDING SWING ANCHORS (20) ---");
            var dummiesRoot = new GameObject("--- NIGHTMARE PHANTOM ENEMIES (8) ---");

            GameObject SpawnTokyoModel(string fbxName, Transform parent, Vector3 pos, float rotY, Vector3 scale)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{TokyoModelsDir}/{fbxName}.fbx");
                if (asset == null)
                {
                    Debug.LogWarning($"[MagicalGirl2D] Missing TokyoNightKit model: {fbxName}.fbx");
                    return null;
                }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                inst.name = fbxName;
                inst.transform.SetParent(parent, false);
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                inst.transform.localScale = scale;
                AssignMaterialsBySlotName(inst, matLib);
                return inst;
            }

            // 5. Rain-Damp Reflective Asphalt Street & Sidewalks (X = -44 .. +44)
            var roadGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roadGo.name = "RainDampAsphaltRoad";
            UnityEngine.Object.DestroyImmediate(roadGo.GetComponent<Collider>());
            roadGo.transform.SetParent(envRoot.transform, false);
            roadGo.transform.position = new Vector3(0f, -0.25f, 0.2f);
            roadGo.transform.localScale = new Vector3(92f, 0.5f, 7.6f);
            roadGo.GetComponent<MeshRenderer>().sharedMaterial = matLib["Mat_AsphaltWet"];

            var sidewalkBack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sidewalkBack.name = "BackSidewalk";
            UnityEngine.Object.DestroyImmediate(sidewalkBack.GetComponent<Collider>());
            sidewalkBack.transform.SetParent(envRoot.transform, false);
            sidewalkBack.transform.position = new Vector3(0f, -0.18f, 6.2f);
            sidewalkBack.transform.localScale = new Vector3(92f, 0.5f, 5.2f);
            sidewalkBack.GetComponent<MeshRenderer>().sharedMaterial = matLib["Mat_ConcreteDark"];

            // 6. Mid-Ground Tokyo/Seoul Architectural Canyon Row (Z = +6.4 .. +7.6, rotY = 180° facing camera!)
            // Varied building heights & alley sky-gaps reveal distant glowing skyline towers & the Giant Full Moon!
            var buildingLayout = new (string fbx, float x, float z, float scaleY)[]
            {
                ("TokyoBldg_OfficeC",     -34.5f, 7.2f, 0.92f),
                ("TokyoBldg_ApartmentB",  -27.5f, 6.6f, 0.86f),
                ("TokyoBldg_NarrowShopD", -21.8f, 6.2f, 0.90f),
                ("TokyoBldg_CommercialA", -16.0f, 6.5f, 0.88f),
                ("TokyoBldg_OfficeC",      -9.2f, 7.4f, 0.84f),
                ("TokyoBldg_NarrowShopD",  -3.2f, 6.2f, 0.82f),
                ("TokyoBldg_ApartmentB",    2.6f, 6.6f, 0.86f),
                ("TokyoBldg_CommercialA",   9.2f, 6.4f, 0.92f),
                ("TokyoBldg_OfficeC",      15.8f, 7.2f, 0.88f),
                ("TokyoBldg_NarrowShopD",  21.4f, 6.2f, 0.86f),
                ("TokyoBldg_ApartmentB",   26.8f, 6.6f, 0.90f),
                ("TokyoBldg_CommercialA",  33.2f, 6.4f, 0.92f),
            };
            foreach (var b in buildingLayout)
            {
                SpawnTokyoModel(b.fbx, envRoot.transform, new Vector3(b.x, 0f, b.z), 180f, new Vector3(1f, b.scaleY, 1f));
            }

            // 7. Street-Level Urban Detail: Utility Poles + Sagging Power Lines + Vending Machines + Warm Streetlamps!
            float[] poleXs = { -28f, -16f, -4f, 8f, 20f, 32f };
            var polePositions = new List<Vector3>();
            for (int i = 0; i < poleXs.Length; i++)
            {
                Vector3 p = new Vector3(poleXs[i], 0f, 3.45f);
                SpawnTokyoModel("TokyoProp_UtilityPole", envRoot.transform, p, 0f, Vector3.one);
                polePositions.Add(p);

                // Warm sodium-amber streetlamp Point Light casting golden reflections onto the wet road!
                AddPointLight(lightsRoot.transform, $"StreetLampLight_{i}", new Vector3(p.x + 1.0f, 4.55f, 2.8f),
                    new Color(1.0f, 0.72f, 0.36f), intensity: 11.0f, range: 10.5f);
            }
            // String crisp sagging black overhead Tokyo power lines between poles!
            Material cableMat = matLib["Mat_MetalDark"];
            for (int i = 0; i < polePositions.Count - 1; i++)
            {
                CreateCatenaryCable(envRoot.transform, $"PowerLine_Upper_{i}",
                    polePositions[i] + new Vector3(0.65f, 6.65f, 0f),
                    polePositions[i + 1] + new Vector3(-0.65f, 6.65f, 0f), 0.42f, cableMat);
                CreateCatenaryCable(envRoot.transform, $"PowerLine_Lower_{i}",
                    polePositions[i] + new Vector3(-0.55f, 6.10f, 0f),
                    polePositions[i + 1] + new Vector3(0.55f, 6.10f, 0f), 0.36f, cableMat);
            }

            // Glowing Japanese Street Vending Machines along the sidewalk (rotY = 180° facing street!)
            float[] vendXs = { -21.2f, -6.4f, 4.2f, 16.4f };
            for (int i = 0; i < vendXs.Length; i++)
            {
                Vector3 vp = new Vector3(vendXs[i], 0f, 3.65f);
                SpawnTokyoModel("TokyoProp_VendingMachine", envRoot.transform, vp, 180f, Vector3.one);
                AddPointLight(lightsRoot.transform, $"VendingGlow_{i}", vp + new Vector3(0f, 1.05f, -0.75f),
                    new Color(0.76f, 0.90f, 1.0f), intensity: 4.5f, range: 5.5f);
            }

            // Subtle colored Neon Bounce Point Lights on upper building facades for rich HD-2D night color!
            var neonLights = new (Vector3 pos, Color col)[]
            {
                (new Vector3(-19.5f, 5.4f, 2.8f), new Color(1.0f, 0.68f, 0.25f)),
                (new Vector3( -5.8f, 5.2f, 2.8f), new Color(1.0f, 0.34f, 0.48f)),
                (new Vector3(  3.2f, 6.8f, 2.8f), new Color(0.32f, 0.94f, 0.80f)),
                (new Vector3( 16.8f, 5.8f, 2.8f), new Color(1.0f, 0.68f, 0.25f)),
            };
            for (int i = 0; i < neonLights.Length; i++)
            {
                AddPointLight(lightsRoot.transform, $"NeonBounce_{i}", neonLights[i].pos, neonLights[i].col, intensity: 8.0f, range: 9.0f);
            }

            // 8. Far Atmospheric Night Skyline Towers (Z = +22 .. +30, rotY = 180° facing camera!)
            float[] farXs = { -38f, -26f, -14f, -2f, 10f, 22f, 34f };
            for (int i = 0; i < farXs.Length; i++)
            {
                float sy = 0.85f + (i % 3) * 0.22f;
                float fz = (i % 2 == 0) ? 23f : 29f;
                SpawnTokyoModel("TokyoSkyline_TowerFar", envRoot.transform, new Vector3(farXs[i], -1f, fz), 180f, new Vector3(1.1f, sy, 1.0f));
            }

            // 9. GIANT LUMINOUS FULL MOON framed cleanly through the skyline gaps!
            CreateFullMoonQuad(envRoot.transform, new Vector3(-6.2f, 13.4f, 38f), scale: 11.5f);

            // 10. Safety Ground Floor (Y = 0), Walls & 3 Hero Playable Rooftop Launch Decks!
            Create2DCollider(collidersRoot.transform, "CanyonFloor_Collider2D", new Vector2(0f, -0.5f), new Vector2(86f, 1.0f));
            Create2DCollider(collidersRoot.transform, "LeftWall_2D",  new Vector2(-33.5f, 10f), new Vector2(1f, 26f));
            Create2DCollider(collidersRoot.transform, "RightWall_2D", new Vector2( 33.5f, 10f), new Vector2(1f, 26f));

            CreateTokyoLaunchRooftop(collidersRoot.transform, "Rooftop_StartLeft", new Vector2(-19.0f, 3.0f), 4.8f, SpawnTokyoModel);
            CreateTokyoLaunchRooftop(collidersRoot.transform, "Rooftop_CenterMid", new Vector2(  0.0f, 2.2f), 4.2f, SpawnTokyoModel);
            CreateTokyoLaunchRooftop(collidersRoot.transform, "Rooftop_RightTurn", new Vector2( 19.0f, 3.0f), 4.8f, SpawnTokyoModel);

            // 11. 20 Architectural Building Swing Anchors (Iron Pylon + Glowing Amber-Cyan Beacon Core!)
            Material metalMat = matLib["Mat_MetalDark"];
            Material beaconMat = matLib["Mat_AnchorBeacon"];
            void AddSwingAnchor(string aname, Vector3 pos)
            {
                var go = new GameObject(aname);
                go.transform.SetParent(anchorsRoot.transform, false);
                go.transform.position = pos;
                go.AddComponent<WireAnchorPoint>();

                var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beam.name = "AnchorPylon";
                UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());
                beam.transform.SetParent(go.transform, false);
                beam.transform.localPosition = new Vector3(0f, 0f, 1.85f);
                beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                beam.transform.localScale = new Vector3(0.11f, 1.85f, 0.11f);
                beam.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

                var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                tip.name = "AnchorGlowCore";
                UnityEngine.Object.DestroyImmediate(tip.GetComponent<Collider>());
                tip.transform.SetParent(go.transform, false);
                tip.transform.localScale = Vector3.one * 0.17f;
                tip.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
            }

            float[] midAnchorXs = { -24.0f, -18.4f, -12.8f, -7.2f, -1.6f, 4.0f, 9.6f, 15.2f, 20.8f, 26.4f };
            for (int i = 0; i < midAnchorXs.Length; i++)
            {
                float y = (i % 2 == 0) ? 6.6f : 7.3f;
                AddSwingAnchor($"Anchor_Mid_{i:00}", new Vector3(midAnchorXs[i], y, 0f));
            }
            float[] highAnchorXs = { -21.2f, -15.6f, -10.0f, -4.4f, 1.2f, 6.8f, 12.4f, 18.0f, 23.6f, -26.8f };
            for (int i = 0; i < highAnchorXs.Length; i++)
            {
                float y = (i % 2 == 0) ? 9.7f : 10.3f;
                AddSwingAnchor($"Anchor_High_{i:00}", new Vector3(highAnchorXs[i], y, 0f));
            }

            // 12. 8 Animated 192px Nightmare Phantom Enemies (LIGHT Wisps & HEAVY Masked Sentinels!)
            void SpawnAerialDummy(string dname, Vector2 pos, WireDummyTarget.WeightClass weight, Vector2 patrolAmp = default, float patrolSpd = 1.15f, float firstDelay = 2.0f)
            {
                var d = new GameObject(dname);
                d.transform.SetParent(dummiesRoot.transform, false);
                d.transform.position = new Vector3(pos.x, pos.y, 0f);
                var sr = d.AddComponent<SpriteRenderer>();
                sr.sprite = (weight == WireDummyTarget.WeightClass.Heavy) ? heavyCoreSprite : lightDroneSprite;
                sr.sortingOrder = 9;
                if (litSpriteMat != null) sr.sharedMaterial = litSpriteMat;
                var comp = d.AddComponent<WireDummyTarget>();
                int hp = (weight == WireDummyTarget.WeightClass.Heavy) ? 4 : 2;
                comp.ConfigureDummy(weight, aerial: true, attachOffset: Vector2.zero, hp: hp, patrolAmp: patrolAmp, patrolSpd: patrolSpd, enableAI: true, firstAttackDelay: firstDelay);
                if (weight == WireDummyTarget.WeightClass.Heavy)
                    comp.SetAnimationSprites(maskIdle, maskTele, maskHurt);
                else
                    comp.SetAnimationSprites(wispIdle, wispTele, wispHurt);
            }

            SpawnAerialDummy("AerialDummy_LIGHT_01", new Vector2(-13.2f, 4.2f), WireDummyTarget.WeightClass.Light, firstDelay: 1.7f);
            SpawnAerialDummy("AerialDummy_HEAVY_01", new Vector2( -7.4f, 5.4f), WireDummyTarget.WeightClass.Heavy, firstDelay: 2.4f);
            SpawnAerialDummy("AerialDummy_LIGHT_02", new Vector2( -1.8f, 4.5f), WireDummyTarget.WeightClass.Light, new Vector2(1.7f, 0.35f), 1.25f, firstDelay: 2.2f);
            SpawnAerialDummy("AerialDummy_HEAVY_02", new Vector2(  3.8f, 6.4f), WireDummyTarget.WeightClass.Heavy, new Vector2(0.0f, 0.65f), 0.85f, firstDelay: 3.1f);
            SpawnAerialDummy("AerialDummy_LIGHT_03", new Vector2(  9.4f, 4.8f), WireDummyTarget.WeightClass.Light, new Vector2(0.45f, 1.1f), 1.35f, firstDelay: 1.9f);
            SpawnAerialDummy("AerialDummy_HEAVY_03", new Vector2( 15.0f, 5.8f), WireDummyTarget.WeightClass.Heavy, firstDelay: 2.8f);
            SpawnAerialDummy("AerialDummy_LIGHT_04", new Vector2( 20.6f, 6.8f), WireDummyTarget.WeightClass.Light, new Vector2(1.4f, 0.75f), 1.15f, firstDelay: 2.5f);
            SpawnAerialDummy("AerialDummy_HEAVY_04", new Vector2(-16.5f, 7.6f), WireDummyTarget.WeightClass.Heavy, firstDelay: 3.4f);

            // 13. Ensure PixelAfterimageTrail & HD-2D Lit Sprite Material on Player Prefab, then spawn!
            {
                var prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
                bool prefabChanged = false;
                if (prefabRoot.GetComponent<PixelAfterimageTrail>() == null)
                {
                    prefabRoot.AddComponent<PixelAfterimageTrail>();
                    prefabChanged = true;
                }
                var psr = prefabRoot.GetComponent<SpriteRenderer>();
                if (psr != null && litSpriteMat != null && psr.sharedMaterial != litSpriteMat)
                {
                    psr.sharedMaterial = litSpriteMat;
                    prefabChanged = true;
                }
                if (prefabChanged) PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
                PrefabUtility.UnloadPrefabContents(prefabRoot);
                playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = new Vector3(-19.0f, 3.02f, 0f);
            var ctrl = player.GetComponent<MagicalGirl2DController>();
            if (ctrl != null) ctrl.startTransformed = true;
            camCtrl.target = player.transform;

            EditorSceneManager.SaveScene(scene, AerialScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MagicalGirl2D] HD-2D Tokyo/Seoul Night City Aerial Combat Scene built! -> {AerialScenePath}");
        }

        // ======================================================================
        // TOKYO NIGHT URP PBR & EMISSIVE MATERIAL LIBRARY
        // ======================================================================

        private static Material BuildLitPixelSpriteMaterial()
        {
            string matPath = $"{RootDir}/Materials/PixelSpriteLit_URP.mat";
            Shader sh = Shader.Find("MagicalGirl2D/PixelSpriteLitURP");
            if (sh == null)
            {
                Debug.LogWarning("[MagicalGirl2D] PixelSpriteLitURP shader not found; falling back to Sprites/Default.");
                return null;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = sh;
            }
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_LightBands", 3.5f);
            mat.SetFloat("_MinAmbient", 0.56f);
            mat.SetFloat("_MainLightInfluence", 0.55f);
            mat.SetFloat("_PointLightBoost", 1.55f);
            mat.SetFloat("_RimGlowStrength", 0.52f);
            mat.SetFloat("_SelfIllumPreserve", 0.36f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static Dictionary<string, Material> BuildTokyoNightMaterialLibrary()
        {
            Directory.CreateDirectory(TokyoMatDir);
            Shader pixelLitShader = Shader.Find("MagicalGirl2D/TokyoPixelLitURP");
            if (pixelLitShader == null) pixelLitShader = Shader.Find("Universal Render Pipeline/Lit");
            var dict = new Dictionary<string, Material>();

            Texture2D LoadTex(string name, bool isNormal = false)
            {
                string p = $"{TokyoTexDir}/{name}.png";
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp != null)
                {
                    bool dirty = false;
                    if (isNormal && imp.textureType != TextureImporterType.NormalMap)
                    {
                        imp.textureType = TextureImporterType.NormalMap;
                        dirty = true;
                    }
                    if (imp.wrapMode != TextureWrapMode.Repeat)
                    {
                        imp.wrapMode = TextureWrapMode.Repeat;
                        dirty = true;
                    }
                    if (imp.filterMode != FilterMode.Point)
                    {
                        imp.filterMode = FilterMode.Point; // Crisp HD-2D pixel-art architecture texels!
                        dirty = true;
                    }
                    if (dirty) imp.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }

            Material SaveMat(string matName, Color baseCol, Texture2D albedo, Texture2D normal, float metallic, float smoothness,
                Texture2D emissionMap = null, Color emissionCol = default, float emissionMul = 0f, Vector2 tiling = default, float texelGrid = 128f)
            {
                string path = $"{TokyoMatDir}/{matName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(pixelLitShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = pixelLitShader;
                }

                mat.SetColor("_BaseColor", baseCol);
                if (albedo != null) mat.SetTexture("_BaseMap", albedo);
                if (tiling.x > 0f && tiling.y > 0f) mat.SetTextureScale("_BaseMap", tiling);
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", 0.90f);
                }
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_LightBands")) mat.SetFloat("_LightBands", 4.0f);
                if (mat.HasProperty("_TexelGrid")) mat.SetFloat("_TexelGrid", texelGrid);
                if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.24f);
                if (mat.HasProperty("_ShadowFloor")) mat.SetFloat("_ShadowFloor", 0.22f);

                if (emissionMul > 0f)
                {
                    mat.EnableKeyword("_EMISSION");
                    if (emissionMap != null) mat.SetTexture("_EmissionMap", emissionMap);
                    mat.SetColor("_EmissionColor", emissionCol * emissionMul);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }

                EditorUtility.SetDirty(mat);
                dict[matName] = mat;
                return mat;
            }

            var tConc = LoadTex("tex_concrete_albedo");
            var tConcN = LoadTex("tex_concrete_normal", true);
            var tTile = LoadTex("tex_tile_indigo_albedo");
            var tTileN = LoadTex("tex_tile_indigo_normal", true);
            var tBrick = LoadTex("tex_brick_night_albedo");
            var tBrickN = LoadTex("tex_brick_night_normal", true);
            var tAsph = LoadTex("tex_asphalt_wet");
            var tAsphN = LoadTex("tex_asphalt_normal", true);
            var tWinW = LoadTex("tex_window_warm");
            var tWinC = LoadTex("tex_window_cool");
            var tSignA = LoadTex("tex_sign_amber");
            var tSignC = LoadTex("tex_sign_coral");
            var tSignM = LoadTex("tex_sign_mint");
            var tVend = LoadTex("tex_vending_front");

            SaveMat("Mat_ConcreteDark",  Color.white, tConc,  tConcN,  0.05f, 0.24f, texelGrid: 128f);
            SaveMat("Mat_TileIndigo",    Color.white, tTile,  tTileN,  0.12f, 0.44f, texelGrid: 128f);
            SaveMat("Mat_BrickNight",    Color.white, tBrick, tBrickN, 0.04f, 0.26f, texelGrid: 128f);
            SaveMat("Mat_MetalDark",     new Color(0.14f, 0.16f, 0.22f, 1f), null, null, 0.65f, 0.50f, texelGrid: 0f);
            SaveMat("Mat_GlassDark",     new Color(0.06f, 0.09f, 0.16f, 1f), null, null, 0.25f, 0.88f, texelGrid: 0f);
            SaveMat("Mat_AsphaltWet",    Color.white, tAsph,  tAsphN,  0.10f, 0.80f, tiling: new Vector2(10f, 1f), texelGrid: 128f);

            // HDR Emissive Glowing Lit Windows & Vertical Neon Signboards (crisp pixel grid + URP Bloom!)
            SaveMat("Mat_WindowWarmLit", Color.white, tWinW,  null, 0.0f, 0.4f, tWinW,  new Color(1.0f, 0.88f, 0.65f), 1.60f, texelGrid: 128f);
            SaveMat("Mat_WindowCoolLit", Color.white, tWinC,  null, 0.0f, 0.4f, tWinC,  new Color(0.76f, 0.90f, 1.0f), 1.40f, texelGrid: 128f);
            SaveMat("Mat_SignAmber",     Color.white, tSignA, null, 0.0f, 0.5f, tSignA, new Color(1.0f, 0.85f, 0.45f), 1.90f, texelGrid: 128f);
            SaveMat("Mat_SignCoral",     Color.white, tSignC, null, 0.0f, 0.5f, tSignC, new Color(1.0f, 0.48f, 0.55f), 1.85f, texelGrid: 128f);
            SaveMat("Mat_SignMint",      Color.white, tSignM, null, 0.0f, 0.5f, tSignM, new Color(0.45f, 1.0f, 0.88f), 1.75f, texelGrid: 128f);
            SaveMat("Mat_SignVending",   Color.white, tVend,  null, 0.0f, 0.6f, tVend,  new Color(0.92f, 0.96f, 1.0f), 1.55f, texelGrid: 128f);
            SaveMat("Mat_AnchorBeacon",  new Color(1f, 0.94f, 0.72f), null, null, 0.0f, 0.8f, null, new Color(1f, 0.88f, 0.45f), 2.40f, texelGrid: 0f);

            AssetDatabase.SaveAssets();
            return dict;
        }

        private static void AssignMaterialsBySlotName(GameObject root, Dictionary<string, Material> matLib)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>())
            {
                var orig = mr.sharedMaterials;
                var next = new Material[orig.Length];
                for (int i = 0; i < orig.Length; i++)
                {
                    string slotName = orig[i] != null ? orig[i].name : "";
                    Material matched = null;
                    foreach (var kv in matLib)
                    {
                        if (slotName.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            matched = kv.Value;
                            break;
                        }
                    }
                    next[i] = matched ?? matLib["Mat_ConcreteDark"];
                }
                mr.sharedMaterials = next;
            }
        }

        private static void CreateFullMoonQuad(Transform parent, Vector3 pos, float scale)
        {
            string moonPath = $"{TokyoTexDir}/tex_full_moon.png";
            var imp = AssetImporter.GetAtPath(moonPath) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.Sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.filterMode = FilterMode.Bilinear;
                imp.SaveAndReimport();
            }
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(moonPath);
            var go = new GameObject("GiantFullMoon");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = new Color(1.0f, 0.98f, 0.90f, 0.95f);
            sr.sortingOrder = -20;
        }

        private static void CreateCatenaryCable(Transform parent, string name, Vector3 a, Vector3 b, float sag, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = 0.032f;
            lr.endWidth = 0.032f;
            lr.sharedMaterial = mat;
            const int segs = 12;
            lr.positionCount = segs;
            for (int i = 0; i < segs; i++)
            {
                float u = i / (float)(segs - 1);
                Vector3 p = Vector3.Lerp(a, b, u);
                p.y -= Mathf.Sin(u * Mathf.PI) * sag;
                lr.SetPosition(i, p);
            }
        }

        private static void AddPointLight(Transform parent, string name, Vector3 pos, Color col, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static void Create2DCollider(Transform parent, string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateTokyoLaunchRooftop(Transform parent, string name, Vector2 topCenter, float width,
            Func<string, Transform, Vector3, float, Vector3, GameObject> spawnFn)
        {
            const float thickness = 0.24f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(topCenter.x, topCenter.y - thickness * 0.5f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, thickness);

            // Spawn hero architectural Tokyo rooftop deck mesh (rotY = 180° so safety railing sits behind player!)
            spawnFn("TokyoProp_RooftopDeck", go.transform,
                new Vector3(topCenter.x, topCenter.y, 0.5f), 180f,
                new Vector3(width / 4.8f, 1f, 1f));
        }

        private static Sprite[] ImportAndSliceEnemyStrip(string assetPath, string prefix, int frameCount, int cellSize)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[MagicalGirl2D] Enemy sprite sheet not found: {assetPath}");
                return Array.Empty<Sprite>();
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 192f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;

            var metas = new SpriteMetaData[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{prefix}_{i:00}",
                    rect = new Rect(i * cellSize, 0, cellSize, cellSize),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero
                };
            }
#pragma warning disable CS0618
            importer.spritesheet = metas;
#pragma warning restore CS0618
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
#endif
