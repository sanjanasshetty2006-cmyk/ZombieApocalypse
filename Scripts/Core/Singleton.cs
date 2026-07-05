// ============================================================
// Singleton.cs — Generic persistent singleton base class
// All game managers inherit from this.
// Ensures exactly one instance persists across scene loads.
// ============================================================

using UnityEngine;

namespace ZombieApocalypse.Core
{
    /// <summary>
    /// Persistent singleton MonoBehaviour.
    /// Survives scene loads. Only one instance ever exists.
    /// </summary>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T _instance;
        private static bool _applicationIsQuitting = false;

        public static T Instance
        {
            get
            {
                if (_applicationIsQuitting)
                {
                    Debug.LogWarning($"[Singleton] Instance of {typeof(T)} already destroyed. Returning null.");
                    return null;
                }

                if (_instance == null)
                {
                    _instance = FindObjectOfType<T>();

                    if (_instance == null)
                    {
                        var go = new GameObject($"[{typeof(T).Name}]");
                        _instance = go.AddComponent<T>();
                        DontDestroyOnLoad(go);
                    }
                }

                return _instance;
            }
        }

        protected virtual void Awake()
        {
            if (_instance == null)
            {
                _instance = this as T;
                DontDestroyOnLoad(gameObject);
                OnInitialize();
            }
            else if (_instance != this)
            {
                Debug.LogWarning($"[Singleton] Duplicate {typeof(T).Name} found. Destroying duplicate.");
                Destroy(gameObject);
            }
        }

        /// <summary>Called once on the first and only valid instance. Override for initialization logic.</summary>
        protected virtual void OnInitialize() { }

        protected virtual void OnApplicationQuit()
        {
            _applicationIsQuitting = true;
        }
    }
}
