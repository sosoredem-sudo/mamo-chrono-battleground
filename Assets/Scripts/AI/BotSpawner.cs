using MAMO.Pooling;
using UnityEngine;
using UnityEngine.AI;

namespace MAMO.AI
{
    /// <summary>
    /// Spawns pooled AI Chrono-Bots around the Battle Arena ring on valid NavMesh points.
    /// </summary>
    public sealed class BotSpawner : MonoBehaviour
    {
        [SerializeField] private string botPoolKey = "ChronoBot";
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private float arenaRadius = 52f;

        public void Configure(Transform[] points, float radius)
        {
            spawnPoints = points;
            arenaRadius = radius;
        }

        public int SpawnWave(int count)
        {
            if (ObjectPoolManager.Instance == null)
            {
                Debug.LogError("[BotSpawner] ObjectPoolManager is missing.");
                return 0;
            }

            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = GetSpawnPosition(i, count);
                Quaternion rot = Quaternion.LookRotation(-pos.normalized, Vector3.up);
                GameObject botObj = ObjectPoolManager.Instance.Spawn(botPoolKey, pos, rot);
                if (botObj == null) continue;

                EnemyBotController bot = botObj.GetComponent<EnemyBotController>();
                if (bot != null)
                {
                    Transform muzzle = botObj.transform.Find("MuzzlePoint");
                    bot.InitializeBot("ChronoBot_" + (i + 1), arenaRadius, muzzle);
                }
                spawned++;
            }

            return spawned;
        }

        public void DespawnAllActiveBots()
        {
            if (ObjectPoolManager.Instance == null) return;
            var snapshot = EnemyBotController.ActiveBots.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i] != null && snapshot[i].gameObject.activeSelf)
                {
                    ObjectPoolManager.Instance.Despawn(snapshot[i].gameObject);
                }
            }
            EnemyBotController.ActiveBots.Clear();
        }

        private Vector3 GetSpawnPosition(int index, int total)
        {
            Vector3 desired;
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                desired = spawnPoints[index % spawnPoints.Length].position;
            }
            else
            {
                float angle = (index / (float)Mathf.Max(1, total)) * Mathf.PI * 2f;
                float radius = arenaRadius * 0.72f;
                desired = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            {
                return hit.position;
            }
            return desired;
        }
    }
}
