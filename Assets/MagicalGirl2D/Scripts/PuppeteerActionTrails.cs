using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Part B Real-Time Puppeteer Motion VFX:
    /// 1. Dual-strand curving Magic Silk Ribbon Trail that physically follows high-speed Swings,
    ///    Air Dashes, ODM Zips, Overdrive Slingshots, and Ricochet Launches in lockstep!
    /// 2. Instantaneous SANABI / Katana-ZERO Space-Cut Slash Lines drawn at the exact attack angle
    ///    across targets on Finishers, Puppet Crash, Heavy Crunch, and Slash Deflects!
    /// </summary>
    public class PuppeteerActionTrails : MonoBehaviour
    {
        public static PuppeteerActionTrails Instance { get; private set; }

        [Header("Real-Time Silk Ribbon Trail (Inspector Tunable)")]
        [SerializeField] private int ribbonPoints = 20;
        [SerializeField] private float ribbonSampleInterval = 0.015f;
        [SerializeField] private float ribbonHeadWidth = 0.24f;
        [SerializeField] private float minSpeedForTrail = 5.5f;
        [SerializeField] private Vector3 trailOriginOffset = new Vector3(0f, 0.56f, -0.02f);

        private sealed class SpaceCut
        {
            public GameObject Go;
            public LineRenderer CoreLr;
            public LineRenderer GlowLr;
            public float Age;
            public float Lifetime;
            public float MaxWidth;
            public Color GlowColor;
        }

        private LineRenderer _primaryRibbon;
        private LineRenderer _echoRibbon;
        private Material _ribbonMat;
        private Material _cutMat;
        private Rigidbody2D _rb;

        private readonly Vector3[] _history = new Vector3[32];
        private int _pointCount;
        private float _sampleTimer;
        private float _activeTrailTimer;
        private Color _currentRibbonColor = new Color(0.42f, 0.94f, 1.0f, 0.92f);
        private Color _targetRibbonColor = new Color(0.42f, 0.94f, 1.0f, 0.92f);

        private readonly List<SpaceCut> _activeCuts = new List<SpaceCut>(12);
        private readonly Stack<SpaceCut> _cutPool = new Stack<SpaceCut>(12);
        private Transform _cutsContainer;

        private void Awake()
        {
            Instance = this;
            _rb = GetComponent<Rigidbody2D>();
            _ribbonMat = CreateUrpTransparentLineMaterial(CreatePixelSilkRibbonTexture());
            _cutMat = CreateUrpTransparentLineMaterial(CreatePixelSpaceCutTexture());

            var container = new GameObject("PuppeteerRibbonTrails");
            container.transform.SetParent(transform, false);
            _primaryRibbon = CreateRibbonLr(container.transform, "SilkRibbon_Primary", 9);
            _echoRibbon = CreateRibbonLr(container.transform, "SilkRibbon_Echo", 8);

            var cutsGo = new GameObject("PuppeteerSpaceCuts");
            _cutsContainer = cutsGo.transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_cutsContainer != null) Destroy(_cutsContainer.gameObject);
        }

        /// <summary>
        /// Activates and tints the real-time curving ribbon trail for swings, dashes, overdrive, or ricochet.
        /// </summary>
        public void PulseRibbon(float duration, Color color)
        {
            _activeTrailTimer = Mathf.Max(_activeTrailTimer, duration);
            _targetRibbonColor = color;
        }

        /// <summary>
        /// Spawns a razor-sharp instantaneous Space-Cut Slash Line across a target at the exact strike angle!
        /// </summary>
        public void SpawnSpaceCut(Vector3 center, float angleDeg, float length = 3.4f, Color glowColor = default, float duration = 0.22f, float maxWidth = 0.14f)
        {
            if (glowColor.a <= 0.01f) glowColor = new Color(1.0f, 0.42f, 0.84f, 1.0f);

            SpaceCut cut;
            if (_cutPool.Count > 0)
            {
                cut = _cutPool.Pop();
                cut.Go.SetActive(true);
            }
            else
            {
                var go = new GameObject("SpaceCutLine");
                if (_cutsContainer != null) go.transform.SetParent(_cutsContainer, false);
                var glow = CreateCutLr(go.transform, "Glow", 27);
                var core = CreateCutLr(go.transform, "Core", 28);
                cut = new SpaceCut { Go = go, GlowLr = glow, CoreLr = core };
            }

            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
            Vector3 a = center - dir * (length * 0.5f) + new Vector3(0f, 0f, -0.09f);
            Vector3 b = center + dir * (length * 0.5f) + new Vector3(0f, 0f, -0.09f);
            Vector3 mid = center + new Vector3(0f, 0f, -0.09f);

            cut.CoreLr.positionCount = 3;
            cut.CoreLr.SetPosition(0, a);
            cut.CoreLr.SetPosition(1, mid);
            cut.CoreLr.SetPosition(2, b);

            cut.GlowLr.positionCount = 3;
            cut.GlowLr.SetPosition(0, a);
            cut.GlowLr.SetPosition(1, mid);
            cut.GlowLr.SetPosition(2, b);

            cut.Age = 0f;
            cut.Lifetime = Mathf.Max(0.08f, duration);
            cut.MaxWidth = maxWidth;
            cut.GlowColor = glowColor;
            ApplyCutVisual(cut, 0f);
            _activeCuts.Add(cut);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateRibbonTrail(dt);
            UpdateSpaceCuts(dt);
        }

        private void UpdateRibbonTrail(float dt)
        {
            float speed = _rb != null ? _rb.linearVelocity.magnitude : 0f;
            if (_activeTrailTimer > 0f) _activeTrailTimer -= dt;
            bool emitting = _activeTrailTimer > 0f || speed >= minSpeedForTrail;

            _currentRibbonColor = Color.Lerp(_currentRibbonColor, _targetRibbonColor, dt * 12f);
            Vector3 head = transform.position + trailOriginOffset;
            int maxPts = Mathf.Clamp(ribbonPoints, 6, _history.Length);

            _sampleTimer -= dt;
            if (_sampleTimer <= 0f)
            {
                _sampleTimer = ribbonSampleInterval;
                if (emitting)
                {
                    int nextCount = Mathf.Min(_pointCount + 1, maxPts);
                    for (int i = nextCount - 1; i > 0; i--) _history[i] = _history[i - 1];
                    _history[0] = head;
                    _pointCount = nextCount;
                }
                else if (_pointCount > 0)
                {
                    _pointCount = Mathf.Max(0, _pointCount - 2);
                }
            }
            else if (_pointCount > 0 && emitting)
            {
                _history[0] = head;
            }

            if (_pointCount < 2)
            {
                _primaryRibbon.enabled = false;
                _echoRibbon.enabled = false;
                return;
            }

            _primaryRibbon.enabled = true;
            _echoRibbon.enabled = true;
            _primaryRibbon.positionCount = _pointCount;
            _echoRibbon.positionCount = _pointCount;

            float spdFade = emitting ? 1.0f : Mathf.Clamp01(_pointCount / (float)maxPts);
            float t = Time.unscaledTime;

            for (int i = 0; i < _pointCount; i++)
            {
                float frac = i / (float)(_pointCount - 1);
                Vector3 p = _history[i];
                // Subtle silky flutter perpendicular to motion on the echo strand!
                float wave = Mathf.Sin(t * 24f - i * 0.65f) * 0.085f * frac;
                _primaryRibbon.SetPosition(i, p);
                _echoRibbon.SetPosition(i, p + new Vector3(0f, wave + 0.07f * frac, 0.01f));
            }

            _primaryRibbon.startWidth = ribbonHeadWidth * spdFade;
            _primaryRibbon.endWidth = 0.018f;
            Color headCol = Color.Lerp(_currentRibbonColor, Color.white, 0.22f);
            headCol.a = 0.96f * spdFade;
            Color tailCol = new Color(_currentRibbonColor.r, _currentRibbonColor.g, _currentRibbonColor.b, 0.06f);
            _primaryRibbon.startColor = headCol;
            _primaryRibbon.endColor = tailCol;

            _echoRibbon.startWidth = ribbonHeadWidth * 0.62f * spdFade;
            _echoRibbon.endWidth = 0.012f;
            Color echoHead = new Color(1.0f, 0.44f, 0.86f, 0.88f * spdFade);
            _echoRibbon.startColor = echoHead;
            _echoRibbon.endColor = new Color(1.0f, 0.44f, 0.86f, 0.04f);
        }

        private void UpdateSpaceCuts(float dt)
        {
            for (int i = _activeCuts.Count - 1; i >= 0; i--)
            {
                var c = _activeCuts[i];
                c.Age += dt;
                float u = Mathf.Clamp01(c.Age / c.Lifetime);
                if (u >= 1f)
                {
                    c.Go.SetActive(false);
                    _cutPool.Push(c);
                    _activeCuts.RemoveAt(i);
                }
                else
                {
                    ApplyCutVisual(c, u);
                }
            }
        }

        private static void ApplyCutVisual(SpaceCut c, float u)
        {
            // Instantaneous SANABI / Katana-ZERO razor snap open on frame 0, peaking at u=0.08, then pinching shut!
            float env = u < 0.08f
                ? Mathf.Lerp(0.82f, 1.0f, u / 0.08f)
                : Mathf.Pow(1f - (u - 0.08f) / 0.92f, 1.55f);
            float coreW = c.MaxWidth * 0.62f * env;
            float glowW = c.MaxWidth * 1.85f * env;

            c.CoreLr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.006f),
                new Keyframe(0.5f, Mathf.Max(0.006f, coreW)),
                new Keyframe(1f, 0.006f)
            );
            c.GlowLr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.008f),
                new Keyframe(0.5f, Mathf.Max(0.008f, glowW)),
                new Keyframe(1f, 0.008f)
            );

            Color cc = new Color(1f, 0.99f, 0.92f, Mathf.Clamp01(env * 1.35f));
            Color gc = new Color(c.GlowColor.r, c.GlowColor.g, c.GlowColor.b, Mathf.Clamp01(env * 0.96f));
            c.CoreLr.startColor = cc;
            c.CoreLr.endColor = cc;
            c.GlowLr.startColor = gc;
            c.GlowLr.endColor = gc;
        }

        private LineRenderer CreateRibbonLr(Transform parent, string name, int sortOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sharedMaterial = _ribbonMat;
            lr.textureMode = LineTextureMode.Tile;
            lr.alignment = LineAlignment.TransformZ;
            lr.sortingOrder = sortOrder;
            lr.numCapVertices = 2;
            lr.numCornerVertices = 2;
            lr.enabled = false;
            return lr;
        }

        private LineRenderer CreateCutLr(Transform parent, string name, int sortOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sharedMaterial = _cutMat;
            lr.textureMode = LineTextureMode.Stretch;
            lr.alignment = LineAlignment.TransformZ;
            lr.sortingOrder = sortOrder;
            lr.positionCount = 3;
            return lr;
        }

        private static Texture2D CreatePixelSilkRibbonTexture()
        {
            // 16x16 Point-filtered 192px-style silk ribbon texture: crisp 1px dark-ink edge + luminous woven silk core!
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    Color c;
                    if (y == 0 || y == 15)
                        c = new Color(0f, 0f, 0f, 0f);
                    else if (y == 1 || y == 14)
                        c = new Color(0.10f, 0.07f, 0.22f, 0.95f); // 1px dark-ink pixel outline!
                    else if (y == 2 || y == 13)
                        c = new Color(0.75f, 0.78f, 0.92f, 0.95f); // shaded silk edge
                    else if (y >= 6 && y <= 9)
                        c = new Color(1.0f, 1.0f, 1.0f, 1.0f); // bright luminous silk core
                    else
                    {
                        float weave = ((x + y) % 4 == 0) ? 1.0f : 0.88f;
                        c = new Color(weave, weave, 1.0f, 0.96f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePixelSpaceCutTexture()
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 8; y++)
            {
                float edge = (y == 0 || y == 7) ? 0.35f : 1.0f;
                for (int x = 0; x < 8; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
            }
            tex.Apply();
            return tex;
        }

        private static Material CreateUrpTransparentLineMaterial(Texture2D baseTex)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            mat.mainTexture = baseTex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseTex);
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
    }
}
