using System;
using System.Text.Json;
using MAMO.Core;

namespace MAMO.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Console.WriteLine("=== MAMO: CHRONO BATTLEGROUND — Core System Tests (C# 9.0) ===");

            Run("HealthLogic: damage, invulnerability, heal, and death", TestHealthLogic);
            Run("WeaponLogic: fire rate, auto-reload, manual reload, ammo cap", TestWeaponLogic);
            Run("WeaponLogic: damage falloff, headshot multiplier, ADS spread", TestWeaponBallistics);
            Run("ChronoPowerLogic: activate, slow factor, drain, cooldown, recharge", TestChronoPower);
            Run("MatchLogic: offline Battle Royale kills, zone shrink, victory/defeat", TestMatchLogic);
            Run("BotTacticsLogic: patrol/chase/strafe/retreat/reload & chrono penalty", TestBotTactics);
            Run("SaveData: sanitize bounds and match result recording", TestSaveData);
            Run("GraphicsPresetConfig: Low/Balanced/High Android URP profiles", TestGraphicsPresets);
            Run("PoolBudget: prewarm, rent reuse, max cap, return tracking", TestPoolBudget);

            Console.WriteLine($"=== SUMMARY: {_passed} passed, {_failed} failed ===");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("  [PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("  [FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void AssertNear(float actual, float expected, float eps, string message)
        {
            if (Math.Abs(actual - expected) > eps)
            {
                throw new Exception($"{message} (expected {expected}, got {actual})");
            }
        }

        private static void TestHealthLogic()
        {
            var hp = new HealthLogic(120f, invulnerabilityDuration: 0.25f);
            bool died = false;
            hp.OnDied += _ => died = true;

            Assert(hp.ApplyDamage(30f, "Bot1"), "First damage should apply");
            AssertNear(hp.CurrentHealth, 90f, 0.01f, "HP after 30 dmg");
            Assert(!hp.ApplyDamage(30f, "Bot2"), "Invulnerability window should block immediate follow-up hit");

            hp.Tick(0.30f);
            AssertNear(hp.Heal(20f), 20f, 0.01f, "Heal 20 should restore 20");
            AssertNear(hp.CurrentHealth, 110f, 0.01f, "HP after heal");
            AssertNear(hp.Heal(50f), 10f, 0.01f, "Heal should clamp at max HP");

            Assert(hp.ApplyDamage(150f, "Bot1"), "Lethal hit should apply");
            Assert(hp.IsDead && died, "Actor should be dead after lethal hit");
            AssertNear(hp.Heal(50f), 0f, 0.01f, "Dead actor cannot heal");

            hp.Reset();
            Assert(!hp.IsDead && hp.CurrentHealth == 120f, "Reset restores full HP");
        }

        private static void TestWeaponLogic()
        {
            var w = new WeaponLogic(magazineCapacity: 3, startingReserve: 5, maxReserve: 10, roundsPerSecond: 10f, reloadDurationSeconds: 1.0f);
            bool reloadStarted = false;
            bool reloadDone = false;
            w.OnReloadStarted += () => reloadStarted = true;
            w.OnReloadCompleted += () => reloadDone = true;

            Assert(w.TryFire(), "Shot 1");
            Assert(!w.TryFire(), "Fire cooldown must block immediate second shot");
            w.Tick(0.11f);
            Assert(w.TryFire(), "Shot 2");
            w.Tick(0.11f);
            Assert(w.TryFire(), "Shot 3 (last in mag)");
            Assert(w.CurrentAmmo == 0 && w.IsReloading && reloadStarted, "Empty mag auto-starts reload");

            w.Tick(0.5f);
            AssertNear(w.ReloadProgress, 0.5f, 0.05f, "Reload halfway progress");
            w.Tick(0.6f);
            Assert(!w.IsReloading && reloadDone, "Reload completes");
            Assert(w.CurrentAmmo == 3 && w.ReserveAmmo == 2, "Reload loads 3 from 5 reserve leaving 2");

            Assert(w.AddReserveAmmo(20) == 8, "Reserve ammo caps cleanly at maxReserve=10");
        }

        private static void TestWeaponBallistics()
        {
            var w = new WeaponLogic(baseDamage: 20f, optimalRange: 25f, maxRange: 75f);
            AssertNear(w.ComputeDamageAtDistance(10f, false), 20f, 0.01f, "Optimal range full damage");
            AssertNear(w.ComputeDamageAtDistance(10f, true), 33f, 0.01f, "Headshot multiplier");
            AssertNear(w.ComputeDamageAtDistance(90f, false), 9f, 0.01f, "Max range falloff floor");
            Assert(w.ComputeSpreadAngle(true, false) < w.ComputeSpreadAngle(false, true), "ADS standing tighter than hipfire moving");
        }

        private static void TestChronoPower()
        {
            var c = new ChronoPowerLogic(maxEnergy: 100f, activationThreshold: 25f, drainPerSecond: 25f, rechargePerSecond: 10f, slowFactor: 0.25f, effectRadius: 20f, cooldownDuration: 1.5f);
            Assert(c.TryActivate(), "Chrono activates at full energy");
            AssertNear(c.GetTargetTimeScale(10f), 0.25f, 0.001f, "Enemy inside radius slowed to 0.25x");
            AssertNear(c.GetTargetTimeScale(30f), 1.0f, 0.001f, "Enemy outside radius unaffected");

            c.Tick(5.0f); // drains all 100 energy and deactivates
            Assert(!c.IsActive && c.Energy == 0f, "Chrono auto-deactivates when depleted");
            Assert(!c.TryActivate(), "Cannot reactivate during cooldown and low energy");

            c.Tick(3.0f); // cooldown finished, energy = 30
            Assert(c.CanActivate, "Ready to reactivate once cooldown ends and energy >= threshold");
        }

        private static void TestMatchLogic()
        {
            var m = new MatchLogic(totalBots: 3, initialZoneRadius: 56f, minZoneRadius: 10f, zoneShrinkDuration: 100f);
            m.StartMatch();
            Assert(m.Phase == MatchPhase.Active && m.AliveBots == 3, "Match starts Active with 3 bots");

            m.Tick(50f);
            AssertNear(m.CurrentZoneRadius, 33f, 0.1f, "Zone shrinks linearly halfway");
            Assert(m.IsOutsideZone(40f) && !m.IsOutsideZone(20f), "Zone boundary check");

            m.SetPaused(true);
            Assert(m.Phase == MatchPhase.Paused, "Pause works");
            m.Tick(20f);
            AssertNear(m.ElapsedSeconds, 50f, 0.01f, "Zone does not advance while paused");
            m.SetPaused(false);

            m.RegisterBotEliminated(true);
            m.RegisterBotEliminated(false);
            Assert(m.PlayerKills == 1 && m.AliveBots == 1, "Tracks player vs rival bot eliminations");

            m.RegisterBotEliminated(true);
            Assert(m.Phase == MatchPhase.Victory && m.PlayerPlacement == 1, "Victory triggers when 0 bots remain");

            // Defeat path
            m.StartMatch(2);
            m.RegisterPlayerEliminated();
            Assert(m.Phase == MatchPhase.Defeat && m.PlayerPlacement == 3, "Defeat placement = aliveBots + 1");
        }

        private static void TestBotTactics()
        {
            Assert(BotTacticsLogic.EvaluateState(false, false, 10f, 1f, false) == BotState.Patrol, "No target -> Patrol");
            Assert(BotTacticsLogic.EvaluateState(true, true, 12f, 1f, true) == BotState.Reload, "Reloading overrides combat");
            Assert(BotTacticsLogic.EvaluateState(true, true, 10f, 0.2f, false) == BotState.Retreat, "Low HP close -> Retreat");
            Assert(BotTacticsLogic.EvaluateState(true, true, 8f, 0.9f, false, 18f) == BotState.Strafe, "Close LOS -> Strafe");
            Assert(BotTacticsLogic.EvaluateState(true, true, 16f, 0.9f, false, 18f) == BotState.Combat, "Mid LOS -> Combat");
            Assert(BotTacticsLogic.EvaluateState(true, false, 24f, 0.9f, false, 18f, 36f) == BotState.Chase, "No LOS in detect range -> Chase");

            float normalSpeed = BotTacticsLogic.ComputeEffectiveMoveSpeed(5f, BotState.Chase, 1f);
            float slowSpeed = BotTacticsLogic.ComputeEffectiveMoveSpeed(5f, BotState.Chase, 0.25f);
            AssertNear(slowSpeed, normalSpeed * 0.25f, 0.001f, "Chrono slows bot movement");
            Assert(BotTacticsLogic.ComputeAccuracy(15f, 0.25f) < BotTacticsLogic.ComputeAccuracy(15f, 1f), "Chrono degrades bot tracking");
        }

        private static void TestSaveData()
        {
            var s = new SaveData { graphicsPreset = 99, masterVolume = -2f, aimSensitivity = 50f, targetFps = 120 };
            s.RecordMatchResult(kills: 6, survivalSeconds: 95.5f, won: true);
            Assert(s.graphicsPreset == (int)GraphicsQualityPreset.High, "Preset clamped");
            AssertNear(s.masterVolume, 0f, 0.001f, "Volume clamped");
            AssertNear(s.aimSensitivity, 3.0f, 0.001f, "Sensitivity clamped");
            Assert(s.matchesPlayed == 1 && s.matchesWon == 1 && s.bestKills == 6, "Match stats recorded");
            string json = JsonSerializer.Serialize(s, new JsonSerializerOptions { IncludeFields = true });
            Assert(json.Contains("bestKills"), "JSON serialization works");
        }

        private static void TestGraphicsPresets()
        {
            var low = GraphicsPresetConfig.GetProfile(GraphicsQualityPreset.Low);
            var bal = GraphicsPresetConfig.GetProfile(GraphicsQualityPreset.Balanced);
            var high = GraphicsPresetConfig.GetProfile(GraphicsQualityPreset.High);
            Assert(low.RenderScale < bal.RenderScale && bal.RenderScale < high.RenderScale, "Render scales monotonic");
            Assert(bal.TargetFps == 60 && low.TargetFps == 30, "Balanced targets 60fps, Low saves battery at 30fps");
        }

        private static void TestPoolBudget()
        {
            var pool = new PoolBudget("ChronoProjectile", initialCapacity: 2, maxCapacity: 3);
            pool.RecordPrewarm(2);
            Assert(pool.RecordRent(out bool reused1) && reused1, "Rent 1 reuses prewarmed");
            Assert(pool.RecordRent(out bool reused2) && reused2, "Rent 2 reuses prewarmed");
            Assert(pool.RecordRent(out bool reused3) && !reused3, "Rent 3 expands up to cap");
            Assert(!pool.RecordRent(out _), "Rent 4 blocked at maxCapacity=3");
            pool.RecordReturn();
            Assert(pool.IdleCount == 1 && pool.RecordRent(out bool reused4) && reused4, "Returned instance reused");
        }
    }
}
