using System;

namespace MAMO.Core
{
    /// <summary>
    /// Tracks capacity, active instances, reuse efficiency, and cap enforcement for object pools.
    /// </summary>
    public sealed class PoolBudget
    {
        public string PoolKey { get; }
        public int InitialCapacity { get; }
        public int MaxCapacity { get; }
        public int TotalCreated { get; private set; }
        public int ActiveCount { get; private set; }
        public int ReuseHits { get; private set; }
        public int IdleCount => Math.Max(0, TotalCreated - ActiveCount);
        public bool CanCreateMore => TotalCreated < MaxCapacity;

        public PoolBudget(string poolKey, int initialCapacity, int maxCapacity)
        {
            PoolKey = poolKey ?? "UnnamedPool";
            InitialCapacity = Math.Max(0, initialCapacity);
            MaxCapacity = Math.Max(InitialCapacity, maxCapacity);
        }

        public void RecordPrewarm(int count)
        {
            TotalCreated = Math.Min(MaxCapacity, TotalCreated + Math.Max(0, count));
        }

        public bool RecordRent(out bool wasReused)
        {
            if (IdleCount > 0)
            {
                ActiveCount++;
                ReuseHits++;
                wasReused = true;
                return true;
            }

            if (CanCreateMore)
            {
                TotalCreated++;
                ActiveCount++;
                wasReused = false;
                return true;
            }

            wasReused = false;
            return false;
        }

        public void RecordReturn()
        {
            if (ActiveCount > 0)
            {
                ActiveCount--;
            }
        }
    }
}
