#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Builds a dedicated, standalone HD-2D Tokyo Evening/Night Rooftop Prologue Map
    /// completely isolated to the left of Stage 1 (X = -176 .. -66) for the
    /// MapleStory / LaTale-style Visual Novel + 01~06 Interactive Warmup Prologue!
    /// </summary>
    public static class PrologueMapBuilder
    {
        private const string KitDir = "Assets/MagicalGirl2D/TokyoNightKit";
        private const string ModelsDir = KitDir + "/Models";
        private const string MatDir = KitDir + "/Materials";
        private const string TexDir = KitDir + "/Textures";
        private const string PrologueRootName = "--- PROLOGUE TRAINING MAP ---";

        [MenuItem("Tools/MagicalGirl2D/Build Dedicated Prologue Map")]
        public static string BuildPrologueMap()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid()) return "No active scene!";

            var oldRoot = GameObject.Find(PrologueRootName);
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);

            var root = new GameObject(PrologueRootName);

            var matLib = LoadTokyoMaterialLibrary();
            Material litSpriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/MagicalGirl2D/Materials/PixelSpriteLit_URP.mat");
            Material concreteMat = GetMat(matLib, "Mat_ConcreteDark", new Color(0.16f, 0.17f, 0.23f));
            Material asphaltMat = GetMat(matLib, "Mat_AsphaltWet", new Color(0.11f, 0.12f, 0.18f));
            Material metalMat = GetMat(matLib, "Mat_MetalDark", new Color(0.12f, 0.14f, 0.20f));
            Material beaconMat = GetMat(matLib, "Mat_AnchorBeacon", new Color(1f, 0.92f, 0.56f), new Color(1f, 0.88f, 0.45f) * 2.2f);
            Material signAmber = GetMat(matLib, "Mat_SignAmber", Color.white);
            Material signCoral = GetMat(matLib, "Mat_SignCoral", Color.white);
            Material signMint = GetMat(matLib, "Mat_SignMint", Color.white);

            Material neonCyanMat = GetOrCreatePixelMat("Prologue_NeonCyan", new Color(0.28f, 0.96f, 1f), new Color(0.35f, 1.8f, 2.2f));
            Material neonPinkMat = GetOrCreatePixelMat("Prologue_NeonPink", new Color(1f, 0.34f, 0.78f), new Color(2.0f, 0.38f, 1.35f));
            Material neonGoldMat = GetOrCreatePixelMat("Prologue_NeonGold", new Color(1f, 0.86f, 0.36f), new Color(2.0f, 1.48f, 0.32f));

            GameObject SpawnTokyo(string fbxName, Transform parent, Vector3 pos, float rotY, Vector3 scale)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsDir}/{fbxName}.fbx");
                if (asset == null)
                {
                    Debug.LogWarning($"[PrologueMapBuilder] Missing model: {fbxName}.fbx");
                    return null;
                }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
                inst.name = fbxName;
                inst.transform.SetParent(parent, false);
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                inst.transform.localScale = scale;
                AssignMaterialsBySlotName(inst, matLib, concreteMat);
                foreach (var c in inst.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
                return inst;
            }

            // ==================================================================
            // 1. ISOLATED PROLOGUE BOUNDARY WALLS (X = -176 .. -66)
            // ==================================================================
            var boundsRoot = new GameObject("PrologueBounds");
            boundsRoot.transform.SetParent(root.transform, false);
            CreateInvisibleWall(boundsRoot.transform, "PrologueLeftWall_2D", new Vector2(-175.8f, 8.0f), new Vector2(1.2f, 24f));
            CreateInvisibleWall(boundsRoot.transform, "PrologueRightWall_2D", new Vector2(-66.8f, 8.0f), new Vector2(1.2f, 24f));

            // ==================================================================
            // 2. TOKYO BACKDROP ARCHITECTURE + SKYLINE + FULL MOON (X = -182 .. -60)
            // ==================================================================
            var archRoot = new GameObject("PrologueTokyoBackdrop");
            archRoot.transform.SetParent(root.transform, false);

            var midBuildings = new (string fbx, float x, float y, float z, float scaleY)[]
            {
                ("TokyoBldg_ApartmentB",  -174.0f, -0.6f, 7.2f, 1.08f),
                ("TokyoBldg_CommercialA", -167.2f, -0.5f, 6.8f, 1.12f),
                ("TokyoBldg_NarrowShopD", -160.8f, -0.6f, 6.6f, 1.04f),
                ("TokyoBldg_OfficeC",     -154.2f, -0.4f, 7.2f, 1.15f),
                ("TokyoBldg_ApartmentB",  -147.0f,  0.0f, 7.0f, 1.16f),
                ("TokyoBldg_CommercialA", -139.8f,  0.2f, 7.4f, 1.18f),
                ("TokyoBldg_NarrowShopD", -133.2f,  0.0f, 7.0f, 1.10f),
                // Open sky vista over Wire Gap (-126 .. -112)
                ("TokyoBldg_OfficeC",     -125.5f, -1.6f, 9.8f, 1.05f),
                ("TokyoBldg_ApartmentB",  -112.5f, -1.4f, 9.5f, 1.08f),
                // Training Arena Rooftop Backdrop (-105 .. -64)
                ("TokyoBldg_CommercialA", -104.5f,  0.4f, 7.4f, 1.22f),
                ("TokyoBldg_OfficeC",      -97.5f,  0.6f, 7.8f, 1.25f),
                ("TokyoBldg_ApartmentB",   -90.2f,  0.4f, 7.6f, 1.18f),
                // Open Moon Gap around -82..-74
                ("TokyoBldg_NarrowShopD",  -70.5f,  0.6f, 7.8f, 1.24f),
                ("TokyoBldg_CommercialA",  -63.5f,  0.8f, 7.4f, 1.26f),
            };
            foreach (var b in midBuildings)
            {
                SpawnTokyo(b.fbx, archRoot.transform, new Vector3(b.x, b.y, b.z), 180f, new Vector3(1.02f, b.scaleY, 1.0f));
            }

            // Distant Tokyo Skyline silhouettes for lush depth
            for (float fx = -182f; fx <= -60f; fx += 11.0f)
            {
                if (fx >= -86f && fx <= -74f) continue; // Clear sky framing for Giant Full Moon!
                int idx = Mathf.Abs(Mathf.RoundToInt(fx));
                float sy = 1.02f + (idx % 3) * 0.22f;
                float fz = (idx % 2 == 0) ? 22.0f : 27.5f;
                SpawnTokyo("TokyoSkyline_TowerFar", archRoot.transform, new Vector3(fx, -1.0f, fz), 180f, new Vector3(1.12f, sy, 1.0f));
            }

            // Giant Luminous Moon framing the Prologue Departure Rooftop!
            CreateFullMoonQuad(archRoot.transform, "Prologue_FullMoon", new Vector3(-79.5f, 13.8f, 34.0f), 12.5f);

            // ==================================================================
            // 3. DECK A: 01. 방과 후 산책로 (X = -175 .. -145, Y = 0.0)
            //    Includes cozy step ledges so player warms up Move + Jump / Double Jump!
            // ==================================================================
            var decksRoot = new GameObject("PrologueDecks");
            decksRoot.transform.SetParent(root.transform, false);

            CreateTexturedDeck(decksRoot.transform, "Prologue_DeckA_Walkway",
                new Vector2(-160.0f, 0.0f), 31.0f, 7.4f, 1.4f, asphaltMat, concreteMat, metalMat, neonGoldMat);

            // Two fun ascending ONE-WAY ledges leading smoothly onto Deck B (Y = 2.6) — NEVER bonks head!
            CreateRooftopStep(decksRoot.transform, "Prologue_StepLedge_01", new Vector2(-157.5f, 1.42f), 3.8f, SpawnTokyo, neonGoldMat);
            CreateRooftopStep(decksRoot.transform, "Prologue_StepLedge_02", new Vector2(-150.5f, 2.12f), 4.2f, SpawnTokyo, neonCyanMat);

            // Warm Dusk Street Props on Deck A
            SpawnTokyo("TokyoProp_VendingMachine", decksRoot.transform, new Vector3(-171.2f, 0.0f, 3.8f), 180f, Vector3.one);
            AddPointLight(decksRoot.transform, "PrologueVendingGlow_A", new Vector3(-171.2f, 1.4f, 2.8f), new Color(0.82f, 0.95f, 1f), 6.5f, 8.0f);

            float[] deckALamps = { -168.5f, -158.0f, -148.5f };
            for (int i = 0; i < deckALamps.Length; i++)
            {
                SpawnTokyo("TokyoProp_StreetLamp", decksRoot.transform, new Vector3(deckALamps[i], 0.0f, 4.3f), 180f, Vector3.one);
                AddPointLight(decksRoot.transform, $"PrologueLamp_A_{i}", new Vector3(deckALamps[i], 3.8f, 2.5f),
                    new Color(1.0f, 0.78f, 0.44f), 10.5f, 11.5f);
            }
            CreateHangingNeonSign(decksRoot.transform, "PrologueSign_A1", new Vector3(-164.5f, 4.4f, 4.8f), signAmber, metalMat, 1.0f);
            CreateHangingNeonSign(decksRoot.transform, "PrologueSign_A2", new Vector3(-152.5f, 4.8f, 4.8f), signMint, metalMat, 1.0f);
            CreateRooftopRailingSegment(decksRoot.transform, "PrologueRailing_A", new Vector3(-160.0f, 0.0f, 4.7f), 29.5f, metalMat);

            // ==================================================================
            // 4. DECK B: 02. 변신 전망대 (X = -145 .. -128, Y = 2.6)
            // ==================================================================
            CreateTexturedDeck(decksRoot.transform, "Prologue_DeckB_TransformTerrace",
                new Vector2(-136.5f, 2.6f), 17.4f, 7.2f, 1.4f, asphaltMat, concreteMat, metalMat, neonPinkMat);

            SpawnTokyo("TokyoProp_VendingMachine", decksRoot.transform, new Vector3(-141.5f, 2.6f, 3.9f), 180f, Vector3.one);
            SpawnTokyo("TokyoProp_StreetLamp", decksRoot.transform, new Vector3(-137.0f, 2.6f, 4.2f), 180f, Vector3.one);
            SpawnTokyo("TokyoProp_StreetLamp", decksRoot.transform, new Vector3(-130.0f, 2.6f, 4.2f), 180f, Vector3.one);
            AddPointLight(decksRoot.transform, "PrologueLamp_B1", new Vector3(-137.0f, 6.4f, 2.4f), new Color(1.0f, 0.56f, 0.84f), 11.0f, 12.0f);
            AddPointLight(decksRoot.transform, "PrologueLamp_B2", new Vector3(-130.0f, 6.4f, 2.4f), new Color(0.45f, 0.94f, 1.0f), 11.0f, 12.0f);
            CreateHangingNeonSign(decksRoot.transform, "PrologueSign_B1", new Vector3(-133.5f, 6.8f, 4.7f), signCoral, metalMat, 1.08f);
            CreateRooftopRailingSegment(decksRoot.transform, "PrologueRailing_B", new Vector3(-136.5f, 2.6f, 4.6f), 16.5f, metalMat);

            // ==================================================================
            // 5. WIRE GAP: 03. 와이어 도약 구간 (X = -128 .. -108)
            //    Two glowing rooftop Swing Anchors suspended cleanly across the gap!
            // ==================================================================
            var anchorsRoot = new GameObject("PrologueWireAnchors");
            anchorsRoot.transform.SetParent(root.transform, false);
            AddSwingAnchor(anchorsRoot.transform, "PrologueAnchor_01", new Vector3(-121.8f, 6.8f, 0f), metalMat, beaconMat);
            AddSwingAnchor(anchorsRoot.transform, "PrologueAnchor_02", new Vector3(-114.2f, 7.1f, 0f), metalMat, beaconMat);
            // Extra anchor over Deck C for stylish aerial combat practice!
            AddSwingAnchor(anchorsRoot.transform, "PrologueAnchor_03", new Vector3(-94.0f, 7.6f, 0f), metalMat, beaconMat);
            AddSwingAnchor(anchorsRoot.transform, "PrologueAnchor_04", new Vector3(-84.0f, 7.6f, 0f), metalMat, beaconMat);

            // Soft cyan safety-net light ribbon beneath the wire gap
            var safetyGlow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            safetyGlow.name = "PrologueGap_SoftNetVisual";
            UnityEngine.Object.DestroyImmediate(safetyGlow.GetComponent<Collider>());
            safetyGlow.transform.SetParent(decksRoot.transform, false);
            safetyGlow.transform.position = new Vector3(-118.0f, -2.1f, 0.8f);
            safetyGlow.transform.localScale = new Vector3(19.5f, 0.14f, 6.0f);
            safetyGlow.GetComponent<MeshRenderer>().sharedMaterial = neonCyanMat;

            // ==================================================================
            // 6. DECK C: 04~06 네온 옥상 연습장 & 순찰 출발 게이트 (X = -108 .. -68, Y = 2.6)
            // ==================================================================
            CreateTexturedDeck(decksRoot.transform, "Prologue_DeckC_TrainingArena",
                new Vector2(-88.0f, 2.6f), 40.4f, 7.8f, 1.4f, asphaltMat, concreteMat, metalMat, neonCyanMat);

            CreateRooftopRailingSegment(decksRoot.transform, "PrologueRailing_C", new Vector3(-88.0f, 2.6f, 5.0f), 39.0f, metalMat);
            float[] deckCLamps = { -104.0f, -94.0f, -84.0f, -73.0f };
            for (int i = 0; i < deckCLamps.Length; i++)
            {
                SpawnTokyo("TokyoProp_StreetLamp", decksRoot.transform, new Vector3(deckCLamps[i], 2.6f, 4.7f), 180f, Vector3.one);
                AddPointLight(decksRoot.transform, $"PrologueLamp_C_{i}", new Vector3(deckCLamps[i], 6.6f, 2.8f),
                    (i % 2 == 0) ? new Color(0.42f, 0.94f, 1.0f) : new Color(1.0f, 0.74f, 0.42f), 11.5f, 12.5f);
            }

            Vector3 poleL = new Vector3(-105.5f, 2.6f, 4.9f);
            Vector3 poleR = new Vector3(-70.5f, 2.6f, 4.9f);
            SpawnTokyo("TokyoProp_UtilityPole", decksRoot.transform, poleL, 0f, Vector3.one * 0.92f);
            SpawnTokyo("TokyoProp_UtilityPole", decksRoot.transform, poleR, 0f, Vector3.one * 0.92f);
            CreateCatenaryCable(decksRoot.transform, "ProloguePowerLine_Top", poleL + new Vector3(0.4f, 6.0f, 0f), poleR + new Vector3(-0.4f, 6.0f, 0f), 0.75f, metalMat);
            CreateCatenaryCable(decksRoot.transform, "ProloguePowerLine_Mid", poleL + new Vector3(0.4f, 5.3f, 0f), poleR + new Vector3(-0.4f, 5.3f, 0f), 0.62f, metalMat);

            CreateHangingNeonSign(decksRoot.transform, "PrologueSign_C1", new Vector3(-100.5f, 7.2f, 5.1f), signMint, metalMat, 1.15f);
            CreateHangingNeonSign(decksRoot.transform, "PrologueSign_C2", new Vector3(-88.5f, 7.0f, 5.1f), signAmber, metalMat, 1.12f);
            CreateHangingNeonSign(decksRoot.transform, "PrologueSign_C3", new Vector3(-72.0f, 7.4f, 5.1f), signCoral, metalMat, 1.22f);

            // ==================================================================
            // 6B. DEDICATED PROLOGUE 2.5D 3-LANE PRACTICE ZONE (X = -86 .. -70, Z = 0 / 2.2 / 4.4)
            //     Dormant until Step 06 (2.5D 3-Lane), then awakens with 2.5D camera tilt + Depth Radar!
            // ==================================================================
            var depthGo = new GameObject("Prologue_25D_3LaneZone");
            depthGo.transform.SetParent(root.transform, false);
            var depthZone = depthGo.AddComponent<AlleyDepthZone>();
            depthZone.isActiveZone = false;
            depthZone.isThreeLaneArena = true;
            depthZone.lockHorizontalWallsWhenDeep = false;
            depthZone.minX = -86.5f;
            depthZone.maxX = -69.5f;
            depthZone.minZ = 0.0f;
            depthZone.maxZ = 4.4f;
            depthZone.maxAllowedY = 12.0f;
            depthZone.deckFloorY = 2.62f;
            depthZone.laneZs = new float[] { 0.0f, 2.2f, 4.4f };
            depthZone.autoShiftOnHorizontalEntry = true;
            depthZone.alleyCameraYawDeg = -16f;
            depthZone.alleyCameraPitchDeg = 15.5f;
            depthZone.alleyCameraDistance = 10.4f;
            depthZone.alleyCameraFov = 38f;

            // Subtle glowing 3-lane floor strips (FRONT=Cyan, MID=Gold, BACK=Pink) on Deck C right wing!
            float[] laneZs = { 0.0f, 2.2f, 4.4f };
            Material[] laneMats = { neonCyanMat, neonGoldMat, neonPinkMat };
            for (int l = 0; l < 3; l++)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = $"PrologueLaneStrip_{l}";
                UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.transform.SetParent(depthGo.transform, false);
                strip.transform.position = new Vector3(-78.0f, 2.63f, laneZs[l]);
                strip.transform.localScale = new Vector3(15.5f, 0.025f, 0.14f);
                strip.GetComponent<MeshRenderer>().sharedMaterial = laneMats[l];
            }

            // ==================================================================
            // 7. DEDICATED PROLOGUE TRAINING DUMMIES (Inactive until Steps 04A, 04B, 07!)
            // ==================================================================
            var enemySprites = FindExistingEnemySprites();
            var dummiesRoot = new GameObject("PrologueTrainingDummies");
            dummiesRoot.transform.SetParent(root.transform, false);

            CreatePrologueDummy(dummiesRoot.transform, "Prologue_CombatDummy_01", new Vector3(-94.0f, 4.3f, 0f),
                hp: 4, litSpriteMat, enemySprites);
            CreatePrologueDummy(dummiesRoot.transform, "Prologue_CaptureDummy_02", new Vector3(-89.5f, 4.3f, 0f),
                hp: 4, litSpriteMat, enemySprites);
            CreatePrologueDummy(dummiesRoot.transform, "Prologue_UltDummy_01", new Vector3(-76.5f, 4.4f, 0f),
                hp: 6, litSpriteMat, enemySprites);
            CreatePrologueDummy(dummiesRoot.transform, "Prologue_UltDummy_02", new Vector3(-73.0f, 4.6f, 0f),
                hp: 6, litSpriteMat, enemySprites);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Built Dedicated Prologue Training Map (X = -176 .. -66) with TokyoNightKit architecture, 3 rooftop decks, 4 wire anchors, and 2 practice dummies!";
        }

        private static void CreatePrologueDummy(Transform parent, string name, Vector3 pos, int hp,
            Material litSpriteMat, EnemySpriteSet sprites)
        {
            var d = new GameObject(name);
            d.transform.SetParent(parent, false);
            d.transform.position = pos;
            var sr = d.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 9;
            if (litSpriteMat != null) sr.sharedMaterial = litSpriteMat;

            var comp = d.AddComponent<WireDummyTarget>();
            comp.ConfigureDummy(WireDummyTarget.WeightClass.Light, aerial: true, attachOffset: Vector2.zero,
                hp: hp, patrolAmp: new Vector2(0.85f, 0.35f), patrolSpd: 1.15f, enableAI: true, firstAttackDelay: 1.6f, respawn: false);

            if (sprites.wispIdle != null && sprites.wispIdle.Length > 0)
            {
                sr.sprite = sprites.wispIdle[0];
                comp.SetAnimationSprites(sprites.wispIdle, sprites.wispTele, sprites.wispHurt);
            }
            d.SetActive(false); // Activated cleanly by PrologueDirector on Step 04A / 04B!
        }

        private static void CreateInvisibleWall(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = size;
        }

        private static void CreateRooftopStep(Transform parent, string name, Vector2 topCenter, float width,
            Func<string, Transform, Vector3, float, Vector3, GameObject> spawnTokyo, Material trimMat)
        {
            const float thickness = 0.22f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(topCenter.x, topCenter.y - thickness * 0.5f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, thickness);
            col.usedByEffector = true;

            // One-way platform effector so jumping up from underneath passes cleanly through and lands on top!
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.useOneWayGrouping = true;
            eff.surfaceArc = 160f;
            eff.useSideFriction = false;
            eff.useSideBounce = false;

            spawnTokyo("TokyoProp_RooftopDeck", go.transform,
                new Vector3(topCenter.x, topCenter.y, 0.45f), 180f,
                new Vector3(width / 4.8f, 1.0f, 0.9f));

            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "StepNeonTrim";
            UnityEngine.Object.DestroyImmediate(trim.GetComponent<Collider>());
            trim.transform.SetParent(go.transform, false);
            trim.transform.localPosition = new Vector3(0f, 0.08f, -0.58f);
            trim.transform.localScale = new Vector3(width, 0.07f, 0.08f);
            trim.GetComponent<MeshRenderer>().sharedMaterial = trimMat;
        }

        private static void CreateTexturedDeck(Transform parent, string name, Vector2 topCenter, float width, float depthZ, float zCenter,
            Material asphaltMat, Material concreteMat, Material metalMat, Material neonTrimMat)
        {
            const float thickness = 0.36f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(topCenter.x, topCenter.y - thickness * 0.5f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, thickness);

            var topRoad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topRoad.name = "AsphaltSurface";
            UnityEngine.Object.DestroyImmediate(topRoad.GetComponent<Collider>());
            topRoad.transform.SetParent(go.transform, false);
            topRoad.transform.localPosition = new Vector3(0f, 0.04f, zCenter);
            topRoad.transform.localScale = new Vector3(width, 0.28f, depthZ);
            topRoad.GetComponent<MeshRenderer>().sharedMaterial = asphaltMat;

            var apron = GameObject.CreatePrimitive(PrimitiveType.Cube);
            apron.name = "ConcreteUnderstructure";
            UnityEngine.Object.DestroyImmediate(apron.GetComponent<Collider>());
            apron.transform.SetParent(go.transform, false);
            apron.transform.localPosition = new Vector3(0f, -1.65f, zCenter);
            apron.transform.localScale = new Vector3(width - 0.4f, 3.1f, depthZ - 0.6f);
            apron.GetComponent<MeshRenderer>().sharedMaterial = concreteMat;

            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "NeonEdgeTrim";
            UnityEngine.Object.DestroyImmediate(trim.GetComponent<Collider>());
            trim.transform.SetParent(go.transform, false);
            trim.transform.localPosition = new Vector3(0f, 0.04f, zCenter - depthZ * 0.5f - 0.04f);
            trim.transform.localScale = new Vector3(width, 0.11f, 0.12f);
            trim.GetComponent<MeshRenderer>().sharedMaterial = neonTrimMat;

            int beamCount = Mathf.Max(2, Mathf.RoundToInt(width / 5.5f));
            for (int i = 0; i < beamCount; i++)
            {
                float bx = -width * 0.45f + (width * 0.90f) * (i / (float)Mathf.Max(1, beamCount - 1));
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"SupportPillar_{i:00}";
                UnityEngine.Object.DestroyImmediate(pillar.GetComponent<Collider>());
                pillar.transform.SetParent(go.transform, false);
                pillar.transform.localPosition = new Vector3(bx, -5.2f, zCenter);
                pillar.transform.localScale = new Vector3(0.55f, 8.0f, 0.55f);
                pillar.GetComponent<MeshRenderer>().sharedMaterial = metalMat;
            }
        }

        private static void CreateRooftopRailingSegment(Transform parent, string name, Vector3 baseCenter, float length, Material metalMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = baseCenter;

            float[] railYs = { 0.45f, 0.92f };
            for (int i = 0; i < railYs.Length; i++)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = $"RailBar_{i}";
                UnityEngine.Object.DestroyImmediate(bar.GetComponent<Collider>());
                bar.transform.SetParent(root.transform, false);
                bar.transform.localPosition = new Vector3(0f, railYs[i], 0f);
                bar.transform.localScale = new Vector3(length, 0.06f, 0.06f);
                bar.GetComponent<MeshRenderer>().sharedMaterial = metalMat;
            }
            int posts = Mathf.Max(3, Mathf.RoundToInt(length / 2.8f));
            for (int i = 0; i < posts; i++)
            {
                float px = -length * 0.5f + length * (i / (float)(posts - 1));
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = $"RailPost_{i:00}";
                UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = new Vector3(px, 0.48f, 0f);
                post.transform.localScale = new Vector3(0.07f, 0.96f, 0.07f);
                post.GetComponent<MeshRenderer>().sharedMaterial = metalMat;
            }
        }

        private static void CreateHangingNeonSign(Transform parent, string name, Vector3 pos, Material signMat, Material metalMat, float scale = 1f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * scale;

            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "SignFrame";
            UnityEngine.Object.DestroyImmediate(frame.GetComponent<Collider>());
            frame.transform.SetParent(root.transform, false);
            frame.transform.localScale = new Vector3(0.95f, 3.4f, 0.24f);
            frame.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "SignFace";
            UnityEngine.Object.DestroyImmediate(face.GetComponent<Collider>());
            face.transform.SetParent(root.transform, false);
            face.transform.localPosition = new Vector3(0f, 0f, -0.14f);
            face.transform.localScale = new Vector3(0.84f, 3.2f, 1f);
            face.GetComponent<MeshRenderer>().sharedMaterial = signMat;
        }

        private static void CreateFullMoonQuad(Transform parent, string name, Vector3 pos, float scale)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{TexDir}/tex_full_moon.png");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = new Color(1.0f, 0.96f, 0.86f, 0.95f);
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
            const int segs = 14;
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

        private static void AddSwingAnchor(Transform parent, string name, Vector3 pos, Material metalMat, Material beaconMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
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
            tip.transform.localScale = Vector3.one * 0.24f;
            tip.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
        }

        private static Dictionary<string, Material> LoadTokyoMaterialLibrary()
        {
            var dict = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { MatDir });
            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) dict[mat.name] = mat;
            }
            return dict;
        }

        private static Material GetMat(Dictionary<string, Material> dict, string key, Color fallbackCol, Color emission = default)
        {
            if (dict.TryGetValue(key, out var m) && m != null) return m;
            return GetOrCreatePixelMat($"Prologue_{key}", fallbackCol, emission);
        }

        private static void AssignMaterialsBySlotName(GameObject root, Dictionary<string, Material> matLib, Material fallbackMat)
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
                    next[i] = matched ?? fallbackMat;
                }
                mr.sharedMaterials = next;
            }
        }

        private static Material GetOrCreatePixelMat(string matName, Color baseCol, Color emissionCol)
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
            if (mat.HasProperty("_EmissionColor"))
            {
                if (emissionCol.maxColorComponent > 0.01f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emissionCol);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private struct EnemySpriteSet
        {
            public Sprite[] wispIdle, wispTele, wispHurt;
        }

        private static EnemySpriteSet FindExistingEnemySprites()
        {
            var set = new EnemySpriteSet();
            string dir = "Assets/MagicalGirl2D/Sprites/Enemies";
            set.wispIdle = LoadSprites($"{dir}/enemy_wisp_idle.png");
            set.wispTele = LoadSprites($"{dir}/enemy_wisp_telegraph.png");
            set.wispHurt = LoadSprites($"{dir}/enemy_wisp_hurt.png");
            return set;
        }

        private static Sprite[] LoadSprites(string path)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            var list = new List<Sprite>();
            foreach (var a in assets) if (a is Sprite sp) list.Add(sp);
            return list.OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
        }
    }
}
#endif
