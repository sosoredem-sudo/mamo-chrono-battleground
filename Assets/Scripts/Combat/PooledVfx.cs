using MAMO.Pooling;
using UnityEngine;

namespace MAMO.Combat
{
    /// <summary>
    /// Auto-returning pooled visual burst (hit sparks, muzzle flashes, elimination bursts).
    /// </summary>
    public sealed class PooledVfx : MonoBehaviour, IPoolable
    {
        [SerializeField] private float lifetime = 0.28f;
        [SerializeField] private float startScale = 0.22f;
        [SerializeField] private float endScale = 0.9f;

        private float _elapsed;
        private bool _playing;

        public void OnSpawnedFromPool()
        {
            _elapsed = 0f;
            _playing = true;
            transform.localScale = Vector3.one * startScale;
        }

        public void OnReturnedToPool()
        {
            _playing = false;
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, lifetime));
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);

            if (t >= 1f)
            {
                _playing = false;
                if (ObjectPoolManager.Instance != null)
                {
                    ObjectPoolManager.Instance.Despawn(gameObject);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
