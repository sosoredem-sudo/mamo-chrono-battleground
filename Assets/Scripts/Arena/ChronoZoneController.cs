using MAMO.Combat;
using UnityEngine;

namespace MAMO.Arena
{
    /// <summary>
    /// Visualizes the shrinking Battle Royale Chrono Zone perimeter ring and applies
    /// periodic zone damage to any actor standing outside the safe boundary.
    /// </summary>
    public sealed class ChronoZoneController : MonoBehaviour
    {
        [SerializeField] private LineRenderer ringRenderer;
        [SerializeField] private int segments = 64;
        [SerializeField] private float ringHeight = 1.6f;

        private float _damageTickTimer;

        private void Awake()
        {
            if (ringRenderer == null)
            {
                ringRenderer = GetComponent<LineRenderer>();
            }
            if (ringRenderer != null)
            {
                ringRenderer.loop = true;
                ringRenderer.useWorldSpace = true;
                ringRenderer.positionCount = segments;
            }
        }

        public void UpdateZoneVisual(float radius)
        {
            if (ringRenderer == null) return;
            if (ringRenderer.positionCount != segments) ringRenderer.positionCount = segments;

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 pt = new Vector3(Mathf.Cos(angle) * radius, ringHeight, Mathf.Sin(angle) * radius);
                ringRenderer.SetPosition(i, pt);
            }
        }

        public void TickZoneDamage(float radius, float dps, Transform playerTransform)
        {
            _damageTickTimer += Time.deltaTime;
            if (_damageTickTimer < 0.75f) return;
            float appliedDamage = dps * _damageTickTimer;
            _damageTickTimer = 0f;

            if (playerTransform != null)
            {
                float flatDist = new Vector2(playerTransform.position.x, playerTransform.position.z).magnitude;
                if (flatDist > radius)
                {
                    DamageableActor playerActor = playerTransform.GetComponent<DamageableActor>();
                    playerActor?.TakeDamage(appliedDamage, "ChronoZone");
                }
            }
        }
    }
}
