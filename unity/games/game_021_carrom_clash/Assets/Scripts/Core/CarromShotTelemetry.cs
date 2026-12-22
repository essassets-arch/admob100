using System;
using System.Collections.Generic;
using UnityEngine;

namespace Emperor.CarromClash.Core
{
    public struct CarromShotTelemetryRecord
    {
        public string MatchId;
        public string PlayerId;
        public int ShotSeq;
        public int TurnNumber;
        public long ClientSentAtMs;
        public int AckRttMs;
        public int AnimDurationMs;
        public int WsRttMs;
        public float MinFps;
        public float WorstFrameMs;
        public bool RolledBack;
        public bool WatchdogRecovered;
        public string Status;
    }

    /// <summary>
    /// Deterministic client shot-sync watchdog, error classification, and physics catch-up budget rules.
    /// Extracted for 100% deterministic EditMode verification alongside CarromClashApp & CarromTabletop3D.
    /// </summary>
    public static class CarromShotSyncPolicy
    {
        public const float PostAnimAckTimeoutSec = 3.0f;
        public const float MaxShotAckCeilingSec = 18.0f;
        public const float PendingShotMaxAgeSec = 4.0f;
        public const float PhysicsMaxFrameDeltaSec = 0.12f;
        public const int NormalMaxSubstepsPerFrame = 30;
        public const int FastTailMaxSubstepsPerFrame = 60;

        public static bool ShouldTriggerShotAckWatchdog(
            bool isOnlineMatch,
            bool localShotInFlight,
            bool isAnimating,
            float elapsedSinceSentSec,
            float elapsedSinceAnimDoneSec,
            int avgWsRttMs,
            out bool settledTimeout)
        {
            settledTimeout = false;
            if (!isOnlineMatch || !localShotInFlight) return false;

            if (elapsedSinceSentSec >= MaxShotAckCeilingSec)
            {
                return true;
            }

            if (isAnimating || elapsedSinceAnimDoneSec < 0f)
            {
                return false;
            }

            float rttSlackSec = avgWsRttMs > 0 ? Mathf.Clamp(avgWsRttMs / 1000f, 0f, 2.0f) : 0f;
            if (elapsedSinceAnimDoneSec >= PostAnimAckTimeoutSec + rttSlackSec)
            {
                settledTimeout = true;
                return true;
            }
            return false;
        }

        public static bool ShouldRollbackOnServerError(string msgType, string errorCode)
        {
            if (string.Equals(msgType, "SHOT_REJECTED", StringComparison.Ordinal)) return true;
            if (string.IsNullOrEmpty(errorCode)) return false;
            return string.Equals(errorCode, "NOT_YOUR_TURN", StringComparison.Ordinal)
                || string.Equals(errorCode, "SHOT_RATE_LIMIT", StringComparison.Ordinal)
                || string.Equals(errorCode, "WS_RATE_LIMITED", StringComparison.Ordinal)
                || string.Equals(errorCode, "ROOM_NOT_ACTIVE", StringComparison.Ordinal)
                || string.Equals(errorCode, "ROOM_EXPIRED", StringComparison.Ordinal);
        }

        public static int ComputePhysicsStepBudget(
            float unscaledDeltaTime,
            float currentAccumulator,
            float tailSpeedMultiplier,
            out float nextAccumulator)
        {
            float clampedDt = Mathf.Min(Mathf.Max(0f, unscaledDeltaTime), PhysicsMaxFrameDeltaSec);
            float mult = Mathf.Max(1f, tailSpeedMultiplier);
            float totalAccum = Math.Max(0f, currentAccumulator) + clampedDt * CarromEngine.SUBSTEPS_PER_SEC * mult;
            int cap = mult > 1.05f ? FastTailMaxSubstepsPerFrame : NormalMaxSubstepsPerFrame;
            int substeps = Mathf.Min(cap, Mathf.FloorToInt(totalAccum));
            nextAccumulator = Mathf.Max(0f, totalAccum - substeps);
            return substeps;
        }
    }

    /// <summary>
    /// Ring-buffered shot & frame-time diagnostics for detecting rollback & lag spikes on real devices.
    /// Zero allocation once warmed up; stores no credentials or tokens.
    /// </summary>
    public sealed class CarromShotTelemetry
    {
        private const int MaxEntries = 40;
        private readonly List<CarromShotTelemetryRecord> _records = new List<CarromShotTelemetryRecord>(MaxEntries);

        public int TotalOnlineShots { get; private set; }
        public int ConfirmedShots { get; private set; }
        public int RollbackCount { get; private set; }
        public int WatchdogCount { get; private set; }
        public int DisconnectedShotBlocks { get; private set; }
        public int SlowFrameHitches { get; private set; }
        public int LastShotRttMs { get; private set; }
        public int AvgShotRttMs { get; private set; }
        public float WorstFrameMsObserved { get; private set; }

