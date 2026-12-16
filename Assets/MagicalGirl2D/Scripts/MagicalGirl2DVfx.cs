using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Part A + B Unified HD-2D 192px Animated Pixel VFX Engine!
    /// Plays true multi-frame morphing 192px pixel-art sprite sheets (1px dark-ink outlines, Point filter,
    /// 1:1 pixel density with the Magical Girl & Nightmare Phantoms) combined with dynamic 3D skill flash lights
    /// and real-time PuppeteerActionTrails Space-Cut slash lines!
    /// </summary>
    public partial class MagicalGirl2DVfx : MonoBehaviour
    {
        public static MagicalGirl2DVfx Instance { get; private set; }

        [Header("VFX Intensity & Dynamic Lighting (Inspector Tunable)")]
        [Range(0.5f, 2f)] public float globalScale = 1.0f;
        public int vfxBaseSortingOrder = 22;
        public bool enableDynamicSkillLights = true;
        [Range(0.5f, 2.5f)] public float skillLightIntensityScale = 1.0f;

        private sealed class AnimVfx
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Sprite[] Frames;
            public float Fps;
            public float Age;
            public float Scale;
            public float RotZ;
            public Color Tint;
            public Transform FollowTarget;
            public Vector3 FollowOffset;
        }

        private sealed class FxParticle
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public float Age;
            public float Lifetime;
            public Vector3 Velocity;
            public float Drag;
            public float Gravity;
            public float StartScale;
            public float EndScale;
            public float StartRotZ;
            public float AngularVelZ;
            public Color StartColor;
            public Color EndColor;
            public bool ScaleEaseOut;
        }

        private sealed class FlashLight
        {
            public GameObject Go;
            public Light LightComp;
            public float Age;
            public float Lifetime;
            public float StartIntensity;
        }

        private readonly List<AnimVfx> _activeAnims = new List<AnimVfx>(32);
        private readonly Stack<AnimVfx> _animPool = new Stack<AnimVfx>(32);

        private readonly List<FxParticle> _active = new List<FxParticle>(64);
        private readonly Stack<FxParticle> _pool = new Stack<FxParticle>(64);

        private readonly List<FlashLight> _activeLights = new List<FlashLight>(12);
        private readonly Stack<FlashLight> _lightPool = new Stack<FlashLight>(12);

        private Material _pixelAlphaMat;
        private Material _additiveSparkMat;

        // Multi-frame 192px animated pixel VFX strips (rendered in Blender 5.3!)
        private Sprite[] _slashFrames;
        private Sprite[] _burstFrames;
        private Sprite[] _magicSealFrames;
        private Sprite[] _nightmareSealFrames;

        // Lightweight utility sprites
        private Sprite _ringSprite;
        private Sprite _sparkSprite;
        private Sprite _dustSprite;
        private Sprite _arrowSprite;

        private GameObject _ricochetArrowGo;
        private SpriteRenderer _ricochetArrowSr;

        public Material AdditiveBloomMaterial => _additiveSparkMat;
        public Sprite NightmareOccultSprite => (_nightmareSealFrames != null && _nightmareSealFrames.Length > 2) ? _nightmareSealFrames[2] : null;

        public static MagicalGirl2DVfx EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<MagicalGirl2DVfx>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }
            var go = new GameObject("MagicalGirl2D_VfxManager");
            Instance = go.AddComponent<MagicalGirl2DVfx>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildMaterials();
            LoadAnimatedPixelSheets();
            BuildUtilitySprites();
            BuildMotifs();
            BuildRicochetAimArrow();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;

            // 1. Update True Multi-Frame Pixel-Art VFX Animations!
            for (int i = _activeAnims.Count - 1; i >= 0; i--)
            {
                var a = _activeAnims[i];
                a.Age += dt;
                int frameIdx = Mathf.FloorToInt(a.Age * a.Fps);
                if (a.Frames == null || frameIdx >= a.Frames.Length)
                {
                    a.Go.SetActive(false);
                    _animPool.Push(a);
                    _activeAnims.RemoveAt(i);
                    continue;
                }

                a.Sr.sprite = a.Frames[frameIdx];
                if (a.FollowTarget != null)
                {
                    a.Go.transform.position = a.FollowTarget.position + a.FollowOffset;
                }
                a.Go.transform.rotation = Quaternion.Euler(0f, camYaw, a.RotZ);
                a.Go.transform.localScale = Vector3.one * (a.Scale * globalScale);
                a.Sr.color = a.Tint;
            }

            // 2. Update Crisp Spark / Dust / Ring Micro-Particles
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.Age += dt;
                float u = Mathf.Clamp01(p.Age / p.Lifetime);
                if (u >= 1f)
                {
                    p.Go.SetActive(false);
                    _pool.Push(p);
                    _active.RemoveAt(i);
                    continue;
                }

                if (p.Gravity != 0f) p.Velocity.y -= p.Gravity * dt;
                if (p.Drag > 0f) p.Velocity *= Mathf.Clamp01(1f - p.Drag * dt);
                p.Go.transform.position += p.Velocity * dt;

                float su = p.ScaleEaseOut ? (1f - (1f - u) * (1f - u)) : u;
                float sc = Mathf.Lerp(p.StartScale, p.EndScale, su) * globalScale;
                p.Go.transform.localScale = new Vector3(sc, sc, 1f);

                float rotZ = p.StartRotZ + p.AngularVelZ * p.Age;
                p.Go.transform.rotation = Quaternion.Euler(0f, camYaw, rotZ);

                Color c = Color.Lerp(p.StartColor, p.EndColor, u);
                c.a = Mathf.Lerp(p.StartColor.a, p.EndColor.a, u * u);
                p.Sr.color = c;
            }

            // 3. Update Dynamic 3D Skill Flash Point Lights
            for (int i = _activeLights.Count - 1; i >= 0; i--)
            {
                var fl = _activeLights[i];
                fl.Age += dt;
                float u = Mathf.Clamp01(fl.Age / fl.Lifetime);
                if (u >= 1f)
                {
                    fl.Go.SetActive(false);
                    _lightPool.Push(fl);
                    _activeLights.RemoveAt(i);
                }
                else
                {
                    fl.LightComp.intensity = fl.StartIntensity * (1f - u) * (1f - u);
                }
            }
        }

        // ======================================================================
        // PART A: MULTI-FRAME PIXEL VFX PLAYBACK
        // ======================================================================

        public void PlayAnimatedSheet(Sprite[] frames, Vector3 pos, float fps, float scale = 1.0f,
            float rotZ = 0f, bool flipX = false, Color? tint = null, int orderOffset = 4,
            Transform followTarget = null, Vector3 followOffset = default)
        {
            if (frames == null || frames.Length == 0) return;

            AnimVfx a;
            if (_animPool.Count > 0)
            {
                a = _animPool.Pop();
                a.Go.SetActive(true);
            }
            else
            {
                var go = new GameObject("PixelAnimVfx");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                a = new AnimVfx { Go = go, Sr = sr };
            }

            a.Frames = frames;
            a.Fps = Mathf.Max(4f, fps);
            a.Age = 0f;
            a.Scale = scale;
            a.RotZ = rotZ;
            a.Tint = tint ?? Color.white;
            a.FollowTarget = followTarget;
            a.FollowOffset = followOffset;

            a.Sr.sharedMaterial = _pixelAlphaMat;
            a.Sr.sprite = frames[0];
            a.Sr.flipX = flipX;
            a.Sr.color = a.Tint;
            a.Sr.sortingOrder = vfxBaseSortingOrder + orderOffset;

            a.Go.transform.position = followTarget != null ? (followTarget.position + followOffset) : pos;
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            a.Go.transform.rotation = Quaternion.Euler(0f, camYaw, rotZ);
            a.Go.transform.localScale = Vector3.one * (scale * globalScale);

            _activeAnims.Add(a);
        }

        // ======================================================================
        // PUBLIC COMBAT VFX API (PART A ANIMATED SHEETS + PART B SPACE-CUTS!)
        // ======================================================================

        public void SpawnFlashLight(Vector3 pos, Color color, float intensity = 14f, float range = 8.5f, float duration = 0.18f)
        {
            if (!enableDynamicSkillLights) return;

            FlashLight fl;
            if (_lightPool.Count > 0)
            {
                fl = _lightPool.Pop();
                fl.Go.SetActive(true);
            }
            else
            {
                var go = new GameObject("SkillFlashLight");
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                fl = new FlashLight { Go = go, LightComp = l };
            }

            fl.Go.transform.position = new Vector3(pos.x, pos.y, pos.z - 0.85f);
            fl.LightComp.color = color;
            fl.StartIntensity = intensity * skillLightIntensityScale;
            fl.LightComp.intensity = fl.StartIntensity;
            fl.LightComp.range = range;
            fl.Age = 0f;
            fl.Lifetime = Mathf.Max(0.05f, duration);
            _activeLights.Add(fl);
        }

        public void SpawnMagicCircle(Vector3 pos, Color color, float maxScale = 2.0f, float duration = 0.36f, float spinSpeed = 160f, Transform followTarget = null)
        {
            bool isEnemyOccult = spinSpeed < 0f;
            if (isEnemyOccult)
            {
                // Enemy 8-Frame Gothic Nightmare Curse Seal Blast!
                float sc = Mathf.Clamp(maxScale * 0.62f, 0.9f, 2.2f);
                PlayAnimatedSheet(_nightmareSealFrames, pos + new Vector3(0f, 0f, -0.05f),
                    fps: 22f, scale: sc, rotZ: Random.Range(-15f, 15f), flipX: false, tint: Color.white, orderOffset: 3);
                SpawnFlashLight(pos, color, intensity: 14f, range: 8.5f, duration: 0.28f);
                return;
            }

            // Player 10-Frame Progressive Magic Seal -> Twin Spiraling Ribbons -> Golden Halo Crown!
            float heroSc = Mathf.Clamp(maxScale * 0.72f, 1.25f, 1.85f);
            PlayAnimatedSheet(_magicSealFrames, pos + new Vector3(0f, 0.14f, -0.03f),
                fps: 24f, scale: heroSc, rotZ: 0f, flipX: false, tint: Color.white, orderOffset: 2,
                followTarget: followTarget, followOffset: new Vector3(0f, 0.62f, -0.03f));
            SpawnFlashLight(pos, color, intensity: 12f, range: 8.0f, duration: 0.30f);
        }

        public void SpawnImpactStar(Vector3 pos, Color color, float maxScale = 2.2f, float duration = 0.22f)
        {
            // 10-Frame Puppeteer X-Bind -> 1-Frame Space-Cut Flash -> Silk/Crystal Shatter Burst!
            float sc = Mathf.Clamp(maxScale * 0.68f, 1.15f, 2.05f);
            PlayAnimatedSheet(_burstFrames, pos + new Vector3(0f, 0f, -0.07f),
                fps: 32f, scale: sc, rotZ: Random.Range(-25f, 25f), flipX: false, tint: Color.white, orderOffset: 7);

            // Pair with Part B Real-Time Razor Space-Cut Slash Line!
            if (PuppeteerActionTrails.Instance != null)
            {
                float ang = Random.Range(-32f, 32f);
                PuppeteerActionTrails.Instance.SpawnSpaceCut(pos, ang, length: maxScale * 1.65f, glowColor: color, duration: 0.22f, maxWidth: 0.20f);
            }
        }

        public void SpawnSlashArc(Vector3 pos, bool facingRight, int comboStep, bool isFinisher)
        {
            float dir = facingRight ? 1f : -1f;
            float baseAngle = (comboStep % 3) switch
            {
                0 => facingRight ? -12f : 12f,
                1 => facingRight ? 24f : -24f,
                _ => 0f
            };

            // 8-Frame Morphing 192px Silk-Blade Slash Animation (Anticipation -> Peak Blade -> Tear -> Ribbons!)
            Color tint = isFinisher
                ? Color.white
                : ((comboStep % 2 == 0) ? new Color(1.0f, 0.94f, 1.0f, 1f) : new Color(0.88f, 0.98f, 1.0f, 1f));
            float sc = isFinisher ? 1.68f : 1.28f;

            PlayAnimatedSheet(_slashFrames, pos + new Vector3(dir * 0.50f, 0.04f, -0.06f),
                fps: isFinisher ? 30f : 34f, scale: sc, rotZ: baseAngle, flipX: !facingRight, tint: tint, orderOffset: 5);

            Color lightCol = isFinisher
                ? new Color(1.0f, 0.84f, 0.34f, 1f)
                : ((comboStep % 2 == 0) ? new Color(1.0f, 0.48f, 0.84f, 1f) : new Color(0.42f, 0.94f, 1f));
            SpawnFlashLight(pos + new Vector3(dir * 0.55f, 0.08f, 0f), lightCol, isFinisher ? 14f : 7.5f, isFinisher ? 8f : 5.5f, 0.16f);

            Crescent(pos,dir,lightCol,isFinisher);
            // 3rd-Hit Finisher: Cross-Slash Reverse Arc + Razor Real-Time Space-Cut Line!
            if (isFinisher)
            {
                PlayAnimatedSheet(_slashFrames, pos + new Vector3(dir * 0.58f, 0.08f, -0.07f),
                    fps: 28f, scale: 1.48f, rotZ: facingRight ? 38f : -38f, flipX: !facingRight,
                    tint: new Color(1.0f, 0.92f, 0.78f, 1f), orderOffset: 6);

                if (PuppeteerActionTrails.Instance != null)
                {
                    PuppeteerActionTrails.Instance.SpawnSpaceCut(
                        pos + new Vector3(dir * 0.95f, 0.08f, 0f),
                        facingRight ? -18f : 18f,
                        length: 3.8f,
                        glowColor: new Color(1.0f, 0.78f, 0.30f, 1f),
                        duration: 0.24f,
                        maxWidth: 0.20f
                    );
                }
            }
        }

        public void SpawnHitSparks(Vector3 pos, Vector2 hitDir, bool isHeavy, bool isFinisher)
        {
            Vector2 baseDir = hitDir.sqrMagnitude > 0.01f ? hitDir.normalized : Vector2.right;
            Color primary = isHeavy ? new Color(1.0f, 0.82f, 0.28f, 1f) : new Color(1.0f, 0.48f, 0.86f, 1f);

            if (isFinisher || isHeavy)
            {
                // Play full 10-frame X-Bind -> Space-Cut -> Crystal Burst!
                PlayAnimatedSheet(_burstFrames, pos + new Vector3(0f, 0f, -0.07f),
                    fps: 32f, scale: isFinisher ? 1.28f : 0.96f, rotZ: Random.Range(-20f, 20f),
                    flipX: false, tint: Color.white, orderOffset: 7);
                SpawnFlashLight(pos, primary, isFinisher ? 17f : 10f, isFinisher ? 9f : 6.5f, 0.18f);

                if (PuppeteerActionTrails.Instance != null)
                {
                    float ang = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
                    PuppeteerActionTrails.Instance.SpawnSpaceCut(pos, ang, length: isFinisher ? 3.5f : 2.3f, glowColor: primary, duration: 0.20f, maxWidth: isFinisher ? 0.14f : 0.09f);
                }
            }

            // Crisp needle-star sparks flying along the impact vector!
            int count = isFinisher ? 8 : 5;
            for (int i = 0; i < count; i++)
            {
                float spread = Random.Range(-115f, 115f) * Mathf.Deg2Rad;
                float ang = Mathf.Atan2(baseDir.y, baseDir.x) + spread;
                float spd = Random.Range(3.2f, isFinisher ? 9.2f : 6.5f);
                SpawnOne(
                    _sparkSprite,
                    pos + new Vector3(0f, 0f, -0.08f),
                    new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd, 0f),
                    drag: 6.5f,
                    gravity: 3.8f,
                    startScale: Random.Range(0.24f, isFinisher ? 0.48f : 0.36f),
                    endScale: 0.04f,
                    rotZ: 0f,
                    angularVelZ: Random.Range(-90f, 90f),
                    startCol: (i % 2 == 0) ? Color.white : primary,
                    endCol: new Color(primary.r, primary.g, primary.b, 0f),
                    lifetime: Random.Range(0.16f, 0.28f),
                    flipX: false,
                    scaleEaseOut: false,
                    orderOffset: 8,
                    useAdditiveBloom: true
                );
            }
        }

        public void SpawnOrbTrailSpark(Vector3 pos, Color col)
        {
            SpawnOne(
                _sparkSprite,
                pos + new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.08f, 0.08f), -0.05f),
                new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-0.4f, 0.8f), 0f),
                drag: 4.8f,
                gravity: 0f,
                startScale: Random.Range(0.16f, 0.28f),
                endScale: 0.03f,
                rotZ: 0f,
                angularVelZ: 140f,
                startCol: col,
                endCol: new Color(col.r, col.g, col.b, 0f),
                lifetime: 0.20f,
                flipX: false,
                scaleEaseOut: false,
                orderOffset: 2,
                useAdditiveBloom: true
            );
        }

        public void SpawnShockwaveRing(Vector3 pos, Color color, float maxScale = 2.2f, float duration = 0.24f)
        {
            SpawnOne(
                _ringSprite,
                pos + new Vector3(0f, 0f, -0.06f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                startScale: 0.25f,
                endScale: maxScale,
                rotZ: Random.Range(0f, 360f),
                angularVelZ: 95f,
                startCol: color,
                endCol: new Color(color.r, color.g, color.b, 0f),
                lifetime: duration,
                flipX: false,
                scaleEaseOut: true,
                orderOffset: 2,
                useAdditiveBloom: true
            );

            if (maxScale >= 2.1f)
            {
                SpawnFlashLight(pos, color, intensity: Mathf.Min(20f, maxScale * 6.0f), range: maxScale * 3.5f, duration: duration);
            }
        }

        public void SpawnDustPuff(Vector3 footPos, int count = 5, float spreadSpeed = 2.6f)
        {
            for (int i = 0; i < count; i++)
            {
                float frac = (count > 1) ? ((i / (float)(count - 1)) * 2f - 1f) : 0f;
                Vector3 vel = new Vector3(frac * spreadSpeed + Random.Range(-0.4f, 0.4f), Random.Range(0.35f, 1.35f), 0f);
                SpawnOne(
                    _dustSprite,
                    footPos + new Vector3(frac * 0.18f, 0.06f, -0.02f),
                    vel,
                    drag: 5.5f,
                    gravity: -0.6f,
                    startScale: Random.Range(0.55f, 0.95f),
                    endScale: Random.Range(1.2f, 1.65f),
                    rotZ: Random.Range(0f, 360f),
                    angularVelZ: Random.Range(-110f, 110f),
                    startCol: new Color(0.84f, 0.88f, 1.0f, 0.65f),
                    endCol: new Color(0.70f, 0.76f, 0.92f, 0f),
                    lifetime: Random.Range(0.22f, 0.34f),
                    flipX: false,
                    scaleEaseOut: true,
                    orderOffset: -4,
                    useAdditiveBloom: false
                );
            }
        }

        public void UpdateRicochetAimArrow(Vector3 origin, Vector2 aimDir, bool visible, float pulsePhase = 0f, bool isPuppetThrow = false, bool lockedOntoEnemy = false)
        {
            if (_ricochetArrowGo == null) return;
            _ricochetArrowGo.SetActive(visible);
            if (!visible) return;

            Vector2 dir = aimDir.sqrMagnitude > 0.01f ? aimDir.normalized : Vector2.right;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            float pulse = 1.0f + 0.16f * Mathf.Sin(Time.unscaledTime * 22f + pulsePhase);

            _ricochetArrowGo.transform.position = origin + (Vector3)(dir * 0.72f) + new Vector3(0f, 0f, -0.10f);
            _ricochetArrowGo.transform.rotation = Quaternion.Euler(0f, camYaw, ang);
            _ricochetArrowGo.transform.localScale = Vector3.one * ((lockedOntoEnemy ? 0.86f : 0.76f) * pulse * globalScale);

            Color baseCol = isPuppetThrow
                ? (lockedOntoEnemy ? new Color(1.0f, 0.36f, 0.78f, 1.0f) : new Color(0.84f, 0.62f, 1.0f, 0.96f))
                : new Color(1.0f, 0.84f, 0.25f, 0.98f);
            _ricochetArrowSr.color = Color.Lerp(baseCol, Color.white, 0.28f + 0.28f * Mathf.Sin(Time.unscaledTime * 26f));
        }

        // ======================================================================
        // STRIP SLICING, MATERIALS & UTILITY SPRITES
        // ======================================================================

        private void BuildMaterials()
        {
            _pixelAlphaMat = new Material(Shader.Find("Sprites/Default"));
            Shader addSh = Shader.Find("MagicalGirl2D/PixelVfxAdditiveURP");
            _additiveSparkMat = new Material(addSh != null ? addSh : Shader.Find("Sprites/Default"));
            if (_additiveSparkMat.HasProperty("_GlowIntensity")) _additiveSparkMat.SetFloat("_GlowIntensity", 1.35f);
            if (_additiveSparkMat.HasProperty("_UseLumaAlpha")) _additiveSparkMat.SetFloat("_UseLumaAlpha", 0.0f);
        }

        private void LoadAnimatedPixelSheets()
        {
            _slashFrames = SliceStripResource("VFX/vfx_anim_silk_slash", 8, 224, 192f);
            _burstFrames = SliceStripResource("VFX/vfx_anim_puppeteer_burst", 10, 256, 192f);
            _magicSealFrames = SliceStripResource("VFX/vfx_anim_magic_seal", 10, 256, 192f);
            _nightmareSealFrames = SliceStripResource("VFX/vfx_anim_nightmare_seal", 8, 288, 192f);
        }

        private static Sprite[] SliceStripResource(string resPath, int frameCount, int cellSize, float ppu)
        {
            Texture2D tex = Resources.Load<Texture2D>(resPath);
            if (tex == null)
            {
                Debug.LogWarning($"[MagicalGirl2DVfx] Animated VFX sheet not found in Resources: {resPath}");
                return System.Array.Empty<Sprite>();
            }
            tex.filterMode = FilterMode.Point;
            int actualCellW = Mathf.Max(1, tex.width / Mathf.Max(1, frameCount));
            var arr = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                arr[i] = Sprite.Create(tex, new Rect(i * actualCellW, 0, actualCellW, tex.height), new Vector2(0.5f, 0.5f), ppu);
            }
            return arr;
        }

        private void SpawnOne(Sprite sprite, Vector3 pos, Vector3 vel, float drag, float gravity,
            float startScale, float endScale, float rotZ, float angularVelZ,
            Color startCol, Color endCol, float lifetime, bool flipX, bool scaleEaseOut, int orderOffset, bool useAdditiveBloom)
        {
            FxParticle p;
            if (_pool.Count > 0)
            {
                p = _pool.Pop();
                p.Go.SetActive(true);
            }
            else
            {
                var go = new GameObject("PixelVfx");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                p = new FxParticle { Go = go, Sr = sr };
            }

            p.Sr.sharedMaterial = useAdditiveBloom ? _additiveSparkMat : _pixelAlphaMat;
            p.Sr.sprite = sprite;
            p.Sr.flipX = flipX;
            p.Sr.sortingOrder = vfxBaseSortingOrder + orderOffset;
            p.Sr.color = startCol;
            p.Go.transform.position = pos;
            float sc = startScale * globalScale;
            p.Go.transform.localScale = new Vector3(sc, sc, 1f);
            p.Age = 0f;
            p.Lifetime = Mathf.Max(0.04f, lifetime);
            p.Velocity = vel;
            p.Drag = drag;
            p.Gravity = gravity;
            p.StartScale = startScale;
            p.EndScale = endScale;
            p.StartRotZ = rotZ;
            p.AngularVelZ = angularVelZ;
            p.StartColor = startCol;
            p.EndColor = endCol;
            p.ScaleEaseOut = scaleEaseOut;

            _active.Add(p);
        }

        private void BuildRicochetAimArrow()
        {
            _ricochetArrowGo = new GameObject("SanabiRicochetAimArrow");
            _ricochetArrowGo.transform.SetParent(transform, false);
            _ricochetArrowSr = _ricochetArrowGo.AddComponent<SpriteRenderer>();
            _ricochetArrowSr.sprite = _arrowSprite;
            _ricochetArrowSr.sortingOrder = vfxBaseSortingOrder + 12;
            _ricochetArrowGo.SetActive(false);
        }

        private void BuildUtilitySprites()
        {
            _ringSprite = CreateRingSprite();
            _sparkSprite = CreateSparkSprite();
            _dustSprite = CreateDustSprite();
            _arrowSprite = CreateArrowSprite();
        }

        private static Sprite CreateRingSprite()
        {
            int s = 48;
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
                    bool ring = r >= 0.78f && r <= 0.94f;
                    tex.SetPixel(x, y, ring ? Color.white : clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 40f);
        }

        private static Sprite CreateSparkSprite()
        {
            // Razor-sharp 64x64 4-point celestial needle-star glint
            int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - half + 0.5f) / half;
                    float dy = Mathf.Abs(y - half + 0.5f) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float hRay = Mathf.Exp(-dy * 18f) * Mathf.Clamp01(1f - dx);
                    float vRay = Mathf.Exp(-dx * 18f) * Mathf.Clamp01(1f - dy);
                    float core = Mathf.Exp(-r * r * 26f);
                    float a = Mathf.Clamp01(core + hRay + vRay);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 72f);
        }

        private static Sprite CreateDustSprite()
        {
            int s = 16;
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
                    tex.SetPixel(x, y, r <= 0.78f ? new Color(1f, 1f, 1f, r < 0.48f ? 1f : 0.72f) : clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 54f);
        }

        private static Sprite CreateArrowSprite()
        {
            int w = 48, h = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var clear = new Color(0, 0, 0, 0);
            Color outline = new Color(0.10f, 0.06f, 0.14f, 0.95f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cy = Mathf.Abs(y - h * 0.5f);
                    bool shaft = x >= 4 && x <= 28 && cy <= 2.5f;
                    bool head = x >= 26 && x <= 44 && cy <= (44 - x) * 0.58f;
                    tex.SetPixel(x, y, (shaft || head) ? Color.white : clear);
                }
            }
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
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.18f, 0.5f), 42f);
        }
    }
}
