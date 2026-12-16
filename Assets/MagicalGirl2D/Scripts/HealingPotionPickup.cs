using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// 192px-Style Pixel-Art Magical Healing Potion Pickup!
    /// Placed at key Phase 2 & Pre-Boss milestones (2.5D Neon Skybridge & Boss Helipad Entrance).
    /// Restores +2 HP with sparkling magical chime & VFX, and resets cleanly on Stage Retry!
    /// </summary>
    public class HealingPotionPickup : MonoBehaviour
    {
        [Header("Potion Tuning (Inspector Tunable)")]
        public int healAmount = 2;
        public float pickupRadius = 1.35f;

        private SpriteRenderer _sr;
        private SpriteRenderer _auraSr;
        private Light _glowLight;
        private Vector3 _basePos;
        private bool _collected;
        private MagicalGirl2DController _player;

        private void Awake()
        {
            _basePos = transform.position;

            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = CreatePixelPotionSprite();
            _sr.sortingOrder = 14;

            var auraGo = new GameObject("PotionAura");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            _auraSr = auraGo.AddComponent<SpriteRenderer>();
            _auraSr.sprite = CreateGlowAuraSprite();
            _auraSr.color = new Color(1.0f, 0.44f, 0.72f, 0.65f);
            _auraSr.sortingOrder = 13;

            var lightGo = new GameObject("PotionLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            _glowLight = lightGo.AddComponent<Light>();
            _glowLight.type = LightType.Point;
            _glowLight.color = new Color(1.0f, 0.38f, 0.68f);
            _glowLight.intensity = 6.5f;
            _glowLight.range = 4.2f;
        }

        public void ResetPickup()
        {
            _collected = false;
            transform.position = _basePos;
            if (_sr != null) _sr.enabled = true;
            if (_auraSr != null) _auraSr.enabled = true;
            if (_glowLight != null) _glowLight.enabled = true;
        }

        private void Update()
        {
            if (_collected) return;

            float bob = Mathf.Sin(Time.time * 3.4f) * 0.14f;
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            transform.position = _basePos + new Vector3(0f, bob, 0f);
            transform.rotation = Quaternion.Euler(0f, camYaw, Mathf.Sin(Time.time * 2.2f) * 6f);

            if (_auraSr != null)
            {
                float s = 1.15f + 0.18f * Mathf.Sin(Time.time * 6f);
                _auraSr.transform.localScale = Vector3.one * s;
                _auraSr.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 38f);
            }

            if (_player == null) _player = FindAnyObjectByType<MagicalGirl2DController>();
            if (_player == null || !_player.IsAlive) return;

            Vector3 pCtr = _player.transform.position + Vector3.up * 0.56f;
            if (Vector2.Distance(pCtr, transform.position) <= pickupRadius &&
                Mathf.Abs(pCtr.z - transform.position.z) <= 1.65f)
            {
                Collect();
            }
        }

        private void Collect()
        {
            _collected = true;
            if (_sr != null) _sr.enabled = false;
            if (_auraSr != null) _auraSr.enabled = false;
            if (_glowLight != null) _glowLight.enabled = false;

            _player.HealPlayer(healAmount);
            if (MagicalGirl2DVfx.Instance) MagicalGirl2DVfx.Instance.Restore(_player.transform.position+Vector3.up*.65f);

            if (MagicalGirl2DAudio.Instance != null) MagicalGirl2DAudio.Instance.PlayHealPotion();
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(1.0f, 0.42f, 0.78f, 1f), 2.3f, 0.30f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(0.50f, 1.0f, 0.78f, 1f), 1.7f, 0.24f);
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(_player.transform.position + Vector3.up * 0.55f, new Color(1.0f, 0.55f, 0.85f, 1f), 2.0f, 0.40f, 200f, _player.transform);
                MagicalGirl2DVfx.Instance.SpawnFlashLight(transform.position, new Color(1.0f, 0.45f, 0.78f), 12f, 6.5f, 0.24f);
            }
        }

        private static Sprite CreatePixelPotionSprite()
        {
            // 20x24 crisp 192px-style Magical Heart Crystal Potion Flask!
            string[] map = {
                "........OOOO........",
                ".......OCCCCO.......",
                ".......OCCCCO.......",
                "......OOGGGGOO......",
                ".......OGHHGO.......",
                "......OOGGGGOO......",
                ".......O....O.......",
                "......OO....OO......",
                "....OO..WWWW..OO....",
                "...O..WPPPPPPW..O...",
                "..O..WPPPHHHPPW..O..",
                "..O.WPPPHHPPPPPW.O..",
                ".O..WPPPPPPPPPPW..O.",
                ".O.WPPPPPPPPPPPPW.O.",
                ".O.WPPPRRRRRRPPPW.O.",
                ".O.WPRRRRRRRRRRPW.O.",
                ".O.WPRRRRRRRRRRPW.O.",
                "..O.WPRRRRRRRRPW.O..",
                "..O..WPRRRRRRPW..O..",
                "...O..WPRRRRPW..O...",
                "....OO..WWWW..OO....",
                "......OOOOOOOO......",
                "....................",
                "...................."
            };
            int w = 20, h = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color ink = new Color(0.08f, 0.04f, 0.14f, 1f);
            Color cork = new Color(0.76f, 0.50f, 0.26f, 1f);
            Color gold = new Color(1.00f, 0.82f, 0.26f, 1f);
            Color goldHi = new Color(1.00f, 0.96f, 0.72f, 1f);
            Color glass = new Color(0.86f, 0.96f, 1.00f, 0.88f);
            Color pink = new Color(1.00f, 0.36f, 0.68f, 1f);
            Color ruby = new Color(0.86f, 0.14f, 0.42f, 1f);
            Color shine = new Color(1.00f, 0.92f, 0.98f, 1f);

            for (int y = 0; y < h; y++)
            {
                string row = map[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char c = row[x];
                    Color col = c switch
                    {
                        'O' => ink,
                        'C' => cork,
                        'G' => gold,
                        'H' => shine,
                        'W' => glass,
                        'P' => pink,
                        'R' => ruby,
                        _ => Color.clear
                    };
                    if (c == 'H' && y > 16) col = goldHi;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 26f);
        }

        private static Sprite CreateGlowAuraSprite()
        {
            const int s = 32;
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
                    float star = Mathf.Pow(Mathf.Abs(dx) + 0.001f, 0.55f) + Mathf.Pow(Mathf.Abs(dy) + 0.001f, 0.55f);
                    float a = Mathf.Clamp01((r < 0.85f ? (1f - r / 0.85f) * 0.45f : 0f) + (star < 0.82f ? 0.65f : 0f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 26f);
        }
    }
}
