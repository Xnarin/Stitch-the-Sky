using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Phase 3 "고군분투" High-Altitude Skyline Abyss Hazard & Checkpoint Rescue System!
    /// Beneath the wire-gliding chasm (X = 32..104), a glowing crimson-violet Nightmare Mist waits.
    /// Falling into the mist deals -1 HP and silk-rescues the player back up onto the latest safe rooftop checkpoint!
    /// </summary>
    public class SkylineAbyssHazard : MonoBehaviour
    {
        public static SkylineAbyssHazard Instance { get; private set; }

        [Header("Abyss Bounds (Inspector Tunable)")]
        public float abyssStartX = 31.8f;
        public float abyssEndX = 104.2f;
        public float abyssTriggerY = -0.55f;
        public int fallDamage = 1;

        [Header("Safe Rescue Checkpoints (Ordered Left -> Right)")]
        public Vector3[] rescueCheckpoints = new[]
        {
            new Vector3(26.5f, 3.2f, 0f),   // Start of Skyline Gauntlet (Zone 1 Right Edge)
            new Vector3(64.5f, 5.1f, 0f),   // Mid-Course 2.5D Neon Skybridge
            new Vector3(108.0f, 5.6f, 0f)   // Boss Helipad Entrance
        };

        private MagicalGirl2DController _player;
        private float _rescueCooldown;
        private int _furthestCheckpointIdx;
        private int _totalFalls;

        public int TotalFalls => _totalFalls;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetStats()
        {
            _totalFalls = 0;
            _furthestCheckpointIdx = 0;
            _rescueCooldown = 0f;
        }

        private void Update()
        {
            if (_rescueCooldown > 0f) _rescueCooldown -= Time.unscaledDeltaTime;

            if (_player == null) _player = FindAnyObjectByType<MagicalGirl2DController>();
            if (_player == null || !_player.IsAlive) return;

            Vector3 p = _player.transform.position;

            // Advance checkpoint whenever the player reaches a safe elevated zone past it
            for (int i = rescueCheckpoints.Length - 1; i > _furthestCheckpointIdx; i--)
            {
                if (p.x >= rescueCheckpoints[i].x - 3.0f && p.y >= rescueCheckpoints[i].y - 1.2f)
                {
                    _furthestCheckpointIdx = i;
                    if (MagicalGirl2DVfx.Instance != null)
                    {
                        MagicalGirl2DVfx.Instance.SpawnShockwaveRing(p + Vector3.up * 0.5f, new Color(0.42f, 0.96f, 1f, 1f), 2.2f, 0.28f);
                    }
                    break;
                }
            }

            // Check high-altitude abyss fall!
            if (_rescueCooldown <= 0f && p.x >= abyssStartX && p.x <= abyssEndX && p.y <= abyssTriggerY)
            {
                TriggerAbyssFallRescue(p);
            }
        }

        private void TriggerAbyssFallRescue(Vector3 fallPos)
        {
            _rescueCooldown = 0.85f;
            _totalFalls++;

            Vector3 safePos = rescueCheckpoints[Mathf.Clamp(_furthestCheckpointIdx, 0, rescueCheckpoints.Length - 1)];
            if (_player.transform.position.x < rescueCheckpoints[0].x)
            {
                safePos = rescueCheckpoints[0];
            }

            // If this abyss fall is lethal, silk-pull her limp to the rooftop edge first so her collapse plays visibly on-screen!
            if (fallDamage >= _player.CurrentHp)
            {
                _player.transform.position = safePos + Vector3.up * 0.45f;
                var prb = _player.GetComponent<Rigidbody2D>();
                if (prb != null) prb.linearVelocity = Vector2.zero;
                _player.TakeDamage(fallDamage, -1f, safePos + Vector3.up * 0.45f);
                return;
            }

            // Deal -1 HP (go-gun-bun-tu fall penalty!)
            _player.TakeDamage(fallDamage, 0f, fallPos + Vector3.down);

            if (!_player.IsAlive) return;

            // Silk-rescue vault back onto the nearest reached safe rooftop checkpoint!
            _player.RescueToSafeLedge(safePos);
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(fallPos, new Color(1.0f, 0.22f, 0.42f, 1f), 2.6f, 0.28f);
                MagicalGirl2DVfx.Instance.SpawnMagicCircle(safePos + Vector3.up * 0.55f, new Color(0.45f, 0.94f, 1f, 1f), 2.2f, 0.38f, 200f, _player.transform);
            }
        }
    }
}
