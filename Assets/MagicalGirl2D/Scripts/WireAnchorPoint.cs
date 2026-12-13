using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Grapple / Spider-Man Swing anchor placed on streetlights, rooftop corners, and alley lamps.
    /// Shows a crisp pixel-art reticle when in range and locks on with a spinning highlight when aimed!
    /// </summary>
    public class WireAnchorPoint : MonoBehaviour
    {
        public enum VisualState { Hidden, InRange, Aimed, Attached }

        [Header("Anchor Settings")]
        [SerializeField] private float baseScale = 0.42f;

        private SpriteRenderer _outerRing;
        private SpriteRenderer _innerDiamond;
        private VisualState _state = VisualState.Hidden;
        private Camera _mainCam;

        public Vector3 AnchorWorldPos => transform.position;

        private void Awake()
        {
            CreateReticleVisuals();
            SetState(VisualState.Hidden);
        }

        private void CreateReticleVisuals()
        {
            var outerGo = new GameObject("AnchorReticle_Outer");
            outerGo.transform.SetParent(transform, false);
            _outerRing = outerGo.AddComponent<SpriteRenderer>();
            _outerRing.sprite = CreateRingSprite();
            _outerRing.sortingOrder = 25;

            var innerGo = new GameObject("AnchorReticle_Inner");
            innerGo.transform.SetParent(transform, false);
            _innerDiamond = innerGo.AddComponent<SpriteRenderer>();
            _innerDiamond.sprite = CreateDiamondSprite();
            _innerDiamond.sortingOrder = 26;
        }

        public void SetState(VisualState state)
        {
            _state = state;
        }

        private void LateUpdate()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam != null)
            {
                // Billboard cleanly toward camera so reticle always faces player even during alley camera orbit!
                transform.rotation = _mainCam.transform.rotation;
            }

            if (_outerRing == null || _innerDiamond == null) return;

            if (_state == VisualState.Hidden)
            {
                _outerRing.enabled = false;
                _innerDiamond.enabled = false;
                return;
            }

            _outerRing.enabled = true;
            _innerDiamond.enabled = true;

            float pulse = 1f + 0.14f * Mathf.Sin(Time.time * 9f);
            if (_state == VisualState.InRange)
            {
                _outerRing.color = new Color(0.82f, 0.88f, 1.0f, 0.42f);
                _innerDiamond.color = new Color(1f, 0.94f, 0.82f, 0.65f);
                _outerRing.transform.localScale = Vector3.one * (baseScale * 0.72f);
                _innerDiamond.transform.localScale = Vector3.one * (baseScale * 0.55f);
                _outerRing.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 28f);
            }
            else if (_state == VisualState.Aimed)
            {
                _outerRing.color = new Color(1.0f, 0.86f, 1.0f, 0.96f);
                _innerDiamond.color = new Color(1.0f, 0.96f, 0.55f, 1.0f);
                _outerRing.transform.localScale = Vector3.one * (baseScale * 1.15f * pulse);
                _innerDiamond.transform.localScale = Vector3.one * (baseScale * 0.82f);
                _outerRing.transform.localRotation = Quaternion.Euler(0f, 0f, -Time.time * 135f);
            }
            else // Attached!
            {
                _outerRing.color = new Color(0.68f, 0.96f, 1.0f, 1.0f);
                _innerDiamond.color = Color.white;
                _outerRing.transform.localScale = Vector3.one * (baseScale * 1.25f * pulse);
                _innerDiamond.transform.localScale = Vector3.one * (baseScale * 0.95f);
                _outerRing.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 210f);
            }
        }

        private static Sprite CreateRingSprite()
        {
            int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float half = (s - 1) * 0.5f;
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    bool ring = r >= 11.2f && r <= 13.6f;
                    bool ticks = (Mathf.Abs(dx) < 1.3f || Mathf.Abs(dy) < 1.3f) && r >= 9.0f && r <= 15.0f;
                    tex.SetPixel(x, y, (ring || ticks) ? Color.white : clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite CreateDiamondSprite()
        {
            int s = 16;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float half = (s - 1) * 0.5f;
            var clear = new Color(0, 0, 0, 0);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float man = Mathf.Abs(x - half) + Mathf.Abs(y - half);
                    tex.SetPixel(x, y, man <= 4.5f ? Color.white : clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
