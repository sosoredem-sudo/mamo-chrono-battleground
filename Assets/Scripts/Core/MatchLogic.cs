using System;

namespace MAMO.Core
{
    public enum MatchPhase
    {
        Warmup,
        Active,
        Paused,
        Victory,
        Defeat
    }

    /// <summary>
    /// Pure C# offline Battle Royale match state, enemy counter, kills, and shrinking Chrono Zone.
    /// </summary>
    public sealed class MatchLogic
    {
        public int TotalBots { get; private set; }
        public int AliveBots { get; private set; }
        public int PlayerKills { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public float InitialZoneRadius { get; }
        public float MinZoneRadius { get; }
        public float ZoneShrinkDuration { get; }
        public float CurrentZoneRadius { get; private set; }
        public float ZoneDamagePerSecond { get; private set; }
        public MatchPhase Phase { get; private set; } = MatchPhase.Warmup;
        public bool IsFinished => Phase == MatchPhase.Victory || Phase == MatchPhase.Defeat;
        public int PlayerPlacement => Phase == MatchPhase.Victory ? 1 : AliveBots + 1;

        public event Action<MatchPhase> OnPhaseChanged;
        public event Action<int, int> OnCountsChanged; // playerKills, aliveBots

        public MatchLogic(
            int totalBots = 11,
            float initialZoneRadius = 56f,
            float minZoneRadius = 10f,
            float zoneShrinkDuration = 210f)
        {
            TotalBots = Math.Max(1, totalBots);
            AliveBots = TotalBots;
            InitialZoneRadius = Math.Max(15f, initialZoneRadius);
            MinZoneRadius = Math.Clamp(minZoneRadius, 3f, InitialZoneRadius - 1f);
            ZoneShrinkDuration = Math.Max(30f, zoneShrinkDuration);
            CurrentZoneRadius = InitialZoneRadius;
            ZoneDamagePerSecond = 2f;
        }

        public void StartMatch(int totalBots = -1)
        {
            if (totalBots > 0) TotalBots = totalBots;
            AliveBots = TotalBots;
            PlayerKills = 0;
            ElapsedSeconds = 0f;
            CurrentZoneRadius = InitialZoneRadius;
            ZoneDamagePerSecond = 2f;
            SetPhase(MatchPhase.Active);
            OnCountsChanged?.Invoke(PlayerKills, AliveBots);
        }

        public void SetPaused(bool paused)
        {
            if (IsFinished) return;
            if (paused && Phase == MatchPhase.Active)
            {
                SetPhase(MatchPhase.Paused);
            }
            else if (!paused && Phase == MatchPhase.Paused)
            {
                SetPhase(MatchPhase.Active);
            }
        }

        public void Tick(float deltaTime)
        {
            if (Phase != MatchPhase.Active) return;

            ElapsedSeconds += Math.Max(0f, deltaTime);
            float t = Math.Clamp(ElapsedSeconds / ZoneShrinkDuration, 0f, 1f);
            CurrentZoneRadius = InitialZoneRadius + (MinZoneRadius - InitialZoneRadius) * t;
            ZoneDamagePerSecond = 2f + 10f * t;
        }

        public bool IsOutsideZone(float distanceFromCenter)
        {
            return distanceFromCenter > CurrentZoneRadius;
        }

        public void RegisterBotEliminated(bool killedByPlayer)
        {
            if (Phase != MatchPhase.Active || AliveBots <= 0) return;

            AliveBots--;
            if (killedByPlayer)
            {
                PlayerKills++;
            }

            OnCountsChanged?.Invoke(PlayerKills, AliveBots);

            if (AliveBots == 0)
            {
                SetPhase(MatchPhase.Victory);
            }
        }

        public void RegisterPlayerEliminated()
        {
            if (IsFinished) return;
            SetPhase(MatchPhase.Defeat);
        }

        private void SetPhase(MatchPhase next)
        {
            if (Phase == next) return;
            Phase = next;
            OnPhaseChanged?.Invoke(next);
        }
    }
}
