// ============================================================
// ObjectPool.cs — Simple component-based object pool
// Phase 1: Instantiate/Destroy (pool size = 0 means passthrough).
// Phase 2: Set poolSize > 0 in Inspector to enable true pooling.
// Systems that call Instantiate/Destroy today need NO changes —
// just replace those calls with ObjectPool.Spawn / ObjectPool.Recycle
// at that future point.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

namespace ZombieApocalypse.Utilities
{
    public class ObjectPool : MonoBehaviour
    {
        [Header("Pool Settings")]
        [SerializeField] private GameObject _prefab;
        [SerializeField] private int        _initialPoolSize = 0; // 0 = passthrough (Phase 1)
        [SerializeField] private Transform  _poolParent;          // optional container

        private readonly Queue<GameObject> _pool = new Queue<GameObject>();

        // ── Lifecycle ─────────────────────────────────────────

        private void Awake()
        {
            if (_poolParent == null) _poolParent = transform;

            for (int i = 0; i < _initialPoolSize; i++)
                ReturnToPool(CreateInstance());
        }

        // ── Public API ────────────────────────────────────────

        /// <summary>Get an instance from the pool, or Instantiate if empty.</summary>
        public GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            GameObject go;

            if (_pool.Count > 0)
            {
                go = _pool.Dequeue();
                go.transform.SetPositionAndRotation(position, rotation);
                go.SetActive(true);
            }
            else
            {
                go = Instantiate(_prefab, position, rotation, _poolParent);
            }

            return go;
        }

        /// <summary>Return an instance to the pool rather than Destroy-ing it.</summary>
        public void Recycle(GameObject go, float delay = 0f)
        {
            if (delay > 0f)
            {
                StartCoroutine(DelayedRecycle(go, delay));
                return;
            }

            ReturnToPool(go);
        }

        // ── Helpers ──────────────────────────────────────────

        private GameObject CreateInstance()
        {
            var go = Instantiate(_prefab, _poolParent);
            go.SetActive(false);
            return go;
        }

        private void ReturnToPool(GameObject go)
        {
            go.SetActive(false);
            go.transform.SetParent(_poolParent);
            _pool.Enqueue(go);
        }

        private System.Collections.IEnumerator DelayedRecycle(GameObject go, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (go != null) ReturnToPool(go);
        }
    }
}
