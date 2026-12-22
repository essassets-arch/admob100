using System;
using System.Collections.Generic;
using UnityEngine;

namespace Emperor.CarromClash.Core
{
    public enum CarromBotTier
    {
        WarmWelcome = 1,
        Casual = 2,
        ClubRegular = 3,
        Shark = 4,
        Grandmaster = 5
    }

    /// <summary>
    /// 5-Tier Human-Like Carrom Bot AI Brain (C# mirror of AWS `carromBotBrain.ts`).
    /// Solves exact Ghost-Ball pocket angles across 11 baseline slides with obstacle clearance,
    /// Queen-cover priority, 1-wall cushion rebounds, and controlled human angular jitter.
    /// </summary>
    public static class CarromBotBrain
    {
        private static readonly float[] SlideSamples = { -0.94f, -0.75f, -0.56f, -0.37f, -0.18f, 0f, 0.18f, 0.37f, 0.56f, 0.75f, 0.94f };
        private const float ImpactDist = (float)(CarromEngine.STRIKER_RADIUS + CarromEngine.PUCK_RADIUS); // 55,000 micro
        private const float BoardBound = (float)(CarromEngine.BOARD_HALF - CarromEngine.PUCK_RADIUS);     // 476,000 micro

        private struct Candidate
        {
            public long SlideMicro;
            public float AimX;
            public float AimY;
            public float PowerNorm;
            public float Score;
        }

        public static ShotCommand ComputeShot(CarromMatchState state, CarromBotTier tier, System.Random rng = null)
        {
            int seat = state.ActiveSeat;
            int team = CarromEngine.GetTeamForSeat(seat, state.PlayerCount);

            if (state.ShotCount == 0)
            {
                long breakSlide = CarromEngine.FindNearestValidStrikerSlide(state, seat, 180_000L);
                Vec2Micro sp = CarromEngine.GetStrikerBaselinePosition(seat, state.PlayerCount, breakSlide);
                bool horizontalBaseline = Math.Abs(sp.Y) >= Math.Abs(sp.X);
                float dx = horizontalBaseline ? -sp.X * 0.85f : -sp.X;
                float dy = horizontalBaseline ? -sp.Y : -sp.Y * 0.85f;
                ToAimMicro(dx, dy, out long bx, out long by);
                return new ShotCommand
                {
                    Seat = seat,
                    StrikerSlideMicro = breakSlide,
                    AimDirXMicro = bx,
                    AimDirYMicro = by,
                    PowerMicro = 860_000L
                };
            }

            float jitterDeg;
            float minCosCut;
            bool useRebounds;
            switch (tier)
            {
                case CarromBotTier.WarmWelcome: jitterDeg = 5.2f; minCosCut = 0.62f; useRebounds = false; break;
                case CarromBotTier.Casual:      jitterDeg = 3.3f; minCosCut = 0.52f; useRebounds = false; break;
                case CarromBotTier.ClubRegular: jitterDeg = 1.8f; minCosCut = 0.42f; useRebounds = true; break;
                case CarromBotTier.Shark:       jitterDeg = 0.95f; minCosCut = 0.34f; useRebounds = true; break;
                default:                        jitterDeg = 0.35f; minCosCut = 0.28f; useRebounds = true; break;
            }

            bool isFreestyle = state.Mode == CarromMode.Freestyle || state.PlayerCount == 3;
            PieceKind desiredKind = team == 0 ? PieceKind.White : PieceKind.Black;
            bool mustCoverQueen =
                (team == 0 && state.QueenState == QueenState.PendingCoverTeam0) ||
                (team == 1 && state.QueenState == QueenState.PendingCoverTeam1) ||
                (team == 2 && state.QueenState == QueenState.PendingCoverTeam2);

            bool queenOnBoard = false;
            int ownRemaining = 0;
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                if (!p.Pocketed)
                {
                    if (p.Kind == PieceKind.Queen) queenOnBoard = true;
                    if (p.Kind == desiredKind) ownRemaining++;
                }
            }
            bool mustPocketQueenFirst =
                queenOnBoard &&
                !isFreestyle &&
                state.Mode == CarromMode.ClassicQueen &&
                state.QueenState == QueenState.OnBoard &&
                !mustCoverQueen &&
                ownRemaining <= 1;

