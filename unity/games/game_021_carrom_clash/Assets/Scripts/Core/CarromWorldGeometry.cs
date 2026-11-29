using System;
using UnityEngine;

namespace Emperor.CarromClash.Core
{
    public struct CarromBaselineSpec
    {
        public int Seat;
        public string Name;
        public bool IsHorizontal;
        public long FixedMicro;
        public long MinMicro;
        public long MaxMicro;
        public long EndCircleRadiusMicro;
    }

    public struct CarromPocketSpec
    {
        public int Id;
        public string Name;
        public long XMicro;
        public long YMicro;
        public long CaptureRadiusMicro;
        public long RimLipRadiusMicro;
    }

    public struct CarromPocketDropSample
    {
        public Vector3 Position;
        public float Scale;
        public float Alpha;
        public int StageIndex; // 1 = rim-lip roll, 2 = tilted gravity sink, 3 = deep net fade
    }

    /// <summary>
    /// Single-Source Mathematical WorldGeometry for Carrom Clash (#021).
    /// Mirrored 1:1 with TypeScript `packages/ess-game-shared/src/geometry/carrom.geometry.ts`
    /// and `CarromEngine`. All art, baselines, pockets, 3D world projections, debug wireframes,
    /// and 3-stage pocket drop animations MUST read exclusively from this class.
    /// </summary>
    public static class CarromWorldGeometry
    {
        public const long MicroScale = 1_000_000L;
        public const float IcfBoardMm = 740f;
        public const float UnityBoardOuterSpan = 10.0f;
        public const float UnityPlayfieldSpan = 8.44f;
        public const float HalfWallNorm = 0.468f;

        public const long BoardHalfMicro = 500_000L;
        public const long BoardCenterXMicro = 0L;
        public const long BoardCenterYMicro = 0L;

        public const long PuckRadiusMicro = 24_000L;
        public const long QueenRadiusMicro = 24_000L;
        public const long StrikerRadiusMicro = 31_000L;

        public const long BaselineCoordMicro = 345_000L;
        public const long BaselineHalfSpanMicro = 285_000L;
        public const long BaselineEndCircleMicro = 22_000L;

        public const long PocketOffsetMicro = 456_000L;
        public const long PocketCaptureRadiusMicro = 44_000L;
        public const long PocketRimLipRadiusMicro = 56_000L;
        public const float PocketDropDurationSec = 0.28f; // 280ms 3-stage drop — NEVER 0ms instant vanish!

        public static readonly CarromBaselineSpec[] Baselines =
        {
            new CarromBaselineSpec { Seat = 0, Name = "SOUTH", IsHorizontal = true,  FixedMicro = -BaselineCoordMicro, MinMicro = -BaselineHalfSpanMicro, MaxMicro = BaselineHalfSpanMicro, EndCircleRadiusMicro = BaselineEndCircleMicro },
            new CarromBaselineSpec { Seat = 1, Name = "EAST",  IsHorizontal = false, FixedMicro =  BaselineCoordMicro, MinMicro = -BaselineHalfSpanMicro, MaxMicro = BaselineHalfSpanMicro, EndCircleRadiusMicro = BaselineEndCircleMicro },
            new CarromBaselineSpec { Seat = 2, Name = "NORTH", IsHorizontal = true,  FixedMicro =  BaselineCoordMicro, MinMicro = -BaselineHalfSpanMicro, MaxMicro = BaselineHalfSpanMicro, EndCircleRadiusMicro = BaselineEndCircleMicro },
            new CarromBaselineSpec { Seat = 3, Name = "WEST",  IsHorizontal = false, FixedMicro = -BaselineCoordMicro, MinMicro = -BaselineHalfSpanMicro, MaxMicro = BaselineHalfSpanMicro, EndCircleRadiusMicro = BaselineEndCircleMicro }
        };

        public static readonly CarromPocketSpec[] Pockets =
        {
            new CarromPocketSpec { Id = 0, Name = "BOTTOM_LEFT",  XMicro = -PocketOffsetMicro, YMicro = -PocketOffsetMicro, CaptureRadiusMicro = PocketCaptureRadiusMicro, RimLipRadiusMicro = PocketRimLipRadiusMicro },
            new CarromPocketSpec { Id = 1, Name = "BOTTOM_RIGHT", XMicro =  PocketOffsetMicro, YMicro = -PocketOffsetMicro, CaptureRadiusMicro = PocketCaptureRadiusMicro, RimLipRadiusMicro = PocketRimLipRadiusMicro },
            new CarromPocketSpec { Id = 2, Name = "TOP_RIGHT",    XMicro =  PocketOffsetMicro, YMicro =  PocketOffsetMicro, CaptureRadiusMicro = PocketCaptureRadiusMicro, RimLipRadiusMicro = PocketRimLipRadiusMicro },
            new CarromPocketSpec { Id = 3, Name = "TOP_LEFT",     XMicro = -PocketOffsetMicro, YMicro =  PocketOffsetMicro, CaptureRadiusMicro = PocketCaptureRadiusMicro, RimLipRadiusMicro = PocketRimLipRadiusMicro }
        };

