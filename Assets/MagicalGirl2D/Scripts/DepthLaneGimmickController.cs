using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Phase 2B Signature 2.5D Gimmick ("THE 3-LANE NEON SKYBRIDGE"):
    /// - Divides the Tokyo Neon Skybridge (X = 58..72, Z = 0.0 / 2.2 / 4.4) into 3 glowing neon lanes!
    /// - Telegraphed Crimson Scissor Sweeper waves surge down 1-2 Z-lanes at a time (too tall to jump —
    ///   teaches players to weave forward/backward with [W]/[S] and [W/S + C] Depth-Step Dash!).
    /// - 2 glowing Back-Lane Seal Cores (Z = 4.15) tether an East Gate Barrier (X = 72.2).
    ///   Players must weave into the Back Lane between sweeper waves to sever both Seal Cores and unlock the bridge!
    /// </summary>
    public class DepthLaneGimmickController : MonoBehaviour
    {
        public static DepthLaneGimmickController Instance { get; private set; }

        [Header("Skybridge 3-Lane Coordinates")]
        public float bridgeMinX = 58.0f;
        public float bridgeMaxX = 72.0f;
        public float deckFloorY = 4.62f;
        public float gateBarrierX = 72.25f;
        public float[] laneZs = new float[] { 0.0f, 2.2f, 4.4f };

        [Header("Sweeper Wave Tuning")]
        public float telegraphDuration = 1.05f;
        public float sweepDuration = 0.56f;
        public float waveCooldown = 1.35f;

        private MagicalGirl2DController _player;
        private GameObject _gateBarrierObj;
        private readonly List<WireDummyTarget> _sealCores = new List<WireDummyTarget>();
        private readonly List<LineRenderer> _coreTethers = new List<LineRenderer>();

        private readonly MeshRenderer[] _laneGuideStrips = new MeshRenderer[3];
        private readonly MeshRenderer[] _laneWarningCarpets = new MeshRenderer[3];
        private readonly GameObject[] _sweeperWalls = new GameObject[3];
        private readonly bool[] _dangerLanes = new bool[3];

        private Material _matUnlitTrans;
        private bool _isUnlocked;
        private bool _waveRunning;
        private float _cooldownTimer = 0.85f;
        private int _patternIndex;

        public bool IsUnlocked => _isUnlocked;
        public int RemainingCores
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _sealCores.Count; i++)
                    if (_sealCores[i] != null && _sealCores[i].IsAlive) c++;
                return c;
            }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<MagicalGirl2DController>();
            BuildVisualsAndCores();
            ResetGimmick();
        }

        public bool IsLaneDanger(int lane)
        {
            if (lane < 0 || lane >= _dangerLanes.Length) return false;
            return _dangerLanes[lane];
        }

        public bool IsPlayerOnBridge()
        {
            if (_player == null) return false;
            float px = _player.transform.position.x;
            return px >= bridgeMinX - 1.5f && px <= bridgeMaxX + 1.5f && _player.transform.position.y >= deckFloorY - 1.2f;
        }

        public void ResetGimmick()
        {
            StopAllCoroutines();
            _isUnlocked = false;
            _waveRunning = false;
            _cooldownTimer = 0.85f;
            _patternIndex = 0;
            ClearDangerVisuals();

            if (_gateBarrierObj != null) _gateBarrierObj.SetActive(true);

            Vector3[] corePos =
            {
                new Vector3(61.5f, deckFloorY + 0.92f, 4.15f),
                new Vector3(68.5f, deckFloorY + 0.92f, 4.15f)
            };
            for (int i = 0; i < _sealCores.Count; i++)
            {
                var core = _sealCores[i];
                if (core == null) continue;
                core.transform.position = corePos[i];
                core.gameObject.SetActive(true);
                core.ConfigureDummy(WireDummyTarget.WeightClass.Light, aerial: true, attachOffset: Vector2.zero,
                    hp: 3, patrolAmp: Vector2.zero, patrolSpd: 0f, enableAI: false, firstAttackDelay: 99f, respawn: false);
                core.customMaxTargetZDiff = 1.95f;
            }
            UpdateCoreTethers();
            if (_player != null) _player.RefreshCachedSceneRefs();
        }

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<MagicalGirl2DController>();
            if (_player == null) return;

            UpdateCoreTethers();

            // Rotate active Seal Cores for unmistakable pixel-gem allure!
            for (int i = 0; i < _sealCores.Count; i++)
            {
                if (_sealCores[i] != null && _sealCores[i].IsAlive)
                {
                    float bob = Mathf.Sin(Time.time * 3.6f + i * 2.1f) * 0.11f;
                    Vector3 p = _sealCores[i].transform.position;
                    p.y = deckFloorY + 0.92f + bob;
                    _sealCores[i].transform.position = p;
                }
            }

            if (_isUnlocked) return;

            int rem = RemainingCores;
            if (rem <= 0)
            {
                UnlockSkybridge();
                return;
            }

            bool onBridge = IsPlayerOnBridge();
            if (onBridge && _player.IsAlive && !_waveRunning)
            {
                _cooldownTimer -= Time.deltaTime;
                if (_cooldownTimer <= 0f)
                {
                    StartCoroutine(RunSweeperWaveRoutine());
                }
            }
            else if (!onBridge && _waveRunning)
            {
                StopAllCoroutines();
                _waveRunning = false;
                ClearDangerVisuals();
                _cooldownTimer = 0.65f;
            }
        }

        private IEnumerator RunSweeperWaveRoutine()
        {
            _waveRunning = true;

            // Smart 3-lane sequence designed to teach [W]/[S] weaving & reward pushing into Back Lane!
            int[][] patterns =
            {
                new[] { 0, 1 }, // Pattern 0: Front + Mid DANGER -> BACK SAFE! (Invites player to press [W] toward Seal Cores!)
                new[] { 0, 2 }, // Pattern 1: Front + Back DANGER -> MID SAFE!
                new[] { 1, 2 }, // Pattern 2: Mid + Back DANGER -> FRONT SAFE!
                new[] { 0, 1 }, // Pattern 3: Back safe again for Seal Core assault!
                new[] { 2 },    // Pattern 4: Quick Back-Lane sweep!
            };
            int[] lanes = patterns[_patternIndex % patterns.Length];
            _patternIndex++;

            ClearDangerVisuals();
            for (int i = 0; i < lanes.Length; i++)
                _dangerLanes[lanes[i]] = true;

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(false);

            // BEAT 1: Crisp Crimson Floor Warning Carpets (1.05s telegraph)
            float t = 0f;
            while (t < telegraphDuration)
            {
                t += Time.deltaTime;
                if (_isUnlocked) { ClearDangerVisuals(); _waveRunning = false; yield break; }
                float u = Mathf.Clamp01(t / telegraphDuration);
                float blink = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * (10f + u * 18f)));
                for (int i = 0; i < lanes.Length; i++)
                {
                    int ln = lanes[i];
                    if (_laneWarningCarpets[ln] != null)
                    {
                        _laneWarningCarpets[ln].enabled = true;
                        var m = _laneWarningCarpets[ln].material;
                        Color c = new Color(1.0f, 0.16f, 0.34f, Mathf.Lerp(0.32f, 0.82f, u) * blink);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                        else m.color = c;
                    }
                }
                yield return null;
            }

            // BEAT 2: Tall Crimson Scissor Energy Curtains rocket from East -> West down the danger lanes!
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
            for (int i = 0; i < lanes.Length; i++)
            {
                int ln = lanes[i];
                if (_sweeperWalls[ln] != null) _sweeperWalls[ln].SetActive(true);
                if (MagicalGirl2DVfx.Instance != null)
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(new Vector3(bridgeMaxX, deckFloorY + 1.4f, laneZs[ln]), new Color(1f, 0.22f, 0.38f, 1f), 2.4f, 0.26f);
            }

            bool hitApplied = false;
            t = 0f;
            while (t < sweepDuration)
            {
                t += Time.deltaTime;
                if (_isUnlocked) { ClearDangerVisuals(); _waveRunning = false; yield break; }
                float u = Mathf.Clamp01(t / sweepDuration);
                float waveX = Mathf.Lerp(bridgeMaxX + 0.8f, bridgeMinX - 0.8f, u);

                for (int i = 0; i < lanes.Length; i++)
                {
                    int ln = lanes[i];
                    if (_sweeperWalls[ln] != null)
                        _sweeperWalls[ln].transform.position = new Vector3(waveX, deckFloorY + 2.0f, laneZs[ln]);

                    if (!hitApplied && _player != null && _player.IsAlive)
                    {
                        Vector3 pp = _player.transform.position;
                        if (Mathf.Abs(pp.x - waveX) <= 1.22f &&
                            Mathf.Abs(pp.z - laneZs[ln]) <= 0.88f &&
                            pp.y <= deckFloorY + 4.2f)
                        {
                            hitApplied = true;
                            Vector3 src = new Vector3(waveX, pp.y + 0.6f, laneZs[ln]);
                            if (_player.IsEvading)
                                _player.TriggerPerfectDodge(src);
                            else
                                _player.TakeDamage(1, -1f, src);
                        }
                    }
                }
                yield return null;
            }

            ClearDangerVisuals();
            _cooldownTimer = waveCooldown;
            _waveRunning = false;
        }

        private void UnlockSkybridge()
        {
            _isUnlocked = true;
            StopAllCoroutines();
            _waveRunning = false;
            ClearDangerVisuals();

            if (_gateBarrierObj != null) _gateBarrierObj.SetActive(false);
            UpdateCoreTethers();

            Vector3 gatePos = new Vector3(gateBarrierX, deckFloorY + 2.4f, 2.2f);
            if (MagicalGirl2DAudio.Instance != null)
            {
                MagicalGirl2DAudio.Instance.PlayPuppetCrash();
                MagicalGirl2DAudio.Instance.PlaySlingshot(true);
            }
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnImpactStar(gatePos, new Color(1f, 0.88f, 0.34f, 1f), 3.6f, 0.36f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(gatePos, new Color(0.45f, 0.96f, 1f, 1f), 4.8f, 0.42f);
            }
            if (PuppeteerActionTrails.Instance != null)
            {
                PuppeteerActionTrails.Instance.SpawnSpaceCut(gatePos, 35f, 7.0f, new Color(0.45f, 0.96f, 1f, 1f), 0.35f, 0.24f);
                PuppeteerActionTrails.Instance.SpawnSpaceCut(gatePos, -35f, 7.0f, new Color(1f, 0.84f, 0.32f, 1f), 0.35f, 0.24f);
            }
            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetObjective(
                    "SKYBRIDGE UNLOCKED!! ▶▶ 보스 헬리패드로!",
                    "뒤쪽 레인 봉인 해제 완료! 오른쪽 고층 활강으로 보스전 진입!",
                    new Color(0.42f, 0.98f, 0.78f, 1f));
            }
        }

        private void ClearDangerVisuals()
        {
            for (int i = 0; i < 3; i++)
            {
                _dangerLanes[i] = false;
                if (_laneWarningCarpets[i] != null) _laneWarningCarpets[i].enabled = false;
                if (_sweeperWalls[i] != null) _sweeperWalls[i].SetActive(false);
            }
        }

        private void UpdateCoreTethers()
        {
            Vector3 gateAnchor = new Vector3(gateBarrierX, deckFloorY + 2.2f, 2.2f);
            for (int i = 0; i < _coreTethers.Count; i++)
            {
                var lr = _coreTethers[i];
                if (lr == null) continue;
                bool alive = i < _sealCores.Count && _sealCores[i] != null && _sealCores[i].IsAlive && !_isUnlocked;
                lr.enabled = alive;
                if (alive)
                {
                    lr.SetPosition(0, _sealCores[i].transform.position);
                    lr.SetPosition(1, gateAnchor);
                    float w = 0.08f + 0.03f * Mathf.Sin(Time.time * 12f + i);
                    lr.startWidth = w;
                    lr.endWidth = w;
                }
            }
        }

        private void BuildVisualsAndCores()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _matUnlitTrans = new Material(sh);
            if (_matUnlitTrans.HasProperty("_BaseColor")) _matUnlitTrans.SetColor("_BaseColor", Color.white);
            if (_matUnlitTrans.HasProperty("_Surface")) _matUnlitTrans.SetFloat("_Surface", 1f);
            if (_matUnlitTrans.HasProperty("_SrcBlend")) _matUnlitTrans.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_matUnlitTrans.HasProperty("_DstBlend")) _matUnlitTrans.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_matUnlitTrans.HasProperty("_ZWrite")) _matUnlitTrans.SetFloat("_ZWrite", 0f);
            _matUnlitTrans.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _matUnlitTrans.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            float width = bridgeMaxX - bridgeMinX;
            float cx = (bridgeMinX + bridgeMaxX) * 0.5f;
            Color[] laneColors =
            {
                new Color(0.28f, 0.94f, 1.00f, 0.34f), // FRONT: Cyan
                new Color(1.00f, 0.84f, 0.32f, 0.34f), // MID: Gold
                new Color(1.00f, 0.34f, 0.82f, 0.42f)  // BACK: Magenta (Seal Core lane!)
            };

            for (int i = 0; i < 3; i++)
            {
                // 1. Crisp Neon Deck Lane Guide Strip
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = $"SkybridgeLaneStrip_{i}";
                Destroy(strip.GetComponent<Collider>());
                strip.transform.SetParent(transform, false);
                strip.transform.position = new Vector3(cx, deckFloorY + 0.02f, laneZs[i]);
                strip.transform.localScale = new Vector3(width, 0.025f, 0.16f);
                var sm = new Material(_matUnlitTrans);
                if (sm.HasProperty("_BaseColor")) sm.SetColor("_BaseColor", laneColors[i]);
                strip.GetComponent<MeshRenderer>().sharedMaterial = sm;
                _laneGuideStrips[i] = strip.GetComponent<MeshRenderer>();

                // 2. Crimson Telegraph Warning Carpet
                var warn = GameObject.CreatePrimitive(PrimitiveType.Cube);
                warn.name = $"SkybridgeLaneWarn_{i}";
                Destroy(warn.GetComponent<Collider>());
                warn.transform.SetParent(transform, false);
                warn.transform.position = new Vector3(cx, deckFloorY + 0.045f, laneZs[i]);
                warn.transform.localScale = new Vector3(width, 0.03f, 1.65f);
                var wm = new Material(_matUnlitTrans);
                if (wm.HasProperty("_BaseColor")) wm.SetColor("_BaseColor", new Color(1f, 0.16f, 0.34f, 0.65f));
                var wmr = warn.GetComponent<MeshRenderer>();
                wmr.material = wm;
                wmr.enabled = false;
                _laneWarningCarpets[i] = wmr;

                // 3. Tall Crimson Scissor Energy Sweeper Wall
                var wall = new GameObject($"SkybridgeSweeperWall_{i}");
                wall.transform.SetParent(transform, false);
                var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(core.GetComponent<Collider>());
                core.transform.SetParent(wall.transform, false);
                core.transform.localScale = new Vector3(0.42f, 4.2f, 1.55f);
                var wallMat = new Material(_matUnlitTrans);
                if (wallMat.HasProperty("_BaseColor")) wallMat.SetColor("_BaseColor", new Color(1.0f, 0.20f, 0.40f, 0.88f));
                core.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

                var edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(edge.GetComponent<Collider>());
                edge.transform.SetParent(wall.transform, false);
                edge.transform.localPosition = new Vector3(-0.24f, 0f, 0f);
                edge.transform.localScale = new Vector3(0.14f, 4.35f, 1.65f);
                var edgeMat = new Material(_matUnlitTrans);
                if (edgeMat.HasProperty("_BaseColor")) edgeMat.SetColor("_BaseColor", new Color(1.0f, 0.94f, 0.68f, 0.96f));
                edge.GetComponent<MeshRenderer>().sharedMaterial = edgeMat;

                wall.SetActive(false);
                _sweeperWalls[i] = wall;
            }

            // 4. East Gate Barrier (X = 72.25) spanning the whole Skybridge depth
            _gateBarrierObj = new GameObject("Skybridge_EastSealBarrier");
            _gateBarrierObj.transform.SetParent(transform, false);
            _gateBarrierObj.transform.position = new Vector3(gateBarrierX, deckFloorY + 4.2f, 0f);
            var bc = _gateBarrierObj.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(0.75f, 14.0f);

            var gateVis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(gateVis.GetComponent<Collider>());
            gateVis.transform.SetParent(_gateBarrierObj.transform, false);
            gateVis.transform.localPosition = new Vector3(0f, 0f, 2.2f);
            gateVis.transform.localScale = new Vector3(0.26f, 9.2f, 5.6f);
            var gMat = new Material(_matUnlitTrans);
            if (gMat.HasProperty("_BaseColor")) gMat.SetColor("_BaseColor", new Color(1.0f, 0.24f, 0.68f, 0.52f));
            gateVis.GetComponent<MeshRenderer>().sharedMaterial = gMat;

            // 5. Two Pixel-Art Back-Lane Seal Cores (Z = 4.15)
            Sprite coreSprite = CreatePixelSealCoreSprite();
            Sprite hurtSprite = CreatePixelSealCoreSprite(isFlash: true);
            Vector3[] corePos =
            {
                new Vector3(61.5f, deckFloorY + 0.92f, 4.15f),
                new Vector3(68.5f, deckFloorY + 0.92f, 4.15f)
            };
            for (int i = 0; i < 2; i++)
            {
                var cGo = new GameObject($"Skybridge_BackSealCore_{i + 1}");
                cGo.transform.SetParent(transform, false);
                cGo.transform.position = corePos[i];
                var sr = cGo.AddComponent<SpriteRenderer>();
                sr.sprite = coreSprite;
                sr.sortingOrder = 12;

                var wd = cGo.AddComponent<WireDummyTarget>();
                wd.ConfigureDummy(WireDummyTarget.WeightClass.Light, aerial: true, attachOffset: Vector2.zero,
                    hp: 3, patrolAmp: Vector2.zero, patrolSpd: 0f, enableAI: false, firstAttackDelay: 99f, respawn: false);
                wd.customMaxTargetZDiff = 1.95f;
                wd.SetAnimationSprites(new[] { coreSprite }, new[] { coreSprite }, new[] { hurtSprite });
                _sealCores.Add(wd);

                var lGo = new GameObject($"CoreLight_{i + 1}");
                lGo.transform.SetParent(cGo.transform, false);
                lGo.transform.localPosition = new Vector3(0f, 0f, -0.5f);
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.36f, 0.86f);
                pt.intensity = 7.5f;
                pt.range = 5.0f;

                // Tether beam connecting Seal Core -> East Gate Barrier
                var tGo = new GameObject($"CoreTetherBeam_{i + 1}");
                tGo.transform.SetParent(transform, false);
                var lr = tGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.sharedMaterial = _matUnlitTrans;
                lr.startColor = new Color(1.0f, 0.36f, 0.88f, 0.86f);
                lr.endColor = new Color(0.42f, 0.96f, 1.0f, 0.65f);
                lr.sortingOrder = 10;
                _coreTethers.Add(lr);
            }
        }

        private static Sprite CreatePixelSealCoreSprite(bool isFlash = false)
        {
            const int s = 24;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color ink = new Color(0.08f, 0.04f, 0.14f, 1f);
            Color gold = new Color(1.00f, 0.86f, 0.32f, 1f);
            Color mag = isFlash ? Color.white : new Color(1.00f, 0.32f, 0.84f, 1f);
            Color hi = isFlash ? Color.white : new Color(1.00f, 0.88f, 1.00f, 1f);
            Color cyan = new Color(0.40f, 0.96f, 1.00f, 1f);

            int half = s / 2;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Abs(x - half);
                    int dy = Mathf.Abs(y - half);
                    int manh = dx + dy;
                    Color c = Color.clear;
                    if (manh == 10 || (dx == 9 && dy <= 1) || (dy == 9 && dx <= 1)) c = ink;
                    else if (manh == 9) c = gold;
                    else if (manh <= 8)
                    {
                        if (manh <= 3) c = hi;
                        else if ((dx == 0 || dy == 0) && manh <= 7) c = cyan;
                        else c = mag;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 20f);
        }
    }
}
