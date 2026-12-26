using UnityEngine;

namespace MAMO.Pooling
{
    /// <summary>
    /// Registers Battle Arena object pools on scene start for zero-spike combat.
    /// </summary>
    public sealed class PoolBootstrap : MonoBehaviour
    {
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private GameObject hitSparkPrefab;
        [SerializeField] private GameObject muzzleFlashPrefab;
        [SerializeField] private GameObject eliminationBurstPrefab;
        [SerializeField] private GameObject botPrefab;
        [SerializeField] private GameObject medKitPrefab;
        [SerializeField] private GameObject ammoPrefab;

        public void ConfigurePrefabs(
            GameObject projectile,
            GameObject hitSpark,
            GameObject muzzleFlash,
            GameObject elimBurst,
            GameObject bot,
            GameObject medKit,
            GameObject ammo)
        {
            projectilePrefab = projectile;
            hitSparkPrefab = hitSpark;
            muzzleFlashPrefab = muzzleFlash;
            eliminationBurstPrefab = elimBurst;
            botPrefab = bot;
            medKitPrefab = medKit;
            ammoPrefab = ammo;
        }

        private void Awake()
        {
            ObjectPoolManager pool = ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance
                : FindObjectOfType<ObjectPoolManager>();

            if (pool == null)
            {
                GameObject go = new GameObject("ObjectPoolManager");
                pool = go.AddComponent<ObjectPoolManager>();
            }

            if (projectilePrefab != null) pool.RegisterPool("ChronoProjectile", projectilePrefab, 36, 96);
            if (hitSparkPrefab != null) pool.RegisterPool("HitSpark", hitSparkPrefab, 20, 48);
            if (muzzleFlashPrefab != null) pool.RegisterPool("MuzzleFlash", muzzleFlashPrefab, 12, 24);
            if (eliminationBurstPrefab != null) pool.RegisterPool("EliminationBurst", eliminationBurstPrefab, 6, 16);
            if (botPrefab != null) pool.RegisterPool("ChronoBot", botPrefab, 12, 16);
            if (medKitPrefab != null) pool.RegisterPool("MedKitPickup", medKitPrefab, 8, 16);
            if (ammoPrefab != null) pool.RegisterPool("AmmoPickup", ammoPrefab, 8, 16);
        }
    }
}
