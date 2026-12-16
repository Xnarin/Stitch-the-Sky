using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Crisp 192px-consistent pixel-art magic orb fired by Light Aerial Drones.
    /// Supports:
    /// - Fair hit detection against MagicalGirl2DController
    /// - Near-miss PERFECT DODGE triggering when the player dashes / wire-zips / slingshots past it!
    /// - Mid-air Wire Slash Deflection (slice incoming orbs with J / LClick for combo & sparks!)
    /// </summary>
    public class EnemyAttackProjectile : MonoBehaviour
    {
        private static readonly List<EnemyAttackProjectile> ActiveProjectiles = new List<EnemyAttackProjectile>(32);
        private static Sprite _orbSprite;
        private static Sprite _orbHaloSprite;

        private bool _needle;
        static Sprite spindle, garnet;

        // A ruby in a stepped gold setting. The rain variant tapers into a silver needle.
        static Sprite CutGem(bool needle)
        {
            var tex=new Texture2D(33,65,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            for(int y=0;y<65;y++) for(int x=0;x<33;x++)
            {
                int dx=Mathf.Abs(x-16);
                int dy=Mathf.Abs(y-(needle?42:32));
                int facet=dx*2+dy;
                Color c=Color.clear;
                if(needle && y<40 && dx<=1+y/9)
                    c=x==16 ? Color.white : x<16 ? new Color(.63f,.7f,1) : new Color(.43f,.12f,.37f);
                if(facet<24 || (dy<3 && dx+dy<=16))
                {
                    c=facet>20 ? new Color(.26f,.018f,.12f) : facet>15 ? new Color(1,.73f,.26f) :
                        facet<7 ? new Color(1,.97f,.78f) : x<16 ? new Color(1,.15f,.28f) : new Color(.75f,.02f,.18f);
                }
                tex.SetPixel(x,y,c);
            }
            tex.Apply();
            return Sprite.Create(tex,new Rect(0,0,33,65),new Vector2(.5f,.5f),needle?39:57);
        }

        public void MarkGarnet()
        {
            if(!garnet) garnet=CutGem(false);
            _sr.sprite=garnet;
            _haloTransform.GetComponent<SpriteRenderer>().color=new Color(1,.42f,.12f,.82f);
        }

        public void MarkNeedle()
        {
            _needle = true;
            transform.position=_spawnOrigin;
            if(!spindle) spindle=CutGem(true);
            _sr.sprite=spindle;
            _haloTransform.gameObject.SetActive(false);
        }

        private Vector2 _velocity;
        private Vector3 _spawnOrigin;
        private float _maxRange;
        private float _lifeRemaining;
        private float _hitRadius;
        private float _perfectDodgeRadius;
        private bool _dodgeTriggered;
        private float _trailTimer;
        private SpriteRenderer _sr;
        private Transform _haloTransform;
        private MagicalGirl2DController _player;

        public static EnemyAttackProjectile Spawn(Vector3 origin, Vector2 direction, float speed = 6.8f, float lifetime = 4.2f, float hitRadius = 0.38f, float dodgeRadius = 1.25f, float maxRange = 11.5f)
        {
            var go = new GameObject("EnemyMagicOrb");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            var proj = go.AddComponent<EnemyAttackProjectile>();
            proj.Init(origin, direction, speed, lifetime, hitRadius, dodgeRadius, maxRange);
            return proj;
        }

        /// <summary>
        /// Destroys any enemy projectiles caught inside a player's Wire Slash arc!
        /// Returns number of deflected/destroyed orbs.
        /// </summary>
        public static int DeflectNear(Vector3 slashCenter, float radius)
        {
            int count = 0;
            float r2 = radius * radius;
            for (int i = ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                var p = ActiveProjectiles[i];
                if (p == null) { ActiveProjectiles.RemoveAt(i); continue; }
                if(p._needle && Mathf.Abs(p.transform.position.z-slashCenter.z)>1.1f) continue;
                Vector2 delta = (Vector2)(p.transform.position - slashCenter);
                if (delta.sqrMagnitude <= r2)
                {
                    p.DeflectAndDestroy();
                    count++;
                }
            }
            return count;
        }

        public static void ClearAll()
        {
            for (int i = ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                if (ActiveProjectiles[i] != null) Destroy(ActiveProjectiles[i].gameObject);
            }
            ActiveProjectiles.Clear();
        }

        private void Init(Vector3 origin, Vector2 dir, float speed, float lifetime, float hitRadius, float dodgeRadius, float maxRange)
        {
            _spawnOrigin = origin;
            _maxRange = Mathf.Max(2.0f, maxRange);
            _velocity = (dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.left) * speed;
            _lifeRemaining = lifetime;
            _hitRadius = hitRadius;
            _perfectDodgeRadius = dodgeRadius;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            if (_orbSprite == null) _orbSprite = CreateMagicOrbSprite();
            if (_orbHaloSprite == null) _orbHaloSprite = CreateOrbHaloSprite();
            _sr.sprite = _orbSprite;
            _sr.sortingOrder = 18;

            // Rotating crisp 192px pixel Nightmare Halo Ring around the orb!
            var haloGo = new GameObject("OrbNightmareHalo");
            haloGo.transform.SetParent(transform, false);
            haloGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            var hsr = haloGo.AddComponent<SpriteRenderer>();
            hsr.sprite = _orbHaloSprite;
            hsr.color = new Color(1.0f, 0.30f, 0.66f, 0.94f);
            hsr.sortingOrder = 19;
            _haloTransform = haloGo.transform;

            // Dynamic magenta 3D Point Light moving with the orb (illuminates Tokyo bricks & lit characters!)
            var lightGo = new GameObject("OrbPointLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(1.0f, 0.25f, 0.62f);
            pl.intensity = 5.2f;
            pl.range = 4.8f;
            pl.shadows = LightShadows.None;

            _player = FindAnyObjectByType<MagicalGirl2DController>();
            ActiveProjectiles.Add(this);
        }

        private void OnDestroy()
        {
            ActiveProjectiles.Remove(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _lifeRemaining -= dt;
            if (_lifeRemaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(_velocity * dt);
            if (_maxRange > 0f && Vector2.Distance(_spawnOrigin, transform.position) >= _maxRange)
            {
                if (MagicalGirl2DVfx.Instance != null)
                {
                    MagicalGirl2DVfx.Instance.SpawnOrbTrailSpark(transform.position, new Color(1.0f, 0.36f, 0.78f, 0.85f));
                }
                Destroy(gameObject);
                return;
            }
            float pulse = 1.0f + 0.14f * Mathf.Sin(Time.time * 18f);
            transform.localScale = _needle ? Vector3.one : Vector3.one * pulse;
            float camYaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            float angle = _needle ? Mathf.Atan2(_velocity.x,-_velocity.y)*Mathf.Rad2Deg : Time.time*280f;
            transform.rotation = Quaternion.Euler(0f, camYaw, angle);
            if (_haloTransform != null)
            {
                _haloTransform.localRotation = Quaternion.Euler(0f, 0f, -Time.time * 420f);
                _haloTransform.localScale = Vector3.one * (1.22f + 0.12f * Mathf.Sin(Time.time * 24f));
            }

            // Emit continuous glowing magenta-violet pixel trail sparks!
            _trailTimer -= dt;
            if (_trailTimer <= 0f && MagicalGirl2DVfx.Instance != null)
            {
                _trailTimer = 0.038f;
                Color trailCol = Random.value > 0.45f
                    ? new Color(1.0f, 0.34f, 0.72f, 0.92f)
                    : new Color(0.72f, 0.38f, 1.0f, 0.88f);
                MagicalGirl2DVfx.Instance.SpawnOrbTrailSpark(transform.position, trailCol);
            }

            if (_player == null) _player = FindAnyObjectByType<MagicalGirl2DController>();
            if (_player == null || !_player.IsAlive) return;

            if(_needle && Mathf.Abs(_player.transform.position.z-transform.position.z)>1.1f) return;
            Vector2 playerCenter = (Vector2)_player.transform.position + new Vector2(0f, 0.56f);
            Vector2 toPlayer = playerCenter - (Vector2)transform.position;
            float dist = toPlayer.magnitude;

            // 1. Check PERFECT DODGE if player is actively evading (Dash / Wire Shoot / Zip / Slingshot / Ricochet!)
            if (!_dodgeTriggered && _player.IsEvading && dist <= _perfectDodgeRadius)
            {
                _dodgeTriggered = true;
                _player.TriggerPerfectDodge(transform.position);
                // Fade & pass cleanly through or dissipate so it never double-hits right after dodge!
                if (MagicalGirl2DVfx.Instance != null)
                {
                    MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(0.55f, 0.96f, 1f, 0.9f), 1.35f, 0.20f);
                }
                Destroy(gameObject);
                return;
            }

            // 2. Direct Hit Check!
            if (dist <= _hitRadius)
            {
                float kbDir = Mathf.Sign(_velocity.x);
                if (Mathf.Approximately(kbDir, 0f)) kbDir = toPlayer.x >= 0f ? 1f : -1f;
                bool tookHit = _player.TakeDamage(1, kbDir, transform.position);
                if (tookHit || !_player.IsEvading)
                {
                    if (MagicalGirl2DVfx.Instance != null)
                    {
                        MagicalGirl2DVfx.Instance.SpawnHitSparks(transform.position, _velocity.normalized, false, false);
                    }
                    Destroy(gameObject);
                }
            }
        }

        private void DeflectAndDestroy()
        {
            if (MagicalGirl2DVfx.Instance != null)
            {
                MagicalGirl2DVfx.Instance.StarBreak(transform.position,true);
                MagicalGirl2DVfx.Instance.SpawnHitSparks(transform.position, -_velocity.normalized, false, true);
                MagicalGirl2DVfx.Instance.SpawnImpactStar(transform.position, new Color(0.55f, 0.96f, 1f, 1f), 1.85f, 0.20f);
                MagicalGirl2DVfx.Instance.SpawnShockwaveRing(transform.position, new Color(0.68f, 0.96f, 1f, 1f), 1.65f, 0.20f);
            }
            if (MagicalGirl2DAudio.Instance != null)
            {
                MagicalGirl2DAudio.Instance.PlayProjectileDeflect();
            }
            Destroy(gameObject);
        }

        private static Sprite CreateOrbHaloSprite()
        {
            int s = 32;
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
                    bool dashedRing = r >= 0.72f && r <= 0.90f && Mathf.Sin(ang * 6f) > -0.25f;
                    bool spikes = r >= 0.62f && r <= 0.98f && Mathf.Abs(Mathf.Sin(ang * 3f)) > 0.93f;
                    tex.SetPixel(x, y, (dashedRing || spikes) ? Color.white : clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
        }

        private static Sprite CreateMagicOrbSprite()
        {
            int s = 24;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var clear = new Color(0, 0, 0, 0);
            float half = s * 0.5f;
            Color outline = new Color(0.24f, 0.04f, 0.16f, 1f);
            Color outer = new Color(1.0f, 0.28f, 0.56f, 1f);
            Color mid = new Color(1.0f, 0.68f, 0.86f, 1f);
            Color core = new Color(1.0f, 0.98f, 0.90f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half + 0.5f) / (half - 2f);
                    float dy = (y - half + 0.5f) / (half - 2f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r <= 0.42f) tex.SetPixel(x, y, core);
                    else if (r <= 0.72f) tex.SetPixel(x, y, mid);
                    else if (r <= 0.94f) tex.SetPixel(x, y, outer);
                    else if (r <= 1.08f) tex.SetPixel(x, y, outline);
                    else tex.SetPixel(x, y, clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 46f);
        }
    }
}
