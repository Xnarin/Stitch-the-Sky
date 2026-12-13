using UnityEngine;

namespace MagicalGirl2D
{
    /// <summary>
    /// Defines a 2.5D Intersection / Side-Alley Depth Zone where the player can walk along the Z axis (W/S)
    /// into the 3D city alley while the camera smoothly orbits to look down the alleyway!
    /// </summary>
    public class AlleyDepthZone : MonoBehaviour
    {
        [Header("Corridor Bounds (World Space)")]
        public float minX = 1.1f;
        public float maxX = 4.3f;
        public float minZ = 0.0f;
        public float maxZ = 12.6f;
        public float maxAllowedY = 2.8f;

        [Header("Camera Orbit Settings")]
        [Tooltip("When true, camera smoothly shifts to 2.5D angled perspective immediately upon entering X bounds (great for Neon Skybridges!).")]
        public bool autoShiftOnHorizontalEntry = false;
        [Tooltip("Target camera Y-rotation (degrees) when fully inside the alley (kept clear of alley side walls!).")]
        public float alleyCameraYawDeg = -9f;
        [Tooltip("Camera pitch (degrees) while inside the alley.")]
        public float alleyCameraPitchDeg = 14.5f;
        [Tooltip("Camera distance behind player while inside the alley.")]
        public float alleyCameraDistance = 7.0f;
        [Tooltip("Wider FOV inside alley for dramatic 3D corridor perspective shift!")]
        public float alleyCameraFov = 36f;

        public bool ContainsEntrance(Vector3 playerPos)
        {
            return playerPos.x >= minX && playerPos.x <= maxX &&
                   playerPos.z >= (minZ - 0.35f) && playerPos.z <= (maxZ + 0.35f) &&
                   playerPos.y <= maxAllowedY;
        }

        public bool IsDeepInside(Vector3 playerPos)
        {
            if (autoShiftOnHorizontalEntry && playerPos.x >= minX && playerPos.x <= maxX && playerPos.y <= maxAllowedY)
            {
                return true;
            }
            return playerPos.z > (minZ + 0.45f) && playerPos.x >= (minX - 0.4f) && playerPos.x <= (maxX + 0.4f);
        }

        /// <summary>
        /// Normalized 0..1 blend of how far into the alley/2.5D bridge the player has stepped.
        /// </summary>
        public float GetCameraOrbitBlend(Vector3 playerPos)
        {
            if (playerPos.x < minX - 1.2f || playerPos.x > maxX + 1.2f) return 0f;
            if (autoShiftOnHorizontalEntry)
            {
                float xBlendIn = Mathf.Clamp01((playerPos.x - (minX - 1.0f)) / 2.2f);
                float xBlendOut = Mathf.Clamp01(((maxX + 1.0f) - playerPos.x) / 2.2f);
                float horizBlend = Mathf.Min(xBlendIn, xBlendOut);
                float zBonus = Mathf.Clamp01((playerPos.z - 0.15f) / 1.8f);
                return Mathf.Clamp01(Mathf.Max(horizBlend * 0.85f, zBonus));
            }
            return Mathf.Clamp01((playerPos.z - 0.25f) / 2.75f);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.45f, 0.85f, 1f, 0.35f);
            Vector3 ctr = new Vector3((minX + maxX) * 0.5f, 1.0f, (minZ + maxZ) * 0.5f);
            Vector3 sz = new Vector3(maxX - minX, 2.0f, maxZ - minZ);
            Gizmos.DrawWireCube(ctr, sz);
        }
    }
}
