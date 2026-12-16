using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Stage 1 Final Boss: "NIGHTMARE MARIONETTE EMPRESS" (High-Detail 384x384 6-Frame Pixel-Art Boss!).
    /// 6 Distinct High-Skill Patterns:
    ///   1. Twin Scissor Cross-Wave (overlapping deflectable fan barrages)
    ///   2. Homing Nightmare Needles (4-6 sequential tracking needle shots — rewards wire-swinging!)
    ///   3. Vertical Guillotine Pillars (3-4 telegraphed crimson floor-to-sky columns — forces aerial combat!)
    ///   4. Double Crimson Scissor Dive (high-speed cross-arena dash + Phase 2 reverse counter-dash!)
    ///   5. Marionette Barrier Shield + Wisp Summon (capture & throw Wisp into Boss or [R] Ultimate to SHATTER SHIELD -> 3.5s 2x DMG!)
    ///   6. Phase 2 Enrage Desperation ("Nightmare Curtain" 12-orb spiral burst at 50% HP!)
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(WireDummyTarget))]
    public partial class NightmareBoss : MonoBehaviour
    {
        [Header("Boss Tuning (Inspector Tunable)")]
        public string bossDisplayName = "악몽의 인형 여왕";
        public int bossMaxHp = 164;
        public const float Phase2Threshold = 0.58f;
        public const float Phase3Threshold = 0.28f;
        public float arenaMinX = 113.0f;
        public float arenaMaxX = 135.0f;
        public float arenaHoverY = 8.1f;
        public float helipadFloorY = 5.22f;
        public float[] bossLaneZs = new float[] { 0.0f, 2.2f, 4.4f };

        private SpriteRenderer _sr;
        private WireDummyTarget _dummy;
        private MagicalGirl2DController _player;

        private Sprite[] _frames;
        private SpriteRenderer _shieldRingSr;
        private LineRenderer _diveTelegraphLr;
        private readonly LineRenderer[] _pillarBeams = new LineRenderer[4];
        private Material _beamMat;

        // Phase 2 2.5D Dimensional Arena Runtime Visuals & Zone
        private AlleyDepthZone _bossDepthZone;
        private GameObject _bossLaneRoot;
        private readonly MeshRenderer[] _bossLaneStrips = new MeshRenderer[3];
        private readonly MeshRenderer[] _bossLaneWarns = new MeshRenderer[3];
        private readonly GameObject[] _bossSweeperWalls = new GameObject[3];
        private readonly bool[] _bossDangerLanes = new bool[3];
        private int _depthSweepCycle;

        private bool _active;
        private bool _phase2Triggered;
        private bool _phase3Triggered;
        private bool _isShielded;
        private float _staggerTimer;
        private float _patternCooldown = 1.05f;
        private int _patternCycle;
        private bool _isExecutingPattern;

        private readonly List<WireDummyTarget> _summonedWisps = new List<WireDummyTarget>();

        public event System.Action OnBossDefeated;
        public bool IsActive => _active;
        public bool IsPhase2 => _phase2Triggered;
        public bool IsPhase3 => _phase3Triggered;
        public bool IsShielded => _isShielded;
        public bool IsStaggered => _staggerTimer > 0f;
        public bool IsDepthArenaActive => _active && _phase2Triggered && _bossDepthZone != null && _bossDepthZone.isActiveZone;
        public bool IsFrontShieldFlankable => _active && _phase2Triggered && _isShielded;
        public int BossCurrentLane => _bossDepthZone != null ? _bossDepthZone.GetClosestLaneIndex(transform.position.z) : 0;

        public bool IsBossLaneDanger(int lane)
        {
            if (lane < 0 || lane >= _bossDangerLanes.Length) return false;
            return _bossDangerLanes[lane];
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _dummy = GetComponent<WireDummyTarget>();

            LoadBossFrames();
            BuildBossOverlays();
            DressQueen();

            _dummy.weightClass = WireDummyTarget.WeightClass.Heavy;
            _dummy.isAerial = true;
            _dummy.maxHp = bossMaxHp;
            _dummy.allowRespawn = false;
            _dummy.enableCombatAI = false;
            _dummy.suppressOverheadHpBar = true;
            _dummy.customMaxTargetZDiff = 5.4f;
            _dummy.ExternalMotion = true;
            _dummy.CustomDamageModifier = HandleBossDamageFilter;
            _dummy.OnDefeated += HandleBossDummyDefeated;

            if (_frames != null && _frames.Length >= 6)
            {
                _sr.sprite = _frames[0];
                _dummy.SetAnimationSprites(
                    new[] { _frames[0], _frames[1], _frames[2] },
                    new[] { _frames[3], _frames[4] },
                    new[] { _frames[5] }
                );
            }

            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_dummy != null) _dummy.OnDefeated -= HandleBossDummyDefeated;
            if (_player != null) _player.OnUltimateStrikeWorld -= HandlePlayerUltimate;
            ReleaseRegalia();
            if (porcelain) Destroy(porcelain);
            if (_bossLaneRoot != null) Destroy(_bossLaneRoot);
        }

        private void EnsureBossOverlays()
        {
            if (_pillarBeams != null && _pillarBeams.Length > 0 && _pillarBeams[0] != null && _bossLaneRoot != null) return;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_pillarBeams == null || _pillarBeams[0] == null) BuildBossOverlays();
            if (_bossLaneRoot == null) EnsureBossDepthArenaSetup();
        }

        readonly Transform[,] sweepBlades=new Transform[3,2];

        private void EnsureBossDepthArenaSetup()
        {
            BuildStage();
            // Find or create the Helipad's 2.5D 3-Lane AlleyDepthZone (dormant in Phase 1, awakens at Phase 2 <= 50% HP!)
            var existingZones = FindObjectsByType<AlleyDepthZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var z in existingZones)
            {
                if (z != null && z.minX >= 100f)
                {
                    _bossDepthZone = z;
                    break;
                }
            }
            if (_bossDepthZone == null)
            {
                var zGo = new GameObject("BossHelipad_25D_DepthZone");
                _bossDepthZone = zGo.AddComponent<AlleyDepthZone>();
                _bossDepthZone.minX = 104.5f;
                _bossDepthZone.maxX = 143.5f;
                _bossDepthZone.minZ = 0.0f;
                _bossDepthZone.maxZ = 4.4f;
                _bossDepthZone.maxAllowedY = 16.5f;
                _bossDepthZone.deckFloorY = helipadFloorY;
                _bossDepthZone.isThreeLaneArena = true;
                _bossDepthZone.lockHorizontalWallsWhenDeep = false;
                _bossDepthZone.laneZs = new float[] { 0.0f, 2.2f, 4.4f };
                _bossDepthZone.autoShiftOnHorizontalEntry = true;
                _bossDepthZone.alleyCameraYawDeg = -11.5f;
                _bossDepthZone.alleyCameraPitchDeg = 13.0f;
                _bossDepthZone.alleyCameraDistance = 15.2f;
                _bossDepthZone.alleyCameraFov = 42f;
                _bossDepthZone.isActiveZone = false;
            }

            if (_bossLaneRoot != null) return;
            _bossLaneRoot = new GameObject("BossPhase2_DimensionalLanes");
            float width = 38.0f;
            float cx = 124.0f;
            Color[] laneColors =
            {
                new Color(0.28f, 0.94f, 1.00f, 0.36f), // FRONT: Cyan
                new Color(1.00f, 0.84f, 0.32f, 0.38f), // MID: Gold
                new Color(1.00f, 0.30f, 0.78f, 0.44f)  // BACK: Magenta (Flank Shatter Lane!)
            };

            for (int i = 0; i < 3; i++)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = $"BossLaneStrip_{i}";
                Destroy(strip.GetComponent<Collider>());
                strip.transform.SetParent(_bossLaneRoot.transform, false);
                strip.transform.position = new Vector3(cx, helipadFloorY + 0.03f, bossLaneZs[i]);
                strip.transform.localScale = new Vector3(width, 0.025f, 0.18f);
                var sm = new Material(_beamMat);
                if (sm.HasProperty("_BaseColor")) sm.SetColor("_BaseColor", laneColors[i]);
                strip.GetComponent<MeshRenderer>().sharedMaterial = sm;
                _bossLaneStrips[i] = strip.GetComponent<MeshRenderer>();

                var warn = GameObject.CreatePrimitive(PrimitiveType.Cube);
                warn.name = $"BossLaneWarn_{i}";
                Destroy(warn.GetComponent<Collider>());
                warn.transform.SetParent(_bossLaneRoot.transform, false);
                warn.transform.position = new Vector3(cx, helipadFloorY + 0.055f, bossLaneZs[i]);
                warn.transform.localScale = new Vector3(width, 0.03f, 1.72f);
                var wm = new Material(_beamMat);
                if (wm.HasProperty("_BaseColor")) wm.SetColor("_BaseColor", new Color(1f, 0.16f, 0.34f, 0.65f));
                var wmr = warn.GetComponent<MeshRenderer>();
                wmr.material = wm;
                wmr.enabled = false;
                _bossLaneWarns[i] = wmr;

                var wall = new GameObject($"BossSweeperWall_{i}");
                wall.transform.SetParent(_bossLaneRoot.transform, false);
                // The two suspended blades fill the same vertical reach as the sweep hitbox.
                for(int j=0;j<2;j++)
                {
                    var half=Group(wall.transform,"Guillotine");
                    sweepBlades[i,j]=half;
                    AddMetal(half,bladeMesh,bladeMetal,16+j);
                    half.localPosition=new Vector3(0,0,-.18f*j);
                    half.localScale=new Vector3(1.06f,1.32f,1);
                }
                for(int j=-1;j<=1;j++)
                {
                    float x=j*.28f;
                    Stroke(wall.transform,"Trailing silk",j==0?Brass:Ruby,14,j==0?.08f:.045f,
                        new Vector3(x,-2.85f),new Vector3(-x,0),new Vector3(x,2.85f));
                }
                wall.SetActive(false);
                _bossSweeperWalls[i] = wall;
            }
            _bossLaneRoot.SetActive(false);
        }

        private void SetBossDepthArenaActive(bool enabled)
        {
            if (_bossDepthZone != null) _bossDepthZone.isActiveZone = enabled;
            if (_bossLaneRoot != null) _bossLaneRoot.SetActive(enabled);
            if (!enabled) ClearBossDangerLanes();
            if (_player != null) _player.RefreshCachedSceneRefs();
        }

        private void ClearBossDangerLanes()
        {
            for (int i = 0; i < 3; i++)
            {
                _bossDangerLanes[i] = false;
                if (_bossLaneWarns[i] != null) _bossLaneWarns[i].enabled = false;
                if (_bossSweeperWalls[i] != null) _bossSweeperWalls[i].SetActive(false);
            }
        }

        public void ActivateBoss(MagicalGirl2DController player, Vector3 spawnPos)
        {
            EnsureBossOverlays();
            ResetStage();
            _player = player;
            if (_player != null)
            {
                _player.OnUltimateStrikeWorld -= HandlePlayerUltimate;
                _player.OnUltimateStrikeWorld += HandlePlayerUltimate;
            }

            StopAllCoroutines();
            ClearSummonedWisps();
            HideAllTelegraphs();

            transform.position = spawnPos;
            gameObject.SetActive(true);

            _dummy.ConfigureDummy(WireDummyTarget.WeightClass.Heavy, aerial: true, attachOffset: Vector2.zero,
                hp: bossMaxHp, patrolAmp: Vector2.zero, patrolSpd: 0f, enableAI: false, firstAttackDelay: 99f, respawn: false);
            _dummy.suppressOverheadHpBar = true;
            _dummy.customMaxTargetZDiff = 5.4f;
            _sr.enabled = true;

            _active = true;
            _phase2Triggered = false;
            _phase3Triggered = false;
            _isShielded = false;
            _staggerTimer = 0f;
            _isExecutingPattern = false;
            _patternCycle = 0;
            _depthSweepCycle = 0;
            _patternCooldown = 1.05f;
            SetBossDepthArenaActive(false);

            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetBossBar(true, bossDisplayName, 1f, false, false);
            }
            StartCoroutine(Entrance());
        }

        public void DeactivateAndReset()
        {
            ResetStage();
            StopAllCoroutines();
            ClearSummonedWisps();
            HideAllTelegraphs();
            _active = false;
            _phase2Triggered = false;
            _phase3Triggered = false;
            _isShielded = false;
            _staggerTimer = 0f;
            _isExecutingPattern = false;
            SetBossDepthArenaActive(false);
            if (MagicalGirl2DHud.Instance != null) MagicalGirl2DHud.Instance.SetBossBar(false, bossDisplayName, 0f, false, false);
            gameObject.SetActive(false);
        }

        private void HideAllTelegraphs()
        {
            ResetLoom();
            if (_shieldRingSr != null) _shieldRingSr.enabled = false;
            if (_diveTelegraphLr != null) _diveTelegraphLr.enabled = false;
            for (int i = 0; i < _pillarBeams.Length; i++)
                if (_pillarBeams[i] != null) _pillarBeams[i].enabled = false;
            ClearBossDangerLanes();
        }

        private int HandleBossDamageFilter(int rawDmg, bool isFinisher)
        {
            if (!_active || directing) return 0;

            if (_isShielded)
            {
                // SIGNATURE 2.5D MECHANIC: In Phase 2, weaving behind Boss into the BACK Lane (Z >= 2.55)
                // bypasses her Front-Guard Aegis Shield for an instant DEPTH FLANK SHATTER!!
                if (_phase2Triggered && _player != null && _player.transform.position.z >= 2.55f)
                {
                    BreakBossShield(byDepthFlank: true);
                    return Mathf.Max(7, rawDmg * 2);
                }
                if (isFinisher && rawDmg >= 3)
                {
                    BreakBossShield(byDepthFlank: false);
                    return Mathf.Max(5, rawDmg);
                }
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayProjectileDeflect();
                return 1;
            }

            if (_staggerTimer > 0f) return rawDmg * 2;
            return rawDmg;
        }

        private void HandlePlayerUltimate(Vector3 heroPos, float radius, int dmg)
        {
            if (!_active || !_dummy.IsAlive) return;
            if (Vector2.Distance(heroPos, transform.position) <= radius + 3.0f)
            {
                bool wasShielded = _isShielded;
                if (wasShielded) BreakBossShield();
                // Single crisp tactical burst (never double-stacks 2x stagger on its own shield break!)
                int applied = wasShielded ? Mathf.Max(4, dmg / 2) : dmg;
                _dummy.OnWireSlashHit(((Vector2)(transform.position - heroPos)).normalized, isFinisher: true, damage: applied);
            }
        }

        public void BreakBossShield(bool byDepthFlank = false)
        {
            if (!_isShielded) return;
            _isShielded = false;
            _staggerTimer = byDepthFlank ? 2.65f : 2.15f;
            _isExecutingPattern = false;
            StopAllCoroutines();
            HideAllTelegraphs();

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayPuppetCrash();
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnImpactStar(transform.position, new Color(1f, 0.86f, 0.28f, 1f), byDepthFlank ? 4.2f : 3.4f, 0.34f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, byDepthFlank ? new Color(1f, 0.38f, 0.88f, 1f) : new Color(0.45f, 0.96f, 1f, 1f), 4.8f, 0.38f);
            }
            if (PuppeteerActionTrails.Instance != null)
            {
                PuppeteerActionTrails.Instance.SpawnSpaceCut(transform.position, 26f, 7.2f, new Color(1f, 0.86f, 0.30f, 1f), 0.36f, 0.26f);
                PuppeteerActionTrails.Instance.SpawnSpaceCut(transform.position, -26f, 7.2f, byDepthFlank ? new Color(1f, 0.36f, 0.88f, 1f) : new Color(0.45f, 0.96f, 1f, 1f), 0.36f, 0.26f);
            }
            if (MagicalGirl2DHud.Instance != null)
            {
                if (byDepthFlank)
                    MagicalGirl2DHud.Instance.SetObjective("★ 후방 공격 성공 ★", "방어막 파괴! 3.8초 동안 피해 2배", new Color(1f, 0.86f, 0.28f, 1f));
                else
                    MagicalGirl2DHud.Instance.SetObjective("방어막 파괴!", "3.5초 동안 피해 2배", new Color(1f, 0.86f, 0.28f, 1f));
            }
        }

        private void HandleBossDummyDefeated(WireDummyTarget d)
        {
            _active = false;
            _phase2Triggered = false;
            _phase3Triggered = false;
            _isShielded = false;
            _staggerTimer = 0f;
            StopAllCoroutines();
            ClearSummonedWisps();
            HideAllTelegraphs();
            SetBossDepthArenaActive(false);
            EnemyAttackProjectile.ClearAll();

            if (MagicalGirl2DHud.Instance != null) MagicalGirl2DHud.Instance.SetBossBar(false, bossDisplayName, 0f, false, false);
            StartCoroutine(LastFall());
        }

        private void Update()
        {
            if (directing || !_active || _dummy == null || !_dummy.IsAlive) return;

            float hp01 = Mathf.Clamp01(_dummy.CurrentHp / (float)Mathf.Max(1, _dummy.maxHp));

            // PHASE 2: 2.5D DIMENSIONAL AWAKENING AT <= 58% HP!
            if (!_phase2Triggered && hp01 <= Phase2Threshold)
            {
                _phase2Triggered = true;
                _patternCycle = 0;
                _sr.enabled = true;
                _isShielded = false;
                _staggerTimer = 0;
                StopAllCoroutines();
                HideAllTelegraphs();
                _isExecutingPattern = false;
                StartCoroutine(PatternEnrageCurtainRoutine());
            }
            // PHASE 3: GRAND MARIONETTE FINALE DESPERATION AT <= 28% HP!
            else if (_phase2Triggered && !_phase3Triggered && hp01 <= Phase3Threshold)
            {
                _phase3Triggered = true;
                _patternCycle = 1; // Awakening already plays the rain pattern.
                StopAllCoroutines();
                HideAllTelegraphs();
                _isExecutingPattern = false;
                StartCoroutine(PatternPhase3AwakeningRoutine());
            }

            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetBossBar(true, bossDisplayName, hp01, _isShielded, _staggerTimer > 0f);
            }

            if (_shieldRingSr != null)
            {
                _shieldRingSr.enabled = _isShielded;
                if (_isShielded)
                {
                    float pulse = 1.0f + 0.06f * Mathf.Sin(Time.time * 10f);
                    _shieldRingSr.transform.localScale = Vector3.one * (3.15f * pulse);
                    _shieldRingSr.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 48f);
                }
            }

            if (_staggerTimer > 0f)
            {
                _staggerTimer -= Time.deltaTime;
                if (_frames != null && _frames.Length >= 6) _sr.sprite = _frames[5];
                transform.position = Vector3.Lerp(transform.position, new Vector3(transform.position.x, arenaHoverY - 1.5f, 0f), Time.deltaTime * 4f);
                if (_staggerTimer <= 0f && MagicalGirl2DHud.Instance != null)
                {
                    MagicalGirl2DHud.Instance.SetObjective("악몽의 인형 여왕", "다중 패턴 회피 및 반격!", new Color(1f, 0.34f, 0.56f, 1f));
                }
                return;
            }

            if (_isExecutingPattern) return;

            // Regal hovering figure-8 drift across the upper moonlight arena (keeps Front Lane when Front-Shielded!)
            float spd = _phase3Triggered ? 1.24f : (_phase2Triggered ? 0.96f : 0.68f);
            float driftX = Mathf.Lerp(arenaMinX + 4f, arenaMaxX - 4f, 0.5f + 0.44f * Mathf.Sin(Time.time * spd));
            if (_player)
                driftX=Mathf.Clamp(driftX,_player.transform.position.x-11f,_player.transform.position.x+11f);
            float baseHoverY = _phase2Triggered ? (arenaHoverY - 0.85f) : arenaHoverY;
            float driftY = baseHoverY + Mathf.Sin(Time.time * (spd * 2.4f)) * 0.58f;
            float driftZ = (_phase2Triggered && !_isShielded)
                ? Mathf.Lerp(0.2f, 2.4f, 0.5f + 0.5f * Mathf.Sin(Time.time * 0.65f))
                : 0.1f;
            transform.position = Vector3.Lerp(transform.position, new Vector3(driftX, driftY, driftZ), Time.deltaTime * 2.8f);

            _patternCooldown -= Time.deltaTime * (_phase3Triggered ? 1.8f : _phase2Triggered ? 1.6f : 1.36f);
            if (_patternCooldown <= 0f && _player != null && _player.IsAlive)
            {
                if (_phase3Triggered)
                {
                    int pat = _patternCycle % 7;
                    _patternCycle++;
                    switch (pat)
                    {
                        case 0: StartCoroutine(PatternGrandFinaleRainRoutine()); break;
                        case 1: StartCoroutine(PatternDepthLaneSweepRoutine()); break;
                        case 2: StartCoroutine(PatternPhantomSpiralAmbushRoutine()); break;
                        case 3: StartCoroutine(PatternShieldAndSummonRoutine()); break;
                        case 4: StartCoroutine(PatternDoubleScissorDiveRoutine()); break;
                        case 5: StartCoroutine(CrossStitch()); break;
                        default: StartCoroutine(PatternGuillotinePillarsRoutine()); break;
                    }
                }
                else if (_phase2Triggered)
                {
                    int pat = _patternCycle % 8;
                    _patternCycle++;
                    switch (pat)
                    {
                        case 7: StartCoroutine(PatternPhantomSpiralAmbushRoutine()); break;
                        case 0: StartCoroutine(PatternDepthLaneSweepRoutine()); break;
                        case 1: StartCoroutine(CrossStitch()); break;
                        case 2: StartCoroutine(PatternShieldAndSummonRoutine()); break;
                        case 3: StartCoroutine(PatternDoubleScissorDiveRoutine()); break;
                        case 4: StartCoroutine(PatternDepthLaneSweepRoutine()); break;
                        case 5: StartCoroutine(PatternGuillotinePillarsRoutine()); break;
                        default: StartCoroutine(PatternTwinCrossWaveRoutine()); break;
                    }
                }
                else
                {
                    int pat = _patternCycle % 7;
                    _patternCycle++;
                    switch (pat)
                    {
                        case 0: StartCoroutine(PatternTwinCrossWaveRoutine()); break;
                        case 1: StartCoroutine(CrossStitch()); break;
                        case 2: StartCoroutine(PatternGuillotinePillarsRoutine()); break;
                        case 3: StartCoroutine(PatternHomingNeedlesRoutine()); break;
                        case 4: StartCoroutine(PatternDoubleScissorDiveRoutine()); break;
                        case 5: StartCoroutine(PatternPhantomSpiralAmbushRoutine()); break;
                        default: StartCoroutine(PatternShieldAndSummonRoutine()); break;
                    }
                }
            }
        }

        // PATTERN 1: Twin Overlapping Scissor Cross-Wave Fan Barrage
        private IEnumerator PatternTwinCrossWaveRoutine()
        {
            castPose = 1;
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);
            float teleDur = _phase2Triggered ? 0.55f : 0.72f;
            float t = 0f;
            while (t < teleDur)
            {
                t += Time.deltaTime;
                if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[t > teleDur * 0.5f ? 4 : 3];
                yield return null;
            }

            int waveCount = _phase2Triggered ? 4 : 3;
            for (int wave = 0; wave < waveCount; wave++)
            {
                if (_player == null || !_dummy.IsAlive) break;
                Vector3 origin = transform.position;
                QueenBurst(origin);
                Vector2 toP = ((Vector2)((_player.transform.position + Vector3.up * 0.58f) - origin)).normalized;
                float baseAng = Mathf.Atan2(toP.y, toP.x) * Mathf.Rad2Deg + (wave == 1 ? 9f : (wave == 2 ? -9f : 0f));
                int count = _phase3Triggered ? 8 : (_phase2Triggered ? (wave % 2 == 0 ? 7 : 6) : (wave == 0 ? 6 : 5));
                float span = _phase2Triggered ? 78f : 62f;
                float projSpd = _phase3Triggered ? 14.8f : (_phase2Triggered ? 13.4f : 11.8f);
                for (int i = 0; i < count; i++)
                {
                    float frac = count > 1 ? (i / (float)(count - 1) - 0.5f) : 0f;
                    float rad = (baseAng + frac * span) * Mathf.Deg2Rad;
                    EnemyAttackProjectile.Spawn(origin, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), projSpd, maxRange: 23.0f).MarkGarnet();
                }
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
                if (MagicalGirl2DVfx.Instance != null)
                    MagicalGirl2DVfx.Instance.SpawnMagicCircle(origin, new Color(1f, 0.22f, 0.36f, 1f), 2.9f, 0.36f, -200f);
                if (wave < waveCount - 1) yield return new WaitForSeconds(_phase3Triggered ? 0.20f : (_phase2Triggered ? 0.25f : 0.32f));
            }

            _patternCooldown = _phase3Triggered ? 0.72f : (_phase2Triggered ? 0.92f : 1.18f);
            _isExecutingPattern = false;
        }

        // NEW PATTERN 8: Phantom Teleport Ambush + Counter-Rotating Double-Helix Spiral + Aimed Needles!
        private IEnumerator PatternPhantomSpiralAmbushRoutine()
        {
            castPose = 1;
            Sound(MagicalGirl2DAudio.QueenCue.Spiral);
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);
            if (MagicalGirl2DVfx.Instance != null)
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(1f, 0.24f, 0.72f, 1f), 3.6f, 0.26f);

            // Blink across to the opposite flank of the player!
            if (_sr != null) _sr.enabled = false;
            yield return new WaitForSeconds(_phase3Triggered ? 0.22f : 0.32f);
            if (_player != null)
            {
                float px = _player.transform.position.x;
                float targetX = (px > (arenaMinX + arenaMaxX) * 0.5f) ? (arenaMinX + 4.5f) : (arenaMaxX - 4.5f);
                float targetY = Mathf.Clamp(arenaHoverY + Random.Range(-0.9f, 0.9f), 6.8f, 9.8f);
                transform.position = new Vector3(targetX, targetY, transform.position.z);
            }
            if (_sr != null) _sr.enabled = true;
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(transform.position, new Color(1f, 0.18f, 0.54f, 1f), 3.6f, 0.42f, 240f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(1f, 0.84f, 0.32f, 1f), 4.0f, 0.28f);
            }
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlaySlingshot(true);

            // Let the reappearance telegraph finish before the first spiral.
            yield return new WaitForSeconds(_phase3Triggered ? .21f : .30f);
            // 3 staggered counter-rotating spiral bursts!
            int rings = _phase3Triggered ? 4 : 3;
            int spokes = _phase2Triggered ? 8 : 6;
            for (int r = 0; r < rings; r++)
            {
                if (_player == null || !_dummy.IsAlive) break;
                if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[4];
                float baseRot = (r % 2 == 0 ? 1f : -1f) * (r * 22f);
                float spd = (_phase3Triggered ? 13.6f : (_phase2Triggered ? 12.2f : 10.6f)) + r * 0.7f;
                for (int k = 0; k < spokes; k++)
                {
                    float rad = (baseRot + k * (360f / spokes)) * Mathf.Deg2Rad;
                    EnemyAttackProjectile.Spawn(transform.position, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), spd, maxRange: 23.0f).MarkGarnet();
                }
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(false);
                yield return new WaitForSeconds(_phase3Triggered ? 0.18f : 0.24f);
            }

            // Follow-up twin aimed sniper needles!
            for (int s = 0; s < 2; s++)
            {
                if (_player == null || !_dummy.IsAlive) break;
                Vector2 aim = ((Vector2)((_player.transform.position + Vector3.up * 0.58f) - transform.position)).normalized;
                EnemyAttackProjectile.Spawn(transform.position, aim, _phase3Triggered ? 16.0f : 14.2f, maxRange: 24.0f).MarkGarnet();
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
                yield return new WaitForSeconds(0.16f);
            }

            _patternCooldown = _phase3Triggered ? 0.68f : (_phase2Triggered ? 0.90f : 1.15f);
            _isExecutingPattern = false;
        }

        // NEW PHASE 3 AWAKENING (<= 28% HP): GRAND MARIONETTE FINALE!
        private IEnumerator PatternPhase3AwakeningRoutine()
        {
            _isExecutingPattern = true;
            yield return BreakFree();
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);
            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetObjective("3페이즈 · 풀려난 여왕", "낙하 바늘과 연속 휩쓸기를 피하세요!", Ruby);
            }
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(transform.position, new Color(1f, 0.14f, 0.28f, 1f), 4.6f, 0.55f, -260f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(1f, 0.86f, 0.30f, 1f), 5.8f, 0.42f);
            }
            yield return StartCoroutine(PatternGrandFinaleRainRoutine());
        }

        // NEW PATTERN 9 (PHASE 3 SIGNATURE!): Crimson Needle Rain from the Moonlit Sky + Cross-Snipe!
        private IEnumerator PatternGrandFinaleRainRoutine()
        {
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);
            yield return new WaitForSeconds(0.38f);

            int totalNeedles = 18;
            for (int i = 0; i < totalNeedles; i++)
            {
                if (_player == null || !_dummy.IsAlive) break;
                if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[4];
                float rx = (i % 3 == 0)
                    ? Mathf.Clamp(_player.transform.position.x + Random.Range(-1.4f, 1.4f), arenaMinX + 1.5f, arenaMaxX - 1.5f)
                    : Mathf.Lerp(arenaMinX + 2.0f, arenaMaxX - 2.0f, (i % 6) / 5.0f);
                float rainZ=bossLaneZs[i%3==0?_player.CurrentDepthLane:(i/2)%3];
                Vector3 skyOrigin = new Vector3(rx, 14.6f, rainZ);
                float tilt = Random.Range(-0.22f, 0.22f);
                Vector2 downDir = new Vector2(tilt, -1.0f).normalized;
                float impactX = rx + tilt * (skyOrigin.y - helipadFloorY);
                if (MagicalGirl2DVfx.Instance)
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(new Vector3(impactX,helipadFloorY+.22f,rainZ),
                        new Color(1,.23f,.09f),.82f,.72f);
                EnemyAttackProjectile.Spawn(skyOrigin, downDir, speed: 12.6f, maxRange: 18.0f).MarkNeedle();
                if (i % 3 == 0 && MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(false);
                if (i % 4 == 2)
                {
                    // Interleave an aimed shot directly from Boss so player must stay mobile!
                    Vector2 aim = ((Vector2)((_player.transform.position + Vector3.up * 0.58f) - transform.position)).normalized;
                    EnemyAttackProjectile.Spawn(transform.position, aim, speed: 15.0f, maxRange: 24.0f).MarkGarnet();
                }
                yield return new WaitForSeconds(0.11f);
            }

            _patternCooldown = 0.68f;
            _isExecutingPattern = false;
        }

        // PATTERN 2: Sequential Homing Nightmare Needles (rewards wire-swinging!)
        private IEnumerator PatternHomingNeedlesRoutine()
        {
            castPose = 1;
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(false);
            yield return new WaitForSeconds(0.42f);

            int shots = _phase2Triggered ? 6 : 4;
            for (int i = 0; i < shots; i++)
            {
                if (_player == null || !_dummy.IsAlive) break;
                if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[4];
                Vector3 offset = new Vector3((i % 2 == 0 ? -1.4f : 1.4f), 0.7f - (i % 3) * 0.45f, 0f);
                Vector3 origin = transform.position + offset;
                Vector2 dir = ((Vector2)((_player.transform.position + Vector3.up * 0.58f) - origin)).normalized;
                EnemyAttackProjectile.Spawn(origin, dir, _phase2Triggered ? 14.8f : 13.0f, maxRange: 23.0f).MarkGarnet();
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(false);
                if (MagicalGirl2DVfx.Instance != null)
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(origin, new Color(1f, 0.32f, 0.62f, 1f), 1.3f, 0.16f);
                yield return new WaitForSeconds(_phase2Triggered ? 0.16f : 0.20f);
            }

            _patternCooldown = _phase2Triggered ? 1.00f : 1.42f;
            _isExecutingPattern = false;
        }

        // PATTERN 3: Vertical Crimson Guillotine Light Pillars (forces aerial anchor combat!)
        private IEnumerator PatternGuillotinePillarsRoutine()
        {
            castPose = 1;
            Sound(MagicalGirl2DAudio.QueenCue.Curtain);
            EnsureBossOverlays();
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);

            int count = _phase2Triggered ? 4 : 3;
            float[] xs = new float[count];
            float targetZ = (_phase2Triggered && _player != null && _bossDepthZone != null)
                ? _bossDepthZone.GetLaneZ(_bossDepthZone.GetClosestLaneIndex(_player.transform.position.z))
                : 0f;
            float pX = _player != null ? Mathf.Clamp(_player.transform.position.x, arenaMinX + 2f, arenaMaxX - 2f) : 124f;
            xs[0] = pX; // Always targets player's current column!
            for (int i = 1; i < count; i++)
            {
                float step = (i % 2 == 1 ? 1f : -1f) * (4.2f + (i / 2) * 3.8f);
                xs[i] = Mathf.Clamp(pX + step, arenaMinX + 1.5f, arenaMaxX - 1.5f);
            }

            // Telegraph warning laser beams (0.85s)
            float teleDur = _phase2Triggered ? 0.68f : 0.85f;
            float t = 0f;
            while (t < teleDur)
            {
                t += Time.deltaTime;
                if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[3];
                float u = t / teleDur;
                for (int i = 0; i < count; i++)
                {
                    var lr = _pillarBeams[i];
                    if (lr == null) continue;
                    lr.enabled = true;
                    lr.SetPosition(0, new Vector3(xs[i], 5.1f, targetZ - 0.06f));
                    lr.SetPosition(1, new Vector3(xs[i], 15.8f, targetZ - 0.06f));
                    lr.startWidth = Mathf.Lerp(0.08f, 0.24f, u);
                    lr.endWidth = lr.startWidth;
                    Color c = new Color(1f, 0.24f, 0.42f, Mathf.Lerp(0.35f, 0.85f, u));
                    lr.startColor = c;
                    lr.endColor = c;
                }
                yield return null;
            }

            // ERUPTION! Wide blazing guillotine pillars!
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
            for (int i = 0; i < count; i++)
            {
                var lr = _pillarBeams[i];
                if (lr == null) continue;
                lr.startWidth = 1.25f;
                lr.endWidth = 1.05f;
                lr.startColor = new Color(1f, 0.92f, 0.65f, 0.98f);
                lr.endColor = new Color(1f, 0.18f, 0.36f, 0.96f);
                if (MagicalGirl2DVfx.Instance != null)
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(new Vector3(xs[i], 5.4f, targetZ), new Color(1f, 0.22f, 0.38f, 1f), 2.4f, 0.28f);
                if (PuppeteerActionTrails.Instance != null)
                    PuppeteerActionTrails.Instance.SpawnSpaceCut(new Vector3(xs[i], 9.8f, targetZ), 90f, 10.5f, new Color(1f, 0.24f, 0.40f, 1f), 0.26f, 0.28f);
            }

            // Hit check for 0.22s (in Phase 2, sidestepping with W/S into another Z-lane also dodges!)
            float activeT = 0f;
            bool hitDone = false;
            while (activeT < 0.22f)
            {
                activeT += Time.deltaTime;
                if (!hitDone && _player != null && _player.IsAlive)
                {
                    float px = _player.transform.position.x;
                    float pz = _player.transform.position.z;
                    if (!_phase2Triggered || Mathf.Abs(pz - targetZ) <= 1.15f)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            if (Mathf.Abs(px - xs[i]) <= 0.82f)
                            {
                                hitDone = true;
                                if (_player.IsEvading)
                                    _player.TriggerPerfectDodge(new Vector3(xs[i], _player.transform.position.y, targetZ));
                                else
                                    _player.TakeDamage(1, px >= xs[i] ? 1f : -1f, new Vector3(xs[i], _player.transform.position.y, targetZ));
                                break;
                            }
                        }
                    }
                }
                yield return null;
            }

            for (int i = 0; i < count; i++) _pillarBeams[i].enabled = false;
            _patternCooldown = _phase2Triggered ? 1.25f : 1.75f;
            _isExecutingPattern = false;
        }

        // PATTERN 4: Double Crimson Scissor Dive (2 dashes in Phase 2!)
        private IEnumerator PatternDoubleScissorDiveRoutine()
        {
            castPose = 1;
            Sound(MagicalGirl2DAudio.QueenCue.Dive);
            _isExecutingPattern = true;
            int dashes = _phase3Triggered ? 3 : 2;
            for (int d = 0; d < dashes; d++)
            {
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);
                Vector3 startPos = transform.position;
                float diveZ = (_phase2Triggered && _player != null && _bossDepthZone != null)
                    ? _bossDepthZone.GetLaneZ(_bossDepthZone.GetClosestLaneIndex(_player.transform.position.z))
                    : 0f;
                Vector3 targetPos = _player != null
                    ? new Vector3(Mathf.Clamp(_player.transform.position.x, arenaMinX + 2f, arenaMaxX - 2f),
                                  Mathf.Clamp(_player.transform.position.y + 0.9f, 6.4f, arenaHoverY + 1.4f), diveZ)
                    : startPos + Vector3.left * 8f;

                Vector2 diveDir = ((Vector2)(targetPos - startPos)).normalized;
                if (diveDir.sqrMagnitude < 0.01f) diveDir = Vector2.left;
                Vector3 endPos = new Vector3(
                    Mathf.Clamp(targetPos.x + diveDir.x * 5.2f, arenaMinX + 1.5f, arenaMaxX - 1.5f),
                    Mathf.Clamp(targetPos.y + diveDir.y * 2.2f, 6.2f, arenaHoverY + 1.8f), diveZ);

                float teleDur = d == 0 ? (_phase2Triggered ? 0.62f : 0.82f) : 0.44f;
                float t = 0f;
                while (t < teleDur)
                {
                    t += Time.deltaTime;
                    if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[4];
                    if (_diveTelegraphLr != null)
                    {
                        _diveTelegraphLr.enabled = true;
                        _diveTelegraphLr.SetPosition(0, new Vector3(startPos.x, startPos.y, startPos.z - 0.06f));
                        _diveTelegraphLr.SetPosition(1, new Vector3(endPos.x, endPos.y, endPos.z - 0.06f));
                        AimShears(endPos-startPos, t/teleDur);
                        float w = Mathf.Lerp(0.08f, 0.22f, t / teleDur);
                        _diveTelegraphLr.startWidth = w;
                        _diveTelegraphLr.endWidth = w;
                    }
                    yield return null;
                }
                if (_diveTelegraphLr != null) _diveTelegraphLr.enabled = false;

                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
                if (PuppeteerActionTrails.Instance != null)
                {
                    float ang = Mathf.Atan2(endPos.y - startPos.y, endPos.x - startPos.x) * Mathf.Rad2Deg;
                    PuppeteerActionTrails.Instance.SpawnSpaceCut((startPos + endPos) * 0.5f, ang, Vector3.Distance(startPos, endPos) + 2.5f,
                        new Color(1f, 0.22f, 0.36f, 1f), 0.34f, 0.26f);
                }

                QueenBurst(startPos);
                float diveDur = 0.30f;
                t = 0f;
                bool hitChecked = false;
                while (t < diveDur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / diveDur);
                    transform.position = Vector3.Lerp(startPos, endPos, u * u);
                    bladeAngle=36*(1-Mathf.SmoothStep(0,1,u*1.6f));
                    if (!hitChecked && _player != null && _player.IsAlive)
                    {
                        Vector3 pCtr = _player.transform.position + Vector3.up * 0.58f;
                        bool zMatch = !_phase2Triggered || Mathf.Abs(pCtr.z - transform.position.z) <= 1.28f;
                        if (zMatch && Vector2.Distance(transform.position, pCtr) <= 1.95f)
                        {
                            hitChecked = true;
                            if (_player.IsEvading) _player.TriggerPerfectDodge(transform.position);
                            else _player.TakeDamage(1, pCtr.x >= transform.position.x ? 1f : -1f, transform.position);
                        }
                    }
                    yield return null;
                }
            }

            bladeAngle=-1;
            _patternCooldown = _phase2Triggered ? 1.25f : 1.70f;
            _isExecutingPattern = false;
        }

        // PATTERN 5: Marionette Barrier Shield + Summon 2 Light Wisps
        // In Phase 2 (2.5D): Boss shifts to FRONT Lane (Z=0.1) — weaving behind her with [W] to BACK Lane shatters her Front Shield!
        private IEnumerator PatternShieldAndSummonRoutine()
        {
            castPose = 1;
            _isExecutingPattern = true;
            _isShielded = true;
            if (_phase2Triggered)
            {
                transform.position = new Vector3(transform.position.x, arenaHoverY - 0.5f, 0.1f);
            }
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayLightPull();
            if (MagicalGirl2DVfx.Instance != null)
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(0.45f, 0.96f, 1f, 1f), 4.0f, 0.36f);
            if (MagicalGirl2DHud.Instance != null)
            {
                if (_phase2Triggered)
                    MagicalGirl2DHud.Instance.SetObjective("정면 방어막", "[W]로 뒤로 돌아 공격하거나 인형을 던지세요!", new Color(1.0f, 0.46f, 0.92f, 1f));
                else
                    MagicalGirl2DHud.Instance.SetObjective("여왕의 방어막", "[U / 우클릭]으로 작은 인형을 잡아 여왕에게 던지세요!", new Color(0.45f, 0.96f, 1f, 1f));
            }

            PruneDeadWisps();
            if (_summonedWisps.Count < 2)
            {
                SpawnArenaWisp(new Vector3(arenaMinX + 6.5f, arenaHoverY - 1.2f, 0f));
                SpawnArenaWisp(new Vector3(arenaMaxX - 6.5f, arenaHoverY - 1.0f, 0f));
                if (_player != null) _player.RefreshCachedSceneRefs();
            }

            yield return new WaitForSeconds(0.50f);
            _patternCooldown = _phase2Triggered ? 1.45f : 1.95f;
            _isExecutingPattern = false;
        }

        // PATTERN 6: Phase 2 Enrage — 2.5D DIMENSIONAL HELIPAD AWAKENING + 12-Orb Curtain!
        private IEnumerator PatternEnrageCurtainRoutine()
        {
            EnsureBossOverlays();
            _isExecutingPattern = true;
            SetBossDepthArenaActive(true);

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetObjective("2페이즈 · 금이 간 가면", "[W/S]로 뒤쪽 레인에 들어가 방어막을 깨세요!", Ruby);
                MagicalGirl2DHud.Instance.TriggerCutIn("금이 간 가면", "「감히, 내 무대에 흠집을 내다니…」", null, Ruby, 1.10f);
            }
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(transform.position, new Color(1f, 0.16f, 0.32f, 1f), 4.0f, 0.55f, -220f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(1f, 0.20f, 0.36f, 1f), 5.2f, 0.40f);
            }

            Sound(MagicalGirl2DAudio.QueenCue.Whisper);
            yield return new WaitForSeconds(1.3f);
            for (int ring = 0; ring < 2; ring++)
            {
                float offset = ring * 15f;
                for (int k = 0; k < 12; k++)
                {
                    float rad = (offset + k * 30f) * Mathf.Deg2Rad;
                    EnemyAttackProjectile.Spawn(transform.position, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), 9.6f + ring * 1.4f, maxRange: 22.0f).MarkGarnet();
                }
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(false);
                yield return new WaitForSeconds(0.32f);
            }

            _patternCooldown = 0.85f;
            _isExecutingPattern = false;
        }

        // PATTERN 7 (PHASE 2 SIGNATURE!): 2-Wave 3-Lane Dimensional Scissor Sweep!
        // Telegraphs 2 of 3 Z-lanes across the entire Helipad -> forces exhilarating [W]/[S] depth dodging!
        private IEnumerator PatternDepthLaneSweepRoutine()
        {
            castPose = 1;
            Sound(MagicalGirl2DAudio.QueenCue.Curtain);
            EnsureBossOverlays();
            _isExecutingPattern = true;

            int[][] safeCycle =
            {
                new[] { 0, 1 }, // Wave 1: BACK SAFE
                new[] { 1, 2 }, // Wave 2: FRONT SAFE
                new[] { 0, 2 }, // Wave 3: MID SAFE
            };

            int sweepWaves = _phase3Triggered ? 3 : 2;
            for (int wave = 0; wave < sweepWaves; wave++)
            {
                if (_player == null || !_dummy.IsAlive) break;
                int[] danger = safeCycle[(_depthSweepCycle + wave) % safeCycle.Length];

                ClearBossDangerLanes();
                for (int i = 0; i < danger.Length; i++) _bossDangerLanes[danger[i]] = true;
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);

                float teleDur = _phase3Triggered ? (wave == 0 ? 0.9f : 0.76f) : (wave == 0 ? 0.98f : 0.84f);
                float t = 0f;
                while (t < teleDur)
                {
                    t += Time.deltaTime;
                    if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[t > teleDur * 0.5f ? 4 : 3];
                    float u = Mathf.Clamp01(t / teleDur);
                    float blink = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * (12f + u * 18f)));
                    for (int i = 0; i < danger.Length; i++)
                    {
                        int ln = danger[i];
                        if (_bossLaneWarns[ln] != null)
                        {
                            _bossLaneWarns[ln].enabled = true;
                            var m = _bossLaneWarns[ln].material;
                            Color c = new Color(1.0f, 0.16f, 0.36f, Mathf.Lerp(0.34f, 0.84f, u) * blink);
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                            else m.color = c;
                        }
                    }
                    yield return null;
                }

                // Sweep blazing crimson scissor walls across the full Helipad width!
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
                bool fromRight = (wave % 2 == 0);
                float startX = fromRight ? (arenaMaxX + 7.5f) : (arenaMinX - 7.5f);
                float endX = fromRight ? (arenaMinX - 7.5f) : (arenaMaxX + 7.5f);

                for (int i = 0; i < danger.Length; i++)
                {
                    int ln = danger[i];
                    if (_bossSweeperWalls[ln] != null) _bossSweeperWalls[ln].SetActive(true);
                    if (MagicalGirl2DVfx.Instance != null)
                        MagicalGirl2DVfx.Instance.SpawnShockwaveRing(new Vector3(startX, helipadFloorY + 2.2f, bossLaneZs[ln]), new Color(1f, 0.20f, 0.38f, 1f), 3.0f, 0.28f);
                }

                float sweepDur = 0.64f;
                bool hitDone = false;
                t = 0f;
                while (t < sweepDur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / sweepDur);
                    float wx = Mathf.Lerp(startX, endX, u);
                    for (int i = 0; i < danger.Length; i++)
                    {
                        int ln = danger[i];
                        for(int j=0;j<2;j++)
                        {
                            float rake=(fromRight?1:-1)*(8+12*Mathf.Sin(u*12));
                            sweepBlades[ln,j].localRotation=Quaternion.Euler(0,0,(j==0?1:-1)*(90+rake));
                        }
                        if (_bossSweeperWalls[ln] != null)
                            _bossSweeperWalls[ln].transform.position = new Vector3(wx, helipadFloorY + 2.8f, bossLaneZs[ln]);

                        if (!hitDone && _player != null && _player.IsAlive)
                        {
                            Vector3 pp = _player.transform.position;
                            if (Mathf.Abs(pp.x - wx) <= 1.35f &&
                                Mathf.Abs(pp.z - bossLaneZs[ln]) <= 0.92f &&
                                pp.y <= helipadFloorY + 5.6f)
                            {
                                hitDone = true;
                                Vector3 src = new Vector3(wx, pp.y + 0.6f, bossLaneZs[ln]);
                                if (_player.IsEvading)
                                    _player.TriggerPerfectDodge(src);
                                else
                                    _player.TakeDamage(1, fromRight ? -1f : 1f, src);
                            }
                        }
                    }
                    yield return null;
                }
                ClearBossDangerLanes();
                if (wave < sweepWaves - 1) yield return new WaitForSeconds(_phase3Triggered ? 0.18f : 0.24f);
            }

            _depthSweepCycle++;
            _patternCooldown = _phase3Triggered ? 0.78f : 1.02f;
            _isExecutingPattern = false;
        }

        private void SpawnArenaWisp(Vector3 pos)
        {
            WireDummyTarget template = null;
            foreach (var d in FindObjectsByType<WireDummyTarget>(FindObjectsSortMode.None))
            {
                if (d != null && !d.IsHeavy && d.idleFrames != null && d.idleFrames.Length > 0)
                {
                    template = d;
                    break;
                }
            }

            var go = new GameObject("BossSummon_Wisp");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            if (template != null)
            {
                var tsr = template.GetComponent<SpriteRenderer>();
                if (tsr != null) sr.sharedMaterial = tsr.sharedMaterial;
                sr.sprite = template.idleFrames[0];
            }

            var wd = go.AddComponent<WireDummyTarget>();
            wd.ConfigureDummy(WireDummyTarget.WeightClass.Light, aerial: true, attachOffset: Vector2.zero,
                hp: 4, patrolAmp: new Vector2(1.6f, 0.5f), patrolSpd: 1.4f, enableAI: true, firstAttackDelay: 1.5f, respawn: false);
            if (template != null) wd.SetAnimationSprites(template.idleFrames, template.telegraphFrames, template.hurtFrames);
            _summonedWisps.Add(wd);

            if (MagicalGirl2DVfx.Instance != null)
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(pos, new Color(0.95f, 0.36f, 0.88f, 1f), 1.8f, 0.24f);
        }

        private void PruneDeadWisps()
        {
            for (int i = _summonedWisps.Count - 1; i >= 0; i--)
            {
                if (_summonedWisps[i] == null || !_summonedWisps[i].IsAlive)
                {
                    if (_summonedWisps[i] != null) Destroy(_summonedWisps[i].gameObject);
                    _summonedWisps.RemoveAt(i);
                }
            }
        }

        private void ClearSummonedWisps()
        {
            for (int i = 0; i < _summonedWisps.Count; i++)
                if (_summonedWisps[i] != null) Destroy(_summonedWisps[i].gameObject);
            _summonedWisps.Clear();
        }

        private void LoadBossFrames()
        {
            Texture2D tex = Resources.Load<Texture2D>("Boss/nightmare_boss_sheet");
            if (tex == null) return;
            tex.filterMode = FilterMode.Point;
            const int count = 6;
            int cellW = Mathf.Max(1, tex.width / count);
            _frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                _frames[i] = Sprite.Create(tex, new Rect(i * cellW, 0, cellW, tex.height), new Vector2(0.5f, 0.5f), 116f);
            }
        }

        private void BuildBossOverlays()
        {
            var ringGo = new GameObject("BossShieldRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            _shieldRingSr = ringGo.AddComponent<SpriteRenderer>();
            _shieldRingSr.sprite = CreateShieldRingSprite();
            _shieldRingSr.color = new Color(0.45f, 0.96f, 1.0f, 0.88f);
            _shieldRingSr.sortingOrder = _sr.sortingOrder + 5;
            _shieldRingSr.enabled = false;

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _beamMat = new Material(sh);
            if (_beamMat.HasProperty("_BaseColor")) _beamMat.SetColor("_BaseColor", Color.white);
            if (_beamMat.HasProperty("_Surface")) _beamMat.SetFloat("_Surface", 1f);
            if (_beamMat.HasProperty("_SrcBlend")) _beamMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_beamMat.HasProperty("_DstBlend")) _beamMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_beamMat.HasProperty("_ZWrite")) _beamMat.SetFloat("_ZWrite", 0f);
            _beamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _beamMat.EnableKeyword("_ALPHAPREMULTIPLY_OFF");
            _beamMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            _diveTelegraphLr = CreateBeamLr("BossDiveTelegraph", _sr.sortingOrder + 6);
            _diveTelegraphLr.startColor = new Color(1f, 0.22f, 0.36f, 0.95f);
            _diveTelegraphLr.endColor = new Color(1f, 0.84f, 0.30f, 0.45f);

            for (int i = 0; i < _pillarBeams.Length; i++)
            {
                _pillarBeams[i] = CreateBeamLr($"BossGuillotinePillar_{i}", _sr.sortingOrder + 7);
            }
        }

        private LineRenderer CreateBeamLr(string label, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.alignment = LineAlignment.TransformZ;
            lr.sortingOrder = order;
            lr.sharedMaterial = _beamMat;
            lr.enabled = false;
            return lr;
        }

        private static Sprite CreateShieldRingSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    bool outer = r >= 0.84f && r <= 0.96f;
                    bool inner = r >= 0.70f && r <= 0.75f && Mathf.Sin(ang * 8f) > -0.1f;
                    tex.SetPixel(x, y, (outer || inner) ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
        }
    }
}
