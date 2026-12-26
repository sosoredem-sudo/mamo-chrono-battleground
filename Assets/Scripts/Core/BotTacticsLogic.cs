namespace MAMO.Core
{
    public enum BotState
    {
        Patrol,
        Chase,
        Combat,
        Strafe,
        Retreat,
        Reload
    }

    /// <summary>
    /// Pure C# tactical decision rules for offline AI Battle Royale combat bots.
    /// </summary>
    public static class BotTacticsLogic
    {
        public static BotState EvaluateState(
            bool hasTarget,
            bool hasLineOfSight,
            float distanceToTarget,
            float healthNormalized,
            bool isReloading,
            float preferredCombatRange = 18f,
            float detectionRange = 36f)
        {
            if (isReloading) return BotState.Reload;
            if (!hasTarget) return BotState.Patrol;

            if (healthNormalized <= 0.25f && hasLineOfSight && distanceToTarget < preferredCombatRange * 0.9f)
            {
                return BotState.Retreat;
            }

            if (hasLineOfSight && distanceToTarget <= preferredCombatRange)
            {
                return distanceToTarget <= preferredCombatRange * 0.6f
                    ? BotState.Strafe
                    : BotState.Combat;
            }

            if (distanceToTarget <= detectionRange)
            {
                return BotState.Chase;
            }

            return BotState.Patrol;
        }

        public static float ComputeAccuracy(float distanceToTarget, float chronoTimeScale)
        {
            float baseAcc = distanceToTarget <= 12f ? 0.72f
                : distanceToTarget <= 24f ? 0.52f
                : 0.34f;
            // Slowed bots track slightly worse under Chrono distortion.
            float chronoPenalty = chronoTimeScale < 0.99f ? 0.72f : 1f;
            return baseAcc * chronoPenalty;
        }

        public static float ComputeEffectiveMoveSpeed(float baseSpeed, BotState state, float chronoTimeScale)
        {
            float stateMult = state switch
            {
                BotState.Patrol => 0.62f,
                BotState.Chase => 1.0f,
                BotState.Strafe => 0.78f,
                BotState.Combat => 0.45f,
                BotState.Retreat => 1.08f,
                BotState.Reload => 0.55f,
                _ => 0.6f
            };
            return baseSpeed * stateMult * chronoTimeScale;
        }
    }
}
