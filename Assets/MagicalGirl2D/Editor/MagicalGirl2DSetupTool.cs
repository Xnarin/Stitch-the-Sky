#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MagicalGirl2D.Editor
{
    public static class MagicalGirl2DSetupTool
    {
        private const string RootDir = "Assets/MagicalGirl2D";
        private const string SpritesDir = RootDir + "/Sprites";
        private const string AnimsDir = RootDir + "/Animations";
        private const string AnimatorsDir = RootDir + "/Animators";
        private const string PrefabsDir = RootDir + "/Prefabs";
        private const string ScenesDir = RootDir + "/Scenes";

        private const int CellW = 208;
        private const int CellH = 248;
        private const float Ppu = 192f;
        private static readonly Vector2 PivotNorm = new Vector2(0.5f, 10f / 248f);

        private struct AnimDef
        {
            public string Name;
            public int Frames;
            public int Fps;
            public bool Loop;
            public AnimDef(string name, int frames, int fps, bool loop)
            {
                Name = name; Frames = frames; Fps = fps; Loop = loop;
            }
        }

        private static readonly AnimDef[] BeforeDefs =
        {
            new AnimDef("idle",       6,  7, true),
            new AnimDef("walk",       8, 10, true),
            new AnimDef("run",        8, 12, true),
            new AnimDef("jump",       6, 10, false),
            new AnimDef("fall",       4, 10, true),
            new AnimDef("land",       4, 10, false),
            new AnimDef("dash",       4, 14, false),
            new AnimDef("wall_slide", 4,  8, true),
            new AnimDef("attack",     8, 12, false),
            new AnimDef("hurt",       4, 10, false),
            new AnimDef("down",       6, 10, false),
            new AnimDef("victory",    6, 10, false),
            new AnimDef("transform",  8, 10, false),
        };

        private static readonly AnimDef[] AfterDefs =
        {
            new AnimDef("idle",       6,  7, true),
            new AnimDef("walk",       8, 10, true),
            new AnimDef("run",        8, 12, true),
            new AnimDef("jump",       6, 10, false),
            new AnimDef("fall",       4, 10, true),
            new AnimDef("land",       4, 10, false),
            new AnimDef("dash",       4, 14, false),
            new AnimDef("wall_slide", 4,  8, true),
            new AnimDef("attack",     8, 12, false),
            new AnimDef("air_attack", 6, 12, false),
            new AnimDef("wire_pull",  8, 12, false),
            new AnimDef("wire_shoot", 4, 14, false),
            new AnimDef("wire_swing", 6, 10, true),
            new AnimDef("wire_zip",   4, 12, true),
            new AnimDef("hurt",       4, 10, false),
            new AnimDef("down",       6, 10, false),
            new AnimDef("victory",    6, 10, false),
            new AnimDef("transform",  8, 10, false),
            new AnimDef("hover",      6,  8, true),
            new AnimDef("fly",        6, 10, true),
        };

        private static readonly AnimDef[] BackLocoDefs =
        {
            new AnimDef("idle", 6,  7, true),
            new AnimDef("walk", 8, 10, true),
            new AnimDef("run",  8, 12, true),
        };

        private static readonly string[] Dirs = { "45deg", "side", "front" };
        private static readonly string[] BackDirs = { "back_45deg", "back" };

        [MenuItem("Tools/MagicalGirl2D/Build All (Slice, Clips, Animators, Prefab & Demo Scene)")]
        public static void BuildAll()
        {
            EnsureFolders();

            Debug.Log("[MagicalGirl2D] Step 1/5: Slicing all 111 sprite strips + 14 HUD portraits (Point, Uncompressed)...");
            SliceStripsForDirs("Before", "before", BeforeDefs, Dirs);
            SliceStripsForDirs("After",  "after",  AfterDefs,  Dirs);
            SliceStripsForDirs("Before", "before", BackLocoDefs, BackDirs);
            SliceStripsForDirs("After",  "after",  BackLocoDefs, BackDirs);
            ConfigureAllPortraits();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[MagicalGirl2D] Step 2/5: Creating all 111 Animation Clips (.anim)...");
            var beforeClips = CreateClipsForForm("Before", "before", BeforeDefs, Dirs);
            var afterClips  = CreateClipsForForm("After",  "after",  AfterDefs,  Dirs);
            var beforeBackClips = CreateClipsForForm("Before", "before", BackLocoDefs, BackDirs);
            var afterBackClips  = CreateClipsForForm("After",  "after",  BackLocoDefs, BackDirs);

            // Merge fallback non-loco clips into back dicts so OverrideControllers have 0 null action clips
            MergeFallbackClips(beforeBackClips["back_45deg"], beforeClips["45deg"]);
            MergeFallbackClips(beforeBackClips["back"],       beforeClips["45deg"]);
            MergeFallbackClips(afterBackClips["back_45deg"],  afterClips["45deg"]);
            MergeFallbackClips(afterBackClips["back"],        afterClips["45deg"]);

            Debug.Log("[MagicalGirl2D] Step 3/5: Building Base AnimatorController + 10 OverrideControllers (Full 8-Dir)...");
            var baseCtrl = BuildBaseAnimatorController(afterClips["45deg"]);
            var aocBefore45     = CreateOverrideController("AOC_Before_45deg",  baseCtrl, beforeClips["45deg"],           afterClips["45deg"]);
            var aocBeforeSide   = CreateOverrideController("AOC_Before_Side",   baseCtrl, beforeClips["side"],            afterClips["45deg"]);
            var aocBeforeFront  = CreateOverrideController("AOC_Before_Front",  baseCtrl, beforeClips["front"],           afterClips["45deg"]);
            var aocBeforeBack45 = CreateOverrideController("AOC_Before_Back45", baseCtrl, beforeBackClips["back_45deg"],  afterClips["45deg"]);
            var aocBeforeBack   = CreateOverrideController("AOC_Before_Back",   baseCtrl, beforeBackClips["back"],        afterClips["45deg"]);

            var aocAfter45      = CreateOverrideController("AOC_After_45deg",   baseCtrl, afterClips["45deg"],            afterClips["45deg"]);
            var aocAfterSide    = CreateOverrideController("AOC_After_Side",    baseCtrl, afterClips["side"],             afterClips["45deg"]);
            var aocAfterFront   = CreateOverrideController("AOC_After_Front",   baseCtrl, afterClips["front"],            afterClips["45deg"]);
            var aocAfterBack45  = CreateOverrideController("AOC_After_Back45",  baseCtrl, afterBackClips["back_45deg"],   afterClips["45deg"]);
            var aocAfterBack    = CreateOverrideController("AOC_After_Back",    baseCtrl, afterBackClips["back"],         afterClips["45deg"]);

            Debug.Log("[MagicalGirl2D] Step 4/5: Updating MagicalGirl2D_Player Prefab (10 OverrideControllers + Wire)...");
            var defaultSprite = LoadFirstSprite(SpritesDir + "/Before/before_idle_45deg_sheet.png");
            var prefab = BuildPlayerPrefab(defaultSprite,
                aocBefore45, aocBeforeSide, aocBeforeFront, aocBeforeBack45, aocBeforeBack,
                aocAfter45,  aocAfterSide,  aocAfterFront,  aocAfterBack45,  aocAfterBack);

            Debug.Log("[MagicalGirl2D] Step 5/5: Refreshing Playground Demo Scene...");
            BuildDemoScene(prefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MagicalGirl2D] ALL DONE! Open Assets/MagicalGirl2D/Scenes/MagicalGirl2D_Demo.unity and press Play!");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                AnimsDir, AnimsDir + "/Before", AnimsDir + "/After",
                AnimatorsDir, PrefabsDir, ScenesDir, RootDir + "/Materials"
            };
            foreach (var f in folders)
            {
                if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            }
            AssetDatabase.Refresh();
        }

        private static void ConfigureAllPortraits()
        {
            string[] exps = { "Default", "SmileHappy", "Angry", "Surprised", "Sad", "SparkleStar", "WinkLeft" };
            foreach (var (sub, prefix) in new[] { ("Before", "before"), ("After", "after") })
            {
                foreach (var e in exps)
                {
                    string path = $"{RootDir}/Portraits/{sub}/portrait_{prefix}_{e}.png";
                    var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (imp == null) continue;
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.filterMode = FilterMode.Point;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = true;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void MergeFallbackClips(Dictionary<string, AnimationClip> target, Dictionary<string, AnimationClip> fallback)
        {
            foreach (var kv in fallback)
            {
                if (!target.ContainsKey(kv.Key)) target[kv.Key] = kv.Value;
            }
        }

        private static void SliceStripsForDirs(string subFolder, string prefix, AnimDef[] defs, string[] dirs)
        {
            foreach (var def in defs)
            {
                foreach (var dir in dirs)
                {
                    string assetPath = $"{SpritesDir}/{subFolder}/{prefix}_{def.Name}_{dir}_sheet.png";
                    var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null)
                    {
                        Debug.LogError($"[MagicalGirl2D] Missing sprite sheet: {assetPath}");
                        continue;
                    }

                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    importer.spritePixelsPerUnit = Ppu;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.maxTextureSize = 4096;

                    var metas = new SpriteMetaData[def.Frames];
                    for (int i = 0; i < def.Frames; i++)
                    {
                        metas[i] = new SpriteMetaData
                        {
                            name = $"{prefix}_{def.Name}_{dir}_{i:00}",
                            rect = new Rect(i * CellW, 0, CellW, CellH),
                            alignment = (int)SpriteAlignment.Custom,
                            pivot = PivotNorm,
                            border = Vector4.zero
                        };
                    }
#pragma warning disable CS0618
                    importer.spritesheet = metas;
#pragma warning restore CS0618
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                }
            }
        }

        private static Dictionary<string, Dictionary<string, AnimationClip>> CreateClipsForForm(string subFolder, string prefix, AnimDef[] defs, string[] dirs)
        {
            var result = new Dictionary<string, Dictionary<string, AnimationClip>>();
            foreach (var dir in dirs) result[dir] = new Dictionary<string, AnimationClip>();

            foreach (var def in defs)
            {
                foreach (var dir in dirs)
                {
                    string sheetPath = $"{SpritesDir}/{subFolder}/{prefix}_{def.Name}_{dir}_sheet.png";
                    var sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                        .OfType<Sprite>()
                        .OrderBy(s => s.name, StringComparer.Ordinal)
                        .ToArray();

                    if (sprites.Length == 0)
                    {
                        Debug.LogError($"[MagicalGirl2D] No sliced sprites found in {sheetPath}");
                        continue;
                    }

                    string clipPath = $"{AnimsDir}/{subFolder}/{prefix}_{def.Name}_{dir}.anim";
                    var clip = new AnimationClip
                    {
                        frameRate = def.Fps
                    };

                    var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                    var keyframes = new ObjectReferenceKeyframe[sprites.Length + (def.Loop ? 1 : 0)];
                    float dt = 1f / def.Fps;
                    for (int i = 0; i < sprites.Length; i++)
                    {
                        keyframes[i] = new ObjectReferenceKeyframe { time = i * dt, value = sprites[i] };
                    }
                    if (def.Loop)
                    {
                        // Hold last frame for full duration before seamless wrap
                        keyframes[sprites.Length] = new ObjectReferenceKeyframe { time = sprites.Length * dt, value = sprites[0] };
                    }

                    AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

                    var settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = def.Loop;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);

                    if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
                        AssetDatabase.DeleteAsset(clipPath);
                    AssetDatabase.CreateAsset(clip, clipPath);
                    result[dir][def.Name] = clip;
                }
            }
            return result;
        }

        private static AnimatorController BuildBaseAnimatorController(Dictionary<string, AnimationClip> baseClips)
        {
            string ctrlPath = AnimatorsDir + "/MagicalGirl2D_Base.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                AssetDatabase.DeleteAsset(ctrlPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

            // Parameters
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsFlying", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsMovingAir", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsSwinging", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsZipping", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsWallSliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AirAttack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("WirePull", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("WireShoot", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Down", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Victory", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Transform", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Land", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;

            AnimatorState AddState(string stateName, string clipKey, Vector3 pos)
            {
                var st = sm.AddState(stateName, pos);
                if (baseClips.TryGetValue(clipKey, out var c)) st.motion = c;
                return st;
            }

            var stIdle      = AddState("Idle",      "idle",       new Vector3(260,  80, 0));
            var stWalk      = AddState("Walk",      "walk",       new Vector3(520,  20, 0));
            var stRun       = AddState("Run",       "run",        new Vector3(520, 140, 0));
            var stJump      = AddState("Jump",      "jump",       new Vector3(260, 230, 0));
            var stFall      = AddState("Fall",      "fall",       new Vector3(520, 250, 0));
            var stLand      = AddState("Land",      "land",       new Vector3(260, 330, 0));
            var stDash      = AddState("Dash",      "dash",       new Vector3(520, 340, 0));
            var stWallSlide = AddState("WallSlide", "wall_slide", new Vector3(760, 250, 0));
            var stHover     = AddState("Hover",     "hover",      new Vector3(260, -80, 0));
            var stFly       = AddState("Fly",       "fly",        new Vector3(520, -80, 0));
            var stWireShoot = AddState("WireShoot", "wire_shoot", new Vector3(-20, -140, 0));
            var stWireSwing = AddState("WireSwing", "wire_swing", new Vector3(260, -180, 0));
            var stWireZip   = AddState("WireZip",   "wire_zip",   new Vector3(520, -180, 0));
            var stAttack    = AddState("Attack",    "attack",     new Vector3(-20,  20, 0));
            var stAirAttack = AddState("AirAttack", "air_attack", new Vector3(-20, -220, 0));
            var stWirePull  = AddState("WirePull",  "wire_pull",  new Vector3(-20, -60, 0));
            var stHurt      = AddState("Hurt",      "hurt",       new Vector3(-20, 120, 0));
            var stDown      = AddState("Down",      "down",       new Vector3(-20, 300, 0));
            var stVictory   = AddState("Victory",   "victory",    new Vector3(-20, 380, 0));
            var stTransform = AddState("Transform", "transform",  new Vector3(-20, 220, 0));

            sm.defaultState = stIdle;

            void InstantTrans(AnimatorState from, AnimatorState to, params (AnimatorConditionMode mode, float val, string param)[] conds)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false;
                t.duration = 0f;
                foreach (var (mode, val, param) in conds)
                    t.AddCondition(mode, val, param);
            }

            void AnyTrans(AnimatorState to, string triggerParam)
            {
                var t = sm.AddAnyStateTransition(to);
                t.hasExitTime = false;
                t.duration = 0f;
                t.canTransitionToSelf = true;
                t.AddCondition(AnimatorConditionMode.If, 0f, triggerParam);
            }

            void ExitTrans(AnimatorState from, AnimatorState to, params (AnimatorConditionMode mode, float val, string param)[] conds)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = true;
                t.exitTime = 0.98f;
                t.duration = 0f;
                foreach (var (mode, val, param) in conds)
                    t.AddCondition(mode, val, param);
            }

            // Ground locomotion: Idle <-> Walk <-> Run
            InstantTrans(stIdle, stWalk, (AnimatorConditionMode.Greater, 0.1f, "Speed"), (AnimatorConditionMode.Less, 0.75f, "Speed"), (AnimatorConditionMode.If, 0, "IsGrounded"), (AnimatorConditionMode.IfNot, 0, "IsFlying"));
            InstantTrans(stIdle, stRun,  (AnimatorConditionMode.Greater, 0.75f, "Speed"), (AnimatorConditionMode.If, 0, "IsGrounded"), (AnimatorConditionMode.IfNot, 0, "IsFlying"));
            InstantTrans(stWalk, stIdle, (AnimatorConditionMode.Less, 0.1f, "Speed"));
            InstantTrans(stWalk, stRun,  (AnimatorConditionMode.Greater, 0.75f, "Speed"));
            InstantTrans(stRun,  stWalk, (AnimatorConditionMode.Less, 0.75f, "Speed"), (AnimatorConditionMode.Greater, 0.1f, "Speed"));
            InstantTrans(stRun,  stIdle, (AnimatorConditionMode.Less, 0.1f, "Speed"));

            // Jump, Fall & Land transitions
            foreach (var g in new[] { stIdle, stWalk, stRun, stLand })
            {
                InstantTrans(g, stJump, (AnimatorConditionMode.If, 0, "Jump"));
                InstantTrans(g, stFall, (AnimatorConditionMode.IfNot, 0, "IsGrounded"), (AnimatorConditionMode.IfNot, 0, "IsFlying"), (AnimatorConditionMode.IfNot, 0, "IsSwinging"), (AnimatorConditionMode.IfNot, 0, "IsZipping"), (AnimatorConditionMode.Less, -0.5f, "VelocityY"));
            }
            InstantTrans(stJump, stFall, (AnimatorConditionMode.IfNot, 0, "IsGrounded"), (AnimatorConditionMode.IfNot, 0, "IsFlying"), (AnimatorConditionMode.IfNot, 0, "IsSwinging"), (AnimatorConditionMode.IfNot, 0, "IsZipping"), (AnimatorConditionMode.Less, -0.4f, "VelocityY"));
            InstantTrans(stJump, stIdle, (AnimatorConditionMode.If, 0, "IsGrounded"), (AnimatorConditionMode.Less, 0.1f, "Speed"), (AnimatorConditionMode.IfNot, 0, "IsFlying"));
            InstantTrans(stJump, stWalk, (AnimatorConditionMode.If, 0, "IsGrounded"), (AnimatorConditionMode.Greater, 0.1f, "Speed"), (AnimatorConditionMode.Less, 0.75f, "Speed"), (AnimatorConditionMode.IfNot, 0, "IsFlying"));
            InstantTrans(stJump, stRun,  (AnimatorConditionMode.If, 0, "IsGrounded"), (AnimatorConditionMode.Greater, 0.75f, "Speed"), (AnimatorConditionMode.IfNot, 0, "IsFlying"));

            InstantTrans(stFall, stLand, (AnimatorConditionMode.If, 0, "Land"));
            InstantTrans(stFall, stIdle, (AnimatorConditionMode.If, 0, "IsGrounded"), (AnimatorConditionMode.Less, 0.1f, "Speed"));
            InstantTrans(stFall, stWalk, (AnimatorConditionMode.If, 0, "IsGrounded"), (AnimatorConditionMode.Greater, 0.1f, "Speed"), (AnimatorConditionMode.Less, 0.75f, "Speed"));
            InstantTrans(stFall, stRun,  (AnimatorConditionMode.If, 0, "IsGrounded"), (AnimatorConditionMode.Greater, 0.75f, "Speed"));
            InstantTrans(stLand, stWalk, (AnimatorConditionMode.Greater, 0.1f, "Speed"), (AnimatorConditionMode.Less, 0.75f, "Speed"));
            InstantTrans(stLand, stRun,  (AnimatorConditionMode.Greater, 0.75f, "Speed"));
            ExitTrans(stLand, stIdle);

            // Spider-Man Wire Movement States (WireShoot -> WireSwing / WireZip -> Jump/Fall/Idle)
            AnyTrans(stWireShoot, "WireShoot");
            InstantTrans(stWireShoot, stWireSwing, (AnimatorConditionMode.If, 0, "IsSwinging"));
            InstantTrans(stWireShoot, stWireZip,   (AnimatorConditionMode.If, 0, "IsZipping"));
            ExitTrans(stWireShoot, stFall, (AnimatorConditionMode.IfNot, 0, "IsGrounded"), (AnimatorConditionMode.IfNot, 0, "IsSwinging"), (AnimatorConditionMode.IfNot, 0, "IsZipping"));
            ExitTrans(stWireShoot, stIdle, (AnimatorConditionMode.If, 0, "IsGrounded"),    (AnimatorConditionMode.IfNot, 0, "IsSwinging"), (AnimatorConditionMode.IfNot, 0, "IsZipping"));

            foreach (var s in new[] { stIdle, stWalk, stRun, stJump, stFall, stLand })
            {
                InstantTrans(s, stWireSwing, (AnimatorConditionMode.If, 0, "IsSwinging"));
                InstantTrans(s, stWireZip,   (AnimatorConditionMode.If, 0, "IsZipping"));
            }
            InstantTrans(stWireSwing, stWireZip, (AnimatorConditionMode.If, 0, "IsZipping"));
            InstantTrans(stWireSwing, stJump,    (AnimatorConditionMode.IfNot, 0, "IsSwinging"), (AnimatorConditionMode.IfNot, 0, "IsZipping"), (AnimatorConditionMode.IfNot, 0, "IsGrounded"), (AnimatorConditionMode.Greater, 0.2f, "VelocityY"));
            InstantTrans(stWireSwing, stFall,    (AnimatorConditionMode.IfNot, 0, "IsSwinging"), (AnimatorConditionMode.IfNot, 0, "IsZipping"), (AnimatorConditionMode.IfNot, 0, "IsGrounded"), (AnimatorConditionMode.Less, 0.21f, "VelocityY"));
            InstantTrans(stWireSwing, stIdle,    (AnimatorConditionMode.IfNot, 0, "IsSwinging"), (AnimatorConditionMode.IfNot, 0, "IsZipping"), (AnimatorConditionMode.If, 0, "IsGrounded"));

            InstantTrans(stWireZip, stJump, (AnimatorConditionMode.IfNot, 0, "IsZipping"), (AnimatorConditionMode.IfNot, 0, "IsGrounded"), (AnimatorConditionMode.Greater, 0.2f, "VelocityY"));
            InstantTrans(stWireZip, stFall, (AnimatorConditionMode.IfNot, 0, "IsZipping"), (AnimatorConditionMode.IfNot, 0, "IsGrounded"), (AnimatorConditionMode.Less, 0.21f, "VelocityY"));
            InstantTrans(stWireZip, stIdle, (AnimatorConditionMode.IfNot, 0, "IsZipping"), (AnimatorConditionMode.If, 0, "IsGrounded"));

            // Hover / Fly transitions (only entered when IsFlying == true, which controller gates to Transformed form!)
            foreach (var s in new[] { stIdle, stWalk, stRun, stJump })
            {
                InstantTrans(s, stHover, (AnimatorConditionMode.If, 0, "IsFlying"), (AnimatorConditionMode.IfNot, 0, "IsMovingAir"));
                InstantTrans(s, stFly,   (AnimatorConditionMode.If, 0, "IsFlying"), (AnimatorConditionMode.If, 0, "IsMovingAir"));
            }
            InstantTrans(stHover, stFly,  (AnimatorConditionMode.If, 0, "IsMovingAir"));
            InstantTrans(stFly,   stHover,(AnimatorConditionMode.IfNot, 0, "IsMovingAir"));
            InstantTrans(stHover, stIdle, (AnimatorConditionMode.IfNot, 0, "IsFlying"), (AnimatorConditionMode.If, 0, "IsGrounded"));
            InstantTrans(stHover, stJump, (AnimatorConditionMode.IfNot, 0, "IsFlying"), (AnimatorConditionMode.IfNot, 0, "IsGrounded"));
            InstantTrans(stFly,   stIdle, (AnimatorConditionMode.IfNot, 0, "IsFlying"), (AnimatorConditionMode.If, 0, "IsGrounded"));
            InstantTrans(stFly,   stJump, (AnimatorConditionMode.IfNot, 0, "IsFlying"), (AnimatorConditionMode.IfNot, 0, "IsGrounded"));

            // Triggered Action States (Attack, AirAttack, WirePull, Dash, Hurt, Down, Victory, Transform)
            AnyTrans(stAttack,    "Attack");
            AnyTrans(stAirAttack, "AirAttack");
            AnyTrans(stWirePull,  "WirePull");
            AnyTrans(stDash,      "Dash");
            AnyTrans(stHurt,      "Hurt");
            AnyTrans(stDown,      "Down");
            AnyTrans(stVictory,   "Victory");
            AnyTrans(stTransform, "Transform");

            InstantTrans(stFall, stWallSlide, (AnimatorConditionMode.If, 0, "IsWallSliding"));
            InstantTrans(stWallSlide, stIdle, (AnimatorConditionMode.If, 0, "IsGrounded"));
            InstantTrans(stWallSlide, stFall, (AnimatorConditionMode.IfNot, 0, "IsWallSliding"), (AnimatorConditionMode.IfNot, 0, "IsGrounded"));

            ExitTrans(stAttack,    stHover, (AnimatorConditionMode.If, 0, "IsFlying"));
            ExitTrans(stAttack,    stIdle,  (AnimatorConditionMode.IfNot, 0, "IsFlying"));
            ExitTrans(stAirAttack, stFall,  (AnimatorConditionMode.IfNot, 0, "IsGrounded"));
            ExitTrans(stAirAttack, stIdle,  (AnimatorConditionMode.If, 0, "IsGrounded"));
            ExitTrans(stDash,      stFall,  (AnimatorConditionMode.IfNot, 0, "IsGrounded"));
            ExitTrans(stDash,      stIdle,  (AnimatorConditionMode.If, 0, "IsGrounded"));
            ExitTrans(stWirePull,  stHover, (AnimatorConditionMode.If, 0, "IsFlying"));
            ExitTrans(stWirePull,  stIdle,  (AnimatorConditionMode.IfNot, 0, "IsFlying"));
            ExitTrans(stHurt,      stIdle);
            ExitTrans(stDown,      stIdle);
            ExitTrans(stVictory,   stIdle);
            ExitTrans(stTransform, stIdle);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorOverrideController CreateOverrideController(
            string name,
            AnimatorController baseCtrl,
            Dictionary<string, AnimationClip> targetClips,
            Dictionary<string, AnimationClip> baseClips)
        {
            string path = $"{AnimatorsDir}/{name}.overrideController";
            if (AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var aoc = new AnimatorOverrideController(baseCtrl);
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            aoc.GetOverrides(overrides);

            for (int i = 0; i < overrides.Count; i++)
            {
                var origClip = overrides[i].Key;
                string matchedKey = null;
                foreach (var kv in baseClips)
                {
                    if (kv.Value == origClip) { matchedKey = kv.Key; break; }
                }
                if (matchedKey != null && targetClips.TryGetValue(matchedKey, out var replacement))
                {
                    overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(origClip, replacement);
                }
            }
            aoc.ApplyOverrides(overrides);
            AssetDatabase.CreateAsset(aoc, path);
            return aoc;
        }

        private static Sprite LoadFirstSprite(string sheetPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal)
                .FirstOrDefault();
        }

        private static GameObject BuildPlayerPrefab(
            Sprite defaultSprite,
            RuntimeAnimatorController b45, RuntimeAnimatorController bSide, RuntimeAnimatorController bFront, RuntimeAnimatorController bBack45, RuntimeAnimatorController bBack,
            RuntimeAnimatorController a45, RuntimeAnimatorController aSide, RuntimeAnimatorController aFront, RuntimeAnimatorController aBack45, RuntimeAnimatorController aBack)
        {
            var go = new GameObject("MagicalGirl2D_Player");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = defaultSprite;
            sr.sortingOrder = 10;

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = b45;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 2.1f;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.36f, 0.96f);
            col.offset = new Vector2(0f, 0.48f);

            var anchorDb = go.AddComponent<FingertipAnchorDatabase>();
            anchorDb.anchorsJsonAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(RootDir + "/Data/fingertip_anchors.json");

            go.AddComponent<MagicWireRenderer>();
            go.AddComponent<PixelAfterimageTrail>();

            var ctrl = go.AddComponent<MagicalGirl2DController>();
            ctrl.before45deg  = b45;
            ctrl.beforeSide   = bSide;
            ctrl.beforeFront  = bFront;
            ctrl.beforeBack45 = bBack45;
            ctrl.beforeBack   = bBack;
            ctrl.after45deg   = a45;
            ctrl.afterSide    = aSide;
            ctrl.afterFront   = aFront;
            ctrl.afterBack45  = aBack45;
            ctrl.afterBack    = aBack;

            // Auto-wire 14 x 128px Pixel-Art HUD Portraits!
            Texture2D LoadPortrait(string sub, string prefix, string exp) =>
                AssetDatabase.LoadAssetAtPath<Texture2D>($"{RootDir}/Portraits/{sub}/portrait_{prefix}_{exp}.png");
            ctrl.portraitBeforeDefault   = LoadPortrait("Before", "before", "Default");
            ctrl.portraitBeforeHappy     = LoadPortrait("Before", "before", "SmileHappy");
            ctrl.portraitBeforeAngry     = LoadPortrait("Before", "before", "Angry");
            ctrl.portraitBeforeSurprised = LoadPortrait("Before", "before", "Surprised");
            ctrl.portraitBeforeSad       = LoadPortrait("Before", "before", "Sad");
            ctrl.portraitBeforeSparkle   = LoadPortrait("Before", "before", "SparkleStar");
            ctrl.portraitBeforeWink      = LoadPortrait("Before", "before", "WinkLeft");

            ctrl.portraitAfterDefault    = LoadPortrait("After", "after", "Default");
            ctrl.portraitAfterHappy      = LoadPortrait("After", "after", "SmileHappy");
            ctrl.portraitAfterAngry      = LoadPortrait("After", "after", "Angry");
            ctrl.portraitAfterSurprised  = LoadPortrait("After", "after", "Surprised");
            ctrl.portraitAfterSad        = LoadPortrait("After", "after", "Sad");
            ctrl.portraitAfterSparkle    = LoadPortrait("After", "after", "SparkleStar");
            ctrl.portraitAfterWink       = LoadPortrait("After", "after", "WinkLeft");

            string prefabPath = PrefabsDir + "/MagicalGirl2D_Player.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static Sprite CreateSolidColorSpriteAsset(string name, Color color)
        {
            string path = $"{RootDir}/Materials/{name}.png";
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var cols = new Color[16 * 16];
            for (int i = 0; i < cols.Length; i++) cols[i] = color;
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spritePixelsPerUnit = 16f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreatePracticeDummySpriteAsset()
        {
            string path = $"{RootDir}/Materials/PixelDummyTarget.png";
            int w = 48, h = 96;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            Color outline = new Color(0.14f, 0.10f, 0.16f, 1f);
            Color woodDark = new Color(0.36f, 0.25f, 0.22f, 1f);
            Color woodMid  = new Color(0.54f, 0.39f, 0.32f, 1f);
            Color clothDark = new Color(0.45f, 0.36f, 0.56f, 1f);
            Color clothMid  = new Color(0.66f, 0.56f, 0.78f, 1f);
            Color clothHi   = new Color(0.84f, 0.78f, 0.94f, 1f);
            Color gem       = new Color(0.76f, 0.95f, 1.0f, 1f);

            void FillRect(int x0, int y0, int rw, int rh, Color c)
            {
                for (int y = y0; y < y0 + rh; y++)
                    for (int x = x0; x < x0 + rw; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h) tex.SetPixel(x, y, c);
            }

            // Wooden base + post
            FillRect(12, 0, 24, 6, woodDark);
            FillRect(14, 4, 20, 3, woodMid);
            FillRect(21, 6, 6, 30, woodDark);
            FillRect(22, 6, 3, 30, woodMid);

            // Crossbar arms (marionette practice dummy!)
            FillRect(8, 52, 32, 6, woodDark);
            FillRect(9, 54, 30, 3, woodMid);

            // Torso target body
            FillRect(15, 34, 18, 34, clothDark);
            FillRect(16, 36, 14, 30, clothMid);
            FillRect(17, 50, 7, 14, clothHi);
            // Center crystal target emblem
            FillRect(22, 49, 4, 6, gem);

            // Cute round stuffed head
            for (int y = 70; y <= 88; y++)
            {
                for (int x = 15; x <= 32; x++)
                {
                    float dx = (x - 23.5f) / 8.5f;
                    float dy = (y - 79f) / 9.0f;
                    if (dx * dx + dy * dy <= 1.0f)
                        tex.SetPixel(x, y, dx < 0f && dy > -0.2f ? clothHi : clothMid);
                }
            }
            // Button X eyes
            tex.SetPixel(20, 80, outline); tex.SetPixel(21, 79, outline);
            tex.SetPixel(27, 80, outline); tex.SetPixel(26, 79, outline);

            // 1px crisp dark pixel outline
            var src = tex.GetPixels();
            var dst = (Color[])src.Clone();
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    if (src[y * w + x].a > 0.5f) continue;
                    if (src[(y - 1) * w + x].a > 0.5f || src[(y + 1) * w + x].a > 0.5f ||
                        src[y * w + (x - 1)].a > 0.5f || src[y * w + (x + 1)].a > 0.5f)
                    {
                        dst[y * w + x] = outline;
                    }
                }
            }
            tex.SetPixels(dst);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 96f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spritePivot = new Vector2(0.5f, 0f);
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void BuildDemoScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Orthographic 2D Camera (1080p Pixel Scale: orthoSize = 2.8125 -> 192px char = 18% screen height!)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.8125f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.16f, 0.23f, 1f);
            camGo.transform.position = new Vector3(0f, 1.55f, -10f);
            camGo.AddComponent<AudioListener>();

            // 2. Crisp Pixel Ground & Platforms (with 2D BoxCollider2D)
            var floorSprite = CreateSolidColorSpriteAsset("PixelFloorTile", new Color(0.20f, 0.16f, 0.17f, 1f));
            var platSprite  = CreateSolidColorSpriteAsset("PixelPlatformTile", new Color(0.28f, 0.23f, 0.32f, 1f));
            var trimSprite  = CreateSolidColorSpriteAsset("PixelTrimTile", new Color(0.42f, 0.34f, 0.48f, 1f));

            void CreatePlatform(string pname, Vector2 pos, Vector2 size, Sprite sp)
            {
                var p = new GameObject(pname);
                p.transform.position = new Vector3(pos.x, pos.y, 0f);
                p.transform.localScale = new Vector3(size.x, size.y, 1f);
                var psr = p.AddComponent<SpriteRenderer>();
                psr.sprite = sp;
                psr.sortingOrder = 0;
                p.AddComponent<BoxCollider2D>();

                // Thin highlight trim along top edge
                var tr = new GameObject("TopTrim");
                tr.transform.SetParent(p.transform, false);
                tr.transform.localPosition = new Vector3(0f, 0.46f, -0.01f);
                tr.transform.localScale = new Vector3(1f, 0.08f, 1f);
                var tsr = tr.AddComponent<SpriteRenderer>();
                tsr.sprite = trimSprite;
                tsr.sortingOrder = 1;
            }

            CreatePlatform("GroundFloor",       new Vector2( 0.0f, -0.50f), new Vector2(16.0f, 1.0f),  floorSprite);
            CreatePlatform("Platform_LowLeft",  new Vector2(-2.6f,  1.05f), new Vector2( 2.4f, 0.28f), platSprite);
            CreatePlatform("Platform_MidRight", new Vector2( 2.5f,  1.65f), new Vector2( 2.4f, 0.28f), platSprite);
            CreatePlatform("Platform_HighFly",  new Vector2( 0.0f,  2.85f), new Vector2( 2.8f, 0.28f), platSprite);

            // 3. Instantiate MagicalGirl2D_Player standing cleanly on GroundFloor (Y = 0)
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = new Vector3(0f, 0.02f, 0f);

            // 4. Spawn 2 Interactive Practice Dummies for testing Magic Wire Slash & Cross Pull (both L/R facing!)
            var dummySprite = CreatePracticeDummySpriteAsset();
            void CreateDummy(string dname, Vector2 pos)
            {
                var d = new GameObject(dname);
                d.transform.position = new Vector3(pos.x, pos.y, 0f);
                var dsr = d.AddComponent<SpriteRenderer>();
                dsr.sprite = dummySprite;
                dsr.sortingOrder = 8;
                d.AddComponent<WireDummyTarget>();
            }
            CreateDummy("WireDummy_Right", new Vector2( 2.15f, 0.0f));
            CreateDummy("WireDummy_Left",  new Vector2(-2.15f, 0.0f));

            string scenePath = ScenesDir + "/MagicalGirl2D_Demo.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
        }
    }
}
#endif
