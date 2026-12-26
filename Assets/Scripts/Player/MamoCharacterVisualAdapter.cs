using UnityEngine;

namespace MAMO.Player
{
    /// <summary>
    /// Connects the authentic MAMO 3D character asset (when provided at Assets/Resources/MAMO_Hero)
    /// to gameplay sockets without ever substituting a random character or blocky cube model.
    /// </summary>
    public sealed class MamoCharacterVisualAdapter : MonoBehaviour
    {
        [Header("Asset Slot Status")]
        [SerializeField] private bool isUsingAwaitingAssetRig = true;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform weaponHandSocket;
        [SerializeField] private Transform chronoAuraSocket;
        [SerializeField] private Animator characterAnimator;

        public bool IsUsingAwaitingAssetRig => isUsingAwaitingAssetRig;
        public Transform WeaponHandSocket => weaponHandSocket;
        public Transform ChronoAuraSocket => chronoAuraSocket;
        public Animator CharacterAnimator => characterAnimator;

        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");

        public void ConfigureSockets(Transform root, Transform weaponSocket, Transform auraSocket, bool awaitingAsset)
        {
            visualRoot = root;
            weaponHandSocket = weaponSocket;
            chronoAuraSocket = auraSocket;
            isUsingAwaitingAssetRig = awaitingAsset;
            characterAnimator = root != null ? root.GetComponentInChildren<Animator>() : null;
        }

        public void TryLoadAuthenticModelFromResources()
        {
            GameObject mamoPrefab = Resources.Load<GameObject>("MAMO_Hero");
            if (mamoPrefab == null)
            {
                Debug.Log("[MAMO] No Resources/MAMO_Hero prefab detected yet; keeping neutral holographic humanoid rig until authentic MAMO model is provided.");
                return;
            }

            if (visualRoot != null)
            {
                Destroy(visualRoot.gameObject);
            }

            GameObject instance = Instantiate(mamoPrefab, transform);
            instance.name = "MAMO_AuthenticVisual";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;

            visualRoot = instance.transform;
            characterAnimator = instance.GetComponentInChildren<Animator>();
            isUsingAwaitingAssetRig = false;

            if (characterAnimator != null && characterAnimator.isHuman)
            {
                Transform rightHand = characterAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                if (rightHand != null && weaponHandSocket != null)
                {
                    weaponHandSocket.SetParent(rightHand, false);
                    weaponHandSocket.localPosition = new Vector3(0.02f, 0.04f, 0.08f);
                }

                Transform chest = characterAnimator.GetBoneTransform(HumanBodyBones.Chest);
                if (chest != null && chronoAuraSocket != null)
                {
                    chronoAuraSocket.SetParent(chest, false);
                    chronoAuraSocket.localPosition = Vector3.zero;
                }
            }
        }

        public void UpdateLocomotion(float normalizedSpeed, bool isGrounded, bool isAiming)
        {
            if (characterAnimator != null && characterAnimator.runtimeAnimatorController != null)
            {
                characterAnimator.SetFloat(MoveSpeedHash, normalizedSpeed, 0.08f, Time.deltaTime);
                characterAnimator.SetBool(IsGroundedHash, isGrounded);
                characterAnimator.SetBool(IsAimingHash, isAiming);
            }
            else if (visualRoot != null && isUsingAwaitingAssetRig)
            {
                // Subtle procedural hover/stride lean on the neutral holographic rig.
                float targetBob = isGrounded ? Mathf.Sin(Time.time * (normalizedSpeed > 0.1f ? 9.5f : 2.2f)) * (normalizedSpeed > 0.1f ? 0.04f : 0.015f) : 0.04f;
                Vector3 localPos = visualRoot.localPosition;
                localPos.y = Mathf.Lerp(localPos.y, targetBob, Time.deltaTime * 10f);
                visualRoot.localPosition = localPos;
            }
        }
    }
}
