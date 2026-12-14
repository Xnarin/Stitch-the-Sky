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

        public enum PrologueStep
        {
            None = 0,
            Step01_MoveJump = 1,
            Step02_Transform = 2,
            Step03_WireMove = 3,
            Step04A_Combat = 4,
            Step04B_CaptureThrow = 5,
            Step05_Dodge = 6,
            Step06_Depth3Lane = 7,
            Step07_Ultimate = 8,
            Step08_Departure = 9
        }

        [Header("Stage 1 Layout Coordinates")]
        public Vector3 stageStartPos = new Vector3(-19.0f, 3.05f, 0f);
        public Vector3 prologueStartPos = new Vector3(-168.0f, 0.85f, 0f);
        public Vector3 prologueCheckpointPos = new Vector3(-141.5f, 3.35f, 0f);
        public Vector3 prologueBackLaneTargetPos = new Vector3(-78.0f, 3.35f, 4.4f);
        public float zone1BarrierX = 30.8f;
        public float bossTriggerX = 106.5f;
        public float bossEntranceBarrierX = 104.2f;
        public Vector3 bossSpawnPos = new Vector3(128.0f, 9.0f, 0f);

        private StagePhase _phase = StagePhase.Title;
        private PrologueStep _prologueStep = PrologueStep.None;
        private MagicalGirl2DController _player;
        private MagicalGirl2DCamera _cam;
        private MagicalGirl2DHud _hud;
        private MagicalGirl2DBgm _bgm;
        private NightmareBoss _boss;

        private GameObject _zone1BarrierObj;
        private GameObject _bossEntranceBarrierObj;
        private GameObject _prologueGapBarrierObj;
        private GameObject _prologueBeaconObj;
        private AlleyDepthZone _prologueDepthZone;
        private WireDummyTarget _prologueCombatDummy;
        private WireDummyTarget _prologueCaptureDummy;
        private WireDummyTarget _prologueUltDummy1;
        private WireDummyTarget _prologueUltDummy2;
        private float _prologueDodgeShotTimer;
        private bool _prologueStepBusy;
        private bool _chapter4Announced;

        private readonly List<WireDummyTarget> _wave1Enemies = new List<WireDummyTarget>();
        private readonly List<WireDummyTarget> _wave2Enemies = new List<WireDummyTarget>();
        private readonly List<WireDummyTarget> _gauntletEnemies = new List<WireDummyTarget>();
        private readonly List<HealingPotionPickup> _potions = new List<HealingPotionPickup>();

        private float _stageElapsedSec;
        private bool _initialized;

        public StagePhase CurrentPhase => _phase;
        public PrologueStep CurrentPrologueStep => _prologueStep;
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
                _player.OnPlayerPuppetThrown -= HandleProloguePuppetThrown;
                _player.OnPlayerDashed -= HandleProloguePlayerDashed;
                _player.OnUltimateStrikeWorld -= HandlePrologueUltimateCast;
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
                _player.OnPlayerPuppetThrown -= HandleProloguePuppetThrown;
                _player.OnPlayerPuppetThrown += HandleProloguePuppetThrown;
                _player.OnPlayerDashed -= HandleProloguePlayerDashed;
                _player.OnPlayerDashed += HandleProloguePlayerDashed;
                _player.OnUltimateStrikeWorld -= HandlePrologueUltimateCast;
                _player.OnUltimateStrikeWorld += HandlePrologueUltimateCast;
            }
            if (_hud != null)
            {
                _hud.ConfigurePauseCallbacks(RetryStage, EnterTitleScreenPhase);
            }

            _zone1BarrierObj = CreateStageBarrier("Stage1_Zone1GateBarrier", zone1BarrierX, 5.5f, new Color(1.0f, 0.36f, 0.82f));
            _bossEntranceBarrierObj = CreateStageBarrier("Stage1_BossArenaBarrier", bossEntranceBarrierX, 8.5f, new Color(1.0f, 0.20f, 0.36f));
            _bossEntranceBarrierObj.SetActive(false);

            // Dedicated Prologue Map barriers, 2.5D 3-Lane Zone & beacon (X = -176 .. -66, completely separate from Stage 1!)
            _prologueGapBarrierObj = CreateStageBarrier("Prologue_TransformGapBarrier", -128.2f, 5.5f, new Color(0.18f, 0.96f, 1.0f));
            _prologueGapBarrierObj.SetActive(false);
            _prologueBeaconObj = CreatePrologueAwakeningRift(prologueCheckpointPos);
            _prologueBeaconObj.SetActive(false);

            var depthObj = GameObject.Find("Prologue_25D_3LaneZone");
            if (depthObj != null)
            {
                _prologueDepthZone = depthObj.GetComponent<AlleyDepthZone>();
                if (_prologueDepthZone != null) _prologueDepthZone.isActiveZone = false;
            }

            // Find dedicated Prologue practice dummies (inactive by default)
            var allDummiesInc = FindObjectsByType<WireDummyTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var d in allDummiesInc)
            {
                if (d == null) continue;
                if (d.name == "Prologue_CombatDummy_01") { _prologueCombatDummy = d; d.gameObject.SetActive(false); }
                else if (d.name == "Prologue_CaptureDummy_02") { _prologueCaptureDummy = d; d.gameObject.SetActive(false); }
                else if (d.name == "Prologue_UltDummy_01") { _prologueUltDummy1 = d; d.gameObject.SetActive(false); }
                else if (d.name == "Prologue_UltDummy_02") { _prologueUltDummy2 = d; d.gameObject.SetActive(false); }
            }

            // Categorize Stage 1 scene enemies cleanly Left -> Right (excluding isolated Prologue zone X < -60!)
            var allDummies = FindObjectsByType<WireDummyTarget>(FindObjectsSortMode.None);
            var zone1Light = new List<WireDummyTarget>();
            var zone1Heavy = new List<WireDummyTarget>();

            foreach (var d in allDummies)
            {
                if (d == null || d.GetComponent<NightmareBoss>() != null) continue;
                if (d.transform.position.x < -60f) continue;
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
            _prologueStep = PrologueStep.None;
            _prologueStepBusy = false;
            if (_player != null)
            {
                _player.IsPrologueProtected = false;
                _player.ResetForStageRetry(stageStartPos);
                _player.SetTransformedImmediate(true);
                _player.IsInputLocked = true;
            }
            if (_boss != null) _boss.DeactivateAndReset();
            if (_prologueBeaconObj != null) _prologueBeaconObj.SetActive(false);
            if (_prologueGapBarrierObj != null) _prologueGapBarrierObj.SetActive(false);
            if (_prologueDepthZone != null) _prologueDepthZone.isActiveZone = false;
            if (_prologueCombatDummy != null) _prologueCombatDummy.gameObject.SetActive(false);
            if (_prologueCaptureDummy != null) _prologueCaptureDummy.gameObject.SetActive(false);
            if (_prologueUltDummy1 != null) _prologueUltDummy1.gameObject.SetActive(false);
            if (_prologueUltDummy2 != null) _prologueUltDummy2.gameObject.SetActive(false);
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
                _hud.SetPrologueMode(false);
                _hud.StopVnSequence();
                _hud.HideStageTitleCard();
                _hud.HideResultScreen();
                _hud.HideDialogueBanner();
                _hud.SetVictoryBanner(false);
                _hud.SetDefeatOverlay(0f, false);
                _hud.SetNavigationArrow(0, "");
                _hud.ShowTitleScreen(BeginProloguePhase);
            }
        }

        /// <summary>
        /// STANDALONE PROLOGUE MAP (X = -176 .. -66, BEFORE Stage 01!):
        /// MapleStory / LaTale-style Visual Novel Cutscene + Lighthearted 01~06 Warmup -> "— STITCH THE SKY — Stage 01"!
        /// </summary>
        public void BeginProloguePhase()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            _stageElapsedSec = 0f;
            _phase = StagePhase.Prologue;
            _prologueStep = PrologueStep.Step01_MoveJump;
            _prologueStepBusy = false;
            _prologueDodgeShotTimer = 0f;
            _chapter4Announced = false;

            if (SkylineAbyssHazard.Instance != null) SkylineAbyssHazard.Instance.ResetStats();
            if (DepthLaneGimmickController.Instance != null) DepthLaneGimmickController.Instance.ResetGimmick();
            if (_boss != null) _boss.DeactivateAndReset();
            EnemyAttackProjectile.ClearAll();

            if (_player != null)
            {
                _player.IsPrologueProtected = true;
                _player.ResetForStageRetry(prologueStartPos);
                _player.SetTransformedImmediate(false); // Normal Student (변신전) for 01. 순찰 시작!
                _player.IsInputLocked = true; // Locked gently while VN cutscene opens!
                _player.RefreshCachedSceneRefs();
            }
            if (_cam != null)
            {
                _cam.SetBounds(-171.0f, -72.0f, 1.65f, 11.4f);
                _cam.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.GoldenSunset);
            }
            if (_bgm != null) _bgm.SetBossTrack(false);
            if (_zone1BarrierObj != null) _zone1BarrierObj.SetActive(true);
            if (_bossEntranceBarrierObj != null) _bossEntranceBarrierObj.SetActive(false);
            if (_prologueGapBarrierObj != null) _prologueGapBarrierObj.SetActive(true);
            if (_prologueBeaconObj != null)
            {
                _prologueBeaconObj.transform.position = prologueCheckpointPos;
                _prologueBeaconObj.SetActive(true);
            }
            if (_prologueDepthZone != null) _prologueDepthZone.isActiveZone = false;
            if (_prologueCombatDummy != null) _prologueCombatDummy.gameObject.SetActive(false);
            if (_prologueCaptureDummy != null) _prologueCaptureDummy.gameObject.SetActive(false);
            if (_prologueUltDummy1 != null) _prologueUltDummy1.gameObject.SetActive(false);
            if (_prologueUltDummy2 != null) _prologueUltDummy2.gameObject.SetActive(false);

            SetEnemyGroupState(_wave1Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_wave2Enemies, active: false, allowRespawn: false);
            SetEnemyGroupState(_gauntletEnemies, active: false, allowRespawn: true);

            if (_hud != null)
            {
                _hud.SetPaused(false);
                _hud.HideTitleScreen();
                _hud.HideResultScreen();
                _hud.HideStageTitleCard();
                _hud.SetVictoryBanner(false);
                _hud.SetDefeatOverlay(0f, false);
                _hud.SetPrologueMode(true, SkipPrologueToStage1);
                _hud.SetNavigationArrow(0, "");
                _hud.SetObjective("01 · 순찰 시작", "프롤로그 시작 — [SPACE / 클릭]으로 대화 진행", new Color(1f, 0.84f, 0.44f));

                _hud.PlayVnSequence(new[]
                {
                    new MagicalGirl2DHud.VnLine("01 · 순찰 시작", "유나", "「오늘도 별일 없으면 좋겠는데~」", "Default"),
                    new MagicalGirl2DHud.VnLine("01 · 순찰 시작", "유나", "「일단 가볍게 몸부터 풀어 볼까?」", "SmileHappy"),
                }, () =>
                {
                    if (_phase != StagePhase.Prologue) return;
                    _hud.SetObjective("01 · 순찰 시작", "[A / D] 이동 · [SPACE ×2] 점프/더블점프로 오른쪽 옥상 전망대로!", new Color(1f, 0.84f, 0.44f));
                    _hud.SetNavigationArrow(+1, "전망대로 ▶▶", new Color(1f, 0.86f, 0.34f));
                });
            }
        }

        public void SkipPrologueToStage1()
        {
            if (_phase != StagePhase.Prologue) return;
            StopAllCoroutines();
            if (_hud != null)
            {
                _hud.StopVnSequence();
                _hud.SetPrologueMode(false);
                _hud.SetNavigationArrow(0, "");
            }
            PlayStage01TitleCardAndStart();
        }

        private void StartPrologueStep02_Transform()
        {
            _prologueStep = PrologueStep.Step02_Transform;
            if (_prologueBeaconObj != null) _prologueBeaconObj.SetActive(false);
            if (_hud == null) return;
            _hud.SetNavigationArrow(0, "");
            _hud.PlayVnSequence(new[]
            {
                new MagicalGirl2DHud.VnLine("02 · 변신", "유나", "「이쯤이면 아무도 안 보겠지?」", "Surprised"),
                new MagicalGirl2DHud.VnLine("02 · 변신", "유나", "「좋아, 슬슬 변신해 보자!」", "SparkleStar"),
            }, () =>
            {
                if (_phase != StagePhase.Prologue) return;
                _hud.SetObjective("02 · 변신", "[T] — 마법소녀로 변신하기!", new Color(1f, 0.44f, 0.90f));
            });
        }

        private void HandlePlayerTransformedChanged(bool transformedNow)
        {
            if (_phase == StagePhase.Prologue && _prologueStep == PrologueStep.Step02_Transform && transformedNow && !_prologueStepBusy)
            {
                StartCoroutine(AdvanceToStep03WireRoutine());
            }
        }

        private IEnumerator AdvanceToStep03WireRoutine()
        {
            _prologueStepBusy = true;
            if (_cam != null) _cam.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.MagicalNight);
            if (_prologueGapBarrierObj != null)
            {
                if (MagicalGirl2DVfx.Instance != null)
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(new Vector3(-128.2f, 4.0f, 0f), new Color(0.24f, 0.96f, 1f, 1f), 3.6f, 0.35f);
                _prologueGapBarrierObj.SetActive(false);
            }
            yield return new WaitForSeconds(0.45f);
            _prologueStepBusy = false;
            if (_phase != StagePhase.Prologue) yield break;

            _prologueStep = PrologueStep.Step03_WireMove;
            if (_hud != null)
            {
                _hud.PlayVnSequence(new[]
                {
                    new MagicalGirl2DHud.VnLine("03 · 와이어 이동", "마법소녀 유나", "「걸어가기엔 좀 멀잖아?」", "Default"),
                    new MagicalGirl2DHud.VnLine("03 · 와이어 이동", "마법소녀 유나", "「실을 연결해서 건너가 보자.」", "SparkleStar"),
                }, () =>
                {
                    if (_phase != StagePhase.Prologue) return;
                    _hud.SetObjective("03 · 와이어 이동", "[Q] — 와이어 짚 & 스윙으로 건너편 네온 옥상으로!", new Color(0.28f, 0.96f, 1f));
                    _hud.SetNavigationArrow(+1, "와이어로 건너기 ▶▶", new Color(0.28f, 0.96f, 1f));
                });
            }
        }

        private void StartPrologueStep04A_Combat()
        {
            _prologueStep = PrologueStep.Step04A_Combat;
            if (_hud == null) return;
            _hud.SetNavigationArrow(0, "");
            _hud.PlayVnSequence(new[]
            {
                new MagicalGirl2DHud.VnLine("04 · 기본 전투", "마법소녀 유나", "「어라, 벌써 나왔네.」", "Surprised"),
                new MagicalGirl2DHud.VnLine("04 · 기본 전투", "마법소녀 유나", "「가볍게 상대해 볼까?」", "SparkleStar"),
            }, () =>
            {
                if (_phase != StagePhase.Prologue) return;
                if (_prologueCombatDummy != null)
                {
                    _prologueCombatDummy.transform.position = new Vector3(-94.0f, 4.3f, 0f);
                    _prologueCombatDummy.gameObject.SetActive(true);
                    _prologueCombatDummy.ConfigureDummy(WireDummyTarget.WeightClass.Light, aerial: true, Vector2.zero,
                        hp: 4, patrolAmp: new Vector2(0.8f, 0.3f), patrolSpd: 1.1f, enableAI: true, firstAttackDelay: 1.8f, respawn: false);
                    if (MagicalGirl2DVfx.Instance != null)
                        MagicalGirl2DVfx.Instance.SpawnShockwaveRing(_prologueCombatDummy.transform.position, new Color(1f, 0.36f, 0.84f, 1f), 2.4f, 0.32f);
                    if (_player != null) _player.RefreshCachedSceneRefs();
                }
                _hud.SetObjective("04 · 기본 전투", "[J / 좌클릭] — 기본 공격 & 탄환 패링으로 상대하기!", new Color(1f, 0.48f, 0.88f));
            });
        }

        private void StartPrologueStep04B_CaptureThrow()
        {
            _prologueStep = PrologueStep.Step04B_CaptureThrow;
            EnemyAttackProjectile.ClearAll();
            if (_hud == null) return;
            _hud.PlayVnSequence(new[]
            {
                new MagicalGirl2DHud.VnLine("04 · 기본 전투", "마법소녀 유나", "「이번엔 실로 잡아서 던져 보자!」", "SmileHappy"),
            }, () =>
            {
                if (_phase != StagePhase.Prologue) return;
                if (_prologueCaptureDummy != null)
                {
                    _prologueCaptureDummy.transform.position = new Vector3(-90.0f, 4.3f, 0f);
                    _prologueCaptureDummy.gameObject.SetActive(true);
                    _prologueCaptureDummy.ConfigureDummy(WireDummyTarget.WeightClass.Light, aerial: true, Vector2.zero,
                        hp: 4, patrolAmp: new Vector2(0.5f, 0.25f), patrolSpd: 0.9f, enableAI: false, firstAttackDelay: 9f, respawn: false);
                    if (MagicalGirl2DVfx.Instance != null)
                        MagicalGirl2DVfx.Instance.SpawnShockwaveRing(_prologueCaptureDummy.transform.position, new Color(0.28f, 0.96f, 1f, 1f), 2.4f, 0.32f);
                    if (_player != null) _player.RefreshCachedSceneRefs();
                }
                _hud.SetObjective("04 · 기본 전투", "[U / 우클릭] — 포획 & 투척! (실로 붙잡고 한 번 더 눌러 던지기)", new Color(0.45f, 0.96f, 1f));
            });
        }

        private void HandleProloguePuppetThrown()
        {
            if (_phase == StagePhase.Prologue && _prologueStep == PrologueStep.Step04B_CaptureThrow && !_prologueStepBusy)
            {
                StartCoroutine(AdvanceToStep05DodgeRoutine());
            }
        }

        private IEnumerator AdvanceToStep05DodgeRoutine()
        {
            _prologueStepBusy = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayHealPotion();
            yield return new WaitForSeconds(0.55f);
            _prologueStepBusy = false;
            if (_phase != StagePhase.Prologue) yield break;

            if (_prologueCaptureDummy != null) _prologueCaptureDummy.gameObject.SetActive(false);
            EnemyAttackProjectile.ClearAll();
            _prologueStep = PrologueStep.Step05_Dodge;
            _prologueDodgeShotTimer = 0.55f;

            if (_hud != null)
            {
                _hud.PlayVnSequence(new[]
                {
                    new MagicalGirl2DHud.VnLine("05 · 회피", "마법소녀 유나", "「앗, 위험해!」", "Surprised"),
                    new MagicalGirl2DHud.VnLine("05 · 회피", "마법소녀 유나", "「타이밍에 맞춰 피하면 되겠지?」", "SparkleStar"),
                }, () =>
                {
                    if (_phase != StagePhase.Prologue) return;
                    _hud.SetObjective("05 · 회피", "[C / Shift] — 날아오는 마력탄을 대시 & 회피!", new Color(1f, 0.84f, 0.32f));
                    FireProloguePracticeOrb();
                    _prologueDodgeShotTimer = 1.45f;
                });
            }
        }

        private void FireProloguePracticeOrb()
        {
            if (_player == null) return;
            Vector3 target = _player.transform.position + Vector3.up * 0.65f;
            float dir = (target.x < -82f) ? 1f : -1f;
            Vector3 origin = new Vector3(Mathf.Clamp(target.x + dir * 7.5f, -104f, -72f), target.y + 0.15f, 0f);
            Vector2 dirVec = ((Vector2)(target - origin)).normalized;
            if (MagicalGirl2DVfx.Instance != null)
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(origin, new Color(1f, 0.28f, 0.76f, 1f), 1.6f, 0.24f);
            EnemyAttackProjectile.Spawn(origin, dirVec, speed: 6.4f, lifetime: 3.2f, hitRadius: 0.42f, dodgeRadius: 1.55f, maxRange: 17f);
        }

        private void HandleProloguePlayerDashed()
        {
            if (_phase == StagePhase.Prologue && _prologueStep == PrologueStep.Step05_Dodge && !_prologueStepBusy && (_hud == null || !_hud.IsVnActive))
            {
                StartCoroutine(AdvanceToStep06Depth3LaneRoutine());
            }
        }

        private IEnumerator AdvanceToStep06Depth3LaneRoutine()
        {
            _prologueStepBusy = true;
            EnemyAttackProjectile.ClearAll();
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayHealPotion();
            if (_player != null && MagicalGirl2DVfx.Instance != null)
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(_player.transform.position + Vector3.up * 0.6f, new Color(0.28f, 0.96f, 1f, 1f), 3.4f, 0.32f);
            yield return new WaitForSeconds(0.45f);
            _prologueStepBusy = false;
            if (_phase != StagePhase.Prologue) yield break;

            _prologueStep = PrologueStep.Step06_Depth3Lane;
            if (_prologueDepthZone != null) _prologueDepthZone.isActiveZone = true;
            if (_prologueBeaconObj != null)
            {
                _prologueBeaconObj.transform.position = prologueBackLaneTargetPos;
                _prologueBeaconObj.SetActive(true);
            }

            if (_hud != null)
            {
                _hud.PlayVnSequence(new[]
                {
                    new MagicalGirl2DHud.VnLine("06 · 2.5D 3레인", "마법소녀 유나", "「어라? 오른쪽 옥상은 안쪽까지 공간이 넓게 트여 있네!」", "Surprised"),
                    new MagicalGirl2DHud.VnLine("06 · 2.5D 3레인", "마법소녀 유나", "「[W / S]로 앞·뒤 3레인을 오갈 수 있어.\n오른쪽 3레인 구역의 뒤쪽(BACK) 빛까지 이동해 볼까?」", "SparkleStar"),
                }, () =>
                {
                    if (_phase != StagePhase.Prologue) return;
                    _hud.SetObjective("06 · 2.5D 3레인 기동", "오른쪽 3레인 구역에서 [W / S] (또는 W/S+C)로 뒤쪽(BACK) 레인 빛에 도달!", new Color(1f, 0.34f, 0.84f));
                    _hud.SetNavigationArrow(+1, "3레인 BACK으로 ▶▶", new Color(1f, 0.34f, 0.84f));
                });
            }
        }

        private IEnumerator AdvanceToStep07UltimateRoutine()
        {
            _prologueStepBusy = true;
            if (_prologueBeaconObj != null) _prologueBeaconObj.SetActive(false);
            if (_prologueDepthZone != null) _prologueDepthZone.isActiveZone = false;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayHealPotion();
            if (_player != null)
            {
                if (MagicalGirl2DVfx.Instance != null)
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(_player.transform.position + Vector3.up * 0.6f, new Color(1f, 0.86f, 0.32f, 1f), 3.8f, 0.36f);
                _player.transform.position = new Vector3(-84.5f, 3.0f, 0f);
                _player.AddSilkGauge(100f);
            }
            yield return new WaitForSeconds(0.45f);
            _prologueStepBusy = false;
            if (_phase != StagePhase.Prologue) yield break;

            _prologueStep = PrologueStep.Step07_Ultimate;
            if (_hud != null)
            {
                _hud.SetNavigationArrow(0, "");
                _hud.PlayVnSequence(new[]
                {
                    new MagicalGirl2DHud.VnLine("07 · 필살기", "마법소녀 유나", "「마법 실 게이지가 100% 가득 찼어!」", "SparkleStar"),
                    new MagicalGirl2DHud.VnLine("07 · 필살기", "마법소녀 유나", "「마지막으로 [R] 필살기 『천공의 진 실결계』로\n앞에 나타난 인형들을 한 번에 정리해 보자!」", "SmileHappy"),
                }, () =>
                {
                    if (_phase != StagePhase.Prologue) return;
                    if (_prologueUltDummy1 != null)
                    {
                        _prologueUltDummy1.transform.position = new Vector3(-76.5f, 4.4f, 0f);
                        _prologueUltDummy1.gameObject.SetActive(true);
                        _prologueUltDummy1.ConfigureDummy(WireDummyTarget.WeightClass.Light, aerial: true, Vector2.zero,
                            hp: 6, patrolAmp: new Vector2(0.4f, 0.25f), patrolSpd: 0.9f, enableAI: false, firstAttackDelay: 9f, respawn: false);
                    }
                    if (_prologueUltDummy2 != null)
                    {
                        _prologueUltDummy2.transform.position = new Vector3(-73.0f, 4.6f, 0f);
                        _prologueUltDummy2.gameObject.SetActive(true);
                        _prologueUltDummy2.ConfigureDummy(WireDummyTarget.WeightClass.Light, aerial: true, Vector2.zero,
                            hp: 6, patrolAmp: new Vector2(0.4f, 0.25f), patrolSpd: 1.0f, enableAI: false, firstAttackDelay: 9f, respawn: false);
                    }
                    if (_player != null)
                    {
                        _player.AddSilkGauge(100f);
                        _player.RefreshCachedSceneRefs();
                    }
                    _hud.SetObjective("07 · 필살기", "[R] — 필살기 『천공의 진 실결계』 발동!", new Color(1f, 0.88f, 0.34f));
                });
            }
        }

        private void HandlePrologueUltimateCast(Vector3 origin, float radius, int damage)
        {
            if (_phase == StagePhase.Prologue && _prologueStep == PrologueStep.Step07_Ultimate && !_prologueStepBusy)
            {
                StartCoroutine(AdvanceToStep08DepartureRoutine());
            }
        }

        private IEnumerator AdvanceToStep08DepartureRoutine()
        {
            _prologueStepBusy = true;
            yield return new WaitForSeconds(1.35f);
            _prologueStepBusy = false;
            if (_phase != StagePhase.Prologue) yield break;

            if (_prologueUltDummy1 != null) _prologueUltDummy1.gameObject.SetActive(false);
            if (_prologueUltDummy2 != null) _prologueUltDummy2.gameObject.SetActive(false);
            _prologueStep = PrologueStep.Step08_Departure;
            if (_hud != null)
            {
                _hud.PlayVnSequence(new[]
                {
                    new MagicalGirl2DHud.VnLine("08 · 순찰 출발", "마법소녀 유나", "「좋아, 몸풀기는 이 정도면 완벽하고…」", "SmileHappy"),
                    new MagicalGirl2DHud.VnLine("08 · 순찰 출발", "마법소녀 유나", "「본 스테이지에선 우하단 미니맵으로 적·물약 위치를 확인하고,\n잠깐 쉴 땐 [ESC] 일시정지, [M]으로 BGM을 끄고 켤 수 있어.」", "Default"),
                    new MagicalGirl2DHud.VnLine("08 · 순찰 출발", "마법소녀 유나", "「오늘도 빨리 끝내고 집에 가자!」", "SparkleStar"),
                }, PlayStage01TitleCardAndStart);
            }
            else
            {
                PlayStage01TitleCardAndStart();
            }
        }

        private void PlayStage01TitleCardAndStart()
        {
            EnemyAttackProjectile.ClearAll();
            if (_prologueBeaconObj != null) _prologueBeaconObj.SetActive(false);
            if (_prologueGapBarrierObj != null) _prologueGapBarrierObj.SetActive(false);
            if (_prologueDepthZone != null) _prologueDepthZone.isActiveZone = false;
            if (_prologueCombatDummy != null) _prologueCombatDummy.gameObject.SetActive(false);
            if (_prologueCaptureDummy != null) _prologueCaptureDummy.gameObject.SetActive(false);
            if (_prologueUltDummy1 != null) _prologueUltDummy1.gameObject.SetActive(false);
            if (_prologueUltDummy2 != null) _prologueUltDummy2.gameObject.SetActive(false);
            if (_player != null) _player.IsInputLocked = true;

            if (_hud != null)
            {
                _hud.SetPrologueMode(false);
                _hud.SetNavigationArrow(0, "");
                _hud.ShowStageTitleCard("STAGE 01", "NEON NIGHT PATROL · 밤도시 순찰 시작", 2.5f, () =>
                {
                    BeginStageFromWave1(fromPrologue: true);
                });
            }
            else
            {
                BeginStageFromWave1(fromPrologue: true);
            }
        }

        public void BeginStageFromWave1()
        {
            BeginStageFromWave1(fromPrologue: false);
        }

        public void BeginStageFromWave1(bool fromPrologue)
        {
            _stageElapsedSec = 0f;
            _phase = StagePhase.Wave1;
            _prologueStep = PrologueStep.None;
            _prologueStepBusy = false;
            _chapter4Announced = false;

            if (_prologueBeaconObj != null) _prologueBeaconObj.SetActive(false);
            if (_prologueGapBarrierObj != null) _prologueGapBarrierObj.SetActive(false);
            if (_prologueDepthZone != null) _prologueDepthZone.isActiveZone = false;
            if (_prologueCombatDummy != null) _prologueCombatDummy.gameObject.SetActive(false);
            if (_prologueCaptureDummy != null) _prologueCaptureDummy.gameObject.SetActive(false);
            if (_prologueUltDummy1 != null) _prologueUltDummy1.gameObject.SetActive(false);
            if (_prologueUltDummy2 != null) _prologueUltDummy2.gameObject.SetActive(false);
            if (_player != null)
            {
                _player.IsPrologueProtected = false;
                _player.ResetForStageRetry(stageStartPos);
                _player.SetTransformedImmediate(true);
                _player.IsInputLocked = false;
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
                _hud.SetPaused(false);
                _hud.SetPrologueMode(false);
                _hud.StopVnSequence();
                _hud.HideStageTitleCard();
                _hud.HideTitleScreen();
                _hud.HideResultScreen();
                _hud.HideDialogueBanner();
                _hud.SetVictoryBanner(false);
                _hud.SetDefeatOverlay(0f, false);
                _hud.SetNavigationArrow(0, "");
                _hud.SetMinimapContext("STAGE 01 · 도심");
                if (!fromPrologue)
                {
                    _hud.TriggerCutIn("STAGE 01 · 도심 순찰", "밤거리에 나타난 악몽 인형들을 격파하라!", _player != null ? _player.ActivePortraitTexture : null, new Color(0.18f, 0.96f, 1f), 1.15f);
                }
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
                if (_prologueBeaconObj != null && _prologueBeaconObj.activeSelf)
                {
                    _prologueBeaconObj.transform.Rotate(0f, 95f * Time.deltaTime, 45f * Time.deltaTime);
                    float bob = Mathf.Sin(Time.time * 3.2f) * 0.14f;
                    Vector3 baseBeacon = (_prologueStep == PrologueStep.Step06_Depth3Lane) ? prologueBackLaneTargetPos : prologueCheckpointPos;
                    _prologueBeaconObj.transform.position = baseBeacon + Vector3.up * bob;
                }
                if (_player == null || (_hud != null && (_hud.IsVnActive || _hud.IsStageTitleCardActive)) || _prologueStepBusy)
                {
                    return;
                }

                // Soft safety net beneath the Prologue Wire Gap (0 damage, instant cozy rescue!)
                if (_player.transform.position.y < -1.5f)
                {
                    Vector3 safePos = (_prologueStep >= PrologueStep.Step04A_Combat)
                        ? new Vector3(-103.0f, 3.6f, 0f)
                        : new Vector3(-130.5f, 3.6f, 0f);
                    _player.transform.position = safePos;
                    var rb = _player.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.linearVelocity = Vector2.zero;
                    if (MagicalGirl2DVfx.Instance != null)
                        MagicalGirl2DVfx.Instance.SpawnShockwaveRing(safePos, new Color(0.28f, 0.96f, 1f, 1f), 2.4f, 0.28f);
                    return;
                }

                switch (_prologueStep)
                {
                    case PrologueStep.Step01_MoveJump:
                        if (_player.transform.position.x >= -144.2f && _player.transform.position.y >= 2.0f)
                        {
                            StartPrologueStep02_Transform();
                        }
                        break;

                    case PrologueStep.Step03_WireMove:
                        if (_player.transform.position.x >= -107.2f && _player.transform.position.y >= 2.0f)
                        {
                            StartPrologueStep04A_Combat();
                        }
                        break;

                    case PrologueStep.Step04A_Combat:
                        if (_prologueCombatDummy == null || !_prologueCombatDummy.IsAlive)
                        {
                            StartPrologueStep04B_CaptureThrow();
                        }
                        break;

                    case PrologueStep.Step04B_CaptureThrow:
                        if (_prologueCaptureDummy == null || !_prologueCaptureDummy.IsAlive)
                        {
                            StartCoroutine(AdvanceToStep05DodgeRoutine());
                        }
                        break;

                    case PrologueStep.Step05_Dodge:
                        _prologueDodgeShotTimer -= Time.deltaTime;
                        if (_prologueDodgeShotTimer <= 0f)
                        {
                            FireProloguePracticeOrb();
                            _prologueDodgeShotTimer = 1.55f;
                        }
                        break;

                    case PrologueStep.Step06_Depth3Lane:
                        if (_player.transform.position.x >= -86.2f && _player.transform.position.z >= 3.35f)
                        {
                            StartCoroutine(AdvanceToStep07UltimateRoutine());
                        }
                        break;

                    case PrologueStep.Step07_Ultimate:
                        if ((_prologueUltDummy1 == null || !_prologueUltDummy1.IsAlive) &&
                            (_prologueUltDummy2 == null || !_prologueUltDummy2.IsAlive))
                        {
                            StartCoroutine(AdvanceToStep08DepartureRoutine());
                        }
                        break;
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
                            _hud.SetMinimapContext("STAGE 01 · 스카이브릿지");
                            _hud.TriggerCutIn("NEON SKYBRIDGE", "3레인 [W/S] 회피 & BACK 레인 봉인 코어 2개 파괴!", _player.ActivePortraitTexture, new Color(1f, 0.28f, 0.76f), 1.15f);
                        }
                    }
                    if (onLockedBridge && _hud != null)
                    {
                        _hud.SetObjective(
                            $"NEON SKYBRIDGE · 봉인 코어 {gimmick.RemainingCores}개 남음!",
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
                _hud.SetMinimapContext("STAGE 01 · WAVE 2");
                _hud.TriggerCutIn("WAVE 2 · 밤의 골목 습격", "중량 악몽 인형 등장! 포획·투척과 콤보로 격파하라!", _player != null ? _player.ActivePortraitTexture : null, new Color(1f, 0.46f, 0.92f), 1.15f);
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
                _hud.SetMinimapContext("STAGE 01 · 스카이라인");
                _hud.TriggerCutIn("SKYLINE GAUNTLET", "관문 개방! 고층 빌딩을 와이어로 돌파해 보스 헬리패드로!", _player != null ? _player.ActivePortraitTexture : null, new Color(1f, 0.86f, 0.30f), 1.15f);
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

            // Beat 2.5: Dawn Breaks Over Tokyo + Dave-Style Epilogue Cutscene!
            if (_cam != null) _cam.ApplyAtmosphere(MagicalGirl2DCamera.TimeOfDay.GoldenSunset);
            if (_hud != null)
            {
                _hud.SetVictoryBanner(false);
                bool epilogueDone = false;
                _hud.PlayVnSequence(new[]
                {
                    new MagicalGirl2DHud.VnLine("EPILOGUE · 악몽 봉인 완료", "마법소녀 유나", "「후우… 밤하늘의 찢어진 실, 전부 꿰매어 버렸어!」", "SparkleStar"),
                    new MagicalGirl2DHud.VnLine("EPILOGUE · 새벽이 밝아온다", "마법소녀 유나", "「이제 도시도 다시 평화로워졌네. 오늘 순찰도 대성공!」", "SmileHappy"),
                    new MagicalGirl2DHud.VnLine("EPILOGUE · 귀가 시간", "마법소녀 유나", "「자, 마법 풀고 얼른 집으로 돌아가자~」", "Default"),
                }, () => { epilogueDone = true; });
                while (!epilogueDone) yield return null;
            }

            // Beat 3: Show Final Illustrated Dawn Ending Clear Screen!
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
            if (_phase == StagePhase.Prologue)
            {
                BeginProloguePhase();
                return;
            }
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
                    _hud.SetObjective("STAGE 01 · 도심 순찰", $"남은 악몽 인형 {remaining}체 · 밤거리에 나타난 적을 격파하세요!", new Color(0.45f, 0.94f, 1f, 1f));
                    break;
                case StagePhase.Wave2:
                    _hud.SetObjective("STAGE 01 · 밤의 골목 습격", $"남은 적 {remaining}체 · 실 게이지 100% 시 [R] 필살기 발동!", new Color(1.0f, 0.56f, 0.94f, 1f));
                    break;
                case StagePhase.SkylineGauntlet:
                    _hud.SetObjective("STAGE 01 · 고층 스카이라인 돌파 ▶▶", "네온 스카이브릿지를 넘어 월광 헬리패드까지 돌파하세요!", new Color(1.0f, 0.86f, 0.30f, 1f));
                    break;
                case StagePhase.BossFight:
                    _hud.SetObjective("STAGE 01 BOSS · NIGHTMARE EMPRESS", "밤하늘의 인형사 여왕을 마법의 실로 봉인하세요!", new Color(1f, 0.26f, 0.44f, 1f));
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
