using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Lightweight pooled 192px pixel-art afterimage trail for Sanabi/Spider-Man high-speed swings,
    /// ODM zip dashes, air dashes, and Heavy-Enemy ricochet launches!
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PixelAfterimageTrail : MonoBehaviour
    {
        [Header("Afterimage Settings (Inspector Tunable)")]
        [SerializeField] private float spawnInterval = 0.032f;
        [SerializeField] private float ghostLifetime = 0.24f;
        [SerializeField] private Color swingTrailColor = new Color(0.55f, 0.92f, 1.0f, 0.62f);
        [SerializeField] private Color combatTrailColor = new Color(0.95f, 0.68f, 1.0f, 0.68f);
        [SerializeField] private Color overdriveTrailColor = new Color(1.0f, 0.88f, 0.45f, 0.72f);

        private sealed class Ghost
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public float Age;
            public float Lifetime;
            public Color StartColor;
        }

        private SpriteRenderer _sourceSr;
        private readonly List<Ghost> _active = new List<Ghost>(16);
        private readonly Stack<Ghost> _pool = new Stack<Ghost>(16);
        private float _emitTimer;
        private float _burstRemaining;
        private Color _burstColor;

        private void Awake()
        {
            _sourceSr = GetComponent<SpriteRenderer>();
        }

        public void TriggerBurst(float duration, bool isOverdrive = false, bool isCombat = false)
        {
            _burstRemaining = Mathf.Max(_burstRemaining, duration);
            _burstColor = isOverdrive ? overdriveTrailColor : (isCombat ? combatTrailColor : swingTrailColor);
        }

        public void SpawnSingleGhost(bool isOverdrive = false, bool isCombat = false)
        {
            Color col = isOverdrive ? overdriveTrailColor : (isCombat ? combatTrailColor : swingTrailColor);
            SpawnGhostInternal(col);
        }

        private void Update()
        {
            if (_burstRemaining > 0f)
            {
                _burstRemaining -= Time.unscaledDeltaTime;
                _emitTimer -= Time.unscaledDeltaTime;
                if (_emitTimer <= 0f)
                {
                    _emitTimer = spawnInterval;
                    SpawnGhostInternal(_burstColor);
                }
            }

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var g = _active[i];
                g.Age += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(g.Age / g.Lifetime);
                if (u >= 1f)
                {
                    g.Go.SetActive(false);
                    _pool.Push(g);
                    _active.RemoveAt(i);
                }
                else
                {
                    Color c = g.StartColor;
                    c.a = g.StartColor.a * (1f - u) * (1f - u);
                    g.Sr.color = c;
                }
            }
        }

        private void SpawnGhostInternal(Color tint)
        {
            if (_sourceSr == null || _sourceSr.sprite == null) return;

            Ghost g;
            if (_pool.Count > 0)
            {
                g = _pool.Pop();
                g.Go.SetActive(true);
            }
            else
            {
                var go = new GameObject("PixelGhost");
                var sr = go.AddComponent<SpriteRenderer>();
                g = new Ghost { Go = go, Sr = sr };
            }

            g.Go.transform.position = transform.position + new Vector3(0f, 0f, 0.03f);
            g.Go.transform.rotation = transform.rotation;
            g.Go.transform.localScale = transform.localScale;
            g.Sr.sprite = _sourceSr.sprite;
            g.Sr.flipX = _sourceSr.flipX;
            g.Sr.sortingOrder = _sourceSr.sortingOrder - 2;
            g.Sr.color = tint;
            g.StartColor = tint;
            g.Age = 0f;
            g.Lifetime = ghostLifetime;
            _active.Add(g);
        }
    }
}
