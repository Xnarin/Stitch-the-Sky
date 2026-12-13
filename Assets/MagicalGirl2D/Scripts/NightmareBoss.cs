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
    public class NightmareBoss : MonoBehaviour
    {
        [Header("Boss Tuning (Inspector Tunable)")]
        public string bossDisplayName = "NIGHTMARE MARIONETTE EMPRESS";
        public int bossMaxHp = 48;
        public float arenaMinX = 113.0f;
        public float arenaMaxX = 135.0f;
        public float arenaHoverY = 8.1f;

        private SpriteRenderer _sr;
        private WireDummyTarget _dummy;
        private MagicalGirl2DController _player;

        private Sprite[] _frames;
        private SpriteRenderer _shieldRingSr;
        private LineRenderer _diveTelegraphLr;
        private readonly LineRenderer[] _pillarBeams = new LineRenderer[4];
        private Material _beamMat;

        private bool _active;
        private bool _phase2Triggered;
        private bool _isShielded;
        private float _staggerTimer;
        private float _patternCooldown = 1.4f;
        private int _patternCycle;
        private bool _isExecutingPattern;

        private readonly List<WireDummyTarget> _summonedWisps = new List<WireDummyTarget>();

        public event System.Action OnBossDefeated;
        public bool IsActive => _active;
        public bool IsShielded => _isShielded;
        public bool IsStaggered => _staggerTimer > 0f;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _dummy = GetComponent<WireDummyTarget>();

            LoadBossFrames();
            BuildBossOverlays();

            _dummy.weightClass = WireDummyTarget.WeightClass.Heavy;
            _dummy.isAerial = true;
            _dummy.maxHp = bossMaxHp;
            _dummy.allowRespawn = false;
            _dummy.enableCombatAI = false;
            _dummy.suppressOverheadHpBar = true;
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
        }

        private void EnsureBossOverlays()
        {
            if (_pillarBeams != null && _pillarBeams.Length > 0 && _pillarBeams[0] != null) return;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            BuildBossOverlays();
        }

        public void ActivateBoss(MagicalGirl2DController player, Vector3 spawnPos)
        {
            EnsureBossOverlays();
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
            _sr.enabled = true;

            _active = true;
            _phase2Triggered = false;
            _isShielded = false;
            _staggerTimer = 0f;
            _isExecutingPattern = false;
            _patternCycle = 0;
            _patternCooldown = 1.35f;

            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(spawnPos, new Color(1.0f, 0.22f, 0.36f, 1f), 3.6f, 0.55f, -200f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(spawnPos, new Color(1.0f, 0.80f, 0.28f, 1f), 4.6f, 0.40f);
            }
            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetBossBar(true, bossDisplayName, 1f, false, false);
            }
        }

        public void DeactivateAndReset()
        {
            StopAllCoroutines();
            ClearSummonedWisps();
            HideAllTelegraphs();
            _active = false;
            _isShielded = false;
            _staggerTimer = 0f;
            _isExecutingPattern = false;
            if (MagicalGirl2DHud.Instance != null) MagicalGirl2DHud.Instance.SetBossBar(false, bossDisplayName, 0f, false, false);
            gameObject.SetActive(false);
        }

        private void HideAllTelegraphs()
        {
            if (_shieldRingSr != null) _shieldRingSr.enabled = false;
            if (_diveTelegraphLr != null) _diveTelegraphLr.enabled = false;
            for (int i = 0; i < _pillarBeams.Length; i++)
                if (_pillarBeams[i] != null) _pillarBeams[i].enabled = false;
        }

        private int HandleBossDamageFilter(int rawDmg, bool isFinisher)
        {
            if (!_active) return 0;

            if (_isShielded)
            {
                if (isFinisher && rawDmg >= 3)
                {
                    BreakBossShield();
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
                if (_isShielded) BreakBossShield();
                _dummy.OnWireSlashHit(((Vector2)(transform.position - heroPos)).normalized, isFinisher: true, damage: dmg);
            }
        }

        public void BreakBossShield()
        {
            if (!_isShielded) return;
            _isShielded = false;
            _staggerTimer = 3.5f;
            _isExecutingPattern = false;
            StopAllCoroutines();
            HideAllTelegraphs();

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayPuppetCrash();
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnImpactStar(transform.position, new Color(1f, 0.86f, 0.28f, 1f), 3.4f, 0.32f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(0.45f, 0.96f, 1f, 1f), 4.4f, 0.36f);
            }
            if (PuppeteerActionTrails.Instance != null)
            {
                PuppeteerActionTrails.Instance.SpawnSpaceCut(transform.position, 26f, 6.8f, new Color(1f, 0.86f, 0.30f, 1f), 0.34f, 0.24f);
                PuppeteerActionTrails.Instance.SpawnSpaceCut(transform.position, -26f, 6.8f, new Color(0.45f, 0.96f, 1f, 1f), 0.34f, 0.24f);
            }
            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetObjective("BOSS SHIELD SHATTERED!!", "3.5초 스태거 (2배 대미지 기회!)", new Color(1f, 0.86f, 0.28f, 1f));
            }
        }

        private void HandleBossDummyDefeated(WireDummyTarget d)
        {
            _active = false;
            _isShielded = false;
            _staggerTimer = 0f;
            StopAllCoroutines();
            ClearSummonedWisps();
            HideAllTelegraphs();
            EnemyAttackProjectile.ClearAll();

            if (MagicalGirl2DHud.Instance != null) MagicalGirl2DHud.Instance.SetBossBar(false, bossDisplayName, 0f, false, false);
            OnBossDefeated?.Invoke();
        }

        private void Update()
        {
            if (!_active || _dummy == null || !_dummy.IsAlive) return;

            float hp01 = Mathf.Clamp01(_dummy.CurrentHp / (float)Mathf.Max(1, _dummy.maxHp));

            // PHASE 2 ENRAGE DESPERATION AT <= 50% HP!
            if (!_phase2Triggered && hp01 <= 0.50f)
            {
                _phase2Triggered = true;
                StopAllCoroutines();
                HideAllTelegraphs();
                _isExecutingPattern = false;
                StartCoroutine(PatternEnrageCurtainRoutine());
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
                    MagicalGirl2DHud.Instance.SetObjective("BOSS · NIGHTMARE MARIONETTE EMPRESS", "다중 패턴 회피 및 반격!", new Color(1f, 0.34f, 0.56f, 1f));
                }
                return;
            }

            if (_isExecutingPattern) return;

            // Regal hovering figure-8 drift across the upper moonlight arena
            float spd = _phase2Triggered ? 0.92f : 0.60f;
            float driftX = Mathf.Lerp(arenaMinX + 4f, arenaMaxX - 4f, 0.5f + 0.44f * Mathf.Sin(Time.time * spd));
            float driftY = arenaHoverY + Mathf.Sin(Time.time * (spd * 2.4f)) * 0.65f;
            transform.position = Vector3.Lerp(transform.position, new Vector3(driftX, driftY, 0f), Time.deltaTime * 2.5f);

            _patternCooldown -= Time.deltaTime;
            if (_patternCooldown <= 0f && _player != null && _player.IsAlive)
            {
                int pat = _patternCycle % 5;
                _patternCycle++;
                switch (pat)
                {
                    case 0: StartCoroutine(PatternTwinCrossWaveRoutine()); break;
                    case 1: StartCoroutine(PatternGuillotinePillarsRoutine()); break;
                    case 2: StartCoroutine(PatternHomingNeedlesRoutine()); break;
                    case 3: StartCoroutine(PatternDoubleScissorDiveRoutine()); break;
                    default: StartCoroutine(PatternShieldAndSummonRoutine()); break;
                }
            }
        }

        // PATTERN 1: Twin Overlapping Scissor Cross-Wave Fan Barrage
        private IEnumerator PatternTwinCrossWaveRoutine()
        {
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

            for (int wave = 0; wave < 2; wave++)
            {
                if (_player == null || !_dummy.IsAlive) break;
                Vector3 origin = transform.position;
                Vector2 toP = ((Vector2)((_player.transform.position + Vector3.up * 0.58f) - origin)).normalized;
                float baseAng = Mathf.Atan2(toP.y, toP.x) * Mathf.Rad2Deg + (wave == 1 ? 8f : 0f);
                int count = _phase2Triggered ? (wave == 0 ? 7 : 6) : (wave == 0 ? 5 : 4);
                float span = _phase2Triggered ? 72f : 56f;
                for (int i = 0; i < count; i++)
                {
                    float frac = count > 1 ? (i / (float)(count - 1) - 0.5f) : 0f;
                    float rad = (baseAng + frac * span) * Mathf.Deg2Rad;
                    EnemyAttackProjectile.Spawn(origin, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), _phase2Triggered ? 11.8f : 10.2f);
                }
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
                if (MagicalGirl2DVfx.Instance != null)
                    MagicalGirl2DVfx.Instance.SpawnMagicCircle(origin, new Color(1f, 0.22f, 0.36f, 1f), 2.9f, 0.36f, -200f);
                if (wave == 0) yield return new WaitForSeconds(_phase2Triggered ? 0.30f : 0.40f);
            }

            _patternCooldown = _phase2Triggered ? 1.25f : 1.75f;
            _isExecutingPattern = false;
        }

        // PATTERN 2: Sequential Homing Nightmare Needles (rewards wire-swinging!)
        private IEnumerator PatternHomingNeedlesRoutine()
        {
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
                EnemyAttackProjectile.Spawn(origin, dir, _phase2Triggered ? 13.8f : 12.0f);
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(false);
                if (MagicalGirl2DVfx.Instance != null)
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(origin, new Color(1f, 0.32f, 0.62f, 1f), 1.3f, 0.16f);
                yield return new WaitForSeconds(_phase2Triggered ? 0.18f : 0.23f);
            }

            _patternCooldown = _phase2Triggered ? 1.20f : 1.65f;
            _isExecutingPattern = false;
        }

        // PATTERN 3: Vertical Crimson Guillotine Light Pillars (forces aerial anchor combat!)
        private IEnumerator PatternGuillotinePillarsRoutine()
        {
            EnsureBossOverlays();
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);

            int count = _phase2Triggered ? 4 : 3;
            float[] xs = new float[count];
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
                    lr.SetPosition(0, new Vector3(xs[i], 5.1f, -0.06f));
                    lr.SetPosition(1, new Vector3(xs[i], 15.8f, -0.06f));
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
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(new Vector3(xs[i], 5.4f, 0f), new Color(1f, 0.22f, 0.38f, 1f), 2.4f, 0.28f);
                if (PuppeteerActionTrails.Instance != null)
                    PuppeteerActionTrails.Instance.SpawnSpaceCut(new Vector3(xs[i], 9.8f, 0f), 90f, 10.5f, new Color(1f, 0.24f, 0.40f, 1f), 0.26f, 0.28f);
            }

            // Hit check for 0.22s
            float activeT = 0f;
            bool hitDone = false;
            while (activeT < 0.22f)
            {
                activeT += Time.deltaTime;
                if (!hitDone && _player != null && _player.IsAlive)
                {
                    float px = _player.transform.position.x;
                    for (int i = 0; i < count; i++)
                    {
                        if (Mathf.Abs(px - xs[i]) <= 0.82f)
                        {
                            hitDone = true;
                            if (_player.IsEvading)
                                _player.TriggerPerfectDodge(new Vector3(xs[i], _player.transform.position.y, 0f));
                            else
                                _player.TakeDamage(1, px >= xs[i] ? 1f : -1f, new Vector3(xs[i], _player.transform.position.y, 0f));
                            break;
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
            _isExecutingPattern = true;
            int dashes = _phase2Triggered ? 2 : 1;
            for (int d = 0; d < dashes; d++)
            {
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);
                Vector3 startPos = transform.position;
                Vector3 targetPos = _player != null
                    ? new Vector3(Mathf.Clamp(_player.transform.position.x, arenaMinX + 2f, arenaMaxX - 2f),
                                  Mathf.Clamp(_player.transform.position.y + 0.9f, 6.4f, arenaHoverY + 1.4f), 0f)
                    : startPos + Vector3.left * 8f;

                Vector2 diveDir = ((Vector2)(targetPos - startPos)).normalized;
                if (diveDir.sqrMagnitude < 0.01f) diveDir = Vector2.left;
                Vector3 endPos = new Vector3(
                    Mathf.Clamp(targetPos.x + diveDir.x * 5.2f, arenaMinX + 1.5f, arenaMaxX - 1.5f),
                    Mathf.Clamp(targetPos.y + diveDir.y * 2.2f, 6.2f, arenaHoverY + 1.8f), 0f);

                float teleDur = d == 0 ? (_phase2Triggered ? 0.62f : 0.82f) : 0.44f;
                float t = 0f;
                while (t < teleDur)
                {
                    t += Time.deltaTime;
                    if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[4];
                    if (_diveTelegraphLr != null)
                    {
                        _diveTelegraphLr.enabled = true;
                        _diveTelegraphLr.SetPosition(0, new Vector3(startPos.x, startPos.y, -0.06f));
                        _diveTelegraphLr.SetPosition(1, new Vector3(endPos.x, endPos.y, -0.06f));
                        float w = Mathf.Lerp(0.08f, 0.28f, t / teleDur);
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

                float diveDur = 0.30f;
                t = 0f;
                bool hitChecked = false;
                while (t < diveDur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / diveDur);
                    transform.position = Vector3.Lerp(startPos, endPos, u * u);
                    if (!hitChecked && _player != null && _player.IsAlive)
                    {
                        Vector3 pCtr = _player.transform.position + Vector3.up * 0.58f;
                        if (Vector2.Distance(transform.position, pCtr) <= 1.95f)
                        {
                            hitChecked = true;
                            if (_player.IsEvading) _player.TriggerPerfectDodge(transform.position);
                            else _player.TakeDamage(1, pCtr.x >= transform.position.x ? 1f : -1f, transform.position);
                        }
                    }
                    yield return null;
                }
            }

            _patternCooldown = _phase2Triggered ? 1.25f : 1.70f;
            _isExecutingPattern = false;
        }

        // PATTERN 5: Marionette Barrier Shield + Summon 2 Light Wisps
        private IEnumerator PatternShieldAndSummonRoutine()
        {
            _isExecutingPattern = true;
            _isShielded = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayLightPull();
            if (MagicalGirl2DVfx.Instance != null)
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(0.45f, 0.96f, 1f, 1f), 4.0f, 0.36f);
            if (MagicalGirl2DHud.Instance != null)
                MagicalGirl2DHud.Instance.SetObjective("BOSS BARRIER ACTIVE!", "소환된 경량 적을 [U/우클릭] 포획→보스에게 투척해 실드 파괴!", new Color(0.45f, 0.96f, 1f, 1f));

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

        // PATTERN 6: Phase 2 Enrage Desperation — 12-Orb Spiraling Nightmare Curtain!
        private IEnumerator PatternEnrageCurtainRoutine()
        {
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetObjective("BOSS PHASE 2 · NIGHTMARE CURTAIN!!", "패턴 대폭 강화! 와이어 스윙 & 저스트 회피로 반격!", new Color(1f, 0.24f, 0.40f, 1f));
                MagicalGirl2DHud.Instance.TriggerCutIn("PHASE 2 · AWAKENED!!", "NIGHTMARE MARIONETTE EMPRESS 폭주!", null, new Color(1f, 0.22f, 0.38f, 1f), 0.95f);
            }
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(transform.position, new Color(1f, 0.16f, 0.32f, 1f), 4.0f, 0.55f, -220f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(1f, 0.20f, 0.36f, 1f), 5.2f, 0.40f);
            }

            for (int ring = 0; ring < 2; ring++)
            {
                float offset = ring * 15f;
                for (int k = 0; k < 12; k++)
                {
                    float rad = (offset + k * 30f) * Mathf.Deg2Rad;
                    EnemyAttackProjectile.Spawn(transform.position, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), 9.6f + ring * 1.4f);
                }
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(false);
                yield return new WaitForSeconds(0.32f);
            }

            _patternCooldown = 1.20f;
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