        private int _activeIdx = -1;
        private float _shotWorstFrameMs = 0f;
        private float _shotMinFps = 60f;

        public IReadOnlyList<CarromShotTelemetryRecord> Records => _records;

        public void BeginShot(string matchId, string playerId, int shotSeq, int turnNumber, long clientSentAtMs, int wsRttMs)
        {
            TotalOnlineShots++;
            _shotWorstFrameMs = 0f;
            _shotMinFps = 120f;

            var rec = new CarromShotTelemetryRecord
            {
                MatchId = matchId ?? "",
                PlayerId = playerId ?? "",
                ShotSeq = shotSeq,
                TurnNumber = turnNumber,
                ClientSentAtMs = clientSentAtMs,
                AckRttMs = -1,
                AnimDurationMs = -1,
                WsRttMs = wsRttMs,
                MinFps = 60f,
                WorstFrameMs = 0f,
                RolledBack = false,
                WatchdogRecovered = false,
                Status = "IN_FLIGHT"
            };
            if (_records.Count >= MaxEntries)
            {
                _records.RemoveAt(0);
            }
            _records.Add(rec);
            _activeIdx = _records.Count - 1;
        }

        public void SampleActiveFrame(float unscaledDeltaTime)
        {
            if (unscaledDeltaTime <= 0.0001f) return;
            float ms = unscaledDeltaTime * 1000f;
            if (ms > WorstFrameMsObserved) WorstFrameMsObserved = ms;
            if (ms > 50f) SlowFrameHitches++;

            if (_activeIdx < 0 || _activeIdx >= _records.Count) return;
            if (ms > _shotWorstFrameMs) _shotWorstFrameMs = ms;
            float fps = 1000f / ms;
            if (fps < _shotMinFps) _shotMinFps = fps;
        }

        public void MarkAnimCompleted(int animDurationMs)
        {
            if (_activeIdx < 0 || _activeIdx >= _records.Count) return;
            CarromShotTelemetryRecord rec = _records[_activeIdx];
            rec.AnimDurationMs = animDurationMs;
            rec.MinFps = _shotMinFps < 120f ? _shotMinFps : 60f;
            rec.WorstFrameMs = _shotWorstFrameMs;
            _records[_activeIdx] = rec;
        }

        public void MarkAckConfirmed(int shotSeq, int rttMs, int wsRttMs)
        {
            ConfirmedShots++;
            if (rttMs > 0)
            {
                LastShotRttMs = rttMs;
                AvgShotRttMs = AvgShotRttMs <= 0 ? rttMs : Mathf.RoundToInt(AvgShotRttMs * 0.7f + rttMs * 0.3f);
            }
            int idx = FindBySeq(shotSeq);
            if (idx < 0) return;
            CarromShotTelemetryRecord rec = _records[idx];
            rec.AckRttMs = rttMs;
            rec.WsRttMs = wsRttMs;
            rec.Status = rec.WatchdogRecovered ? "CONFIRMED_RETRY" : "CONFIRMED";
            _records[idx] = rec;
        }

        public void MarkWatchdogRecovery(int shotSeq)
        {
            WatchdogCount++;
            int idx = FindBySeq(shotSeq);
            if (idx < 0) return;
            CarromShotTelemetryRecord rec = _records[idx];
            rec.WatchdogRecovered = true;
            rec.Status = "WATCHDOG_SYNC";
            _records[idx] = rec;
        }

        public void MarkRollback(int shotSeq, string reason)
        {
            RollbackCount++;
            int idx = FindBySeq(shotSeq);
            if (idx < 0) return;
            CarromShotTelemetryRecord rec = _records[idx];
            rec.RolledBack = true;
            rec.Status = string.IsNullOrEmpty(reason) ? "ROLLED_BACK" : "ROLLBACK:" + reason;
            _records[idx] = rec;
        }

        public void MarkDisconnectedBlock()
        {
            DisconnectedShotBlocks++;
        }

        public void Reset()
        {
            _records.Clear();
            _activeIdx = -1;
            TotalOnlineShots = 0;
            ConfirmedShots = 0;
            RollbackCount = 0;
            WatchdogCount = 0;
            DisconnectedShotBlocks = 0;
            SlowFrameHitches = 0;
            LastShotRttMs = 0;
            AvgShotRttMs = 0;
            WorstFrameMsObserved = 0f;
        }

        private int FindBySeq(int shotSeq)
        {
            for (int i = _records.Count - 1; i >= 0; i--)
            {
                if (_records[i].ShotSeq == shotSeq) return i;
            }
            return -1;
        }
    }
}
