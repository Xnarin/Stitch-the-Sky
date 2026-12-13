using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Phase 3 Non-Destructive Skyline Course & 2.5D Skybridge + Boss Helipad Extender!
    /// Extends MagicalGirl2D_AerialCombatTest.unity cleanly from X = 32 -> 144:
    /// - Trims Zone 1 floor cleanly at X = +31.5 so Zone 2 (X = 32..104) is a true "고군분투" high-altitude wire chasm!
    /// - Adds crimson-violet glowing Nightmare Abyss Mist + SkylineAbyssHazard (-1 HP & checkpoint rescue on fall).
    /// - Builds Zone 2A (High-Altitude Wire Chasm), Zone 2B (2.5D Perspective Depth-Shift Neon Skybridge with AlleyDepthZone),
    ///   Zone 2C (Rising Wire Ascent), and Zone 3 (Grand Skyscraper Boss Helipad Arena at X = 104..144).
    /// </summary>
    public static class Stage1SkylineExtender
    {
        private const string KitDir = "Assets/MagicalGirl2D/TokyoNightKit";
        private const string ExtRootName = "--- STAGE 1 SKYLINE GAUNTLET & BOSS HELIPAD ---";

        [MenuItem("Tools/MagicalGirl2D/Extend Stage 1 Skyline & 2.5D Course")]
        public static string ExtendOpenScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid()) return "No active scene!";

            // Cleanly rebuild ONLY the extension root so re-running is 100% idempotent!
            var oldExt = GameObject.Find(ExtRootName);
            if (oldExt != null) Object.DestroyImmediate(oldExt);

            var extRoot = new GameObject(ExtRootName);

            // 1. Trim Zone 1 floor at X = +31.5 and move RightWall_2D to X = +145.0!
            var floorObj = GameObject.Find("CanyonFloor_Collider2D");
            if (floorObj != null)
            {
                floorObj.transform.position = new Vector3(-2.5f, -0.5f, 0f);
                var bc = floorObj.GetComponent<BoxCollider2D>();
                if (bc != null) bc.size = new Vector2(68.0f, 1.0f); // spans X = -36.5 .. +31.5!
            }
            var rightWall = GameObject.Find("RightWall_2D");
            if (rightWall != null)
            {
                rightWall.transform.position = new Vector3(144.8f, 11f, 0f);
                var bc = rightWall.GetComponent<BoxCollider2D>();
                if (bc != null) bc.size = new Vector2(1.2f, 30f);
            }

            // Update camera bounds to span the full 1-stage skyline!
            var camCtrl = Object.FindAnyObjectByType<MagicalGirl2DCamera>();
            if (camCtrl != null)
            {
                var soCam = new SerializedObject(camCtrl);
                soCam.FindProperty("minX").floatValue = -21.5f;
                soCam.FindProperty("maxX").floatValue = 136.0f;
                soCam.FindProperty("minY").floatValue = 1.65f;
                soCam.FindProperty("maxY").floatValue = 12.4f;
                soCam.ApplyModifiedProperties();
                EditorUtility.SetDirty(camCtrl);
            }

            // Reuse existing materials & lit sprite material from project
            Material litSpriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/MagicalGirl2D/Materials/PixelSpriteLit_URP.mat");
            Material pixelLitFallback = FindExistingBuildingMat();
            Material metalMat = CreateSimplePixelMat("Stage1_MetalDark", new Color(0.11f, 0.13f, 0.20f), Color.black);
            Material beaconMat = CreateSimplePixelMat("Stage1_AnchorBeacon", new Color(0.55f, 0.96f, 1f), new Color(0.45f, 1.8f, 2.2f));
            Material neonCyanMat = CreateSimplePixelMat("Stage1_NeonCyan", new Color(0.35f, 0.96f, 1f), new Color(0.45f, 2.2f, 2.6f));
            Material neonPinkMat = CreateSimplePixelMat("Stage1_NeonPink", new Color(1f, 0.36f, 0.82f), new Color(2.4f, 0.45f, 1.6f));
            Material neonGoldMat = CreateSimplePixelMat("Stage1_NeonGold", new Color(1f, 0.84f, 0.30f), new Color(2.2f, 1.55f, 0.32f));
            Material abyssMistMat = CreateSimplePixelMat("Stage1_AbyssMist", new Color(0.45f, 0.06f, 0.24f), new Color(1.55f, 0.16f, 0.58f));
            Material deckMat = CreateSimplePixelMat("Stage1_RooftopDeck", new Color(0.14f, 0.15f, 0.24f), new Color(0.06f, 0.07f, 0.12f));

            // 2. Skyline Abyss Hazard Manager + Glowing Crimson-Violet Nightmare Mist Bed (X = 32..104)
            var abyssGo = new GameObject("SkylineAbyssHazard");
            abyssGo.transform.SetParent(extRoot.transform, false);
            var hazard = abyssGo.AddComponent<SkylineAbyssHazard>();
            hazard.abyssStartX = 31.8f;
            hazard.abyssEndX = 104.2f;
            hazard.abyssTriggerY = -0.55f;
            hazard.fallDamage = 1;

            // Visual abyss mist planes (deep glowing danger floor below the chasm!)
            var mistPlane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mistPlane.name = "AbyssNightmareMist_Visual";
            Object.DestroyImmediate(mistPlane.GetComponent<Collider>());
            mistPlane.transform.SetParent(abyssGo.transform, false);
            mistPlane.transform.position = new Vector3(68.0f, -1.65f, 1.5f);
            mistPlane.transform.localScale = new Vector3(74.0f, 0.45f, 14.0f);
            mistPlane.GetComponent<MeshRenderer>().sharedMaterial = abyssMistMat;

            // Subtle warning red-magenta point lights along the chasm bottom
            for (float mx = 38f; mx <= 98f; mx += 15f)
            {
                var lGo = new GameObject($"AbyssGlowLight_{mx:F0}");
                lGo.transform.SetParent(abyssGo.transform, false);
                lGo.transform.position = new Vector3(mx, -0.35f, -0.5f);
                var l = lGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.18f, 0.48f);
                l.intensity = 10f;
                l.range = 10.5f;
            }

            // 3. Clone REAL textured Pixel-Shaded Tokyo/Seoul Night Skyscrapers directly from Zone 1!
            var archRoot = new GameObject("SkylineArchitecture");
            archRoot.transform.SetParent(extRoot.transform, false);
            var existingTemplates = CollectRealTokyoBuildingTemplates();
            int bIdx = 0;
            for (float bx = 34f; bx <= 150f; bx += 9.4f)
            {
                // Leave dramatic moon sky-gap directly behind the Boss Helipad center (X=119..129)
                if (bx >= 119f && bx <= 129f) continue;
                float z = (bIdx % 2 == 0) ? 7.4f : 8.8f;
                float yScale = (bx >= 72f) ? (1.15f + (bIdx % 3) * 0.18f) : (0.95f + (bIdx % 3) * 0.16f);
                CloneTokyoBuilding(existingTemplates, bIdx, archRoot.transform, new Vector3(bx, -2.5f, z), yScale);
                // Distant silhouette skyscraper tower behind
                CloneTokyoBuilding(existingTemplates, bIdx + 1, archRoot.transform, new Vector3(bx + 3.6f, -3.2f, 18.5f), yScale * 1.38f);
                bIdx++;
            }

            // Second Giant Glowing Full Moon framing the Grand Boss Helipad (X = 124, Y = 14.2, Z = 28)!
            var bossMoon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bossMoon.name = "BossHelipad_GiantMoon";
            Object.DestroyImmediate(bossMoon.GetComponent<Collider>());
            bossMoon.transform.SetParent(archRoot.transform, false);
            bossMoon.transform.position = new Vector3(124.0f, 14.2f, 28.0f);
            bossMoon.transform.localScale = Vector3.one * 8.5f;
            bossMoon.GetComponent<MeshRenderer>().sharedMaterial = CreateSimplePixelMat("Stage1_BossMoon", new Color(1f, 0.92f, 0.72f), new Color(1.25f, 1.05f, 0.68f));

            // 4. ZONE 2B: 2.5D PERSPECTIVE DEPTH-SHIFT NEON SKYBRIDGE (X = 58 .. 72, Y = 4.6, Z = 0 .. 4.8)!
            var bridgeRoot = new GameObject("Zone2B_25D_NeonSkybridge");
            bridgeRoot.transform.SetParent(extRoot.transform, false);
            CreateSolidRooftopDeck(bridgeRoot.transform, "Skybridge_Deck", new Vector2(65.0f, 4.6f), 14.0f, 5.6f, 2.2f, deckMat, neonCyanMat);

            // AlleyDepthZone with autoShiftOnHorizontalEntry = true -> Smooth 2.5D Camera Shift + W/S Depth Weaving!
            var zone25 = bridgeRoot.AddComponent<AlleyDepthZone>();
            zone25.minX = 58.2f;
            zone25.maxX = 71.8f;
            zone25.minZ = 0.0f;
            zone25.maxZ = 4.6f;
            zone25.maxAllowedY = 9.5f;
            zone25.autoShiftOnHorizontalEntry = true;
            zone25.alleyCameraYawDeg = -17f;
            zone25.alleyCameraPitchDeg = 15.5f;
            zone25.alleyCameraDistance = 9.4f;
            zone25.alleyCameraFov = 38f;

            // Glowing Cyberpunk Torii / Neon Arch Pillars along the BACK depth of the 2.5D Skybridge (never blocking camera!)
            for (int i = 0; i < 3; i++)
            {
                float gx = 60.0f + i * 5.0f;
                Material archMat = (i % 2 == 0) ? neonCyanMat : neonPinkMat;
                CreateNeonArchGate(bridgeRoot.transform, $"SkybridgeArch_{i}", new Vector3(gx, 4.6f, 3.6f), archMat, metalMat);
            }

            // 5. ZONE 3: GRAND SKYSCRAPER BOSS HELIPAD ARENA (X = 104 .. 144, Y = 5.2)!
            var bossArenaRoot = new GameObject("Zone3_BossHelipadArena");
            bossArenaRoot.transform.SetParent(extRoot.transform, false);
            CreateSolidRooftopDeck(bossArenaRoot.transform, "BossHelipad_Deck", new Vector2(124.0f, 5.2f), 40.0f, 7.0f, 1.5f, deckMat, neonGoldMat);

            // Illuminated Helipad Perimeter Lights
            for (float hx = 107f; hx <= 141f; hx += 8.5f)
            {
                var hl = new GameObject($"HelipadLight_{hx:F0}");
                hl.transform.SetParent(bossArenaRoot.transform, false);
                hl.transform.position = new Vector3(hx, 7.6f, -1.5f);
                var light = hl.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = (hx > 118f && hx < 130f) ? new Color(1.0f, 0.80f, 0.42f) : new Color(0.45f, 0.85f, 1.0f);
                light.intensity = 13f;
                light.range = 12f;
            }

            // 6. HIGH-ALTITUDE SWING ANCHORS across Zone 1 Launch -> Zone 2A, 2B, 2C & Zone 3 Boss Arena!
            // Also place a crisp elevated Launch Deck right at the chasm brink (X = 28.5, Y = 3.0) so swinging into Zone 2 is effortless!
            CreateSolidRooftopDeck(extRoot.transform, "SkylineLaunch_Deck", new Vector2(28.5f, 3.0f), 6.0f, 4.2f, 1.2f, deckMat, neonCyanMat);

            var anchorsRoot = new GameObject("SkylineSwingAnchors");
            anchorsRoot.transform.SetParent(extRoot.transform, false);
            Vector3[] anchorPositions = {
                // Zone 1 -> Zone 2A Bridge Anchor + Chasm (X = 30..58)
                new Vector3(29.8f, 7.2f, 0f),
                new Vector3(33.5f, 7.6f, 0f),
                new Vector3(39.2f, 9.2f, 0f),
                new Vector3(45.0f, 7.8f, 0f),
                new Vector3(50.8f, 9.6f, 0f),
                new Vector3(56.2f, 8.6f, 0f),
                // Zone 2B 2.5D Skybridge overhead anchors (X = 58..72)
                new Vector3(62.0f, 9.8f, 0f),
                new Vector3(68.2f, 9.8f, 0f),
                // Zone 2C Rising Wire Ascent to Boss Helipad (X = 72..104)
                new Vector3(75.5f, 9.2f, 0f),
                new Vector3(81.8f, 10.6f, 0f),
                new Vector3(88.2f, 9.4f, 0f),
                new Vector3(94.5f, 11.2f, 0f),
                new Vector3(100.8f, 10.2f, 0f),
                // Zone 3 Boss Helipad Perimeter Anchors (X = 106..142)
                new Vector3(108.5f, 11.2f, 0f),
                new Vector3(114.8f, 12.6f, 0f),
                new Vector3(121.0f, 11.6f, 0f),
                new Vector3(127.0f, 11.6f, 0f),
                new Vector3(133.2f, 12.6f, 0f),
                new Vector3(139.5f, 11.2f, 0f)
            };
            for (int i = 0; i < anchorPositions.Length; i++)
            {
                AddSwingAnchor(anchorsRoot.transform, $"SkylineAnchor_{i:00}", anchorPositions[i], metalMat, beaconMat);
            }

            // 7. Mid-Air Skyline Gauntlet Guardians (Wisps & Heavy Masks positioned for Ricochet / Puppet Throw traversal!)
            var enemySprites = FindExistingEnemySprites();
            var gauntletEnemiesRoot = new GameObject("SkylineGauntletEnemies");
            gauntletEnemiesRoot.transform.SetParent(extRoot.transform, false);

            var gauntletSpecs = new (string name, Vector2 pos, WireDummyTarget.WeightClass w, Vector2 patrol)[]
            {
                ("Gauntlet_Wisp_01",  new Vector2(41.5f, 5.4f), WireDummyTarget.WeightClass.Light, new Vector2(1.4f, 0.5f)),
                ("Gauntlet_Heavy_01", new Vector2(48.5f, 6.2f), WireDummyTarget.WeightClass.Heavy, new Vector2(0f, 0.6f)),
                ("Gauntlet_Wisp_02",  new Vector2(65.0f, 7.1f), WireDummyTarget.WeightClass.Light, new Vector2(2.2f, 0.4f)),
                ("Gauntlet_Wisp_03",  new Vector2(78.5f, 6.6f), WireDummyTarget.WeightClass.Light, new Vector2(1.4f, 0.7f)),
                ("Gauntlet_Heavy_02", new Vector2(85.5f, 7.6f), WireDummyTarget.WeightClass.Heavy, new Vector2(0f, 0.7f)),
                ("Gauntlet_Wisp_04",  new Vector2(93.5f, 7.2f), WireDummyTarget.WeightClass.Light, new Vector2(1.6f, 0.6f)),
                ("Gauntlet_Heavy_03", new Vector2(99.5f, 8.0f), WireDummyTarget.WeightClass.Heavy, new Vector2(0f, 0.5f)),
            };
            foreach (var spec in gauntletSpecs)
            {
                var d = new GameObject(spec.name);
                d.transform.SetParent(gauntletEnemiesRoot.transform, false);
                d.transform.position = new Vector3(spec.pos.x, spec.pos.y, 0f);
                var sr = d.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 9;
                if (litSpriteMat != null) sr.sharedMaterial = litSpriteMat;

                var comp = d.AddComponent<WireDummyTarget>();
                bool heavy = spec.w == WireDummyTarget.WeightClass.Heavy;
                comp.ConfigureDummy(spec.w, aerial: true, attachOffset: Vector2.zero, hp: heavy ? 8 : 4,
                    patrolAmp: spec.patrol, patrolSpd: 1.45f, enableAI: true, firstAttackDelay: 1.3f, respawn: true);

                if (heavy && enemySprites.maskIdle != null && enemySprites.maskIdle.Length > 0)
                {
                    sr.sprite = enemySprites.maskIdle[0];
                    comp.SetAnimationSprites(enemySprites.maskIdle, enemySprites.maskTele, enemySprites.maskHurt);
                }
                else if (!heavy && enemySprites.wispIdle != null && enemySprites.wispIdle.Length > 0)
                {
                    sr.sprite = enemySprites.wispIdle[0];
                    comp.SetAnimationSprites(enemySprites.wispIdle, enemySprites.wispTele, enemySprites.wispHurt);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Extended Stage 1 Skyline! Anchors={anchorPositions.Length}, GauntletEnemies={gauntletSpecs.Length}, 2.5D Skybridge X=58..72, Boss Helipad X=104..144.";
        }

        private static void CreateSolidRooftopDeck(Transform parent, string name, Vector2 topCenter, float width, float depthZ, float zCenter, Material deckMat, Material trimMat)
        {
            const float thickness = 0.55f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(topCenter.x, topCenter.y - thickness * 0.5f, 0f);
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(width, thickness);

            var deckMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deckMesh.name = "DeckVisual";
            Object.DestroyImmediate(deckMesh.GetComponent<Collider>());
            deckMesh.transform.SetParent(go.transform, false);
            deckMesh.transform.localPosition = new Vector3(0f, 0f, zCenter);
            deckMesh.transform.localScale = new Vector3(width, thickness, depthZ);
            deckMesh.GetComponent<MeshRenderer>().sharedMaterial = deckMat;

            // Luminous neon front edge trim strip!
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "NeonEdgeTrim";
            Object.DestroyImmediate(trim.GetComponent<Collider>());
            trim.transform.SetParent(go.transform, false);
            trim.transform.localPosition = new Vector3(0f, thickness * 0.35f, zCenter - depthZ * 0.5f - 0.04f);
            trim.transform.localScale = new Vector3(width, 0.10f, 0.10f);
            trim.GetComponent<MeshRenderer>().sharedMaterial = trimMat;
        }

        private static void CreateNeonArchGate(Transform parent, string name, Vector3 basePos, Material neonMat, Material metalMat)
        {
            var gate = new GameObject(name);
            gate.transform.SetParent(parent, false);
            gate.transform.position = basePos;

            float[] zs = { -1.1f, 1.4f };
            for (int i = 0; i < zs.Length; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(p.GetComponent<Collider>());
                p.transform.SetParent(gate.transform, false);
                p.transform.localPosition = new Vector3(0f, 2.1f, zs[i]);
                p.transform.localScale = new Vector3(0.18f, 4.2f, 0.18f);
                p.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.transform.SetParent(gate.transform, false);
                strip.transform.localPosition = new Vector3(-0.10f, 2.1f, zs[i]);
                strip.transform.localScale = new Vector3(0.05f, 3.8f, 0.07f);
                strip.GetComponent<MeshRenderer>().sharedMaterial = neonMat;
            }

            var topBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(topBar.GetComponent<Collider>());
            topBar.transform.SetParent(gate.transform, false);
            topBar.transform.localPosition = new Vector3(0f, 4.2f, 0.15f);
            topBar.transform.localScale = new Vector3(0.16f, 0.15f, 2.8f);
            topBar.GetComponent<MeshRenderer>().sharedMaterial = neonMat;
        }

        private static void AddSwingAnchor(Transform parent, string name, Vector3 pos, Material metalMat, Material beaconMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<WireAnchorPoint>();

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "AnchorPylon";
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(go.transform, false);
            beam.transform.localPosition = new Vector3(0f, 0f, 1.85f);
            beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            beam.transform.localScale = new Vector3(0.11f, 1.85f, 0.11f);
            beam.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

            var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tip.name = "AnchorGlowCore";
            Object.DestroyImmediate(tip.GetComponent<Collider>());
            tip.transform.SetParent(go.transform, false);
            tip.transform.localScale = Vector3.one * 0.20f;
            tip.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
        }

        private static List<GameObject> CollectRealTokyoBuildingTemplates()
        {
            var list = new List<GameObject>();
            foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                if ((n.StartsWith("TokyoBld_") || n.Contains("Building_")) && tr.GetComponentsInChildren<MeshRenderer>().Length > 0)
                {
                    if (tr.parent == null || !tr.parent.name.Contains("SkylineArchitecture"))
                    {
                        list.Add(tr.gameObject);
                    }
                }
            }
            return list;
        }

        private static void CloneTokyoBuilding(List<GameObject> templates, int idx, Transform parent, Vector3 pos, float yScaleMul)
        {
            if (templates != null && templates.Count > 0)
            {
                var src = templates[idx % templates.Count];
                var inst = Object.Instantiate(src, parent);
                inst.name = $"SkylineBld_{idx:00}";
                inst.transform.position = pos;
                Vector3 sc = src.transform.localScale;
                inst.transform.localScale = new Vector3(sc.x, sc.y * yScaleMul, sc.z);
                foreach (var col in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
                return;
            }
            var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(fallback.GetComponent<Collider>());
            fallback.transform.SetParent(parent, false);
            fallback.transform.position = pos + new Vector3(0f, 7f * yScaleMul, 0f);
            fallback.transform.localScale = new Vector3(7.5f, 14f * yScaleMul, 6f);
            fallback.GetComponent<MeshRenderer>().sharedMaterial = CreateSimplePixelMat("Stage1_DarkBrick", new Color(0.10f, 0.11f, 0.18f), Color.black);
        }

        private static Material FindExistingBuildingMat()
        {
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { $"{KitDir}/Materials" });
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return CreateSimplePixelMat("Stage1_BuildingFallback", new Color(0.14f, 0.15f, 0.24f), Color.black);
        }

        private static Material CreateSimplePixelMat(string matName, Color baseCol, Color emissionCol)
        {
            string path = $"Assets/MagicalGirl2D/Materials/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("MagicalGirl2D/TokyoPixelLitURP");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseCol);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionCol);
            if (emissionCol.maxColorComponent > 0.01f) mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private struct EnemySpriteBundle
        {
            public Sprite[] wispIdle, wispTele, wispHurt;
            public Sprite[] maskIdle, maskTele, maskHurt;
        }

        private static EnemySpriteBundle FindExistingEnemySprites()
        {
            var b = new EnemySpriteBundle();
            foreach (var d in Object.FindObjectsByType<WireDummyTarget>(FindObjectsSortMode.None))
            {
                if (d.IsHeavy && b.maskIdle == null && d.idleFrames != null && d.idleFrames.Length > 0)
                {
                    b.maskIdle = d.idleFrames;
                    b.maskTele = d.telegraphFrames;
                    b.maskHurt = d.hurtFrames;
                }
                else if (!d.IsHeavy && b.wispIdle == null && d.idleFrames != null && d.idleFrames.Length > 0)
                {
                    b.wispIdle = d.idleFrames;
                    b.wispTele = d.telegraphFrames;
                    b.wispHurt = d.hurtFrames;
                }
            }
            return b;
        }
    }
}