        public static CarromBaselineSpec GetBaselineForSeat(int seat, int playerCount)
        {
            if (playerCount <= 2)
            {
                return (seat & 1) == 0 ? Baselines[0] : Baselines[2];
            }
            int norm = ((seat % 4) + 4) % 4;
            return Baselines[norm];
        }

        public static bool IsStrikerStrictlyOnBaseline(Vec2Micro pos, int seat, int playerCount)
        {
            CarromBaselineSpec b = GetBaselineForSeat(seat, playerCount);
            if (b.IsHorizontal)
            {
                return pos.Y == b.FixedMicro && pos.X >= b.MinMicro && pos.X <= b.MaxMicro;
            }
            return pos.X == b.FixedMicro && pos.Y >= b.MinMicro && pos.Y <= b.MaxMicro;
        }

        public static Vector3 MicroToUnityWorld(long xMicro, long yMicro, float yHeight = 0f)
        {
            return new Vector3(
                (float)xMicro / MicroScale * UnityPlayfieldSpan,
                yHeight,
                (float)yMicro / MicroScale * UnityPlayfieldSpan);
        }

        public static float MicroRadiusToUnityWorld(long radiusMicro)
        {
            return ((float)radiusMicro / MicroScale) * UnityPlayfieldSpan;
        }

        public static Vector3 GetPocketUnityCenter(int pocketIndex)
        {
            int idx = Mathf.Clamp(pocketIndex, 0, Pockets.Length - 1);
            return MicroToUnityWorld(Pockets[idx].XMicro, Pockets[idx].YMicro, 0f);
        }

        /// <summary>
        /// 3-Stage Realistic Pocket Drop Choreography (280ms total):
        /// Stage 1 (0.00 - 0.30): Rim-lip roll toward pocket mouth (slight dip, minimal shrink).
        /// Stage 2 (0.30 - 0.78): Accelerating gravity drop into recessed dark net pocket with slight spiral tuck.
        /// Stage 3 (0.78 - 1.00): Deep shadow-well occlusion fade into velvet pocket floor.
        /// </summary>
        public static CarromPocketDropSample EvaluatePocketDrop3Stage(Vector3 entryPos, Vector3 pocketCenter, float normalizedTime01)
        {
            float u = Mathf.Clamp01(normalizedTime01);
            if (u < 0.30f)
            {
                float t1 = u / 0.30f;
                float ease = t1 * t1 * (3f - 2f * t1);
                Vector3 p = Vector3.Lerp(entryPos, Vector3.Lerp(entryPos, pocketCenter, 0.55f), ease);
                p.y = Mathf.Lerp(0f, -0.045f, ease);
                return new CarromPocketDropSample
                {
                    Position = p,
                    Scale = Mathf.Lerp(1.0f, 0.92f, ease),
                    Alpha = 1.0f,
                    StageIndex = 1
                };
            }
            if (u < 0.78f)
            {
                float t2 = (u - 0.30f) / 0.48f;
                float grav = t2 * t2;
                Vector3 lipPos = Vector3.Lerp(entryPos, pocketCenter, 0.55f);
                Vector3 p = Vector3.Lerp(lipPos, pocketCenter, t2);
                p.y = Mathf.Lerp(-0.045f, -0.24f, grav);
                return new CarromPocketDropSample
                {
                    Position = p,
                    Scale = Mathf.Lerp(0.92f, 0.58f, grav),
                    Alpha = Mathf.Lerp(1.0f, 0.55f, grav),
                    StageIndex = 2
                };
            }
            else
            {
                float t3 = (u - 0.78f) / 0.22f;
                Vector3 p = pocketCenter;
                p.y = Mathf.Lerp(-0.24f, -0.34f, t3);
                return new CarromPocketDropSample
                {
                    Position = p,
                    Scale = Mathf.Lerp(0.58f, 0.36f, t3),
                    Alpha = Mathf.Lerp(0.55f, 0.0f, t3),
                    StageIndex = 3
                };
            }
        }
    }
}
