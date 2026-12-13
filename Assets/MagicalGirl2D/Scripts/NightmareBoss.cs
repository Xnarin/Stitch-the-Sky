using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Phase 4 Stage 1 Final Boss: "NIGHTMARE MARIONETTE LORD" (192px 3D-Rendered 384x384 Pixel Sprite!).
    /// Pairs with WireDummyTarget(Heavy) so ALL player mechanics (Air 3-Hit Combo, Heavy Ricochet,
    /// Wisp Capture->Throw Puppet Crash, and [R] Puppeteer Finale) work seamlessly!
    ///
    /// Patterns:
    /// 1. Scissor Fan Barrage (5-orb / Phase 2 7-orb deflectable fan spread)
    /// 2. Crimson Scissor Dive (telegraphed cross-arena rush, Perfect-Dodgeable!)
    /// 3. Marionette Barrier Shield + Summons 2 Light Wisps -> Throw a captured Wisp into Boss (or [R] Ultimate)
    ///    to SHATTER THE SHIELD for a 3.5s 2x-Damage STAGGER!
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(WireDummyTarget))]
    public class NightmareBoss : MonoBehaviour
    {
        [Header("Boss Tuning (Inspector Tunable)")]
        public string bossDisplayName = "NIGHTMARE MARIONETTE LORD";
        public int bossMaxHp = 42;
        public float arenaMinX = 109.0f;
        public float arenaMaxX = 139.0f;
        public float arenaHoverY = 8.8f;

        private SpriteRenderer _sr;
        private WireDummyTarget _dummy;
        private MagicalGirl2DController _player;

        private Sprite[] _frames;
        private SpriteRenderer _shieldRingSr;
        private LineRenderer _diveTelegraphLr;

        private bool _active;
        private bool _phase2Triggered;
        private bool _isShielded;
        private float _staggerTimer;
        private float _patternCooldown = 1.6f;
        private int _patternCycle;
        private bool _isExecutingPattern;
        private Vector3 _homeAnchor;

        private readonly List<WireDummyTarget> _summonedWisps = new List<WireDummyTarget>();

        public event System.Action OnBossDefeated;
        public bool IsActive => _active;
        public bool IsShielded => _isShielded;
        public bool IsStaggered => _staggerTimer > 0f;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _dummy = GetComponent<WireDummyTarget>();
            _homeAnchor = transform.position;

            LoadBossFrames();
            BuildBossOverlays();

            _dummy.weightClass = WireDummyTarget.WeightClass.Heavy;
            _dummy.isAerial = true;
            _dummy.maxHp = bossMaxHp;
            _dummy.allowRespawn = false;
            _dummy.enableCombatAI = false; // Boss runs its own multi-pattern AI!
            _dummy.suppressOverheadHpBar = true; // Uses grand bottom-screen HUD Boss Bar!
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

            // Stay dormant until player enters Boss Helipad!
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_dummy != null) _dummy.OnDefeated -= HandleBossDummyDefeated;
            if (_player != null) _player.OnUltimateStrikeWorld -= HandlePlayerUltimate;
        }

        public void ActivateBoss(MagicalGirl2DController player, Vector3 spawnPos)
        {
            _player = player;
            if (_player != null)
            {
                _player.OnUltimateStrikeWorld -= HandlePlayerUltimate;
                _player.OnUltimateStrikeWorld += HandlePlayerUltimate;
            }

            StopAllCoroutines();
            ClearSummonedWisps();

            _homeAnchor = spawnPos;
            transform.position = spawnPos;
            gameObject.SetActive(true);

            // Reset WireDummyTarget HP cleanly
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
            _patternCooldown = 1.6f;

            if (_shieldRingSr != null) _shieldRingSr.enabled = false;
            if (_diveTelegraphLr != null) _diveTelegraphLr.enabled = false;

            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(spawnPos, new Color(1.0f, 0.22f, 0.36f, 1f), 3.4f, 0.55f, -200f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(spawnPos, new Color(1.0f, 0.80f, 0.28f, 1f), 4.2f, 0.38f);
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
            _active = false;
            _isShielded = false;
            _staggerTimer = 0f;
            _isExecutingPattern = false;
            if (_shieldRingSr != null) _shieldRingSr.enabled = false;
            if (_diveTelegraphLr != null) _diveTelegraphLr.enabled = false;
            if (MagicalGirl2DHud.Instance != null) MagicalGirl2DHud.Instance.SetBossBar(false, bossDisplayName, 0f, false, false);
            gameObject.SetActive(false);
        }

        private int HandleBossDamageFilter(int rawDmg, bool isFinisher)
        {
            if (!_active) return 0;

            // SHIELD BREAK CHECK! Puppet Crash (3+ finisher) or R-Ultimate breaks shield immediately!
            if (_isShielded)
            {
                if (isFinisher && rawDmg >= 3)
                {
                    BreakBossShield();
                    return Mathf.Max(4, rawDmg);
                }
                // Normal slashes deal reduced 1 damage while shielded -> encourages Wisp Capture/Throw!
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayProjectileDeflect();
                return 1;
            }

            // STAGGERED 2x DAMAGE WINDOW!
            if (_staggerTimer > 0f)
            {
                return rawDmg * 2;
            }

            return rawDmg;
        }

        private void HandlePlayerUltimate(Vector3 heroPos, float radius, int dmg)
        {
            if (!_active || !_dummy.IsAlive) return;
            if (Vector2.Distance(heroPos, transform.position) <= radius + 2.5f)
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
            if (_shieldRingSr != null) _shieldRingSr.enabled = false;
            if (_diveTelegraphLr != null) _diveTelegraphLr.enabled = false;

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayPuppetCrash();
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnImpactStar(transform.position, new Color(1f, 0.86f, 0.28f, 1f), 3.2f, 0.30f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(0.45f, 0.96f, 1f, 1f), 4.0f, 0.34f);
            }
            if (PuppeteerActionTrails.Instance != null)
            {
                PuppeteerActionTrails.Instance.SpawnSpaceCut(transform.position, 26f, 6.2f, new Color(1f, 0.86f, 0.30f, 1f), 0.32f, 0.22f);
                PuppeteerActionTrails.Instance.SpawnSpaceCut(transform.position, -26f, 6.2f, new Color(0.45f, 0.96f, 1f, 1f), 0.32f, 0.22f);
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
            EnemyAttackProjectile.ClearAll();

            if (_shieldRingSr != null) _shieldRingSr.enabled = false;
            if (_diveTelegraphLr != null) _diveTelegraphLr.enabled = false;
            if (MagicalGirl2DHud.Instance != null) MagicalGirl2DHud.Instance.SetBossBar(false, bossDisplayName, 0f, false, false);

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayShatter(true);
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnImpactStar(transform.position, new Color(1f, 0.86f, 0.28f, 1f), 3.6f, 0.36f);
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(transform.position, new Color(1f, 0.50f, 0.92f, 1f), 3.8f, 0.55f, 220f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(1f, 0.88f, 0.32f, 1f), 5.2f, 0.42f);
            }

            OnBossDefeated?.Invoke();
        }

        private void Update()
        {
            if (!_active || _dummy == null || !_dummy.IsAlive) return;

            float hp01 = Mathf.Clamp01(_dummy.CurrentHp / (float)Mathf.Max(1, _dummy.maxHp));

            // Check Phase 2 Enrage at <= 50% HP!
            if (!_phase2Triggered && hp01 <= 0.50f)
            {
                _phase2Triggered = true;
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
                if (MagicalGirl2DVfx.Instance != null)
                {
                    MagicalGirl2DVfx.Instance.SpawnMagicCircle(transform.position, new Color(1f, 0.16f, 0.32f, 1f), 3.6f, 0.50f, -220f);
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(1f, 0.20f, 0.36f, 1f), 4.8f, 0.36f);
                }
                if (MagicalGirl2DHud.Instance != null)
                {
                    MagicalGirl2DHud.Instance.SetObjective("BOSS PHASE 2 · ENRAGED!!", "패턴 가속! 실 포획·저스트 회피로 반격!", new Color(1f, 0.26f, 0.42f, 1f));
                }
            }

            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetBossBar(true, bossDisplayName, hp01, _isShielded, _staggerTimer > 0f);
            }

            // Update Shield Visual Ring
            if (_shieldRingSr != null)
            {
                _shieldRingSr.enabled = _isShielded;
                if (_isShielded)
                {
                    float pulse = 1.0f + 0.06f * Mathf.Sin(Time.time * 10f);
                    _shieldRingSr.transform.localScale = Vector3.one * (2.65f * pulse);
                    _shieldRingSr.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 48f);
                }
            }

            // Stagger Recovery Tick
            if (_staggerTimer > 0f)
            {
                _staggerTimer -= Time.deltaTime;
                if (_frames != null && _frames.Length >= 6) _sr.sprite = _frames[5];
                transform.position = Vector3.Lerp(transform.position, new Vector3(transform.position.x, arenaHoverY - 1.4f, 0f), Time.deltaTime * 4f);
                if (_staggerTimer <= 0f && MagicalGirl2DHud.Instance != null)
                {
                    MagicalGirl2DHud.Instance.SetObjective("BOSS BATTLE · NIGHTMARE MARIONETTE", "공격 패턴 회피 및 반격!", new Color(1f, 0.34f, 0.56f, 1f));
                }
                return;
            }

            if (_isExecutingPattern) return;

            // Majestic hover drift across the upper boss arena
            float driftX = Mathf.Lerp(arenaMinX + 4f, arenaMaxX - 4f, 0.5f + 0.42f * Mathf.Sin(Time.time * (_phase2Triggered ? 0.85f : 0.55f)));
            float driftY = arenaHoverY + Mathf.Sin(Time.time * 1.9f) * 0.55f;
            transform.position = Vector3.Lerp(transform.position, new Vector3(driftX, driftY, 0f), Time.deltaTime * 2.2f);

            _patternCooldown -= Time.deltaTime;
            if (_patternCooldown <= 0f && _player != null && _player.IsAlive)
            {
                int pat = _patternCycle % 3;
                _patternCycle++;
                if (pat == 0) StartCoroutine(PatternFanBarrageRoutine());
                else if (pat == 1) StartCoroutine(PatternScissorDiveRoutine());
                else StartCoroutine(PatternShieldAndSummonRoutine());
            }
        }

        private IEnumerator PatternFanBarrageRoutine()
        {
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);
            float teleDur = _phase2Triggered ? 0.62f : 0.82f;
            float t = 0f;
            while (t < teleDur)
            {
                t += Time.deltaTime;
                if (_frames != null && _frames.Length >= 5) _sr.sprite = _frames[t > teleDur * 0.5f ? 4 : 3];
                yield return null;
            }

            if (_player != null && _dummy.IsAlive)
            {
                Vector3 origin = transform.position;
                Vector2 toP = ((Vector2)((_player.transform.position + Vector3.up * 0.58f) - origin)).normalized;
                float baseAng = Mathf.Atan2(toP.y, toP.x) * Mathf.Rad2Deg;
                int count = _phase2Triggered ? 7 : 5;
                float span = _phase2Triggered ? 66f : 52f;
                for (int i = 0; i < count; i++)
                {
                    float frac = count > 1 ? (i / (float)(count - 1) - 0.5f) : 0f;
                    float rad = (baseAng + frac * span) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    EnemyAttackProjectile.Spawn(origin, dir, _phase2Triggered ? 11.4f : 9.8f);
                }
                if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
                if (MagicalGirl2DVfx.Instance != null)
                {
                    MagicalGirl2DVfx.Instance.SpawnMagicCircle(origin, new Color(1f, 0.22f, 0.36f, 1f), 2.8f, 0.38f, -200f);
                }
            }

            _patternCooldown = _phase2Triggered ? 1.55f : 2.15f;
            _isExecutingPattern = false;
        }

        private IEnumerator PatternScissorDiveRoutine()
        {
            _isExecutingPattern = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(true);

            Vector3 startPos = transform.position;
            Vector3 targetPos = _player != null
                ? new Vector3(Mathf.Clamp(_player.transform.position.x, arenaMinX + 2f, arenaMaxX - 2f),
                              Mathf.Clamp(_player.transform.position.y + 0.8f, 6.2f, arenaHoverY + 1.2f), 0f)
                : startPos + Vector3.left * 8f;

            Vector2 diveDir = ((Vector2)(targetPos - startPos)).normalized;
            if (diveDir.sqrMagnitude < 0.01f) diveDir = Vector2.left;
            Vector3 endPos = new Vector3(
                Mathf.Clamp(targetPos.x + diveDir.x * 4.5f, arenaMinX + 1.5f, arenaMaxX - 1.5f),
                Mathf.Clamp(targetPos.y + diveDir.y * 2.0f, 6.2f, arenaHoverY + 1.5f),
                0f
            );

            // Show blazing crimson dive telegraph beam!
            float teleDur = _phase2Triggered ? 0.72f : 0.92f;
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
                    float w = Mathf.Lerp(0.08f, 0.24f, t / teleDur);
                    _diveTelegraphLr.startWidth = w;
                    _diveTelegraphLr.endWidth = w;
                }
                yield return null;
            }
            if (_diveTelegraphLr != null) _diveTelegraphLr.enabled = false;

            // High-speed crimson scissor dive!
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
            if (PuppeteerActionTrails.Instance != null)
            {
                float ang = Mathf.Atan2(endPos.y - startPos.y, endPos.x - startPos.x) * Mathf.Rad2Deg;
                PuppeteerActionTrails.Instance.SpawnSpaceCut((startPos + endPos) * 0.5f, ang, Vector3.Distance(startPos, endPos) + 2f,
                    new Color(1f, 0.22f, 0.36f, 1f), 0.34f, 0.24f);
            }

            float diveDur = 0.34f;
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
                    if (Vector2.Distance(transform.position, pCtr) <= 1.85f)
                    {
                        hitChecked = true;
                        if (_player.IsEvading)
                            _player.TriggerPerfectDodge(transform.position);
                        else
                            _player.TakeDamage(1, pCtr.x >= transform.position.x ? 1f : -1f, transform.position);
                    }
                }
                yield return null;
            }

            _patternCooldown = _phase2Triggered ? 1.45f : 2.0f;
            _isExecutingPattern = false;
        }

        private IEnumerator PatternShieldAndSummonRoutine()
        {
            _isExecutingPattern = true;
            _isShielded = true;
            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayLightPull();
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(0.45f, 0.96f, 1f, 1f), 3.6f, 0.34f);
            }
            if (MagicalGirl2DHud.Instance != null)
            {
                MagicalGirl2DHud.Instance.SetObjective("BOSS BARRIER ACTIVE!", "소환된 경량 적을 [U/우클릭] 포획→보스에게 투척해 실드 파괴!", new Color(0.45f, 0.96f, 1f, 1f));
            }

            // Summon up to 2 Light Nightmare Wisps right in the Boss Arena so the player can Puppet-Throw them!
            PruneDeadWisps();
            if (_summonedWisps.Count < 2)
            {
                SpawnArenaWisp(new Vector3(arenaMinX + 6.5f, arenaHoverY - 1.2f, 0f));
                SpawnArenaWisp(new Vector3(arenaMaxX - 6.5f, arenaHoverY - 1.0f, 0f));
                if (_player != null) _player.RefreshCachedSceneRefs();
            }

            yield return new WaitForSeconds(0.55f);
            _patternCooldown = _phase2Triggered ? 1.8f : 2.4f;
            _isExecutingPattern = false;
        }

        private void SpawnArenaWisp(Vector3 pos)
        {
            // Clone visual sprites from any existing Light Wisp in scene!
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
                hp: 4, patrolAmp: new Vector2(1.6f, 0.5f), patrolSpd: 1.4f, enableAI: true, firstAttackDelay: 1.6f, respawn: false);
            if (template != null)
            {
                wd.SetAnimationSprites(template.idleFrames, template.telegraphFrames, template.hurtFrames);
            }
            _summonedWisps.Add(wd);

            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(pos, new Color(0.95f, 0.36f, 0.88f, 1f), 1.8f, 0.24f);
            }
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
            {
                if (_summonedWisps[i] != null) Destroy(_summonedWisps[i].gameObject);
            }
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
                _frames[i] = Sprite.Create(tex, new Rect(i * cellW, 0, cellW, tex.height), new Vector2(0.5f, 0.5f), 144f);
            }
        }

        private void BuildBossOverlays()
        {
            // Shimmering Cyan-Gold Barrier Shield Ring
            var ringGo = new GameObject("BossShieldRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            _shieldRingSr = ringGo.AddComponent<SpriteRenderer>();
            _shieldRingSr.sprite = CreateShieldRingSprite();
            _shieldRingSr.color = new Color(0.45f, 0.96f, 1.0f, 0.88f);
            _shieldRingSr.sortingOrder = _sr.sortingOrder + 5;
            _shieldRingSr.enabled = false;

            // Crimson Scissor Dive Telegraph Beam
            var lrGo = new GameObject("BossDiveTelegraph");
            lrGo.transform.SetParent(transform, false);
            _diveTelegraphLr = lrGo.AddComponent<LineRenderer>();
            _diveTelegraphLr.useWorldSpace = true;
            _diveTelegraphLr.positionCount = 2;
            _diveTelegraphLr.alignment = LineAlignment.TransformZ;
            _diveTelegraphLr.sortingOrder = _sr.sortingOrder + 6;
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_OFF");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            _diveTelegraphLr.sharedMaterial = mat;
            _diveTelegraphLr.startColor = new Color(1f, 0.22f, 0.36f, 0.95f);
            _diveTelegraphLr.endColor = new Color(1f, 0.84f, 0.30f, 0.45f);
            _diveTelegraphLr.enabled = false;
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
                    bool outer = r >= 0.82f && r <= 0.96f;
                    bool inner = r >= 0.66f && r <= 0.72f && Mathf.Sin(ang * 8f) > -0.1f;
                    tex.SetPixel(x, y, (outer || inner) ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
        }
    }
}
