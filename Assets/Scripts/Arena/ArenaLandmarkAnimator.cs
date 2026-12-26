using UnityEngine;

namespace MAMO.Arena
{
    /// <summary>
    /// Subtle continuous rotation/pulse for the central Chrono Spire landmark.
    /// </summary>
    public sealed class ArenaLandmarkAnimator : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 6.5f;

        private void Update()
        {
            transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.Self);
        }
    }
}
