using System.Collections.Generic;
using MAMO.Core;
using UnityEngine;

namespace MAMO.Pooling
{
    public interface IPoolable
    {
        void OnSpawnedFromPool();
        void OnReturnedToPool();
    }

    public sealed class PooledInstanceTag : MonoBehaviour
    {
        public string PoolKey { get; set; }
        public ObjectPoolManager Owner { get; set; }
    }

    /// <summary>
    /// Mobile-optimized GameObject pooler reducing GC spikes on mid-range Android devices.
    /// </summary>
    public sealed class ObjectPoolManager : MonoBehaviour
    {
        public static ObjectPoolManager Instance { get; private set; }

        private sealed class PoolEntry
        {
            public GameObject Prefab;
            public Transform Container;
            public Queue<GameObject> Idle = new Queue<GameObject>();
            public PoolBudget Budget;
        }

        private readonly Dictionary<string, PoolEntry> _pools = new Dictionary<string, PoolEntry>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void RegisterPool(string key, GameObject prefab, int initialCapacity, int maxCapacity)
        {
            if (string.IsNullOrEmpty(key) || prefab == null) return;
            if (_pools.ContainsKey(key)) return;

            GameObject containerObj = new GameObject("Pool_" + key);
            containerObj.transform.SetParent(transform, false);

            var entry = new PoolEntry
            {
                Prefab = prefab,
                Container = containerObj.transform,
                Budget = new PoolBudget(key, initialCapacity, maxCapacity)
            };

            _pools.Add(key, entry);

            for (int i = 0; i < initialCapacity; i++)
            {
                GameObject instance = CreateNewInstance(key, entry);
                instance.SetActive(false);
                entry.Idle.Enqueue(instance);
            }
            entry.Budget.RecordPrewarm(initialCapacity);
        }

        public GameObject Spawn(string key, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (!_pools.TryGetValue(key, out PoolEntry entry))
            {
                Debug.LogWarning("[ObjectPoolManager] Pool key not registered: " + key);
                return null;
            }

            if (!entry.Budget.RecordRent(out bool wasReused))
            {
                return null;
            }

            GameObject instance;
            if (wasReused && entry.Idle.Count > 0)
            {
                instance = entry.Idle.Dequeue();
            }
            else
            {
                instance = CreateNewInstance(key, entry);
            }

            if (instance == null) return null;

            Transform t = instance.transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);

            IPoolable[] hooks = instance.GetComponents<IPoolable>();
            for (int i = 0; i < hooks.Length; i++)
            {
                hooks[i].OnSpawnedFromPool();
            }

            return instance;
        }

        public void Despawn(GameObject instance)
        {
            if (instance == null) return;
            PooledInstanceTag tag = instance.GetComponent<PooledInstanceTag>();
            if (tag == null || string.IsNullOrEmpty(tag.PoolKey) || !_pools.TryGetValue(tag.PoolKey, out PoolEntry entry))
            {
                Destroy(instance);
                return;
            }

            if (!instance.activeSelf) return;

            IPoolable[] hooks = instance.GetComponents<IPoolable>();
            for (int i = 0; i < hooks.Length; i++)
            {
                hooks[i].OnReturnedToPool();
            }

            instance.SetActive(false);
            instance.transform.SetParent(entry.Container, false);
            entry.Idle.Enqueue(instance);
            entry.Budget.RecordReturn();
        }

        private GameObject CreateNewInstance(string key, PoolEntry entry)
        {
            GameObject instance = Instantiate(entry.Prefab, entry.Container);
            instance.name = key + "_" + entry.Budget.TotalCreated;
            PooledInstanceTag tag = instance.GetComponent<PooledInstanceTag>();
            if (tag == null)
            {
                tag = instance.AddComponent<PooledInstanceTag>();
            }
            tag.PoolKey = key;
            tag.Owner = this;
            return instance;
        }
    }
}
