using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Phase 4 Complete Stage 1 Loop Director ("Stitch the Sky — Stage 1: Night Skyline")!
    /// Orchestrates the full playable loop seamlessly:
    ///   1. Wave 1 (Zone 1 Rooftop Arena, X = -32..+30)
    ///   2. Wave 2 (Zone 1 Masked Elites)
    ///   3. Skyline Wire Gauntlet ("고군분투" High-Altitude Chasm + 2.5D Neon Skybridge, X = 31..104)
    ///   4. Grand Boss Fight (Zone 3 Helipad, X = 104..144 — NIGHTMARE MARIONETTE LORD)
    ///   5. Stage Clear / Game Over Rank Result Modal with 1-Click Retry!
    /// </summary>
    public class Stage1Director : MonoBehaviour
    {
        public static Stage1Director Instance { get; private set; }

        public enum StagePhase
        {
            Wave1 = 0,
            Wave2 = 1,
            SkylineGauntlet = 2,
            BossFight = 3,
            StageClear = 4,
            StageFailed = 5
        }

        [Header("Stage 1 Layout Coordinates")]
        public Vector3 stageStartPos = new Vector3(-19.0f, 3.05f, 0f);
        public float zone1BarrierX = 30.8f;
        public float bossTriggerX = 106.5f;
        public float bossEntranceBarrierX = 104.2f;
        public Vector3 bossSpawnPos = new Vector3(128.0f, 8.8f, 0f);

        private StagePhase _phase = StagePhase.Wave1;
        private MagicalGirl2DController _player;
        private MagicalGirl2DCamera _cam;
        private MagicalGirl2DHud _hud;
        private MagicalGirl2DBgm _bgm;
        private NightmareBoss _boss;

        private GameObject _zone1BarrierObj;
        private GameObject _bossEntranceBarrierObj;

        private readonly List<WireDummyTarget> _wave1Enemies = new List<WireDummyTarget>();
        private readonly List<WireDummyTarget> _wave2Enemies = new List<WireDummyTarget>();
        private readonly List<WireDummyTarget> _gauntletEnemies = new List<WireDummyTarget>();

        private float _stageElapsedSec;
        private bool _initialized;

        public StagePhase CurrentPhase => _phase;
        public NightmareBoss BossRef => _boss;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_player != null) _player.OnPlayerDefeated -= HandlePlayerDefeated;
            if (_boss != null) _boss.OnBossDefeated -= HandleBossDefeated;
        }

        private void Start()
        {
            InitializeStage();
        }

        private void InitializeStage()
        {
            if (_initialized) return;
            _initialized = true;

            _player = FindAnyObjectByType<MagicalGirl2DController>();
            _cam = FindAnyObjectByType<MagicalGirl2DCamera>();
            _hud = MagicalGirl2DHud.EnsureInstance(_player);
            _bgm = MagicalGirl2DBgm.EnsureInstance();

            if (_player != null)
            {
                _player.OnPlayerDefeated -= HandlePlayerDefeated;
                _player.OnPlayerDefeated += HandlePlayerDefeated;
            }

            // Build removable glowing Neon Stage Barriers!
            _zone1BarrierObj = CreateStageBarrier("Stage1_Zone1GateBarrier", zone1BarrierX, 5.5f, new Color(1.0f, 0.36f, 0.82f));
            _bossEntranceBarrierObj = CreateStageBarrier("Stage1_BossArenaBarrier", bossEntranceBarrierX, 8.5f, new Color(1.0f, 0.20f, 0.36f));
            _bossEntranceBarrierObj.SetActive(false);

            // Categorize scene enemies into Wave 1 (Zone 1 first 4), Wave 2 (Zone 1 remaining 4), and Gauntlet (X > 32)!
            var allDummies = FindObjectsByType<WireDummyTarget>(FindObjectsSortMode.None);
            var zone1Light = new List<WireDummyTarget>();
            var zone1Heavy = new List<WireDummyTarget>();

            foreach (var d in allDummies)
            {
                if (d == null || d.GetComponent<NightmareBoss>() != null) continue;
                if (d.transform.position.x > 32f)
                {
                    _gauntletEnemies.Add(d);
                }
                else
                {
                    if (d.IsHeavy) zone1Heavy.Add(d);
                    else zone1Light.Add(d);
                }
            }

            // Sort Zone 1 enemies cleanly Left -> Right so waves flow naturally toward the right exit gate!
            zone1Light.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            zone1Heavy.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

            // Wave 1 (3 enemies right near the starting rooftop): 2 Light Wisps + 1 Heavy Mask
            // Wave 2 (3 enemies toward the right half): 2 Light Wisps + 1 Heavy Mask
            // (Any extra Zone 1 dummies stay inactive so waves are brisk, readable, and never hide behind you!)
            for (int i = 0; i < zone1Light.Count; i++)
            {
                if (i < 2) _wave1Enemies.Add(zone1Light[i]);
                else if (i < 4) _wave2Enemies.Add(zone1Light[i]);
                else zone1Light[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < zone1Heavy.Count; i++)
            {
                if (i == 1) _wave1Enemies.Add(zone1Heavy[i]);      // X = -7.4 (right ahead of player!)
                else if (i == 2 || i == 3) _wave2Enemies.Add(zone1Heavy[i]); // X = +3.8 & +15.0 (right side!)
                else zone1Heavy[i].gameObject.SetActive(false);    // Hide far-behind X=-16.5 heavy so player never hunts backward!
            }

            // Ensure Boss object exists on Zone 3 Grand Helipad!
            _boss = FindAnyObjectByType<NightmareBoss>(FindObjectsInactive.Include);
            if (_boss == null)
            {
                var bGo = new GameObject("Stage1_NightmareBoss");
                bGo.transform.position = bossSpawnPos;
                var bsr = bGo.AddComponent<SpriteRenderer>();
                bsr.sortingOrder = 11;
                if (_player != null)
                {
                    var psr = _player.GetComponent<SpriteRenderer>();
                    if (psr != null) bsr.sharedMaterial = psr.sharedMaterial;
                }
                bGo.AddComponent<WireDummyTarget>();
                _boss = bGo.AddComponent<NightmareBoss>();
            }
            _boss.OnBossDefeated -= HandleBossDefeated;
            _boss.OnBossDefeated += HandleBossDefeated;

            BeginStageFromWave1();
        }

        public void BeginStageFromWave1()
        {
            _stageElapsedSec = 0f;
            _phase = StagePhase.Wave1;

            if (SkylineAbyssHazard.Instance != null) SkylineAbyssHazard.Instance.ResetStats();
            if (_boss != null) _boss.DeactivateAndReset();
            if (_hud != null) _hud.HideResultScreen();
            if (_bgm != null) _bgm.SetBossTrack(false);

            EnemyAttackProjectile.ClearAll();

            // Lock Zone 1 gate, unlock Boss entrance (allow camera to see up to X = 28 so gate is clearly visible!)
            if (_zone1BarrierObj != null) _zone1BarrierObj.SetActive(true);
            if (_bossEntranceBarrierObj != null) _bossEntranceBarrierObj.SetActive(false);
            if (_cam != null) _cam.SetBounds(-21.5f, 28.0f, 1.65f, 11.4f);

            // Activate Wave 1 enemies (no respawn!), hide Wave 2 until Wave 1 clears!
            SetEnemyGroupState(_wave1Enemies, active: true, allowRespawn: false);
            SetEnemyGroupState(_wave2Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_gauntletEnemies, active: true, allowRespawn: true);

            if (_player != null) _player.RefreshCachedSceneRefs();
            UpdatePhaseHud(CountAlive(_wave1Enemies));
        }

        /// <summary>
        /// Clean helper for testing/jumping straight into the Boss Helipad Fight!
        /// </summary>
        public void JumpToBossFightForShowcase()
        {
            if (!_initialized) InitializeStage();
            if (_zone1BarrierObj != null) _zone1BarrierObj.SetActive(false);
            SetEnemyGroupState(_wave1Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_wave2Enemies, active: false, allowRespawn: false);
            if (_player != null)
            {
                _player.transform.position = new Vector3(114.0f, 5.45f, 0f);
                var rb = _player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
            EnterBossFightPhase();
        }

        private void Update()
        {
            if (!_initialized || _phase == StagePhase.StageClear || _phase == StagePhase.StageFailed) return;

            _stageElapsedSec += Time.deltaTime;

            if (_phase == StagePhase.Wave1)
            {
                int alive = CountAlive(_wave1Enemies);
                if (alive <= 0)
                {
                    EnterWave2Phase();
                }
                else
                {
                    UpdatePhaseHud(alive);
                    UpdateOffscreenEnemyPointer(_wave1Enemies, alive);
                }
            }
            else if (_phase == StagePhase.Wave2)
            {
                int alive = CountAlive(_wave2Enemies);
                if (alive <= 0)
                {
                    EnterSkylineGauntletPhase();
                }
                else
                {
                    UpdatePhaseHud(alive);
                    UpdateOffscreenEnemyPointer(_wave2Enemies, alive);
                }
            }
            else if (_phase == StagePhase.SkylineGauntlet)
            {
                if (_player != null)
                {
                    float distLeft = Mathf.Max(0f, bossTriggerX - _player.transform.position.x);
                    if (_hud != null)
                    {
                        _hud.SetNavigationArrow(+1, $"GO RIGHT ▶▶  ({distLeft:F0}m)", new Color(1f, 0.86f, 0.28f, 1f));
                    }
                    if (_player.transform.position.x >= bossTriggerX)
                    {
                        if (_hud != null) _hud.SetNavigationArrow(0, "");
                        EnterBossFightPhase();
                    }
                }
            }
            else if (_hud != null)
            {
                _hud.SetNavigationArrow(0, "");
            }
        }

        private void UpdateOffscreenEnemyPointer(List<WireDummyTarget> group, int aliveCount)
        {
            if (_hud == null || _player == null) return;
            float px = _player.transform.position.x;
            float nearestDx = 0f;
            float bestAbs = float.MaxValue;
            foreach (var d in group)
            {
                if (d == null || !d.gameObject.activeInHierarchy || !d.IsAlive) continue;
                float dx = d.transform.position.x - px;
                if (Mathf.Abs(dx) < bestAbs)
                {
                    bestAbs = Mathf.Abs(dx);
                    nearestDx = dx;
                }
            }
            // Show directional pointer if nearest remaining enemy is > 8m off to the left or right!
            if (bestAbs > 8.0f && bestAbs < 200f)
            {
                int dir = nearestDx >= 0f ? +1 : -1;
                string txt = dir > 0 ? $"남은 적 {aliveCount}체 ▶▶" : $"◀◀ 남은 적 {aliveCount}체";
                _hud.SetNavigationArrow(dir, txt, new Color(1f, 0.45f, 0.86f, 1f));
            }
            else
            {
                _hud.SetNavigationArrow(0, "");
            }
        }

        private void EnterWave2Phase()
        {
            _phase = StagePhase.Wave2;
            SetEnemyGroupState(_wave2Enemies, active: true, allowRespawn: false);
            if (_player != null) _player.RefreshCachedSceneRefs();

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);
            foreach (var d in _wave2Enemies)
            {
                if (d != null && MagicalGirl2DVfx.Instance != null)
                {
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(d.AttachCenterWorld, new Color(1f, 0.36f, 0.84f, 1f), 2.1f, 0.28f);
                }
            }
            UpdatePhaseHud(CountAlive(_wave2Enemies));
        }

        private void EnterSkylineGauntletPhase()
        {
            _phase = StagePhase.SkylineGauntlet;
            if (_zone1BarrierObj != null) _zone1BarrierObj.SetActive(false);
            if (_cam != null) _cam.SetBounds(-21.5f, 136.0f, 1.65f, 12.4f);

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlaySlingshot(true);
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(new Vector3(zone1BarrierX, 4.5f, 0f), new Color(0.45f, 0.96f, 1f, 1f), 4.2f, 0.40f);
            }
            UpdatePhaseHud();
        }

        private void EnterBossFightPhase()
        {
            _phase = StagePhase.BossFight;
            if (_bossEntranceBarrierObj != null) _bossEntranceBarrierObj.SetActive(true);
            if (_cam != null) _cam.SetBounds(113.5f, 134.5f, 5.4f, 12.6f);
            if (_bgm != null) _bgm.SetBossTrack(true);

            if (_boss != null) _boss.ActivateBoss(_player, bossSpawnPos);
            if (_player != null) _player.RefreshCachedSceneRefs();

            if (_hud != null)
            {
                _hud.TriggerCutIn(
                    "WARNING · BOSS!!",
                    "NIGHTMARE MARIONETTE LORD 강림",
                    _player != null ? _player.ActivePortraitTexture : null,
                    new Color(1.0f, 0.24f, 0.40f, 1f),
                    1.05f
                );
            }
            UpdatePhaseHud();
        }

        private void HandleBossDefeated()
        {
            if (_phase == StagePhase.StageClear) return;
            _phase = StagePhase.StageClear;
            if (_bgm != null) _bgm.SetBossTrack(false);

            int falls = SkylineAbyssHazard.Instance != null ? SkylineAbyssHazard.Instance.TotalFalls : 0;
            int hpLeft = _player != null ? _player.CurrentHp : 5;
            int dodges = _player != null ? _player.PerfectDodgeCount : 0;
            float bestAir = _player != null ? _player.BestNoFloorAirTime : 0f;

            // Compute Final Stage 1 Rank (C -> SSS)!
            int score = 100;
            score -= falls * 18;
            score -= (5 - hpLeft) * 10;
            score += dodges * 12;
            score += Mathf.Min(25, Mathf.RoundToInt(bestAir * 2.5f));
            if (_stageElapsedSec < 110f) score += 15;

            string rank = score >= 120 ? "SSS"
                : (score >= 102 ? "SS"
                : (score >= 85 ? "S"
                : (score >= 68 ? "A"
                : (score >= 50 ? "B" : "C"))));

            string details =
                $"클리어 타임: {_stageElapsedSec:F1}초\n" +
                $"남은 체력: {hpLeft}/5  ·  심연 추락: {falls}회\n" +
                $"저스트 회피: {dodges}회  ·  최대 무착지 체공: {bestAir:F1}초";

            if (_hud != null)
            {
                _hud.SetObjective("STAGE 1 CLEAR!!", $"FINAL RANK {rank}", new Color(1f, 0.86f, 0.28f, 1f));
                _hud.ShowResultScreen(true, rank, details, RetryStage);
            }
        }

        private void HandlePlayerDefeated()
        {
            if (_phase == StagePhase.StageFailed || _phase == StagePhase.StageClear) return;
            StagePhase reachedPhase = _phase;
            _phase = StagePhase.StageFailed;
            if (_bgm != null) _bgm.SetBossTrack(false);

            int falls = SkylineAbyssHazard.Instance != null ? SkylineAbyssHazard.Instance.TotalFalls : 0;
            string details =
                $"도달 페이즈: {reachedPhase}\n" +
                $"생존 시간: {_stageElapsedSec:F1}초  ·  심연 추락: {falls}회\n" +
                "다시 도전해서 하늘을 꿰매세요!";

            if (_hud != null)
            {
                _hud.ShowResultScreen(false, "FAIL", details, RetryStage);
            }
        }

        private void RetryStage()
        {
            if (_player != null) _player.ResetForStageRetry(stageStartPos);
            BeginStageFromWave1();
        }

        private void UpdatePhaseHud(int remaining = 0)
        {
            if (_hud == null) return;
            switch (_phase)
            {
                case StagePhase.Wave1:
                    _hud.SetObjective("WAVE 1/2 · NIGHTMARE VANGUARD", $"남은 적 {remaining}체 처치 시 다음 웨이브! · [J] 베기 / [U] 실 포획→투척", new Color(0.45f, 0.94f, 1f, 1f));
                    break;
                case StagePhase.Wave2:
                    _hud.SetObjective("WAVE 2/2 · MASKED ELITES", $"남은 적 {remaining}체 모두 처치하면 오른쪽 활강 맵 개방! · [R] 필살기", new Color(1.0f, 0.56f, 0.94f, 1f));
                    break;
                case StagePhase.SkylineGauntlet:
                    _hud.SetObjective("SKYLINE OPEN!! ▶▶ 오른쪽으로 와이어 활강!", "바닥 심연 추락 시 -1 HP · 2.5D 네온 브릿지를 넘어 보스전으로!", new Color(1.0f, 0.86f, 0.30f, 1f));
                    break;
                case StagePhase.BossFight:
                    _hud.SetObjective("BOSS · NIGHTMARE MARIONETTE LORD", "실드 시 경량 적 포획→투척으로 실드 파괴!", new Color(1.0f, 0.26f, 0.44f, 1f));
                    break;
            }
        }

        private static void SetEnemyGroupState(List<WireDummyTarget> group, bool active, bool allowRespawn)
        {
            foreach (var d in group)
            {
                if (d == null) continue;
                d.allowRespawn = allowRespawn;
                d.gameObject.SetActive(active);
                if (active)
                {
                    d.ConfigureDummy(d.weightClass, d.isAerial, Vector2.zero,
                        hp: d.IsHeavy ? 8 : 4, patrolAmp: Vector2.zero, patrolSpd: 1.45f,
                        enableAI: true, firstAttackDelay: 1.2f, respawn: allowRespawn);
                }
            }
        }

        private static int CountAlive(List<WireDummyTarget> group)
        {
            int c = 0;
            for (int i = 0; i < group.Count; i++)
            {
                if (group[i] != null && group[i].gameObject.activeInHierarchy && group[i].IsAlive) c++;
            }
            return c;
        }

        private static GameObject CreateStageBarrier(string name, float x, float y, Color col)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(x, y, 0f);
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(0.8f, 22f);

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = new Vector3(0.22f, 14f, 1.4f);

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(col.r, col.g, col.b, 0.55f));
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            vis.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
