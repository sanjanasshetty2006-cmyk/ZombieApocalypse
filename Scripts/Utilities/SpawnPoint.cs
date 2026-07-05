// ============================================================
// SpawnPoint.cs — Marker component for enemy/player spawn locations
// Place on empty GameObjects tagged "SpawnPoint" or "Respawn" in any level scene.
// LevelManager finds these via tag at scene load.
// ============================================================

using UnityEngine;

namespace ZombieApocalypse.Utilities
{
    public enum SpawnPointType
    {
        EnemySpawn,
        PlayerRespawn
    }

    /// <summary>
    /// Visual/editor marker for spawn locations. Functionally, systems
    /// locate spawn points via GameObject tags ("SpawnPoint", "Respawn"),
    /// but this component documents intent and gives a Gizmo in-editor.
    /// </summary>
    public class SpawnPoint : MonoBehaviour
    {
        [SerializeField] private SpawnPointType _type = SpawnPointType.EnemySpawn;
        public SpawnPointType Type => _type;

        private void OnDrawGizmos()
        {
            Gizmos.color = _type == SpawnPointType.EnemySpawn ? Color.red : Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 1.5f);
        }
    }
}
