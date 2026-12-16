using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MagicalGirl2D
{
    /// <summary>
    /// HD-2D Tokyo/Seoul Night City Post-Processing & Atmospheric Spirit Motes controller!
    /// Configures URP Bloom, ACES Tonemapping, subtle midnight Vignette, and drifting ambient light motes
    /// so lit windows, neon signs, full moon, magic wires, and nightmare eyes glow cinematically.
    /// </summary>
    public class NightCityAtmosphere : MonoBehaviour
    {
        [Header("URP HD-2D Post-Processing (Inspector Tunable)")]
        public bool enablePostProcessing = true;
        [Range(0f, 1.5f)] public float bloomIntensity = 0.58f;
        [Range(0.5f, 1.5f)] public float bloomThreshold = 0.85f;
        [Range(0.2f, 0.9f)] public float bloomScatter = 0.68f;
        [Range(0f, 0.5f)] public float vignetteIntensity = 0.24f;

        [Header("Drifting Night Spirit Motes")]
        public int moteCount = 30;
        public Vector2 moteAreaMin = new Vector2(-30f, 1.0f);
        public Vector2 moteAreaMax = new Vector2(30f, 13.5f);

        private Volume _volume;
        private VolumeProfile _runtimeProfile;
        private Transform[] _motes;
        private SpriteRenderer[] _moteSrs;
        private Vector3[] _moteBasePos;
        private float[] _moteSeeds;
        private Color[] _moteColors;

        private void Start()
        {
            gameObject.AddComponent<CityLights>();
            SetupUrpPostProcessing();
            SpawnAmbientMotes();
        }

        private void OnDestroy()
        {
            if (_runtimeProfile != null) Destroy(_runtimeProfile);
        }

        private void SetupUrpPostProcessing()
        {
            if (!enablePostProcessing) return;

            var cam = Camera.main;
            if (cam != null)
            {
                var uac = cam.GetComponent<UniversalAdditionalCameraData>();
                if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = true;
            }

            _volume = GetComponent<Volume>();
            if (_volume == null) _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;

            _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = _runtimeProfile.Add<Bloom>(true);
            bloom.threshold.Override(bloomThreshold);
            bloom.intensity.Override(bloomIntensity);
            bloom.scatter.Override(bloomScatter);
            bloom.tint.Override(new Color(1.0f, 0.96f, 1.0f, 1f));

            var tone = _runtimeProfile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var vig = _runtimeProfile.Add<Vignette>(true);
            vig.color.Override(new Color(0.03f, 0.04f, 0.11f, 1f));
            vig.intensity.Override(vignetteIntensity);
            vig.smoothness.Override(0.42f);

            colorAdj = _runtimeProfile.Add<ColorAdjustments>(true);
            colorAdj.contrast.Override(12f);
            colorAdj.saturation.Override(10f);

            _volume.profile = _runtimeProfile;
        }

        private void SpawnAmbientMotes()
        {
            if (moteCount <= 0) return;
            Sprite sp = CreateSoftMoteSprite();
            _motes = new Transform[moteCount];
            _moteSrs = new SpriteRenderer[moteCount];
            _moteBasePos = new Vector3[moteCount];
            _moteSeeds = new float[moteCount];
            _moteColors = new Color[moteCount];

            Color[] palette =
            {
                new Color(1.0f, 0.86f, 0.50f, 0.65f), // Warm streetlamp amber
                new Color(0.78f, 0.64f, 1.0f, 0.58f), // Nightmare lavender aura
                new Color(0.58f, 0.92f, 1.0f, 0.55f), // Magic silk cyan glimmer
            };

            var root = new GameObject("AmbientSpiritMotes");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < moteCount; i++)
            {
                var g = new GameObject($"Mote_{i:00}");
                g.transform.SetParent(root.transform, false);
                float x = Random.Range(moteAreaMin.x, moteAreaMax.x);
                float y = Random.Range(moteAreaMin.y, moteAreaMax.y);
                float z = Random.Range(-1.8f, 4.2f);
                g.transform.position = new Vector3(x, y, z);
                float sc = Random.Range(0.28f, 0.68f);
                g.transform.localScale = Vector3.one * sc;

                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = z < 0f ? 26 : 3;
                Color c = palette[i % palette.Length];
                sr.color = c;

                _motes[i] = g.transform;
                _moteSrs[i] = sr;
                _moteBasePos[i] = g.transform.position;
                _moteSeeds[i] = Random.Range(0f, 6.28f);
                _moteColors[i] = c;
            }
        }

        ColorAdjustments colorAdj;
        float dodgeFlash;
        public void DodgeFlash() => dodgeFlash = .14f;

        private void Update()
        {
            if (dodgeFlash > 0 && colorAdj != null)
            {
                dodgeFlash = Mathf.Max(0,dodgeFlash-Time.unscaledDeltaTime);
                colorAdj.saturation.Override(Mathf.Lerp(10,-100,dodgeFlash/.08f));
            }
            if (_motes == null) return;
            float t = Time.time;
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            for (int i = 0; i < _motes.Length; i++)
            {
                if (_motes[i] == null) continue;
                float s = _moteSeeds[i];
                Vector3 p = _moteBasePos[i];
                p.x += Mathf.Sin(t * 0.45f + s) * 0.55f;
                p.y += Mathf.Cos(t * 0.38f + s * 1.3f) * 0.42f;
                _motes[i].position = p;
                _motes[i].rotation = Quaternion.Euler(0f, camYaw, 0f);

                Color c = _moteColors[i];
                c.a = _moteColors[i].a * (0.45f + 0.55f * Mathf.Sin(t * 1.9f + s));
                _moteSrs[i].color = c;
            }
        }

        private static Sprite CreateSoftMoteSprite()
        {
            int s = 16;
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
                    float a = Mathf.Clamp01(1f - r);
                    a *= a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 48f);
        }
    }
}
