using System.Collections;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Interactive Destructible Ground / Aerial Combat Dummy supporting Light vs Heavy weight classes,
    /// optional patrol movement, HP pips, crisp crystal shatter explosion, and auto-respawn!
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class WireDummyTarget : MonoBehaviour
    {
        public enum WeightClass { Light = 0, Heavy = 1 }

        [Header("Weight, HP & Aerial Patrol (Inspector Tunable)")]
        public WeightClass weightClass = WeightClass.Light;
        public bool isAerial = false;
        public int maxHp = 4;
        public bool allowRespawn = true;
        public bool suppressOverheadHpBar = false;
        [Tooltip("Optional custom Z-depth targeting tolerance. <= 0 uses default 2.6m.")]
        public float customMaxTargetZDiff = 0f;
        public bool ExternalMotion { get; set; }
        public System.Func<int, bool, int> CustomDamageModifier; // (rawDmg, isFinisher) -> modifiedDmg (used by NightmareBoss!)
        [SerializeField] private float respawnDelay = 4.2f;
        [SerializeField] private Vector2 centerOffset = new Vector2(0f, 0.56f);
        [SerializeField] private float aerialHoverAmp = 0.14f;
        [SerializeField] private float aerialHoverFreq = 2.2f;
        [SerializeField] private Vector2 patrolAmplitude = Vector2.zero;
        [SerializeField] private float patrolSpeed = 1.45f;

        [Header("Reaction & Return Physics")]
        [SerializeField] private float lightKnockbackForce = 0.42f;
        [SerializeField] private float finisherKnockbackForce = 1.15f;
        [SerializeField] private float heavyKnockbackScale = 0.22f;
        [SerializeField] private float returnHomeDelay = 2.2f;
        [SerializeField] private float returnHomeSpeed = 3.6f;

        [Header("192px Multi-Frame Sprite Animation (Auto-Wired)")]
        public Sprite[] idleFrames;
        public Sprite[] telegraphFrames;
        public Sprite[] hurtFrames;
        [SerializeField] private float idleFps = 8.0f;
        [SerializeField] private float hurtAnimDuration = 0.24f;

        [Header("Active Combat AI & Attack Patterns (Inspector Tunable — Range-Limited!)")]
        public bool enableCombatAI = true;
        [SerializeField] private float aggroRange = 11.2f;
        [SerializeField] private float heavyAttackRange = 6.8f;
        [SerializeField] private float projectileMaxRange = 11.2f;
        [SerializeField] private float attackCooldown = 1.85f;
        [SerializeField] private float initialAttackDelay = 1.15f;
        [SerializeField] private float lightTelegraphDuration = 0.56f;
        [SerializeField] private float lightProjectileSpeed = 12.6f;
        [SerializeField] private float heavyTelegraphDuration = 0.82f;
        [SerializeField] private float heavyPulseRadius = 3.55f;

        private SpriteRenderer _sr;
        private SpriteRenderer _bindRingSr;
        private SpriteRenderer _impactFlashSr;
        private SpriteRenderer _lockBracketSr;
        private GameObject _hpBarRoot;
        private SpriteRenderer _hpBarBg;
        private SpriteRenderer _hpBarDrain;
        private SpriteRenderer _hpBarFill;
        private float _hpDrain01 = 1f;
        private LineRenderer _aimSightLine;
        private SpriteRenderer _heavyDangerRingSr;
        private MagicalGirl2DController _playerRef;

        public event System.Action<WireDummyTarget> OnDefeated;

        private float _aiCooldownTimer;
        private bool _isTelegraphing;
        private float _telegraphTimer;
        private float _hurtAnimTimer;
        private Vector2 _lockedAimDir = Vector2.left;

        private Vector3 _homePos;
        private Vector3 _velocity;
        private int _currentHp;
        private bool _isAlive = true;
        private float _respawnTimer;
        private float _shakeTimer;
        private float _shakeIntensity;
        private float _returnTimer;
        private float _floatSeed;
        private bool _isBound;
        private float _bindTension;
        private Color _baseColor = Color.white;
        private bool _isHighlighted;

        // --- Puppeteer Thrown Projectile Mode ---
        private bool _isThrownPuppet;
        private Vector2 _thrownVelocity;
        private float _thrownTimer;
        private float _thrownSparkTimer;
        private float _thrownSpinDeg;
        private int _thrownCrashDamage = 3;
        private float _thrownSplashRadius = 3.2f;
        private System.Action<WireDummyTarget, WireDummyTarget, int, Vector3> _onPuppetCrash;
        private LineRenderer _thrownSilkTrailA;
        private LineRenderer _thrownSilkTrailB;
        private readonly Vector3[] _thrownTrailHist = new Vector3[16];
        private int _thrownTrailCount;
        private float _thrownTrailSampleTimer;

        public int CurrentHp => _currentHp;
        public bool IsHeavy => weightClass == WeightClass.Heavy;
        public bool IsAlive => _isAlive;
        public bool IsThrownPuppet => _isThrownPuppet;
        public Vector3 AttachCenterWorld => transform.position + (Vector3)centerOffset;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _homePos = transform.position;
            _baseColor = _sr.color;
            _floatSeed = Random.Range(0f, 6.28f);
            if (isAerial && Mathf.Approximately(centerOffset.y, 0.56f))
            {
                centerOffset = Vector2.zero;
            }
            // Difficulty Patch floor so older scene instances immediately get engaging HP & pacing!
            if (IsHeavy)
            {
                if (maxHp < 10) maxHp = 10;
                attackCooldown = Mathf.Min(attackCooldown, 2.40f);
                heavyTelegraphDuration = Mathf.Min(heavyTelegraphDuration, 0.82f);
                aggroRange = Mathf.Min(aggroRange, 10.5f);
            }
            else
            {
                if (maxHp < 5) maxHp = 5;
                attackCooldown = Mathf.Min(attackCooldown, 1.85f);
                lightTelegraphDuration = Mathf.Min(lightTelegraphDuration, 0.56f);
                lightProjectileSpeed = Mathf.Max(lightProjectileSpeed, 12.6f);
                aggroRange = Mathf.Min(aggroRange, 11.2f);
                projectileMaxRange = Mathf.Min(projectileMaxRange, 11.2f);
            }
            _currentHp = Mathf.Max(1, maxHp);
            _hpDrain01 = 1f;
            _aiCooldownTimer = Mathf.Max(0.65f, initialAttackDelay);
            CreateOverlays();
            UpdateHpPips();
        }

        public void ConfigureDummy(WeightClass weight, bool aerial, Vector2 attachOffset, int hp = -1, Vector2 patrolAmp = default, float patrolSpd = 1.45f, bool enableAI = true, float firstAttackDelay = 1.4f, bool respawn = true)
        {
            weightClass = weight;
            isAerial = aerial;
            centerOffset = attachOffset;
            maxHp = hp > 0 ? hp : (weight == WeightClass.Heavy ? 10 : 5);
            _currentHp = maxHp;
            _hpDrain01 = 1f;
            _isAlive = true;
            _isThrownPuppet = false;
            _isBound = false;
            _velocity = Vector3.zero;
            if (_sr != null) { _sr.enabled = true; _sr.color = _baseColor; }
            patrolAmplitude = patrolAmp;
            patrolSpeed = patrolSpd;
            enableCombatAI = enableAI;
            allowRespawn = respawn;
            initialAttackDelay = firstAttackDelay;
            attackCooldown = (weight == WeightClass.Heavy) ? 2.40f : 1.85f;
            _aiCooldownTimer = Mathf.Max(0.65f, firstAttackDelay);
            UpdateHpPips();
        }

        public void SetAnimationSprites(Sprite[] idle, Sprite[] telegraph, Sprite[] hurt)
        {
            idleFrames = idle;
            telegraphFrames = telegraph;
            hurtFrames = hurt;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr != null && idle != null && idle.Length > 0) _sr.sprite = idle[0];
        }

        private void CreateOverlays()
        {
            var ringGo = new GameObject("MagicBindRings");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(centerOffset.x, centerOffset.y, -0.02f);
            _bindRingSr = ringGo.AddComponent<SpriteRenderer>();
            _bindRingSr.sortingOrder = _sr.sortingOrder + 3;
            _bindRingSr.sprite = CreateBindRingSprite();
            _bindRingSr.color = new Color(0.95f, 0.72f, 1.0f, 0f);

            var flashGo = new GameObject("WireImpactSpark");
            flashGo.transform.SetParent(transform, false);
            flashGo.transform.localPosition = new Vector3(centerOffset.x, centerOffset.y, -0.03f);
            _impactFlashSr = flashGo.AddComponent<SpriteRenderer>();
            _impactFlashSr.sortingOrder = _sr.sortingOrder + 4;
            _impactFlashSr.sprite = CreateImpactSparkSprite();
            _impactFlashSr.color = new Color(1f, 0.96f, 0.85f, 0f);

            var lockGo = new GameObject("CombatTargetLock");
            lockGo.transform.SetParent(transform, false);
            lockGo.transform.localPosition = new Vector3(centerOffset.x, centerOffset.y, -0.025f);
            _lockBracketSr = lockGo.AddComponent<SpriteRenderer>();
            _lockBracketSr.sortingOrder = _sr.sortingOrder + 5;
            _lockBracketSr.sprite = CreateLockBracketSprite();
            _lockBracketSr.enabled = false;

            // Crisp Smooth Pixel-Art HP Bar above every monster (replaces chunky square pips!)
            var barTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            barTex.filterMode = FilterMode.Point;
            barTex.SetPixel(0, 0, Color.white);
            barTex.Apply();
            Sprite barSp = Sprite.Create(barTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

            float yOff = centerOffset.y + (IsHeavy ? 1.05f : 0.66f);
            _hpBarRoot = new GameObject("PixelHpBar");
            _hpBarRoot.transform.SetParent(transform, false);
            _hpBarRoot.transform.localPosition = new Vector3(centerOffset.x, yOff, -0.04f);

            _hpBarBg = CreateBarLayer(_hpBarRoot.transform, "BG", barSp, _sr.sortingOrder + 6);
            _hpBarDrain = CreateBarLayer(_hpBarRoot.transform, "Drain", barSp, _sr.sortingOrder + 7);
            _hpBarFill = CreateBarLayer(_hpBarRoot.transform, "Fill", barSp, _sr.sortingOrder + 8);

            // Light Drone aim-telegraph sightline (URP Particles/Unlit transparent material!)
            var lineGo = new GameObject("AimSightTelegraph");
            lineGo.transform.SetParent(transform, false);
            _aimSightLine = lineGo.AddComponent<LineRenderer>();
            _aimSightLine.useWorldSpace = true;
            _aimSightLine.positionCount = 2;
            _aimSightLine.startWidth = 0.045f;
            _aimSightLine.endWidth = 0.025f;
            _aimSightLine.sortingOrder = _sr.sortingOrder + 7;
            _aimSightLine.material = CreateUrpTelegraphMaterial();
            _aimSightLine.enabled = false;

            // Heavy Core radial 192px pixel-art Gothic Nightmare Rune Ring telegraph!
            var dangerGo = new GameObject("HeavyPulseDangerRing");
            dangerGo.transform.SetParent(transform, false);
            dangerGo.transform.localPosition = new Vector3(centerOffset.x, centerOffset.y, -0.02f);
            _heavyDangerRingSr = dangerGo.AddComponent<SpriteRenderer>();
            _heavyDangerRingSr.sprite = CreateDangerRingSprite();
            _heavyDangerRingSr.sortingOrder = _sr.sortingOrder + 2;
            _heavyDangerRingSr.enabled = false;
        }

        private static SpriteRenderer CreateBarLayer(Transform parent, string name, Sprite sp, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            return sr;
        }

        private void UpdateHpPips()
        {
            if (_hpBarRoot == null) return;
            bool visible = _isAlive && !_isThrownPuppet && !suppressOverheadHpBar;
            _hpBarRoot.SetActive(visible);
            if (!visible) return;

            float hp01 = Mathf.Clamp01(_currentHp / (float)Mathf.Max(1, maxHp));
            if (_hpDrain01 < hp01) _hpDrain01 = hp01;

            float barW = IsHeavy ? 1.24f : 0.78f;
            float barH = IsHeavy ? 0.105f : 0.082f;

            _hpBarBg.transform.localPosition = Vector3.zero;
            _hpBarBg.transform.localScale = new Vector3(barW + 0.065f, barH + 0.055f, 1f);
            _hpBarBg.color = new Color(0.06f, 0.04f, 0.12f, 0.95f);

            float drainW = Mathf.Max(0.001f, barW * _hpDrain01);
            _hpBarDrain.enabled = _hpDrain01 > hp01 + 0.01f;
            _hpBarDrain.transform.localPosition = new Vector3(-barW * 0.5f + drainW * 0.5f, 0f, -0.004f);
            _hpBarDrain.transform.localScale = new Vector3(drainW, barH, 1f);
            _hpBarDrain.color = new Color(1.0f, 0.94f, 0.68f, 0.96f);

            float fillW = Mathf.Max(0.001f, barW * hp01);
            _hpBarFill.enabled = hp01 > 0.001f;
            _hpBarFill.transform.localPosition = new Vector3(-barW * 0.5f + fillW * 0.5f, 0f, -0.008f);
            _hpBarFill.transform.localScale = new Vector3(fillW, barH, 1f);
            _hpBarFill.color = IsHeavy
                ? Color.Lerp(new Color(1.0f, 0.24f, 0.24f, 1f), new Color(1.0f, 0.72f, 0.22f, 1f), hp01)
                : Color.Lerp(new Color(1.0f, 0.24f, 0.42f, 1f), new Color(0.92f, 0.34f, 0.98f, 1f), hp01);
        }

        public void SetRangeHighlight(bool highlighted)
        {
            _isHighlighted = highlighted && _isAlive;
            UpdateHpPips();
        }

        /// <summary>
        /// Deals hit reaction & damage. Returns true if this hit SHATTERED (defeated) the target!
        /// </summary>
        public bool OnWireSlashHit(Vector2 slashDir, bool isFinisher = false, int damage = 1)
        {
            if (!_isAlive) return false;

            int actualDmg = isFinisher ? Mathf.Max(2, damage) : damage;
            if (CustomDamageModifier != null) actualDmg = CustomDamageModifier(actualDmg, isFinisher);
            if (actualDmg <= 0) return false;
            _currentHp = Mathf.Max(0, _currentHp - actualDmg);
            UpdateHpPips();

            if (_currentHp <= 0)
            {
                CancelTelegraph();
                TriggerShatter(slashDir);
                return true;
            }

            // Aggressive reward: any hit interrupts Light Drone telegraph; Finisher interrupts Heavy Core charge!
            if (_isTelegraphing && (!IsHeavy || isFinisher))
            {
                CancelTelegraph();
                _aiCooldownTimer = Mathf.Max(_aiCooldownTimer, 1.35f);
            }

            _shakeTimer = isFinisher ? 0.30f : 0.20f;
            _shakeIntensity = isFinisher ? 0.12f : 0.08f;
            _hurtAnimTimer = hurtAnimDuration;
            _returnTimer = returnHomeDelay;

            float kb = isFinisher ? finisherKnockbackForce : lightKnockbackForce;
            if (IsHeavy) kb *= heavyKnockbackScale;

            Vector2 dir = slashDir.sqrMagnitude > 0.01f ? slashDir.normalized : Vector2.right;
            if (isAerial)
            {
                _velocity = new Vector3(dir.x * kb * 4.5f, (isFinisher ? 1.8f : 0.9f) * (IsHeavy ? 0.25f : 1f), 0f);
            }
            else
            {
                _velocity = new Vector3(Mathf.Sign(dir.x) * kb * 3.5f, 0f, 0f);
            }

            StopCoroutine(nameof(FlashHitRoutine));
            StartCoroutine(nameof(FlashHitRoutine));
            return false;
        }

        public void LaunchAsThrownPuppet(
            Vector2 direction,
            float speed,
            int crashDamage,
            float splashRadius,
            System.Action<WireDummyTarget, WireDummyTarget, int, Vector3> onCrash)
        {
            if (!_isAlive || IsHeavy) return;
            CancelTelegraph();
            _isBound = false;
            _bindTension = 0f;
            _isThrownPuppet = true;
            _thrownVelocity = (direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right) * speed;
            _thrownTimer = 0.62f;
            _thrownSparkTimer = 0f;
            _thrownSpinDeg = 0f;
            _thrownCrashDamage = Mathf.Max(1, crashDamage);
            _thrownSplashRadius = Mathf.Max(0.5f, splashRadius);
            _onPuppetCrash = onCrash;
            _hurtAnimTimer = 0.62f;
            _velocity = Vector3.zero;
            EnsureThrownSilkTrails();
            _thrownTrailCount = 1;
            _thrownTrailHist[0] = AttachCenterWorld;
            _thrownTrailSampleTimer = 0f;
            UpdateHpPips();
        }

        private void EnsureThrownSilkTrails()
        {
            if (_thrownSilkTrailA != null) return;
            var mat = CreateThrownSilkRibbonMaterial();
            _thrownSilkTrailA = CreateThrownSilkLr("ThrownPuppetSilk_Primary", mat, _sr != null ? _sr.sortingOrder + 8 : 18);
            _thrownSilkTrailB = CreateThrownSilkLr("ThrownPuppetSilk_Echo", mat, _sr != null ? _sr.sortingOrder + 7 : 17);
        }

        private LineRenderer CreateThrownSilkLr(string objName, Material mat, int sortOrder)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sharedMaterial = mat;
            lr.textureMode = LineTextureMode.Tile;
            lr.alignment = LineAlignment.TransformZ;
            lr.sortingOrder = sortOrder;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.enabled = false;
            return lr;
        }

        private void HideThrownSilkTrails()
        {
            _thrownTrailCount = 0;
            if (_thrownSilkTrailA != null) _thrownSilkTrailA.enabled = false;
            if (_thrownSilkTrailB != null) _thrownSilkTrailB.enabled = false;
        }

        private void UpdateThrownSilkTrailVisual(float dt)
        {
            if (_thrownSilkTrailA == null || _thrownSilkTrailB == null) return;

            Vector3 head = AttachCenterWorld;
            _thrownTrailSampleTimer -= dt;
            if (_thrownTrailSampleTimer <= 0f)
            {
                _thrownTrailSampleTimer = 0.012f;
                int next = Mathf.Min(_thrownTrailCount + 1, _thrownTrailHist.Length);
                for (int i = next - 1; i > 0; i--) _thrownTrailHist[i] = _thrownTrailHist[i - 1];
                _thrownTrailHist[0] = head;
                _thrownTrailCount = next;
            }
            else if (_thrownTrailCount > 0)
            {
                _thrownTrailHist[0] = head;
            }

            if (_thrownTrailCount < 2)
            {
                _thrownSilkTrailA.enabled = false;
                _thrownSilkTrailB.enabled = false;
                return;
            }

            Vector2 dir = _thrownVelocity.sqrMagnitude > 0.01f ? _thrownVelocity.normalized : Vector2.right;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
            float t = Time.time;

            _thrownSilkTrailA.enabled = true;
            _thrownSilkTrailB.enabled = true;
            _thrownSilkTrailA.positionCount = _thrownTrailCount;
            _thrownSilkTrailB.positionCount = _thrownTrailCount;

            for (int i = 0; i < _thrownTrailCount; i++)
            {
                float frac = i / (float)(_thrownTrailCount - 1);
                float spiralA = Mathf.Sin(t * 36f - i * 0.85f) * 0.24f * Mathf.Clamp01(frac * 1.8f);
                float spiralB = Mathf.Cos(t * 36f - i * 0.85f) * 0.24f * Mathf.Clamp01(frac * 1.8f);
                Vector3 p = _thrownTrailHist[i];
                _thrownSilkTrailA.SetPosition(i, new Vector3(p.x + perp.x * spiralA, p.y + perp.y * spiralA, p.z - 0.05f));
                _thrownSilkTrailB.SetPosition(i, new Vector3(p.x + perp.x * spiralB, p.y + perp.y * spiralB, p.z - 0.04f));
            }

            _thrownSilkTrailA.startWidth = 0.14f;
            _thrownSilkTrailA.endWidth = 0.014f;
            _thrownSilkTrailA.startColor = new Color(1.0f, 0.62f, 0.96f, 0.98f);
            _thrownSilkTrailA.endColor = new Color(1.0f, 0.42f, 0.88f, 0.08f);

            _thrownSilkTrailB.startWidth = 0.10f;
            _thrownSilkTrailB.endWidth = 0.010f;
            _thrownSilkTrailB.startColor = new Color(1.0f, 0.90f, 0.44f, 0.96f);
            _thrownSilkTrailB.endColor = new Color(0.45f, 0.95f, 1.0f, 0.06f);
        }

        private static Material CreateThrownSilkRibbonMaterial()
        {
            var tex = new Texture2D(16, 12, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    Color c;
                    if (y == 0 || y == 11) c = new Color(0f, 0f, 0f, 0f);
                    else if (y == 1 || y == 10) c = new Color(0.10f, 0.05f, 0.22f, 0.92f);
                    else if (y >= 4 && y <= 7) c = Color.white;
                    else c = new Color(0.92f, 0.86f, 1.0f, 0.94f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_OFF");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        private void UpdateThrownPuppetTick()
        {
            float dt = Time.deltaTime;
            _thrownTimer -= dt;
            _thrownSparkTimer -= dt;
            _thrownSpinDeg += (_thrownVelocity.x >= 0f ? -760f : 760f) * dt;

            transform.position += new Vector3(_thrownVelocity.x * dt, _thrownVelocity.y * dt, 0f);
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            transform.rotation = Quaternion.Euler(0f, camYaw, _thrownSpinDeg);
            _sr.color = new Color(1.0f, 0.72f, 1.0f, 1.0f);
            UpdateThrownSilkTrailVisual(dt);

            // Trail sparks while flying like a cursed meteor!
            if (_thrownSparkTimer <= 0f && MagicalGirl2DVfx.Instance != null)
            {
                _thrownSparkTimer = 0.055f;
                MagicalGirl2DVfx.Instance.SpawnHitSparks(AttachCenterWorld, -_thrownVelocity.normalized, false, false);
            }

            // Sweep & destroy any enemy projectiles in our flight path!
            EnemyAttackProjectile.DeflectNear(AttachCenterWorld, 1.25f);

            // Check collision against ALL other alive enemies (Heavy Masks & Light Wisps!)
            var allTargets = FindObjectsByType<WireDummyTarget>();
            WireDummyTarget hitVictim = null;
            foreach (var other in allTargets)
            {
                if (other == null || other == this || !other.IsAlive || other.IsThrownPuppet) continue;
                float hitRadius = other.IsHeavy ? 1.38f : 1.02f;
                float dist = Vector2.Distance((Vector2)AttachCenterWorld, (Vector2)other.AttachCenterWorld);
                if (dist <= hitRadius)
                {
                    hitVictim = other;
                    break;
                }
            }

            if (hitVictim != null)
            {
                Vector3 crashPos = Vector3.Lerp(AttachCenterWorld, hitVictim.AttachCenterWorld, 0.6f);
                Vector2 dir = _thrownVelocity.normalized;
                int kills = 1; // This thrown Wisp shatters in the crash!

                // Primary high-impact hit (3 dmg + Finisher stagger -> breaks Heavy charge!)
                if (hitVictim.OnWireSlashHit(dir, isFinisher: true, damage: _thrownCrashDamage))
                {
                    kills++;
                }

                // Splash AOE shockwave damaging any additional nearby enemies!
                foreach (var other in allTargets)
                {
                    if (other == null || other == this || other == hitVictim || !other.IsAlive || other.IsThrownPuppet) continue;
                    float d = Vector2.Distance((Vector2)crashPos, (Vector2)other.AttachCenterWorld);
                    if (d <= _thrownSplashRadius)
                    {
                        Vector2 away = ((Vector2)(other.AttachCenterWorld - crashPos)).normalized;
                        if (other.OnWireSlashHit(away, isFinisher: true, damage: 2))
                        {
                            kills++;
                        }
                    }
                }

                _isThrownPuppet = false;
                HideThrownSilkTrails();
                var cb = _onPuppetCrash;
                _onPuppetCrash = null;
                TriggerShatter(dir);
                cb?.Invoke(this, hitVictim, kills, crashPos);
                return;
            }

            // End of throw flight without colliding -> crisp magical burst!
            if (_thrownTimer <= 0f)
            {
                _isThrownPuppet = false;
                HideThrownSilkTrails();
                _onPuppetCrash = null;
                if (MagicalGirl2DVfx.Instance != null)
                {
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(AttachCenterWorld, new Color(0.88f, 0.56f, 1f, 0.95f), 1.65f, 0.22f);
                }
                OnWireSlashHit(_thrownVelocity.normalized, isFinisher: false, damage: 1);
            }
        }

        private void TriggerShatter(Vector2 hitDir)
        {
            _isAlive = false;
            _isThrownPuppet = false;
            HideThrownSilkTrails();
            _onPuppetCrash = null;
            _isBound = false;
            _isHighlighted = false;
            _bindTension = 0f;
            _respawnTimer = respawnDelay;
            _sr.enabled = false;
            if (_bindRingSr != null) _bindRingSr.color = new Color(1, 1, 1, 0);
            if (_lockBracketSr != null) _lockBracketSr.enabled = false;
            UpdateHpPips();

            StartCoroutine(ShatterBurstRoutine(AttachCenterWorld, hitDir));
            OnDefeated?.Invoke(this);
        }

        private IEnumerator ShatterBurstRoutine(Vector3 origin, Vector2 hitDir)
        {
            // Spawn 8 crisp pixel shards bursting outward in slow-mo-friendly unscaled time!
            Sprite shardSp = CreatePipSprite();
            int count = IsHeavy ? 10 : 7;
            var shards = new Transform[count];
            var srs = new SpriteRenderer[count];
            var vels = new Vector3[count];
            Color c1 = IsHeavy ? new Color(1f, 0.80f, 0.30f, 1f) : new Color(0.95f, 0.34f, 0.64f, 1f);
            Color c2 = IsHeavy ? new Color(0.95f, 0.26f, 0.36f, 1f) : new Color(0.56f, 0.36f, 0.92f, 1f);

            for (int i = 0; i < count; i++)
            {
                var g = new GameObject("CrystalShard");
                g.transform.position = origin + new Vector3(0f, 0f, -0.05f);
                g.transform.localScale = Vector3.one * Random.Range(1.1f, IsHeavy ? 2.2f : 1.7f);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = shardSp;
                sr.color = (i % 2 == 0) ? c1 : c2;
                sr.sortingOrder = _sr.sortingOrder + 8;
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                float spd = Random.Range(3.2f, IsHeavy ? 6.8f : 5.4f);
                vels[i] = new Vector3(Mathf.Cos(ang) * spd + hitDir.x * 1.8f, Mathf.Sin(ang) * spd + 1.2f, 0f);
                shards[i] = g.transform;
                srs[i] = sr;
            }

            float t = 0f;
            const float dur = 0.45f;
            while (t < dur)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                float u = Mathf.Clamp01(t / dur);
                for (int i = 0; i < count; i++)
                {
                    if (shards[i] == null) continue;
                    vels[i].y -= 9.5f * dt;
                    shards[i].position += vels[i] * dt;
                    shards[i].Rotate(0f, 0f, 320f * dt);
                    Color c = srs[i].color;
                    c.a = 1f - u * u;
                    srs[i].color = c;
                }
                yield return null;
            }
            for (int i = 0; i < count; i++) if (shards[i] != null) Destroy(shards[i].gameObject);
        }

        public void OnWireBindStart()
        {
            if (!_isAlive) return;
            if (!IsHeavy) CancelTelegraph();
            _isBound = true;
            _bindTension = 0.45f;
            _shakeTimer = 0.16f;
            _shakeIntensity = 0.055f;
            _returnTimer = returnHomeDelay;
            UpdateHpPips();
        }

        public void PullLightEnemyToward(Vector3 desiredWorldCenter, float pullSpeed)
        {
            if (!_isAlive || IsHeavy) return;
            _isBound = true;
            _bindTension = 1.0f;
            _returnTimer = returnHomeDelay;

            Vector3 desiredRoot = desiredWorldCenter - (Vector3)centerOffset;
            if (!isAerial) desiredRoot.y = _homePos.y;
            desiredRoot.z = _homePos.z;

            transform.position = Vector3.MoveTowards(transform.position, desiredRoot, pullSpeed * Time.deltaTime);
            _velocity = Vector3.zero;
        }

        public void OnWireBindRelease()
        {
            _isBound = false;
            _bindTension = 0f;
            _shakeTimer = 0.14f;
            _shakeIntensity = 0.045f;
            _returnTimer = returnHomeDelay;
            UpdateHpPips();
        }

        private void Update()
        {
            if (!_isAlive)
            {
                if (!allowRespawn) return;
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    _isAlive = true;
                    _currentHp = Mathf.Max(1, maxHp);
                    _hpDrain01 = 1f;
                    _velocity = Vector3.zero;
                    transform.position = _homePos;
                    _sr.enabled = true;
                    _sr.color = _baseColor;
                    _aiCooldownTimer = Mathf.Max(1.0f, attackCooldown * 0.65f);
                    UpdateHpPips();
                    StartCoroutine(FlashHitRoutine()); // Crisp warp-in flash!
                }
                return;
            }

            // Smooth white-gold damage-drain trail on the monster's pixel HP bar!
            float targetHp01 = Mathf.Clamp01(_currentHp / (float)Mathf.Max(1, maxHp));
            if (_hpDrain01 > targetHp01)
            {
                _hpDrain01 = Mathf.MoveTowards(_hpDrain01, targetHp01, Time.unscaledDeltaTime * 0.75f);
                UpdateHpPips();
            }

            if (_isThrownPuppet)
            {
                UpdateThrownPuppetTick();
                UpdateSpriteAnimation();
                return;
            }

            UpdateCombatAI();
            UpdateSpriteAnimation();

            if (_velocity.sqrMagnitude > 0.0004f)
            {
                transform.position += _velocity * Time.deltaTime;
                _velocity = Vector3.Lerp(_velocity, Vector3.zero, Time.deltaTime * 7.5f);
            }

            if (!_isBound && !ExternalMotion)
            {
                if (_returnTimer > 0f)
                {
                    _returnTimer -= Time.deltaTime;
                }
                else
                {
                    Vector3 targetHome = _homePos;
                    if (isAerial)
                    {
                        targetHome.x += Mathf.Sin(Time.time * patrolSpeed + _floatSeed) * patrolAmplitude.x;
                        targetHome.y += Mathf.Sin(Time.time * aerialHoverFreq + _floatSeed) * aerialHoverAmp
                                      + Mathf.Cos(Time.time * patrolSpeed + _floatSeed) * patrolAmplitude.y;
                    }
                    transform.position = Vector3.Lerp(transform.position, targetHome, Time.deltaTime * returnHomeSpeed);
                }
            }

            Vector3 jitter = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                jitter = new Vector3(
                    Random.Range(-_shakeIntensity, _shakeIntensity),
                    Random.Range(-_shakeIntensity * 0.5f, _shakeIntensity * 0.5f),
                    0f
                );
            }
            else if (_isBound && _bindTension > 0.35f)
            {
                float j = 0.032f * _bindTension;
                jitter = new Vector3(Mathf.Sin(Time.time * 66f) * j, Mathf.Cos(Time.time * 58f) * j * 0.5f, 0f);
            }

            if (_bindRingSr != null)
            {
                _bindRingSr.transform.localPosition = new Vector3(centerOffset.x, centerOffset.y, -0.02f) + jitter;
                float targetAlpha = _isBound ? Mathf.Lerp(0.45f, 1.0f, _bindTension) : 0f;
                Color c = _bindRingSr.color;
                c.a = Mathf.MoveTowards(c.a, targetAlpha, Time.deltaTime * 8f);
                _bindRingSr.color = c;
                float sc = _isBound ? Mathf.Lerp(1.22f, 0.92f, _bindTension) : 1.0f;
                if (IsHeavy) sc *= 1.32f;
                _bindRingSr.transform.localScale = new Vector3(sc, sc, 1f);
            }

            if (_lockBracketSr != null)
            {
                _lockBracketSr.enabled = _isHighlighted || _isBound;
                if (_lockBracketSr.enabled)
                {
                    float pulse = 1f + 0.10f * Mathf.Sin(Time.unscaledTime * 11f);
                    float sz = (IsHeavy ? 1.42f : 1.05f) * pulse;
                    _lockBracketSr.transform.localScale = Vector3.one * sz;
                    _lockBracketSr.transform.localRotation = Quaternion.Euler(0f, 0f, (IsHeavy ? -35f : 45f) * Time.unscaledTime);
                    _lockBracketSr.color = IsHeavy
                        ? new Color(1.0f, 0.72f, 0.30f, 0.94f)
                        : new Color(0.76f, 0.96f, 1.0f, 0.94f);
                }
            }

            float tilt = Mathf.Clamp(-_velocity.x * 5f, -20f, 20f);
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            transform.rotation = Quaternion.Euler(0f, camYaw, tilt);

            if (_shakeTimer <= 0f)
            {
                Color targetTint;
                if (_isTelegraphing)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * 28f);
                    targetTint = IsHeavy
                        ? Color.Lerp(new Color(1.0f, 0.45f, 0.35f, 1f), Color.white, flash)
                        : Color.Lerp(new Color(1.0f, 0.42f, 0.85f, 1f), Color.white, flash);
                }
                else
                {
                    targetTint = _isBound
                        ? (IsHeavy ? new Color(1.0f, 0.88f, 0.72f, 1f) : new Color(1.0f, 0.88f, 1.0f, 1f))
                        : (_isHighlighted ? new Color(1.0f, 0.98f, 1.0f, 1f) : _baseColor);
                }
                _sr.color = Color.Lerp(_sr.color, targetTint, Time.deltaTime * 14f);
            }
        }

        // ======================================================================
        // ACTIVE COMBAT AI: LIGHT DRONE AIMED ORB / HEAVY CORE RADIAL PULSE
        // ======================================================================

        private void UpdateSpriteAnimation()
        {
            if (!_isAlive || _sr == null) return;
            if (_hurtAnimTimer > 0f) _hurtAnimTimer -= Time.unscaledDeltaTime;

            if (_hurtAnimTimer > 0f && hurtFrames != null && hurtFrames.Length > 0)
            {
                float u = 1f - Mathf.Clamp01(_hurtAnimTimer / Mathf.Max(0.05f, hurtAnimDuration));
                int idx = Mathf.Clamp(Mathf.FloorToInt(u * hurtFrames.Length), 0, hurtFrames.Length - 1);
                _sr.sprite = hurtFrames[idx];
            }
            else if (_isTelegraphing && telegraphFrames != null && telegraphFrames.Length > 0)
            {
                float dur = IsHeavy ? heavyTelegraphDuration : lightTelegraphDuration;
                float u = Mathf.Clamp01(_telegraphTimer / Mathf.Max(0.05f, dur));
                int idx = Mathf.Clamp(Mathf.FloorToInt(u * telegraphFrames.Length), 0, telegraphFrames.Length - 1);
                _sr.sprite = telegraphFrames[idx];
            }
            else if (idleFrames != null && idleFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt((Time.time * idleFps + _floatSeed) % idleFrames.Length);
                if (idx < 0) idx = 0;
                _sr.sprite = idleFrames[idx];
            }

            // Light Wisp faces toward the player smoothly!
            if (!IsHeavy && _playerRef != null)
            {
                float dx = _playerRef.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.25f) _sr.flipX = dx > 0f;
            }
        }

        private void CancelTelegraph()
        {
            _isTelegraphing = false;
            _telegraphTimer = 0f;
            if (_aimSightLine != null) _aimSightLine.enabled = false;
            if (_heavyDangerRingSr != null) _heavyDangerRingSr.enabled = false;
        }

        private void UpdateCombatAI()
        {
            if (!enableCombatAI || !_isAlive)
            {
                if (_isTelegraphing) CancelTelegraph();
                return;
            }

            if (_playerRef == null) _playerRef = FindAnyObjectByType<MagicalGirl2DController>();
            if (_playerRef == null || !_playerRef.IsAlive || !_playerRef.IsTransformed)
            {
                if (_isTelegraphing) CancelTelegraph();
                return;
            }

            if (_isBound && !IsHeavy)
            {
                if (_isTelegraphing) CancelTelegraph();
                return;
            }

            Vector3 myCenter = AttachCenterWorld;
            Vector3 playerCenter = _playerRef.transform.position + new Vector3(0f, 0.56f, 0f);
            float distToPlayer = Vector2.Distance((Vector2)myCenter, (Vector2)playerCenter);

            if (!_isTelegraphing)
            {
                float effectiveRange = IsHeavy ? heavyAttackRange : aggroRange;
                if (distToPlayer > effectiveRange) return;

                _aiCooldownTimer -= Time.deltaTime;
                if (_aiCooldownTimer <= 0f)
                {
                    _isTelegraphing = true;
                    _telegraphTimer = 0f;
                    Vector2 dir = (Vector2)(playerCenter - myCenter);
                    _lockedAimDir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.left;
                    if (MagicalGirl2DAudio.Instance != null)
                        MagicalGirl2DAudio.Instance.PlayEnemyTelegraph(IsHeavy);
                }
                return;
            }

            // TELEGRAPH PHASE
            _telegraphTimer += Time.deltaTime;
            float dur = IsHeavy ? heavyTelegraphDuration : lightTelegraphDuration;
            float u = Mathf.Clamp01(_telegraphTimer / Mathf.Max(0.05f, dur));

            if (!IsHeavy)
            {
                // Light Drone tracks player smoothly for the first 70%, then locks aim cleanly before firing!
                if (u < 0.72f)
                {
                    Vector2 dir = (Vector2)(playerCenter - myCenter);
                    if (dir.sqrMagnitude > 0.01f) _lockedAimDir = dir.normalized;
                }

                if (_aimSightLine != null)
                {
                    _aimSightLine.enabled = true;
                    _aimSightLine.SetPosition(0, new Vector3(myCenter.x, myCenter.y, -0.04f));
                    Vector3 endPos = myCenter + (Vector3)(_lockedAimDir * Mathf.Min(distToPlayer + 1.8f, 10.5f));
                    _aimSightLine.SetPosition(1, new Vector3(endPos.x, endPos.y, -0.04f));
                    Color c = u > 0.72f
                        ? new Color(1f, 0.92f, 0.45f, 0.95f)
                        : new Color(1f, 0.28f, 0.58f, Mathf.Lerp(0.35f, 0.85f, u));
                    _aimSightLine.startColor = c;
                    _aimSightLine.endColor = new Color(c.r, c.g, c.b, c.a * 0.25f);
                    _aimSightLine.startWidth = Mathf.Lerp(0.03f, 0.075f, u);
                }

                if (_telegraphTimer >= dur)
                {
                    CancelTelegraph();
                    // Difficulty Patch: Light Wisp fires a crisp 3-Orb Nightmare Fan Burst (-13, 0, +13 deg)!
                    float baseAng = Mathf.Atan2(_lockedAimDir.y, _lockedAimDir.x) * Mathf.Rad2Deg;
                    float[] spreadDeg = { -13f, 0f, 13f };
                    for (int s = 0; s < spreadDeg.Length; s++)
                    {
                        float r = (baseAng + spreadDeg[s]) * Mathf.Deg2Rad;
                        Vector2 d = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
                        EnemyAttackProjectile.Spawn(myCenter, d, lightProjectileSpeed * (s == 1 ? 1.04f : 0.94f), maxRange: projectileMaxRange);
                    }
                    if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(false);
                    if (MagicalGirl2DVfx.Instance != null)
                    {
                        MagicalGirl2DVfx.Instance.SpawnShockwaveRing(myCenter, new Color(1f, 0.30f, 0.68f, 1f), 1.45f, 0.18f);
                        MagicalGirl2DVfx.Instance.SpawnFlashLight(myCenter, new Color(1f, 0.28f, 0.65f), 9f, 5.5f, 0.14f);
                    }
                    _aiCooldownTimer = attackCooldown + Random.Range(-0.35f, 0.40f);
                }
            }
            else
            {
                // Heavy Core ornate Gothic Occult Seal rotating & blooming up to heavyPulseRadius!
                if (_heavyDangerRingSr != null)
                {
                    _heavyDangerRingSr.enabled = true;
                    float spriteUnitDiam = _heavyDangerRingSr.sprite != null ? _heavyDangerRingSr.sprite.bounds.size.x : 1f;
                    float normFactor = spriteUnitDiam > 0.01f ? (1f / spriteUnitDiam) : 1f;
                    float visualScale = Mathf.Lerp(0.85f, heavyPulseRadius * 2.0f, u) * normFactor;
                    _heavyDangerRingSr.transform.localScale = Vector3.one * visualScale;
                    _heavyDangerRingSr.transform.localRotation = Quaternion.Euler(0f, 0f, -Time.time * Mathf.Lerp(32f, 130f, u));
                    float alpha = u > 0.78f ? (0.78f + 0.22f * Mathf.Sin(Time.time * 42f)) : Mathf.Lerp(0.55f, 0.98f, u);
                    // Crisp 192px pixel-art crimson-gold warning pulse!
                    _heavyDangerRingSr.color = u > 0.78f
                        ? new Color(1.0f, 0.86f, 0.28f, alpha)
                        : new Color(1.0f, 0.22f, 0.34f, alpha);
                }

                if (_telegraphTimer >= dur)
                {
                    CancelTelegraph();
                    if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayEnemyFire(true);
                    if (MagicalGirl2DVfx.Instance != null)
                    {
                        MagicalGirl2DVfx.Instance.SpawnShockwaveRing(myCenter, new Color(1f, 0.22f, 0.34f, 1f), heavyPulseRadius * 1.48f, 0.30f);
                        MagicalGirl2DVfx.Instance.SpawnShockwaveRing(myCenter, new Color(1f, 0.80f, 0.28f, 0.98f), heavyPulseRadius * 1.12f, 0.24f);
                        MagicalGirl2DVfx.Instance.SpawnMagicCircle(myCenter, new Color(1f, 0.26f, 0.36f, 0.95f), heavyPulseRadius * 1.15f, 0.34f, -190f);
                        MagicalGirl2DVfx.Instance.SpawnHitSparks(myCenter, Vector2.up, true, true);
                    }

                    // Difficulty Patch: Heavy Mask also fires a 6-orb radial nightmare ring on detonation!
                    float startAng = Random.Range(0f, 30f);
                    for (int k = 0; k < 6; k++)
                    {
                        float r = (startAng + k * 60f) * Mathf.Deg2Rad;
                        Vector2 orbDir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
                        EnemyAttackProjectile.Spawn(myCenter + (Vector3)(orbDir * 0.45f), orbDir, 8.6f, maxRange: 7.5f);
                    }

                    // Check Heavy Pulse Hit vs PERFECT DODGE!
                    if (distToPlayer <= heavyPulseRadius)
                    {
                        if (_playerRef.IsEvading)
                        {
                            _playerRef.TriggerPerfectDodge(myCenter);
                        }
                        else
                        {
                            float kbDir = playerCenter.x >= myCenter.x ? 1f : -1f;
                            _playerRef.TakeDamage(1, kbDir, myCenter);
                        }
                    }

                    _aiCooldownTimer = attackCooldown + Random.Range(-0.30f, 0.45f);
                }
            }
        }

        private static Material CreateUrpTelegraphMaterial()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            mat.renderQueue = 3000;
            return mat;
        }

        private static Sprite CreateDangerRingSprite()
        {
            // Ornate 96x96 pixel-art Occult Nightmare Rune Circle (PPU = 96 -> exact 1.0 unit world diameter!)
            int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var clear = new Color(0, 0, 0, 0);
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    bool outer = r >= 0.88f && r <= 0.97f;
                    bool inner = r >= 0.74f && r <= 0.79f;
                    bool ticks = r > 0.79f && r < 0.88f && Mathf.Abs(Mathf.Sin(ang * 12f)) > 0.88f;
                    bool diamond = r <= 0.76f && Mathf.Abs(Mathf.Abs(dx) + Mathf.Abs(dy) - 0.72f) < 0.032f;
                    bool fill = r < 0.88f;

                    if (outer || inner || ticks || diamond)
                        tex.SetPixel(x, y, Color.white);
                    else if (fill)
                        tex.SetPixel(x, y, new Color(1f, 0.52f, 0.52f, 0.10f));
                    else
                        tex.SetPixel(x, y, clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 96f);
        }

        private IEnumerator FlashHitRoutine()
        {
            _sr.color = IsHeavy ? new Color(1f, 0.84f, 0.55f, 1f) : new Color(1f, 0.76f, 1f, 1f);
            if (_impactFlashSr != null)
            {
                float t = 0f;
                const float dur = 0.22f;
                while (t < dur)
                {
                    t += Time.unscaledDeltaTime;
                    float u = t / dur;
                    float env = Mathf.Sin(u * Mathf.PI);
                    _impactFlashSr.color = new Color(1f, 0.94f, 1f, env);
                    _impactFlashSr.transform.localScale = Vector3.one * Mathf.Lerp(0.65f, 1.75f, u);
                    _impactFlashSr.transform.localRotation = Quaternion.Euler(0f, 0f, u * 65f);
                    yield return null;
                }
                _impactFlashSr.color = new Color(1f, 0.94f, 1f, 0f);
            }
            if (_isAlive) _sr.color = _baseColor;
        }

        private static Sprite CreatePipSprite()
        {
            int s = 8;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, (x == 0 || x == s - 1 || y == 0 || y == s - 1) ? new Color(0.08f, 0.08f, 0.14f, 0.95f) : Color.white);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite CreateBindRingSprite()
        {
            int w = 72, h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, clear);

            for (int i = 0; i < 360; i++)
            {
                float rad = i * Mathf.Deg2Rad;
                PlotEllipse(tex, w, h, rad, 28f, 9f, 18f * Mathf.Deg2Rad, new Color(0.95f, 0.78f, 1f, 1f));
                PlotEllipse(tex, w, h, rad, 28f, 9f, -18f * Mathf.Deg2Rad, new Color(0.74f, 0.94f, 1f, 1f));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 96f);
        }

        private static void PlotEllipse(Texture2D tex, int w, int h, float rad, float rx, float ry, float tilt, Color col)
        {
            float ex = Mathf.Cos(rad) * rx;
            float ey = Mathf.Sin(rad) * ry;
            float cx = ex * Mathf.Cos(tilt) - ey * Mathf.Sin(tilt) + w * 0.5f;
            float cy = ex * Mathf.Sin(tilt) + ey * Mathf.Cos(tilt) + h * 0.5f;
            int ix = Mathf.RoundToInt(cx);
            int iy = Mathf.RoundToInt(cy);
            if (ix >= 1 && ix < w - 1 && iy >= 1 && iy < h - 1)
            {
                tex.SetPixel(ix, iy, Color.white);
                tex.SetPixel(ix, iy + 1, col);
            }
        }

        private static Sprite CreateImpactSparkSprite()
        {
            int s = 48;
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
                    float star = Mathf.Pow(Mathf.Abs(dx) + 0.001f, 0.45f) + Mathf.Pow(Mathf.Abs(dy) + 0.001f, 0.45f);
                    float diag = Mathf.Abs(dx - dy) < 0.14f && r < 0.92f ? 0.95f : 0f;
                    float a = Mathf.Clamp01((star < 0.82f ? 1f : 0f) + diag);
                    Color c = Color.Lerp(new Color(0.86f, 0.66f, 1f, a), new Color(1f, 0.98f, 0.92f, a), Mathf.Clamp01(1f - r));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite CreateLockBracketSprite()
        {
            int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) tex.SetPixel(x, y, clear);

            void Pixel(int x, int y) { if (x >= 0 && x < s && y >= 0 && y < s) tex.SetPixel(x, y, Color.white); }
            for (int i = 0; i < 10; i++)
            {
                Pixel(4 + i, 4); Pixel(4 + i, 5); Pixel(4, 4 + i); Pixel(5, 4 + i);
                Pixel(s - 5 - i, 4); Pixel(s - 5 - i, 5); Pixel(s - 5, 4 + i); Pixel(s - 6, 4 + i);
                Pixel(4 + i, s - 5); Pixel(4 + i, s - 6); Pixel(4, s - 5 - i); Pixel(5, s - 5 - i);
                Pixel(s - 5 - i, s - 5); Pixel(s - 5 - i, s - 6); Pixel(s - 5, s - 5 - i); Pixel(s - 6, s - 5 - i);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 56f);
        }
    }
}
