using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Complete Stage 1 Loop Director ("Stitch the Sky — Stage 1: Night Skyline")!
    ///   0. Title Screen ("STITCH THE SKY" + START GAME + CONTROLS over live night skyline!)
    ///   1. Wave 1 & Wave 2 (Zone 1 Rooftop Arena)
    ///   2. Skyline Wire Gauntlet ("고군분투" High-Altitude Chasm + 2.5D Neon Skybridge + 2 Healing Potions!)
    ///   3. Boss Fight ("NIGHTMARE MARIONETTE EMPRESS" — 6 patterns!)
    ///   4. 3.2-Second Cinematic Boss Victory Sequence (slow-mo bursts + Hero Victory Pose + Fanfare!)
    ///   5. Stage Clear / Game Over Ornate Pixel Rank Modal with 1-Click Retry!
    /// </summary>
    public class Stage1Director : MonoBehaviour
    {
        public static Stage1Director Instance { get; private set; }

        public enum StagePhase
        {
            Title = -1,
            Prologue = -2,
            Wave1 = 0,
            Wave2 = 1,
            SkylineGauntlet = 2,
            BossFight = 3,
            VictorySequence = 4,
            StageClear = 5,
            StageFailed = 6
        }

        [Header("Stage 1 Layout Coordinates")]
        public Vector3 stageStartPos = new Vector3(-19.0f, 3.05f, 0f);
        public Vector3 prologueRiftPos = new Vector3(-5.5f, 1.55f, 0f);
        public float zone1BarrierX = 30.8f;
        public float bossTriggerX = 106.5f;
        public float bossEntranceBarrierX = 104.2f;
        public Vector3 bossSpawnPos = new Vector3(128.0f, 9.0f, 0f);

        private StagePhase _phase = StagePhase.Title;
        private MagicalGirl2DController _player;
        private MagicalGirl2DCamera _cam;
        private MagicalGirl2DHud _hud;
        private MagicalGirl2DBgm _bgm;
        private NightmareBoss _boss;

        private GameObject _zone1BarrierObj;
        private GameObject _bossEntranceBarrierObj;
        private GameObject _prologueRiftObj;
        private bool _prologueRiftReached;
        private bool _chapter4Announced;

        private readonly List<WireDummyTarget> _wave1Enemies = new List<WireDummyTarget>();
        private readonly List<WireDummyTarget> _wave2Enemies = new List<WireDummyTarget>();
        private readonly List<WireDummyTarget> _gauntletEnemies = new List<WireDummyTarget>();
        private readonly List<HealingPotionPickup> _potions = new List<HealingPotionPickup>();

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
            if (_player != null)
            {
                _player.OnPlayerDefeated -= HandlePlayerDefeated;
                _player.OnTransformedChanged -= HandlePlayerTransformedChanged;
            }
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
                _player.OnTransformedChanged -= HandlePlayerTransformedChanged;
                _player.OnTransformedChanged += HandlePlayerTransformedChanged;
            }
            if (_hud != null)
            {
                _hud.ConfigurePauseCallbacks(RetryStage, EnterTitleScreenPhase);
            }

            _zone1BarrierObj = CreateStageBarrier("Stage1_Zone1GateBarrier", zone1BarrierX, 5.5f, new Color(1.0f, 0.36f, 0.82f));
            _bossEntranceBarrierObj = CreateStageBarrier("Stage1_BossArenaBarrier", bossEntranceBarrierX, 8.5f, new Color(1.0f, 0.20f, 0.36f));
            _bossEntranceBarrierObj.SetActive(false);
            _prologueRiftObj = CreatePrologueAwakeningRift(prologueRiftPos);
            _prologueRiftObj.SetActive(false);

            // Categorize scene enemies cleanly Left -> Right!
            var allDummies = FindObjectsByType<WireDummyTarget>(FindObjectsSortMode.None);
            var zone1Light = new List<WireDummyTarget>();
            var zone1Heavy = new List<WireDummyTarget>();

            foreach (var d in allDummies)
            {
                if (d == null || d.GetComponent<NightmareBoss>() != null) continue;
                if (d.transform.position.x > 32f) _gauntletEnemies.Add(d);
                else
                {
                    if (d.IsHeavy) zone1Heavy.Add(d);
                    else zone1Light.Add(d);
                }
            }

            zone1Light.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            zone1Heavy.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

            for (int i = 0; i < zone1Light.Count; i++)
            {
                if (i < 2) _wave1Enemies.Add(zone1Light[i]);
                else if (i < 4) _wave2Enemies.Add(zone1Light[i]);
                else zone1Light[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < zone1Heavy.Count; i++)
            {
                if (i == 1) _wave1Enemies.Add(zone1Heavy[i]);
                else if (i == 2 || i == 3) _wave2Enemies.Add(zone1Heavy[i]);
                else zone1Heavy[i].gameObject.SetActive(false);
            }

            // Spawn 2 Pixel-Art Magical Healing Potions along Phase 2 (Back Lane reward!) & Pre-Boss!
            SpawnHealingPotion("HealingPotion_Skybridge25D", new Vector3(65.0f, 5.45f, 4.0f));
            SpawnHealingPotion("HealingPotion_PreBossHelipad", new Vector3(109.2f, 6.05f, 0f));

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

            EnterTitleScreenPhase();
        }

        private void SpawnHealingPotion(string potionName, Vector3 pos)
        {
            var go = new GameObject(potionName);
            go.transform.position = pos;
            var p = go.AddComponent<HealingPotionPickup>();
            p.healAmount = 2;
            _potions.Add(p);
        }

        public void EnterTitleScreenPhase()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            _phase = StagePhase.Title;
            if (_player != null)
            {
                _player.ResetForStageRetry(stageStartPos);
                _player.SetTransformedImmediate(true);
                _player.IsInputLocked = true;
            }
            if (_boss != null) _boss.DeactivateAndReset();
            if (_prologueRiftObj != null) _prologueRiftObj.SetActive(false);
            if (_cam != null)
            {
                _cam.SetBounds(-21.5f, 28.0f, 1.65f, 11.4f);
                _cam.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.MagicalNight);
            }
            if (_bgm != null) _bgm.SetBossTrack(false);

            // Calmly hide active enemies while Title Screen frames the nocturnal Tokyo skyline
            SetEnemyGroupState(_wave1Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_wave2Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_gauntletEnemies, active: false, allowRespawn: true);

            if (_hud != null)
            {
                _hud.SetPaused(false);
                _hud.HideResultScreen();
                _hud.HideDialogueBanner();
                _hud.SetVictoryBanner(false);
                _hud.SetDefeatOverlay(0f, false);
                _hud.SetNavigationArrow(0, "");
                _hud.ShowTitleScreen(BeginProloguePhase);
            }
        }

        /// <summary>
        /// PROLOGUE ("평범한 방과 후"):
        /// Starts as Normal Student (변신전) in Golden Sunset!
        /// Learn Move [A/D] & Jump / Double Jump [SPACE x2] -> Reach Starlight Rift -> Press [T] for First Transformation!
        /// </summary>
        public void BeginProloguePhase()
        {
            _stageElapsedSec = 0f;
            _phase = StagePhase.Prologue;
            _prologueRiftReached = false;
            _chapter4Announced = false;

            if (SkylineAbyssHazard.Instance != null) SkylineAbyssHazard.Instance.ResetStats();
            if (DepthLaneGimmickController.Instance != null) DepthLaneGimmickController.Instance.ResetGimmick();
            if (_boss != null) _boss.DeactivateAndReset();
            EnemyAttackProjectile.ClearAll();

            if (_player != null)
            {
                _player.ResetForStageRetry(stageStartPos);
                _player.SetTransformedImmediate(false); // Normal Student (변신전) for Prologue!
                _player.IsInputLocked = false;
            }
            if (_cam != null)
            {
                _cam.SetBounds(-21.5f, 28.0f, 1.65f, 11.4f);
                _cam.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.GoldenSunset);
            }
            if (_bgm != null) _bgm.SetBossTrack(false);
            if (_zone1BarrierObj != null) _zone1BarrierObj.SetActive(true);
            if (_bossEntranceBarrierObj != null) _bossEntranceBarrierObj.SetActive(false);
            if (_prologueRiftObj != null) _prologueRiftObj.SetActive(true);

            SetEnemyGroupState(_wave1Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_wave2Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_gauntletEnemies, active: false, allowRespawn: true);

            if (_hud != null)
            {
                _hud.HideTitleScreen();
                _hud.HideResultScreen();
                _hud.SetVictoryBanner(false);
                _hud.SetDefeatOverlay(0f, false);
                _hud.SetMinimapContext("PROLOGUE", showRift: true, riftWorldX: prologueRiftPos.x);
                _hud.SetNavigationArrow(+1, "빛나는 균열로 ▶▶", new Color(1f, 0.88f, 0.34f));
                _hud.SetObjective("PROLOGUE · 평범한 방과 후", "[A/D] 이동 · [SPACE ×2] 더블점프로 오른쪽 빛나는 균열에 다가가세요!", new Color(1f, 0.82f, 0.44f));
                _hud.ShowDialogueBanner(
                    "◆ PROLOGUE · 평범한 방과 후",
                    "\"노을 진 방과 후 골목... 어? 저 앞 하늘에 빛나는 균열이 열렸어!\"\n[A/D] 이동 · [SPACE ×2] 더블점프로 오른쪽 균열에 다가가 보자!"
                );
            }
        }

        private void HandlePlayerTransformedChanged(bool transformedNow)
        {
            if (_phase == StagePhase.Prologue && transformedNow)
            {
                if (_prologueRiftObj != null) _prologueRiftObj.SetActive(false);
                if (_cam != null) _cam.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.MagicalNight);
                if (_hud != null) _hud.HideDialogueBanner();
                BeginStageFromWave1(fromPrologue: true);
            }
        }

        public void BeginStageFromWave1()
        {
            BeginStageFromWave1(fromPrologue: false);
        }

        public void BeginStageFromWave1(bool fromPrologue)
        {
            if (!fromPrologue) _stageElapsedSec = 0f;
            _phase = StagePhase.Wave1;
            _chapter4Announced = false;

            if (_prologueRiftObj != null) _prologueRiftObj.SetActive(false);
            if (_player != null)
            {
                _player.IsInputLocked = false;
                if (!_player.IsTransformed) _player.SetTransformedImmediate(true);
            }
            if (_cam != null)
            {
                _cam.SetBounds(-21.5f, 28.0f, 1.65f, 11.4f);
                _cam.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.MagicalNight);
            }
            if (SkylineAbyssHazard.Instance != null) SkylineAbyssHazard.Instance.ResetStats();
            if (DepthLaneGimmickController.Instance != null) DepthLaneGimmickController.Instance.ResetGimmick();
            if (_boss != null) _boss.DeactivateAndReset();
            if (_hud != null)
            {
                _hud.HideTitleScreen();
                _hud.HideResultScreen();
                _hud.HideDialogueBanner();
                _hud.SetVictoryBanner(false);
                _hud.SetDefeatOverlay(0f, false);
                _hud.SetNavigationArrow(0, "");
                _hud.SetMinimapContext("CH.1 · 첫 변신");
                _hud.TriggerCutIn("CHAPTER 1 · 첫 번째 변신", "기본 공격 [J/좌클릭] & 와이어 이동 [Q]으로 악몽 인형 격파!", _player != null ? _player.ActivePortraitTexture : null, new Color(0.18f, 0.96f, 1f), 1.25f);
            }
            if (_bgm != null) _bgm.SetBossTrack(false);
            if (!fromPrologue && MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayTransform(true);

            EnemyAttackProjectile.ClearAll();
            for (int i = 0; i < _potions.Count; i++)
                if (_potions[i] != null) _potions[i].ResetPickup();

            if (_zone1BarrierObj != null) _zone1BarrierObj.SetActive(true);
            if (_bossEntranceBarrierObj != null) _bossEntranceBarrierObj.SetActive(false);

            SetEnemyGroupState(_wave1Enemies, active: true, allowRespawn: false);
            SetEnemyGroupState(_wave2Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_gauntletEnemies, active: true, allowRespawn: true);

            if (_player != null) _player.RefreshCachedSceneRefs();
            UpdatePhaseHud(CountAlive(_wave1Enemies));
        }

        public void JumpToBossFightForShowcase()
        {
            if (!_initialized) InitializeStage();
            if (_hud != null) _hud.HideTitleScreen();
            if (_player != null) _player.IsInputLocked = false;
            if (_zone1BarrierObj != null) _zone1BarrierObj.SetActive(false);
            SetEnemyGroupState(_wave1Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_wave2Enemies, active: false, allowRespawn: false);
            for (int i = 0; i < _potions.Count; i++)
                if (_potions[i] != null) _potions[i].ResetPickup();
            if (_player != null)
            {
                _player.transform.position = new Vector3(114.0f, 5.45f, 0f);
                var rb = _player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
            EnterBossFightPhase();
        }

        public void JumpToSkybridgeForShowcase()
        {
            if (!_initialized) InitializeStage();
            if (_hud != null) _hud.HideTitleScreen();
            if (_player != null) _player.IsInputLocked = false;
            if (_zone1BarrierObj != null) _zone1BarrierObj.SetActive(false);
            SetEnemyGroupState(_wave1Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_wave2Enemies, active: false, allowRespawn: false);
            if (DepthLaneGimmickController.Instance != null) DepthLaneGimmickController.Instance.ResetGimmick();
            EnterSkylineGauntletPhase();
            if (_player != null)
            {
                _player.transform.position = new Vector3(62.0f, 4.95f, 2.2f);
                var rb = _player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
        }

        private void Update()
        {
            if (!_initialized || _phase == StagePhase.Title || _phase == StagePhase.VictorySequence
                || _phase == StagePhase.StageClear || _phase == StagePhase.StageFailed) return;
            if (_hud != null && _hud.IsPaused) return;

            _stageElapsedSec += Time.deltaTime;

            if (_phase == StagePhase.Prologue)
            {
                if (_prologueRiftObj != null)
                {
                    _prologueRiftObj.transform.Rotate(0f, 90f * Time.deltaTime, 45f * Time.deltaTime);
                    float bob = Mathf.Sin(Time.time * 3.2f) * 0.16f;
                    _prologueRiftObj.transform.position = prologueRiftPos + Vector3.up * bob;
                }
                if (_player != null)
                {
                    float dist = Vector2.Distance(_player.transform.position + Vector3.up * 0.6f, prologueRiftPos);
                    if (!_prologueRiftReached && (dist <= 2.4f || _player.transform.position.x >= prologueRiftPos.x - 1.5f))
                    {
                        _prologueRiftReached = true;
                        if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayHealPotion();
                        if (MagicalGirl2DVfx.Instance != null)
                            MagicalGirl2DVfx.Instance.SpawnShockwaveRing(prologueRiftPos, new Color(1f, 0.38f, 0.88f, 1f), 3.6f, 0.36f);
                        if (_hud != null)
                        {
                            _hud.SetNavigationArrow(0, "");
                            _hud.SetObjective("PROLOGUE · 첫 번째 변신!", "[T] 키를 눌러 마법소녀로 각성하세요!", new Color(1f, 0.42f, 0.90f));
                            _hud.ShowDialogueBanner(
                                "◆ PROLOGUE · 별빛의 공명",
                                "\"이 빛... 내 손끝에서 마법의 실이 깨어나고 있어!!\"\n지금 [T] 키를 눌러 첫 번째 변신을 시작하세요!"
                            );
                        }
                    }
                    else if (!_prologueRiftReached && _player.HasDoubleJumped && _hud != null)
                    {
                        _hud.SetObjective("PROLOGUE · 더블점프 성공!!", "잘했어요! 오른쪽 빛나는 균열까지 이동해 [T]로 변신하세요!", new Color(0.42f, 0.98f, 1f));
                    }
                }
                return;
            }

            if (_phase == StagePhase.Wave1)
            {
                int alive = CountAlive(_wave1Enemies);
                if (alive <= 0) EnterWave2Phase();
                else
                {
                    UpdatePhaseHud(alive);
                    UpdateOffscreenEnemyPointer(_wave1Enemies, alive);
                }
            }
            else if (_phase == StagePhase.Wave2)
            {
                int alive = CountAlive(_wave2Enemies);
                if (alive <= 0) EnterSkylineGauntletPhase();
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
                    var gimmick = DepthLaneGimmickController.Instance;
                    bool onLockedBridge = gimmick != null && !gimmick.IsUnlocked && gimmick.IsPlayerOnBridge();
                    if (!_chapter4Announced && _player.transform.position.x >= 56.5f)
                    {
                        _chapter4Announced = true;
                        if (_hud != null)
                        {
                            _hud.SetMinimapContext("CH.4 · 스카이브릿지");
                            _hud.TriggerCutIn("CHAPTER 4 · 네온 스카이브릿지", "[W/S] 3레인 전투 & BACK 레인 봉인 코어 2개 파괴!", _player.ActivePortraitTexture, new Color(1f, 0.28f, 0.76f), 1.25f);
                        }
                    }
                    if (onLockedBridge && _hud != null)
                    {
                        _hud.SetObjective(
                            $"CHAPTER 4 · 봉인 코어 {gimmick.RemainingCores}개 남음!",
                            "[W/S] 3레인 빔 회피! 뒤쪽(BACK) 레인의 봉인 코어 2개 파괴 시 관문 개방!",
                            new Color(1f, 0.44f, 0.90f, 1f));
                        _hud.SetNavigationArrow(0, "");
                    }
                    else
                    {
                        float distLeft = Mathf.Max(0f, bossTriggerX - _player.transform.position.x);
                        if (_hud != null)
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
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(d.AttachCenterWorld, new Color(1f, 0.36f, 0.84f, 1f), 2.1f, 0.28f);
            }
            if (_hud != null)
            {
                _hud.SetMinimapContext("CH.2 · 밤의 골목");
                _hud.TriggerCutIn("CHAPTER 2 · 밤의 골목", "경량 적 [U/우클릭] 포획 → 투척으로 중량 적 격파!", _player != null ? _player.ActivePortraitTexture : null, new Color(1f, 0.46f, 0.92f), 1.20f);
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
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(new Vector3(zone1BarrierX, 4.5f, 0f), new Color(0.45f, 0.96f, 1f, 1f), 4.2f, 0.40f);
            if (_hud != null)
            {
                _hud.SetMinimapContext("CH.3 · 고층 도시");
                _hud.TriggerCutIn("CHAPTER 3 · 고층 도시", "공중 기동 [Q] · 더블점프 · 탄환 패링 [J]으로 고층 돌파!", _player != null ? _player.ActivePortraitTexture : null, new Color(1f, 0.86f, 0.30f), 1.25f);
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
                _hud.SetMinimapContext("FINAL · BOSS");
                _hud.TriggerCutIn(
                    "WARNING · BOSS!!",
                    "NIGHTMARE MARIONETTE EMPRESS 강림",
                    _player != null ? _player.ActivePortraitTexture : null,
                    new Color(1.0f, 0.24f, 0.40f, 1f),
                    1.05f
                );
            }
            UpdatePhaseHud();
        }

        private void HandleBossDefeated()
        {
            if (_phase == StagePhase.VictorySequence || _phase == StagePhase.StageClear) return;
            _phase = StagePhase.VictorySequence;
            StartCoroutine(BossVictorySequenceRoutine());
        }

        /// <summary>
        /// 3.2-Second Cinematic Boss Victory Celebration!
        /// Slow-mo multi-burst boss shatter -> Triumphant Victory Fanfare -> Hero Victory Pose & Star Shower -> Rank Modal!
        /// </summary>
        private IEnumerator BossVictorySequenceRoutine()
        {
            Vector3 bossPos = _boss != null ? _boss.transform.position : bossSpawnPos;
            if (_bgm != null) _bgm.SetBossTrack(false);

            // Beat 1: Slow-mo dramatic final shatter bursts tearing across the Boss!
            Time.timeScale = 0.22f;
            if (_hud != null) _hud.SetUltimateOverlay(0.45f, whiteFlashAlpha: 0.65f);
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayShatter(true);

            for (int i = 0; i < 4; i++)
            {
                Vector3 off = new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(-1.2f, 1.4f), 0f);
                if (MagicalGirl2DVfx.Instance != null)
                {
                    MagicalGirl2DVfx.Instance.SpawnImpactStar(bossPos + off, new Color(1f, 0.86f, 0.30f, 1f), 3.2f, 0.32f);
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(bossPos + off, (i % 2 == 0) ? new Color(1f, 0.46f, 0.92f, 1f) : new Color(0.45f, 0.96f, 1f, 1f), 4.4f, 0.36f);
                }
                if (PuppeteerActionTrails.Instance != null)
                {
                    PuppeteerActionTrails.Instance.SpawnSpaceCut(bossPos + off, i * 42f - 50f, 7.2f, new Color(1f, 0.86f, 0.34f, 1f), 0.34f, 0.24f);
                }
                if (i == 2 && MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayPuppetCrash();
                yield return new WaitForSecondsRealtime(0.22f);
            }

            // Beat 2: Return to crisp normal time + Triumphant Victory Fanfare + Hero Victory Pose!
            Time.timeScale = 1.0f;
            if (_hud != null)
            {
                _hud.SetUltimateOverlay(0f, whiteFlashAlpha: 0.45f);
                _hud.SetVictoryBanner(true, "★ BOSS DEFEATED!! ★", "밤하늘의 악몽을 꿰매어 봉인했습니다!");
            }
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayVictoryFanfare();
            if (_player != null) _player.PlayVictoryCelebrationPose();

            // Golden-cyan celebratory star-ring shower around the Magical Girl!
            for (int s = 0; s < 3; s++)
            {
                if (_player != null && MagicalGirl2DVfx.Instance != null)
                {
                    Vector3 hc = _player.transform.position + Vector3.up * 0.65f;
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(hc, (s % 2 == 0) ? new Color(1f, 0.88f, 0.34f, 1f) : new Color(0.45f, 0.96f, 1f, 1f), 2.8f + s * 0.9f, 0.42f);
                }
                yield return new WaitForSecondsRealtime(0.55f);
            }

            // Beat 3: Show Final Ornate Pixel-Art Rank Result Modal!
            _phase = StagePhase.StageClear;
            if (_hud != null) _hud.SetVictoryBanner(false);

            int falls = SkylineAbyssHazard.Instance != null ? SkylineAbyssHazard.Instance.TotalFalls : 0;
            int hpLeft = _player != null ? _player.CurrentHp : 5;
            int dodges = _player != null ? _player.PerfectDodgeCount : 0;
            float bestAir = _player != null ? _player.BestNoFloorAirTime : 0f;

            int score = 100 - falls * 18 - (5 - hpLeft) * 10 + dodges * 12 + Mathf.Min(25, Mathf.RoundToInt(bestAir * 2.5f));
            if (_stageElapsedSec < 120f) score += 15;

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
            if (_phase == StagePhase.StageFailed || _phase == StagePhase.StageClear || _phase == StagePhase.VictorySequence) return;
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
                _hud.SetDefeatOverlay(0.42f, false);
                _hud.ShowResultScreen(false, "FAIL", details, RetryStage);
            }
        }

        private void RetryStage()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            if (_player != null)
            {
                _player.IsInputLocked = false;
                _player.ResetForStageRetry(stageStartPos);
            }
            BeginStageFromWave1();
        }

        private void UpdatePhaseHud(int remaining = 0)
        {
            if (_hud == null) return;
            switch (_phase)
            {
                case StagePhase.Wave1:
                    _hud.SetObjective("CHAPTER 1 · 첫 번째 변신", $"남은 적 {remaining}체 · [J/좌클릭] 기본 공격 & [Q] 와이어 이동 익히기!", new Color(0.45f, 0.94f, 1f, 1f));
                    break;
                case StagePhase.Wave2:
                    _hud.SetObjective("CHAPTER 2 · 밤의 골목", $"남은 적 {remaining}체 · [U/우클릭] 포획→투척 익히기! · 100% 시 [R] 필살기", new Color(1.0f, 0.56f, 0.94f, 1f));
                    break;
                case StagePhase.SkylineGauntlet:
                    _hud.SetObjective("CHAPTER 3 · 고층 도시 ▶▶", "[Q] 공중 기동 · [SPACE×2] 더블점프 · [J] 탄환 패링으로 스카이브릿지까지!", new Color(1.0f, 0.86f, 0.30f, 1f));
                    break;
                case StagePhase.BossFight:
                    _hud.SetObjective("FINAL BOSS · NIGHTMARE EMPRESS", "배운 모든 기술 총동원! 2페이즈 [W/S] 3레인 회피 & 등 뒤 우회 파훼!", new Color(1f, 0.26f, 0.44f, 1f));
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
                        hp: d.IsHeavy ? 10 : 5, patrolAmp: Vector2.zero, patrolSpd: 1.55f,
                        enableAI: true, firstAttackDelay: 1.0f, respawn: allowRespawn);
                }
            }
        }

        private static int CountAlive(List<WireDummyTarget> group)
        {
            int c = 0;
            for (int i = 0; i < group.Count; i++)
                if (group[i] != null && group[i].gameObject.activeInHierarchy && group[i].IsAlive) c++;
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

        private static GameObject CreatePrologueAwakeningRift(Vector3 pos)
        {
            var go = new GameObject("Prologue_StarlightRift");
            go.transform.position = pos;

            var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
            core.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1.0f, 0.34f, 0.88f, 0.95f));
            core.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = new Vector3(1.05f, 0.14f, 1.05f);
            var rMat = new Material(sh);
            if (rMat.HasProperty("_BaseColor")) rMat.SetColor("_BaseColor", new Color(0.18f, 0.96f, 1.0f, 0.92f));
            ring.GetComponent<MeshRenderer>().sharedMaterial = rMat;

            var lGo = new GameObject("RiftPointLight");
            lGo.transform.SetParent(go.transform, false);
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.40f, 0.90f);
            pt.intensity = 10.5f;
            pt.range = 8.0f;
            return go;
        }
    }
}
