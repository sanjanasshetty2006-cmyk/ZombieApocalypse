// ============================================================
// Utils.cs — Shared stateless utility functions
// No MonoBehaviour. No dependencies. Pure static helpers.
// ============================================================

using UnityEngine;

namespace ZombieApocalypse.Utilities
{
    public static class MathUtils
    {
        /// <summary>Remap value from one range to another.</summary>
        public static float Remap(float value, float inMin, float inMax,
                                               float outMin, float outMax)
        {
            if (Mathf.Approximately(inMax - inMin, 0f)) return outMin;
            return outMin + (value - inMin) / (inMax - inMin) * (outMax - outMin);
        }

        /// <summary>Random point on NavMesh within radius of origin.</summary>
        public static bool RandomNavMeshPoint(Vector3 origin, float radius,
                                              out Vector3 result)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 candidate = origin + Random.insideUnitSphere * radius;
                if (UnityEngine.AI.NavMesh.SamplePosition(
                        candidate, out UnityEngine.AI.NavMeshHit hit, radius, -1))
                {
                    result = hit.position;
                    return true;
                }
            }
            result = origin;
            return false;
        }

        /// <summary>True if position is within camera frustum + margin.</summary>
        public static bool IsVisibleToCamera(Camera cam, Vector3 worldPos, float margin = 0f)
        {
            Vector3 vp = cam.WorldToViewportPoint(worldPos);
            return vp.z > 0f
                && vp.x > -margin && vp.x < 1f + margin
                && vp.y > -margin && vp.y < 1f + margin;
        }
    }

    public static class StringUtils
    {
        /// <summary>Formats seconds as MM:SS string.</summary>
        public static string FormatTime(float totalSeconds)
        {
            int t = Mathf.FloorToInt(totalSeconds);
            return $"{t / 60:00}:{t % 60:00}";
        }

        /// <summary>Formats a large number with k/M suffix (e.g. 1500 → "1.5k").</summary>
        public static string FormatNumber(int value)
        {
            if (value >= 1_000_000) return $"{value / 1_000_000f:0.#}M";
            if (value >= 1_000)     return $"{value / 1_000f:0.#}k";
            return value.ToString();
        }
    }
}
