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
    /// v4.0 Studio-Quality Stage 1 Skyline & 2.5D Tokyo Skybridge + Grand Moonlit Boss Helipad Builder!
    /// Uses the EXACT same HD-2D TokyoNightKit architectural FBX models, pixel-lit PBR materials,
    /// warm sodium streetlamps, vending machines, utility poles, sagging power lines, vertical neon signs,
    /// distant skyline towers, and Giant Full Moon as Zone 1 so Phase 2 & Phase 3 feel like a seamless,
    /// breathtaking continuation of midnight Tokyo!
    /// </summary>
    public static class Stage1SkylineExtender
    {
        private const string KitDir = "Assets/MagicalGirl2D/TokyoNightKit";
        private const string ModelsDir = KitDir + "/Models";
        private const string MatDir = KitDir + "/Materials";
        private const string TexDir = KitDir + "/Textures";
        private const string ExtRootName = "--- STAGE 1 SKYLINE GAUNTLET & BOSS HELIPAD ---";

        [MenuItem("Tools/MagicalGirl2D/Extend Stage 1 Skyline & 2.5D Course")]
        public static string ExtendOpenScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid()) return "No active scene!";

            // Cleanly rebuild ONLY the extension root so re-running is 100% idempotent!
            var oldExt = GameObject.Find(ExtRootName);
            if (oldExt != null) UnityEngine.Object.DestroyImmediate(oldExt);

            var extRoot = new GameObject(ExtRootName);

            // 1. Trim Zone 1 floor AND visual Road/Sidewalk cleanly at X = +31.5 (ZERO phantom floor over the abyss!)
            var floorObj = GameObject.Find("CanyonFloor_Collider2D");
            if (floorObj != null)
            {
                floorObj.transform.position = new Vector3(-2.5f, -0.5f, 0f);
                var bc = floorObj.GetComponent<BoxCollider2D>();
                if (bc != null) bc.size = new Vector2(68.0f, 1.0f); // spans X = -36.5 .. +31.5
            }
            // Trim visual RainDampAsphaltRoad & BackSidewalk so they end at EXACTLY X = +31.5 (never jutting out to +46!)
            string[] zone1FloorVisuals = { "RainDampAsphaltRoad", "BackSidewalk" };
            foreach (var vName in zone1FloorVisuals)
            {
                var vObj = GameObject.Find(vName);
                if (vObj != null)
                {
                    Vector3 vp = vObj.transform.position;
                    Vector3 vs = vObj.transform.localScale;
                    const float leftEdge = -46.0f;
                    const float rightEdge = 31.5f;
                    vObj.transform.position = new Vector3((leftEdge + rightEdge) * 0.5f, vp.y, vp.z);
                    vObj.transform.localScale = new Vector3(rightEdge - leftEdge, vs.y, vs.z);
                    EditorUtility.SetDirty(vObj);
                }
            }
            var rightWall = GameObject.Find("RightWall_2D");
            if (rightWall != null)
            {
                rightWall.transform.position = new Vector3(144.8f, 11f, 0f);
                var bc = rightWall.GetComponent<BoxCollider2D>();
                if (bc != null) bc.size = new Vector2(1.2f, 30f);
            }

            // Ensure Camera debug badge is OFF & bounds span the full stage cleanly
            var camCtrl = UnityEngine.Object.FindAnyObjectByType<MagicalGirl2DCamera>();
            if (camCtrl != null)
            {
                var soCam = new SerializedObject(camCtrl);
                soCam.FindProperty("minX").floatValue = -21.5f;
                soCam.FindProperty("maxX").floatValue = 136.0f;
                soCam.FindProperty("minY").floatValue = 1.65f;
                soCam.FindProperty("maxY").floatValue = 12.6f;
                var dbgProp = soCam.FindProperty("showCameraDebugBadge");
                if (dbgProp != null) dbgProp.boolValue = false;
                soCam.ApplyModifiedProperties();
                EditorUtility.SetDirty(camCtrl);
            }

            // Load FULL TokyoNightKit Material Library (exact same pixel-shaded brick/concrete/asphalt/neon/windows as Zone 1!)
            var matLib = LoadTokyoMaterialLibrary();
            Material litSpriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/MagicalGirl2D/Materials/PixelSpriteLit_URP.mat");
            Material concreteMat = GetMat(matLib, "Mat_ConcreteDark", new Color(0.16f, 0.17f, 0.23f));
            Material asphaltMat = GetMat(matLib, "Mat_AsphaltWet", new Color(0.11f, 0.12f, 0.18f));
            Material metalMat = GetMat(matLib, "Mat_MetalDark", new Color(0.12f, 0.14f, 0.20f));
            Material beaconMat = GetMat(matLib, "Mat_AnchorBeacon", new Color(1f, 0.92f, 0.56f), new Color(1f, 0.88f, 0.45f) * 2.2f);
            Material signAmber = GetMat(matLib, "Mat_SignAmber", Color.white);
            Material signCoral = GetMat(matLib, "Mat_SignCoral", Color.white);
            Material signMint = GetMat(matLib, "Mat_SignMint", Color.white);

            Material neonCyanMat = CreateSimplePixelMat("Stage1_NeonCyan", new Color(0.32f, 0.94f, 1f), new Color(0.35f, 1.75f, 2.2f));
            Material neonPinkMat = CreateSimplePixelMat("Stage1_NeonPink", new Color(1f, 0.36f, 0.78f), new Color(2.0f, 0.38f, 1.35f));
            Material neonGoldMat = CreateSimplePixelMat("Stage1_NeonGold", new Color(1f, 0.84f, 0.34f), new Color(2.0f, 1.45f, 0.30f));
            Material abyssMistMat = CreateSimplePixelMat("Stage1_AbyssMist", new Color(0.05f, 0.02f, 0.10f), new Color(0.14f, 0.02f, 0.12f));

            GameObject SpawnTokyo(string fbxName, Transform parent, Vector3 pos, float rotY, Vector3 scale)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsDir}/{fbxName}.fbx");
                if (asset == null)
                {
                    Debug.LogWarning($"[Stage1SkylineExtender] Missing model: {fbxName}.fbx");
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
            // 2. NIGHTMARE ABYSS CHASM MIST + HAZARD (X = 32 .. 104)
            // ==================================================================
            var abyssGo = new GameObject("SkylineAbyssHazard");
            abyssGo.transform.SetParent(extRoot.transform, false);
            var hazard = abyssGo.AddComponent<SkylineAbyssHazard>();
            hazard.abyssStartX = 32.1f;
            hazard.abyssEndX = 160.0f;
            hazard.abyssTriggerY = -1.15f;
            hazard.fallDamage = 1;
            hazard.bossApproachWarpX = 94.0f;
            hazard.bossMapWarpPos = new Vector3(110.0f, 5.85f, 0f);

            // Glowing Crimson-Gold Cliff Caution Curb right at X = +31.5 so the drop-off is 100% unmistakable!
            var cliffCurb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cliffCurb.name = "AbyssCliffEdgeCurb";
            UnityEngine.Object.DestroyImmediate(cliffCurb.GetComponent<Collider>());
            cliffCurb.transform.SetParent(abyssGo.transform, false);
            cliffCurb.transform.position = new Vector3(31.42f, 0.04f, 0.6f);
            cliffCurb.transform.localScale = new Vector3(0.28f, 0.14f, 8.8f);
            cliffCurb.GetComponent<MeshRenderer>().sharedMaterial = neonPinkMat;

            var cliffWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cliffWall.name = "AbyssCliffDropFace";
            UnityEngine.Object.DestroyImmediate(cliffWall.GetComponent<Collider>());
            cliffWall.transform.SetParent(abyssGo.transform, false);
            cliffWall.transform.position = new Vector3(31.15f, -2.2f, 0.6f);
            cliffWall.transform.localScale = new Vector3(0.70f, 4.4f, 8.8f);
            cliffWall.GetComponent<MeshRenderer>().sharedMaterial = concreteMat;

            var mistPlane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mistPlane.name = "AbyssNightmareMist_Visual";
            UnityEngine.Object.DestroyImmediate(mistPlane.GetComponent<Collider>());
            mistPlane.transform.SetParent(abyssGo.transform, false);
            mistPlane.transform.position = new Vector3(68.0f, -4.6f, 1.8f);
            mistPlane.transform.localScale = new Vector3(72.6f, 0.45f, 16.0f);
            mistPlane.GetComponent<MeshRenderer>().sharedMaterial = abyssMistMat;

            for (float mx = 38f; mx <= 98f; mx += 15f)
            {
                AddPointLight(abyssGo.transform, $"AbyssGlowLight_{mx:F0}", new Vector3(mx, -2.6f, -0.5f),
                    new Color(0.85f, 0.12f, 0.36f), 4.2f, 8.5f);
            }

            // ==================================================================
            // 3. REAL HD-2D TOKYO/SEOUL SKYLINE ARCHITECTURE (X = 38 .. 152)
            //    Dense authentic Tokyo buildings + distant towers + neon bounce lights + Giant Full Moon!
            // ==================================================================
            var archRoot = new GameObject("TokyoSkylineArchitecture");
            archRoot.transform.SetParent(extRoot.transform, false);

            var midBuildings = new (string fbx, float x, float y, float z, float scaleY)[]
            {
                // Zone 2A High-Altitude Wire Chasm Canyon (X = 38 .. 56)
                ("TokyoBldg_OfficeC",     39.2f, -1.6f, 7.2f, 1.06f),
                ("TokyoBldg_NarrowShopD", 45.2f, -1.2f, 6.5f, 1.04f),
                ("TokyoBldg_ApartmentB",  51.0f, -1.4f, 7.0f, 1.12f),
                ("TokyoBldg_CommercialA", 57.2f, -1.0f, 6.8f, 1.14f),

                // Zone 2B 2.5D Tokyo Neon Skybridge Backdrop (X = 63 .. 74)
                ("TokyoBldg_OfficeC",     63.8f,  0.4f, 8.8f, 1.16f),
                ("TokyoBldg_NarrowShopD", 70.2f,  0.6f, 8.4f, 1.12f),

                // Zone 2C Rising Skyline Ascent (X = 76 .. 103)
                ("TokyoBldg_ApartmentB",  76.8f, -0.6f, 6.8f, 1.20f),
                ("TokyoBldg_CommercialA", 83.2f, -0.4f, 6.6f, 1.24f),
                ("TokyoBldg_OfficeC",     89.8f,  0.0f, 7.2f, 1.28f),
                ("TokyoBldg_NarrowShopD", 96.0f,  0.4f, 6.6f, 1.26f),
                ("TokyoBldg_CommercialA",102.2f,  0.8f, 6.8f, 1.30f),

                // Zone 3 Grand Boss Helipad Flanking Skyscrapers (open sky-gap at X = 117..131 for Giant Moon!)
                ("TokyoBldg_OfficeC",    109.0f,  1.2f, 8.2f, 1.32f),
                ("TokyoBldg_ApartmentB", 115.2f,  1.0f, 9.2f, 1.24f),
                // --- Dramatic Moonlit Center Sky-Gap behind Empress Boss (X = 117..131) ---
                ("TokyoBldg_ApartmentB", 133.2f,  1.0f, 9.2f, 1.26f),
                ("TokyoBldg_CommercialA",139.6f,  1.2f, 8.2f, 1.34f),
                ("TokyoBldg_OfficeC",    146.5f,  0.8f, 7.8f, 1.30f),
            };
            foreach (var b in midBuildings)
            {
                SpawnTokyo(b.fbx, archRoot.transform, new Vector3(b.x, b.y, b.z), 180f, new Vector3(1.02f, b.scaleY, 1.0f));
            }

            // Distant Tokyo Skyline Towers (Z = 21 .. 29) giving rich parallax city depth all the way to Boss!
            for (float fx = 40f; fx <= 154f; fx += 11.2f)
            {
                // Keep clean open silhouette right behind the Giant Full Moon (X = 120..128)
                if (fx >= 120f && fx <= 128f) continue;
                int idx = Mathf.RoundToInt(fx);
                float sy = 1.05f + (idx % 3) * 0.24f;
                float fz = (idx % 2 == 0) ? 22.5f : 28.5f;
                SpawnTokyo("TokyoSkyline_TowerFar", archRoot.transform, new Vector3(fx, -0.8f, fz), 180f, new Vector3(1.15f, sy, 1.0f));
            }

            // Giant Luminous Full Moon Sprite (exact same high-detail moon texture as Zone 1!) behind Boss Arena!
            CreateFullMoonQuad(archRoot.transform, "BossArena_GiantFullMoon", new Vector3(124.0f, 14.8f, 36.0f), scale: 14.5f);

            // Warm Amber / Mint / Coral Urban Neon Bounce Lights along Phase 2 & 3 buildings!
            var urbanLights = new (Vector3 pos, Color col, float intensity)[]
            {
                (new Vector3(42.0f, 6.2f, 2.8f), new Color(1.0f, 0.72f, 0.34f), 9.5f),
                (new Vector3(52.0f, 7.0f, 2.8f), new Color(0.36f, 0.94f, 0.84f), 9.0f),
                (new Vector3(61.5f, 7.6f, 2.4f), new Color(1.0f, 0.72f, 0.36f), 11.0f),
                (new Vector3(68.5f, 7.6f, 2.4f), new Color(1.0f, 0.40f, 0.62f), 10.5f),
                (new Vector3(81.0f, 7.6f, 2.8f), new Color(1.0f, 0.74f, 0.36f), 10.0f),
                (new Vector3(92.0f, 8.2f, 2.8f), new Color(0.40f, 0.92f, 1.0f), 10.0f),
                (new Vector3(101.5f, 8.4f, 2.8f), new Color(1.0f, 0.44f, 0.62f), 10.0f),
            };
            for (int i = 0; i < urbanLights.Length; i++)
            {
                AddPointLight(archRoot.transform, $"SkylineNeonBounce_{i:00}", urbanLights[i].pos, urbanLights[i].col, urbanLights[i].intensity, 12.0f);
            }

            // ==================================================================
            // 4. REAL TOKYO LAUNCH ROOFTOPS & MID-CHASM STEPPING DECKS!
            // ==================================================================
            var decksRoot = new GameObject("TokyoSkylineDecks");
            decksRoot.transform.SetParent(extRoot.transform, false);

            // Launch Deck at Zone 1 Right Edge (X = 28.5, Y = 3.0)
            CreateTokyoRooftopPlatform(decksRoot.transform, "SkylineLaunch_Deck", new Vector2(28.5f, 3.0f), 5.4f, SpawnTokyo, signMint, metalMat);
            // Mid-Chasm Rest / Parkour Balcony (X = 45.2, Y = 3.2) — with warm streetlamp & railing!
            CreateTokyoRooftopPlatform(decksRoot.transform, "ChasmMid_RooftopBalcony", new Vector2(45.2f, 3.2f), 4.6f, SpawnTokyo, signAmber, metalMat);
            // Zone 2C Elevated Neon Overlook (X = 88.0, Y = 4.3) — breaks up the long ascent nicely!
            CreateTokyoRooftopPlatform(decksRoot.transform, "AscentMid_RooftopBalcony", new Vector2(88.0f, 4.3f), 4.6f, SpawnTokyo, signCoral, metalMat);

            // ==================================================================
            // 5. ZONE 2B: 2.5D PERSPECTIVE TOKYO NEON SKYBRIDGE (X = 58 .. 72, Y = 4.6, Z = 0 .. 4.8)
            //    Textured Wet Asphalt Deck + Steel Trusses + Streetlamps + Vending Machine + Utility Poles + Power Lines!
            // ==================================================================
            var bridgeRoot = new GameObject("Zone2B_25D_NeonSkybridge");
            bridgeRoot.transform.SetParent(extRoot.transform, false);
            CreateTexturedSkybridgeDeck(bridgeRoot.transform, "Skybridge_Deck", new Vector2(65.0f, 4.6f), 14.4f, 5.8f, 2.2f,
                asphaltMat, concreteMat, metalMat, neonCyanMat);

            var zone25 = bridgeRoot.AddComponent<AlleyDepthZone>();
            zone25.isActiveZone = true;
            zone25.isThreeLaneArena = true;
            zone25.lockHorizontalWallsWhenDeep = false;
            zone25.minX = 58.0f;
            zone25.maxX = 72.0f;
            zone25.minZ = 0.0f;
            zone25.maxZ = 4.4f;
            zone25.maxAllowedY = 12.5f;
            zone25.deckFloorY = 4.6f;
            zone25.laneZs = new float[] { 0.0f, 2.2f, 4.4f };
            zone25.autoShiftOnHorizontalEntry = true;
            zone25.alleyCameraYawDeg = -17f;
            zone25.alleyCameraPitchDeg = 16.0f;
            zone25.alleyCameraDistance = 10.6f;
            zone25.alleyCameraFov = 38f;

            // Attach Phase 2B Signature 2.5D 3-Lane Depth Gimmick Controller!
            var bridgeGimmick = bridgeRoot.AddComponent<DepthLaneGimmickController>();
            bridgeGimmick.bridgeMinX = 58.0f;
            bridgeGimmick.bridgeMaxX = 72.0f;
            bridgeGimmick.deckFloorY = 4.62f;
            bridgeGimmick.gateBarrierX = 72.25f;
            bridgeGimmick.laneZs = new float[] { 0.0f, 2.2f, 4.4f };

            // Real Tokyo Urban Street Props lining the back walkway of the 2.5D Skybridge!
            SpawnTokyo("TokyoProp_VendingMachine", bridgeRoot.transform, new Vector3(65.0f, 4.6f, 4.5f), 180f, Vector3.one);
            AddPointLight(bridgeRoot.transform, "BridgeVendingGlow", new Vector3(65.0f, 5.8f, 3.5f), new Color(0.75f, 0.94f, 1.0f), 6.0f, 7.5f);

            float[] bridgeLampXs = { 59.6f, 65.0f, 70.4f };
            for (int i = 0; i < bridgeLampXs.Length; i++)
            {
                SpawnTokyo("TokyoProp_StreetLamp", bridgeRoot.transform, new Vector3(bridgeLampXs[i], 4.6f, 4.7f), 180f, Vector3.one);
                AddPointLight(bridgeRoot.transform, $"BridgeLampLight_{i}", new Vector3(bridgeLampXs[i], 8.2f, 3.2f),
                    (i == 1) ? new Color(0.42f, 0.94f, 1.0f) : new Color(1.0f, 0.74f, 0.38f), 11.5f, 11.5f);
            }

            // Tokyo Utility Poles + Sagging Overhead Power Lines across the Skybridge!
            Vector3 pLeft = new Vector3(58.4f, 4.6f, 4.9f);
            Vector3 pRight = new Vector3(71.6f, 4.6f, 4.9f);
            SpawnTokyo("TokyoProp_UtilityPole", bridgeRoot.transform, pLeft, 0f, Vector3.one * 0.9f);
            SpawnTokyo("TokyoProp_UtilityPole", bridgeRoot.transform, pRight, 0f, Vector3.one * 0.9f);
            CreateCatenaryCable(bridgeRoot.transform, "BridgePowerLine_Upper", pLeft + new Vector3(0.4f, 5.9f, 0f), pRight + new Vector3(-0.4f, 5.9f, 0f), 0.55f, metalMat);
            CreateCatenaryCable(bridgeRoot.transform, "BridgePowerLine_Lower", pLeft + new Vector3(0.4f, 5.3f, 0f), pRight + new Vector3(-0.4f, 5.3f, 0f), 0.45f, metalMat);

            // Hanging Japanese Neon Signboards framing the Skybridge depth!
            CreateHangingNeonSign(bridgeRoot.transform, "BridgeNeonSign_Left", new Vector3(60.6f, 7.8f, 4.75f), signMint, metalMat);
            CreateHangingNeonSign(bridgeRoot.transform, "BridgeNeonSign_Right", new Vector3(69.4f, 7.8f, 4.75f), signCoral, metalMat);

            // ==================================================================
            // 6. ZONE 3: GRAND TOKYO SKYSCRAPER BOSS HELIPAD ARENA (X = 104 .. 144, Y = 5.2)
            //    Wet-Asphalt Helipad + Golden "H" Circle Emblem + Guardrails + Streetlamps + Vertical Neon Towers!
            // ==================================================================
            var bossArenaRoot = new GameObject("Zone3_BossHelipadArena");
            bossArenaRoot.transform.SetParent(extRoot.transform, false);
            CreateTexturedSkybridgeDeck(bossArenaRoot.transform, "BossHelipad_Deck", new Vector2(124.0f, 5.2f), 40.0f, 8.2f, 2.0f,
                asphaltMat, concreteMat, metalMat, neonGoldMat);

            // Dormant 2.5D Dimensional Arena Zone on Boss Helipad — Awakens at Boss Phase 2 (<= 50% HP)!
            var bossDepthZone = bossArenaRoot.AddComponent<AlleyDepthZone>();
            bossDepthZone.isActiveZone = false;
            bossDepthZone.isThreeLaneArena = true;
            bossDepthZone.lockHorizontalWallsWhenDeep = false;
            bossDepthZone.minX = 104.5f;
            bossDepthZone.maxX = 143.5f;
            bossDepthZone.minZ = 0.0f;
            bossDepthZone.maxZ = 4.4f;
            bossDepthZone.maxAllowedY = 16.5f;
            bossDepthZone.deckFloorY = 5.22f;
            bossDepthZone.laneZs = new float[] { 0.0f, 2.2f, 4.4f };
            bossDepthZone.autoShiftOnHorizontalEntry = true;
            bossDepthZone.alleyCameraYawDeg = -11.5f;
            bossDepthZone.alleyCameraPitchDeg = 13.0f;
            bossDepthZone.alleyCameraDistance = 15.2f;
            bossDepthZone.alleyCameraFov = 42f;

            // Glowing Golden Helipad "H" Emblem + Octagonal Landing Ring right on the center of the Rooftop Deck!
            CreateHelipadEmblem(bossArenaRoot.transform, new Vector3(124.0f, 5.22f, 1.4f), neonGoldMat);

            // Steel Rooftop Safety Guardrails along the back edge (Z = 5.6) + Perimeter Streetlamps!
            CreateRooftopRailingSegment(bossArenaRoot.transform, "HelipadBackRailing", new Vector3(124.0f, 5.2f, 5.6f), 38.5f, metalMat);

            float[] helipadLampXs = { 106.5f, 115.5f, 132.5f, 141.5f };
            for (int i = 0; i < helipadLampXs.Length; i++)
            {
                SpawnTokyo("TokyoProp_StreetLamp", bossArenaRoot.transform, new Vector3(helipadLampXs[i], 5.2f, 5.4f), 180f, Vector3.one * 1.08f);
                AddPointLight(bossArenaRoot.transform, $"HelipadLampLight_{i}", new Vector3(helipadLampXs[i], 9.2f, 3.6f),
                    (i == 1 || i == 2) ? new Color(1.0f, 0.80f, 0.42f) : new Color(0.45f, 0.88f, 1.0f), 13.5f, 14.0f);
            }

            // Iconic Vertical Japanese Neon Sign Towers framing the Left & Right edges of the Boss Arena!
            CreateHangingNeonSign(bossArenaRoot.transform, "BossArenaSign_L1", new Vector3(106.2f, 9.6f, 5.8f), signCoral, metalMat, 1.35f);
            CreateHangingNeonSign(bossArenaRoot.transform, "BossArenaSign_L2", new Vector3(111.5f, 8.6f, 6.2f), signAmber, metalMat, 1.15f);
            CreateHangingNeonSign(bossArenaRoot.transform, "BossArenaSign_R1", new Vector3(136.5f, 8.6f, 6.2f), signMint, metalMat, 1.15f);
            CreateHangingNeonSign(bossArenaRoot.transform, "BossArenaSign_R2", new Vector3(141.8f, 9.6f, 5.8f), signCoral, metalMat, 1.35f);

            // Rooftop Vending Machine & Utility Poles near Boss Entrance (gives cozy Tokyo rooftop authenticity!)
            SpawnTokyo("TokyoProp_VendingMachine", bossArenaRoot.transform, new Vector3(107.6f, 5.2f, 4.9f), 180f, Vector3.one);
            SpawnTokyo("TokyoProp_UtilityPole", bossArenaRoot.transform, new Vector3(105.0f, 5.2f, 5.6f), 0f, Vector3.one);
            SpawnTokyo("TokyoProp_UtilityPole", bossArenaRoot.transform, new Vector3(143.0f, 5.2f, 5.6f), 0f, Vector3.one);

            // Dramatic Center Moonlit Rim Spotlight over Boss Center
            AddPointLight(bossArenaRoot.transform, "HelipadCenterMoonGlow", new Vector3(124.0f, 11.2f, 1.5f),
                new Color(0.86f, 0.90f, 1.0f), 15.0f, 18.0f);

            // ==================================================================
            // 7. HIGH-ALTITUDE SWING ANCHORS across Zone 1 Launch -> Zone 2 -> Zone 3 Boss Arena!
            // ==================================================================
            var anchorsRoot = new GameObject("SkylineSwingAnchors");
            anchorsRoot.transform.SetParent(extRoot.transform, false);
            Vector3[] anchorPositions = {
                // Zone 1 -> Zone 2A Chasm (X = 29..56)
                new Vector3(29.8f, 7.2f, 0f),
                new Vector3(33.5f, 7.8f, 0f),
                new Vector3(39.2f, 9.2f, 0f),
                new Vector3(45.2f, 8.0f, 0f),
                new Vector3(50.8f, 9.6f, 0f),
                new Vector3(56.2f, 8.6f, 0f),
                // Zone 2B 2.5D Skybridge overhead anchors (X = 58..72)
                new Vector3(62.0f, 9.8f, 0f),
                new Vector3(68.2f, 9.8f, 0f),
                // Zone 2C Rising Wire Ascent to Boss Helipad (X = 72..104)
                new Vector3(75.5f, 9.2f, 0f),
                new Vector3(81.8f, 10.6f, 0f),
                new Vector3(88.2f, 9.6f, 0f),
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

            // ==================================================================
            // 8. MID-AIR SKYLINE GAUNTLET ENEMIES
            // ==================================================================
            var enemySprites = FindExistingEnemySprites();
            var gauntletEnemiesRoot = new GameObject("SkylineGauntletEnemies");
            gauntletEnemiesRoot.transform.SetParent(extRoot.transform, false);

            var gauntletSpecs = new (string name, Vector2 pos, WireDummyTarget.WeightClass w, Vector2 patrol)[]
            {
                ("Gauntlet_Wisp_01",  new Vector2(41.5f, 5.4f), WireDummyTarget.WeightClass.Light, new Vector2(1.4f, 0.5f)),
                ("Gauntlet_Heavy_01", new Vector2(49.5f, 6.2f), WireDummyTarget.WeightClass.Heavy, new Vector2(0f, 0.6f)),
                ("Gauntlet_Wisp_02",  new Vector2(65.0f, 7.2f), WireDummyTarget.WeightClass.Light, new Vector2(2.2f, 0.4f)),
                ("Gauntlet_Wisp_03",  new Vector2(78.5f, 6.6f), WireDummyTarget.WeightClass.Light, new Vector2(1.4f, 0.7f)),
                ("Gauntlet_Heavy_02", new Vector2(85.5f, 7.6f), WireDummyTarget.WeightClass.Heavy, new Vector2(0f, 0.7f)),
                ("Gauntlet_Wisp_04",  new Vector2(93.5f, 7.4f), WireDummyTarget.WeightClass.Light, new Vector2(1.6f, 0.6f)),
                ("Gauntlet_Heavy_03", new Vector2(99.5f, 8.2f), WireDummyTarget.WeightClass.Heavy, new Vector2(0f, 0.5f)),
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
            return $"Rebuilt Stage 1 Phase 2 & 3 with REAL TokyoNightKit! MidBuildings={midBuildings.Length}, Anchors={anchorPositions.Length}, Enemies={gauntletSpecs.Length}.";
        }

        // ======================================================================
        // ARCHITECTURAL & PROP HELPERS
        // ======================================================================

        private static void CreateTokyoRooftopPlatform(Transform parent, string name, Vector2 topCenter, float width,
            Func<string, Transform, Vector3, float, Vector3, GameObject> spawnTokyo, Material signMat, Material metalMat)
        {
            const float thickness = 0.28f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(topCenter.x, topCenter.y - thickness * 0.5f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, thickness);

            spawnTokyo("TokyoProp_RooftopDeck", go.transform,
                new Vector3(topCenter.x, topCenter.y, 0.5f), 180f,
                new Vector3(width / 4.8f, 1.0f, 1.0f));

            // Cozy Tokyo rooftop streetlamp + vertical neon sign on the far corner!
            spawnTokyo("TokyoProp_StreetLamp", go.transform, new Vector3(topCenter.x + width * 0.36f, topCenter.y, 1.55f), 180f, Vector3.one * 0.88f);
            AddPointLight(go.transform, $"{name}_LampGlow", new Vector3(topCenter.x + width * 0.36f, topCenter.y + 3.2f, 0.6f),
                new Color(1.0f, 0.76f, 0.40f), 9.0f, 9.5f);
            CreateHangingNeonSign(go.transform, $"{name}_Sign", new Vector3(topCenter.x - width * 0.38f, topCenter.y + 2.4f, 1.65f), signMat, metalMat, 0.78f);
        }

        private static void CreateTexturedSkybridgeDeck(Transform parent, string name, Vector2 topCenter, float width, float depthZ, float zCenter,
            Material asphaltMat, Material concreteMat, Material metalMat, Material neonTrimMat)
        {
            const float thickness = 0.65f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(topCenter.x, topCenter.y - thickness * 0.5f, 0f);
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(width, thickness);

            // Top rain-damp Tokyo asphalt deck surface
            var topSlab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topSlab.name = "WetAsphaltSurface";
            UnityEngine.Object.DestroyImmediate(topSlab.GetComponent<Collider>());
            topSlab.transform.SetParent(go.transform, false);
            topSlab.transform.localPosition = new Vector3(0f, 0.12f, zCenter);
            topSlab.transform.localScale = new Vector3(width, 0.40f, depthZ);
            topSlab.GetComponent<MeshRenderer>().sharedMaterial = asphaltMat;

            // Architectural dark-concrete under-girder slab
            var subSlab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            subSlab.name = "ConcreteUnderDeck";
            UnityEngine.Object.DestroyImmediate(subSlab.GetComponent<Collider>());
            subSlab.transform.SetParent(go.transform, false);
            subSlab.transform.localPosition = new Vector3(0f, -0.42f, zCenter + 0.15f);
            subSlab.transform.localScale = new Vector3(width - 0.3f, 0.72f, depthZ - 0.3f);
            subSlab.GetComponent<MeshRenderer>().sharedMaterial = concreteMat;

            // Industrial dark-steel support columns plunging into the night abyss below
            int colCount = Mathf.Max(2, Mathf.RoundToInt(width / 10f) + 1);
            for (int i = 0; i < colCount; i++)
            {
                float t = colCount == 1 ? 0.5f : i / (float)(colCount - 1);
                float cx = Mathf.Lerp(-width * 0.44f, width * 0.44f, t);
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"SteelPillar_{i}";
                UnityEngine.Object.DestroyImmediate(pillar.GetComponent<Collider>());
                pillar.transform.SetParent(go.transform, false);
                pillar.transform.localPosition = new Vector3(cx, -5.2f, zCenter + 0.4f);
                pillar.transform.localScale = new Vector3(0.85f, 9.2f, depthZ * 0.55f);
                pillar.GetComponent<MeshRenderer>().sharedMaterial = metalMat;
            }

            // Crisp luminous front curb strip (helps player read platform ledges cleanly in aerial combat!)
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "NeonEdgeTrim";
            UnityEngine.Object.DestroyImmediate(trim.GetComponent<Collider>());
            trim.transform.SetParent(go.transform, false);
            trim.transform.localPosition = new Vector3(0f, 0.24f, zCenter - depthZ * 0.5f - 0.04f);
            trim.transform.localScale = new Vector3(width, 0.09f, 0.09f);
            trim.GetComponent<MeshRenderer>().sharedMaterial = neonTrimMat;
        }

        private static void CreateHelipadEmblem(Transform parent, Vector3 center, Material goldMat)
        {
            var root = new GameObject("Helipad_H_Emblem");
            root.transform.SetParent(parent, false);
            root.transform.position = center;

            // Giant "H" landing bars
            CreateFlatBar(root.transform, "H_Left",  new Vector3(-1.35f, 0f, 0f), new Vector3(0.32f, 0.04f, 2.8f), goldMat);
            CreateFlatBar(root.transform, "H_Right", new Vector3( 1.35f, 0f, 0f), new Vector3(0.32f, 0.04f, 2.8f), goldMat);
            CreateFlatBar(root.transform, "H_Mid",   new Vector3( 0.00f, 0f, 0f), new Vector3(2.85f, 0.04f, 0.34f), goldMat);

            // Illuminated 16-segment outer octagonal landing circle!
            const int segs = 16;
            const float radius = 3.15f;
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = $"RingSeg_{i:00}";
                UnityEngine.Object.DestroyImmediate(seg.GetComponent<Collider>());
                seg.transform.SetParent(root.transform, false);
                seg.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius * 0.72f);
                seg.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                seg.transform.localScale = new Vector3(0.24f, 0.04f, 1.05f);
                seg.GetComponent<MeshRenderer>().sharedMaterial = goldMat;
            }
        }

        private static void CreateFlatBar(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateRooftopRailingSegment(Transform parent, string name, Vector3 centerBase, float width, Material metalMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = centerBase;

            CreateFlatBar(root.transform, "TopRail", new Vector3(0f, 1.05f, 0f), new Vector3(width, 0.07f, 0.07f), metalMat);
            CreateFlatBar(root.transform, "MidRail", new Vector3(0f, 0.56f, 0f), new Vector3(width, 0.05f, 0.05f), metalMat);

            int posts = Mathf.Max(3, Mathf.RoundToInt(width / 2.6f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = Mathf.Lerp(-width * 0.5f, width * 0.5f, i / (float)(posts - 1));
                CreateFlatBar(root.transform, $"Post_{i:00}", new Vector3(x, 0.54f, 0f), new Vector3(0.07f, 1.08f, 0.07f), metalMat);
            }
        }

        private static void CreateHangingNeonSign(Transform parent, string name, Vector3 pos, Material signMat, Material metalMat, float scale = 1.0f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * scale;

            // Dark steel sign casing
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "SignFrame";
            UnityEngine.Object.DestroyImmediate(frame.GetComponent<Collider>());
            frame.transform.SetParent(root.transform, false);
            frame.transform.localScale = new Vector3(0.95f, 3.4f, 0.24f);
            frame.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

            // Glowing Japanese vertical neon front face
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
            string moonPath = $"{TexDir}/tex_full_moon.png";
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(moonPath);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = new Color(1.0f, 0.96f, 0.86f, 0.96f);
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
            tip.transform.localScale = Vector3.one * 0.20f;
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
            return CreateSimplePixelMat($"Stage1_{key}", fallbackCol, emission);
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
            public Sprite[] maskIdle, maskTele, maskHurt;
        }

        private static EnemySpriteSet FindExistingEnemySprites()
        {
            var set = new EnemySpriteSet();
            string dir = "Assets/MagicalGirl2D/Sprites/Enemies";
            set.wispIdle = LoadSprites($"{dir}/enemy_wisp_idle.png");
            set.wispTele = LoadSprites($"{dir}/enemy_wisp_telegraph.png");
            set.wispHurt = LoadSprites($"{dir}/enemy_wisp_hurt.png");
            set.maskIdle = LoadSprites($"{dir}/enemy_mask_idle.png");
            set.maskTele = LoadSprites($"{dir}/enemy_mask_telegraph.png");
            set.maskHurt = LoadSprites($"{dir}/enemy_mask_hurt.png");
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