            var targets = new List<PieceState>(12);
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Pocketed || p.Kind == PieceKind.Striker) continue;
                if (mustCoverQueen)
                {
                    if (isFreestyle ? p.Kind != PieceKind.Queen : p.Kind == desiredKind) targets.Add(p);
                }
                else if (mustPocketQueenFirst)
                {
                    if (p.Kind == PieceKind.Queen) targets.Add(p);
                }
                else if (isFreestyle || p.Kind == desiredKind || p.Kind == PieceKind.Queen)
                {
                    targets.Add(p);
                }
            }

            var slides = new List<(long slideMicro, float sx, float sy)>(SlideSamples.Length);
            var seen = new HashSet<long>();
            for (int i = 0; i < SlideSamples.Length; i++)
            {
                long req = CarromFixedMath.ToMicro(SlideSamples[i]);
                long valid = CarromEngine.FindNearestValidStrikerSlide(state, seat, req);
                if (!seen.Add(valid)) continue;
                Vec2Micro sp = CarromEngine.GetStrikerBaselinePosition(seat, state.PlayerCount, valid);
                slides.Add((valid, sp.X, sp.Y));
            }

            int strikerId = state.Pieces[state.Pieces.Count - 1].Id;
            float clearStriker = (float)(CarromEngine.STRIKER_RADIUS + CarromEngine.PUCK_RADIUS) - 4_000f;
            float clearCoin = (float)(CarromEngine.PUCK_RADIUS * 2L) - 4_000f;
            var candidates = new List<Candidate>(32);

            for (int ti = 0; ti < targets.Count; ti++)
            {
                PieceState coin = targets[ti];
                float cx = coin.X;
                float cy = coin.Y;

                for (int pi = 0; pi < CarromEngine.Pockets.Length; pi++)
                {
                    Vec2Micro pk = CarromEngine.Pockets[pi];
                    float px = pk.X;
                    float py = pk.Y;
                    float c2pX = px - cx;
                    float c2pY = py - cy;
                    float c2pDist = Mathf.Sqrt(c2pX * c2pX + c2pY * c2pY);
                    if (c2pDist < 10_000f) continue;

                    float ux = c2pX / c2pDist;
                    float uy = c2pY / c2pDist;
                    float gx = cx - ux * ImpactDist;
                    float gy = cy - uy * ImpactDist;
                    if (Mathf.Abs(gx) > BoardBound || Mathf.Abs(gy) > BoardBound) continue;
                    if (!IsLaneClear(state.Pieces, coin.Id, strikerId, cx, cy, px, py, clearCoin)) continue;

                    for (int si = 0; si < slides.Count; si++)
                    {
                        var sl = slides[si];
                        float s2gX = gx - sl.sx;
                        float s2gY = gy - sl.sy;
                        float s2gDist = Mathf.Sqrt(s2gX * s2gX + s2gY * s2gY);
                        if (s2gDist < 30_000f) continue;

                        float vx = s2gX / s2gDist;
                        float vy = s2gY / s2gDist;
                        float cosCut = vx * ux + vy * uy;
                        if (cosCut < minCosCut) continue;
                        if (!IsLaneClear(state.Pieces, coin.Id, strikerId, sl.sx, sl.sy, gx, gy, clearStriker)) continue;

                        float distNorm = (s2gDist + c2pDist) / 1_300_000f;
                        float powerNorm = Mathf.Clamp(0.34f + distNorm * 0.44f + (1f - cosCut) * 0.22f, 0.38f, 0.86f);
                        float score = cosCut * 120f - (c2pDist / 1_000_000f) * 45f - (s2gDist / 1_000_000f) * 28f;
                        if (coin.Kind == PieceKind.Queen) score += 28f;
                        if (mustCoverQueen) score *= 2.5f;

                        candidates.Add(new Candidate
                        {
                            SlideMicro = sl.slideMicro,
                            AimX = s2gX,
                            AimY = s2gY,
                            PowerNorm = powerNorm,
                            Score = score
                        });
                    }
                }
            }

            // 1-Wall Cushion Rebound Fallback when coins are tucked behind baseline
            if (useRebounds && candidates.Count < 3 && slides.Count > 0)
            {
                var midSl = slides[slides.Count / 2];
                for (int ti = 0; ti < Math.Min(4, targets.Count); ti++)
                {
                    PieceState coin = targets[ti];
                    for (int pi = 0; pi < CarromEngine.Pockets.Length; pi++)
                    {
                        Vec2Micro pk = CarromEngine.Pockets[pi];
                        float c2pX = pk.X - coin.X;
                        float c2pY = pk.Y - coin.Y;
                        float c2pDist = Mathf.Sqrt(c2pX * c2pX + c2pY * c2pY);
                        if (c2pDist < 10_000f) continue;
                        float gx = coin.X - (c2pX / c2pDist) * ImpactDist;
                        float gy = coin.Y - (c2pY / c2pDist) * ImpactDist;

                        float[] mirrorY = { 2f * BoardBound - gy, -2f * BoardBound - gy };
                        for (int m = 0; m < mirrorY.Length; m++)
                        {
                            float ax = gx - midSl.sx;
                            float ay = mirrorY[m] - midSl.sy;
                            float d = Mathf.Sqrt(ax * ax + ay * ay);
                            if (d < 100_000f) continue;
                            candidates.Add(new Candidate
                            {
                                SlideMicro = midSl.slideMicro,
                                AimX = ax,
                                AimY = ay,
                                PowerNorm = Mathf.Clamp(0.56f + (d / 1_800_000f) * 0.30f, 0.50f, 0.88f),
                                Score = 30f - (c2pDist / 1_000_000f) * 18f
                            });
                        }
                    }
                }
            }

            if (candidates.Count == 0)
            {
                long fbSlide = slides.Count > 0 ? slides[slides.Count / 2].slideMicro : 0L;
                Vec2Micro sp = CarromEngine.GetStrikerBaselinePosition(seat, state.PlayerCount, fbSlide);
                PieceState c = targets.Count > 0 ? targets[0] : null;
                float fx = c != null ? (c.X - sp.X) : 0f;
                float fy = c != null ? (c.Y - sp.Y) : (seat % 2 == 0 ? 1f : -1f);
                ToAimMicro(fx, fy, out long ax, out long ay);
                return new ShotCommand
                {
                    Seat = seat,
                    StrikerSlideMicro = fbSlide,
                    AimDirXMicro = ax,
                    AimDirYMicro = ay,
                    PowerMicro = 620_000L
                };
            }

            candidates.Sort((a, b) => b.Score.CompareTo(a.Score));
            Candidate best = candidates[0];

            // Human-like triangular angular jitter
            float r1 = rng != null ? (float)rng.NextDouble() : UnityEngine.Random.value;
            float r2 = rng != null ? (float)rng.NextDouble() : UnityEngine.Random.value;
            float triRand = (r1 + r2) - 1f;
            float rad = triRand * jitterDeg * Mathf.Deg2Rad;
            float cs = Mathf.Cos(rad);
            float sn = Mathf.Sin(rad);
            float jx = best.AimX * cs - best.AimY * sn;
            float jy = best.AimX * sn + best.AimY * cs;

            ToAimMicro(jx, jy, out long outX, out long outY);
            return new ShotCommand
            {
                Seat = seat,
                StrikerSlideMicro = best.SlideMicro,
                AimDirXMicro = outX,
                AimDirYMicro = outY,
                PowerMicro = CarromFixedMath.ToMicro(Mathf.Clamp(best.PowerNorm, 0.32f, 0.92f))
            };
        }

        private static bool IsLaneClear(List<PieceState> pieces, int ignoreA, int ignoreB, float ax, float ay, float bx, float by, float clearanceRadius)
        {
            float clearSq = clearanceRadius * clearanceRadius;
            float abx = bx - ax;
            float aby = by - ay;
            float lenSq = abx * abx + aby * aby;
            for (int i = 0; i < pieces.Count; i++)
            {
                PieceState p = pieces[i];
                if (p.Pocketed || p.Id == ignoreA || p.Id == ignoreB || p.Kind == PieceKind.Striker) continue;
                float px = p.X;
                float py = p.Y;
                float dSq;
                if (lenSq < 1f)
                {
                    float dx = px - ax;
                    float dy = py - ay;
                    dSq = dx * dx + dy * dy;
                }
                else
                {
                    float t = Mathf.Clamp01(((px - ax) * abx + (py - ay) * aby) / lenSq);
                    float cx = ax + abx * t;
                    float cy = ay + aby * t;
                    float dx = px - cx;
                    float dy = py - cy;
                    dSq = dx * dx + dy * dy;
                }
                if (dSq < clearSq) return false;
            }
            return true;
        }

        private static void ToAimMicro(float dx, float dy, out long outX, out long outY)
        {
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.0001f)
            {
                outX = 0L;
                outY = CarromFixedMath.SCALE;
                return;
            }
            outX = (long)Math.Round((dx / len) * CarromFixedMath.SCALE);
            outY = (long)Math.Round((dy / len) * CarromFixedMath.SCALE);
        }
    }
}
