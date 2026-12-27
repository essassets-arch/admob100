using System;
using System.Collections.Generic;

namespace Emperor.CarromClash.Core
{
    public enum CarromMode
    {
        DiscPool = 0,
        ClassicQueen = 1,
        Freestyle = 2,
        TrickShot = 3
    }

    public enum PieceKind
    {
        White = 0,
        Black = 1,
        Queen = 2,
        Striker = 3
    }

    public enum QueenState
    {
        OnBoard = 0,
        PendingCoverTeam0 = 1,
        PendingCoverTeam1 = 2,
        CoveredTeam0 = 3,
        CoveredTeam1 = 4,
        Removed = 5,
        PendingCoverTeam2 = 6,
        CoveredTeam2 = 7
    }

    public enum ShotRejectReason
    {
        None = 0,
        MatchFinished = 1,
        WrongSeat = 2,
        ZeroAimVector = 3,
        PowerOutOfRange = 4,
        SlideOutOfRange = 5,
        StrikerOverlapsPiece = 6,
        BoostAlreadyUsed = 7
    }

    public struct Vec2Micro
    {
        public long X;
        public long Y;

        public Vec2Micro(long x, long y)
        {
            X = x;
            Y = y;
        }
    }

    public sealed class PieceState
    {
        public int Id;
        public PieceKind Kind;
        public long Radius;
        public long InvMass;
        public long X;
        public long Y;
        public long Vx;
        public long Vy;
        public bool Pocketed;

        public PieceState Clone()
        {
            return new PieceState
            {
                Id = Id,
                Kind = Kind,
                Radius = Radius,
                InvMass = InvMass,
                X = X,
                Y = Y,
                Vx = Vx,
                Vy = Vy,
                Pocketed = Pocketed
            };
        }
    }

    public struct TrickShotPieceSpec
    {
        public PieceKind Kind;
        public long X;
        public long Y;

        public TrickShotPieceSpec(PieceKind kind, long x, long y)
        {
            Kind = kind;
            X = x;
            Y = y;
        }
    }

    public sealed class TrickShotDefinition
    {
        public int Id;
        public int Chapter;
        public string Title;
        public int ParShots;
        public int MaxShots;
        public int CoinReward;
        public bool RequireQueenCover;
        public TrickShotPieceSpec[] Pieces;
    }

    public sealed class CarromMatchState
    {
        public CarromMode Mode;
        public int PlayerCount;
        public int ActiveSeat;
        public int TurnNumber;
        public int ShotCount;
        public QueenState QueenState;
        public int Team0Score;
        public int Team1Score;
        public int Team2Score;
        public int EliminatedMask;
        public int FreestyleTarget;
        public bool IsFinished;
        public int WinnerTeam;
        public int TrickShotId;
        public int TrickParShots;
        public int TrickMaxShots;
        public int TrickStarsEarned;
        public int PowderTurnsRemaining;
        public int PowderUsedMask;
        public int PowerShotUsedMask;
        public int ProSightUsedMask;
        public List<PieceState> Pieces = new List<PieceState>();

        public CarromMatchState Clone()
        {
            var copy = new CarromMatchState
            {
                Mode = Mode,
                PlayerCount = PlayerCount,
                ActiveSeat = ActiveSeat,
                TurnNumber = TurnNumber,
                ShotCount = ShotCount,
                QueenState = QueenState,
                Team0Score = Team0Score,
                Team1Score = Team1Score,
                Team2Score = Team2Score,
                EliminatedMask = EliminatedMask,
                FreestyleTarget = FreestyleTarget,
                IsFinished = IsFinished,
                WinnerTeam = WinnerTeam,
                TrickShotId = TrickShotId,
                TrickParShots = TrickParShots,
                TrickMaxShots = TrickMaxShots,
                TrickStarsEarned = TrickStarsEarned,
                PowderTurnsRemaining = PowderTurnsRemaining,
                PowderUsedMask = PowderUsedMask,
                PowerShotUsedMask = PowerShotUsedMask,
                ProSightUsedMask = ProSightUsedMask,
                Pieces = new List<PieceState>(Pieces.Count)
            };
            for (int i = 0; i < Pieces.Count; i++)
            {
                copy.Pieces.Add(Pieces[i].Clone());
            }
            return copy;
        }

        public void CopyFrom(CarromMatchState src)
        {
            if (src == null) return;
            Mode = src.Mode;
            PlayerCount = src.PlayerCount;
            ActiveSeat = src.ActiveSeat;
            TurnNumber = src.TurnNumber;
            ShotCount = src.ShotCount;
            QueenState = src.QueenState;
            Team0Score = src.Team0Score;
            Team1Score = src.Team1Score;
            Team2Score = src.Team2Score;
            EliminatedMask = src.EliminatedMask;
            FreestyleTarget = src.FreestyleTarget;
            IsFinished = src.IsFinished;
            WinnerTeam = src.WinnerTeam;
            TrickShotId = src.TrickShotId;
            TrickParShots = src.TrickParShots;
            TrickMaxShots = src.TrickMaxShots;
            TrickStarsEarned = src.TrickStarsEarned;
            PowderTurnsRemaining = src.PowderTurnsRemaining;
            PowderUsedMask = src.PowderUsedMask;
            PowerShotUsedMask = src.PowerShotUsedMask;
            ProSightUsedMask = src.ProSightUsedMask;
            if (Pieces.Count == src.Pieces.Count)
            {
                for (int i = 0; i < src.Pieces.Count; i++)
                {
                    PieceState dstP = Pieces[i];
                    PieceState srcP = src.Pieces[i];
                    dstP.Id = srcP.Id;
                    dstP.Kind = srcP.Kind;
                    dstP.Radius = srcP.Radius;
                    dstP.InvMass = srcP.InvMass;
                    dstP.X = srcP.X;
                    dstP.Y = srcP.Y;
                    dstP.Vx = srcP.Vx;
                    dstP.Vy = srcP.Vy;
                    dstP.Pocketed = srcP.Pocketed;
                }
            }
            else
            {
                Pieces.Clear();
                for (int i = 0; i < src.Pieces.Count; i++)
                {
                    Pieces.Add(src.Pieces[i].Clone());
                }
            }
        }
    }

    public struct ShotCommand
    {
        public int Seat;
        public long StrikerSlideMicro;
        public long AimDirXMicro;
        public long AimDirYMicro;
        public long PowerMicro;
        public bool UseBoricPowder;
        public bool UsePowerShot;
        public bool UseProSight;
    }

    public struct PocketEvent
    {
        public int Substep;
        public int PieceId;
        public PieceKind Kind;
        public int PocketIndex;
    }

    public struct PieceFramePos
    {
        public int Id;
        public long X;
        public long Y;
        public bool Pocketed;
    }

    public sealed class TrajectoryFrame
    {
        public int Substep;
        public PieceFramePos[] Positions;
    }

    public sealed class ShotOutcome
    {
        public bool Accepted;
        public ShotRejectReason RejectReason;
        public int SubstepsSimulated;
        public int PieceCollisions;
        public int WallBounces;
        public long MaxImpactSpeed;
        public List<PocketEvent> PocketEvents = new List<PocketEvent>();
        public bool StrikerFouled;
        public bool QueenPocketedThisShot;
        public bool QueenCoveredThisShot;
        public bool QueenReturnedToCenter;
        public int PenaltyPiecesReturned;
        public bool ExtraTurnAwarded;
        public int NextSeat;
        public bool MatchFinished;
        public int WinnerTeam;
        public string StateHash;
        public List<TrajectoryFrame> Trajectory;
    }

    /// <summary>
    /// Deterministic 2D Circle-Physics & Carrom Rules Engine (Unity C#).
    /// 1:1 Bit-Exact Parity with TypeScript `services/carrom-aws-api/src/engine/carromEngine.ts`.
    /// </summary>
    public static class CarromEngine
    {
        public const long SCALE = CarromFixedMath.SCALE;
        public const long BOARD_HALF = 500_000L;
        public const long POCKET_OFFSET = 456_000L;
        public const long POCKET_RADIUS = 44_000L;
        public const long POCKET_RADIUS_SQ = POCKET_RADIUS * POCKET_RADIUS;

        public const long PUCK_RADIUS = 24_000L;
        public const long QUEEN_RADIUS = 24_000L;
        public const long STRIKER_RADIUS = 31_000L;

        public const long PUCK_INV_MASS = 1_000_000L;
        public const long QUEEN_INV_MASS = 1_000_000L;
        public const long STRIKER_INV_MASS = 370_370L; // 1 / 2.7 (Equal physics across ALL cosmetic strikers)

        public const long BASELINE_COORD = 345_000L;
        public const long BASELINE_HALF_SPAN = 285_000L;

        public const long MIN_LAUNCH_SPEED = 290_000L;
        public const long MAX_LAUNCH_SPEED = 2_820_000L;
        public const long POWER_SHOT_SPEED_NUM = 1_350_000L; // 1.35x one-time Thunder Break impulse

        public const long SUBSTEPS_PER_SEC = 240L;
        public const int MAX_SIM_SUBSTEPS = 3360;
        public const long FRICTION_DECEL_PER_SUBSTEP = 1_750L;
        public const long FRICTION_DECEL_POWDER_PER_SUBSTEP = 1_190L; // -32% friction with Boric Powder!
        public const long DRAG_NUM = 9994L;
        public const long DRAG_DEN = 10000L;
        public const long SLEEP_SPEED = 3_500L;
        public const long SLEEP_SPEED_SQ = SLEEP_SPEED * SLEEP_SPEED;

        public const long RESTITUTION_PIECE = 905_000L;
        public const long RESTITUTION_WALL = 840_000L;
        public const long POS_CORRECTION_NUM = 800_000L;
        public const long POS_SLOP = 100L;
        public const int SOLVER_ITERS = 3;

        public static readonly Vec2Micro[] Pockets =
        {
            new Vec2Micro(-POCKET_OFFSET, -POCKET_OFFSET), // 0: Bottom-Left
            new Vec2Micro(POCKET_OFFSET, -POCKET_OFFSET),  // 1: Bottom-Right
            new Vec2Micro(POCKET_OFFSET, POCKET_OFFSET),   // 2: Top-Right
            new Vec2Micro(-POCKET_OFFSET, POCKET_OFFSET)   // 3: Top-Left
        };

        private static readonly long[] Cos12 =
        {
            1_000_000L, 866_025L, 500_000L, 0L, -500_000L, -866_025L,
            -1_000_000L, -866_025L, -500_000L, 0L, 500_000L, 866_025L
        };

        private static readonly long[] Sin12 =
        {
            0L, 500_000L, 866_025L, 1_000_000L, 866_025L, 500_000L,
            0L, -500_000L, -866_025L, -1_000_000L, -866_025L, -500_000L
        };

        public static int GetTeamForSeat(int seat, int playerCount)
        {
            if (playerCount <= 1) return 0;
            if (playerCount == 3) return ((seat % 3) + 3) % 3;
            return ((seat % 2) + 2) % 2;
        }

        public static void AdvanceToNextActiveSeat(CarromMatchState state)
        {
            if (state == null || state.PlayerCount <= 1) return;
            int next = state.ActiveSeat;
            for (int step = 0; step < state.PlayerCount; step++)
            {
                next = (next + 1) % state.PlayerCount;
                if ((state.EliminatedMask & (1 << (next & 3))) == 0) break;
            }
            state.ActiveSeat = next;
        }

        public static Vec2Micro GetStrikerBaselinePosition(int seat, int playerCount, long slideMicro)
        {
            long clampedSlide = CarromFixedMath.Clamp(slideMicro, -SCALE, SCALE);
            long offset = CarromFixedMath.MulFix(clampedSlide, BASELINE_HALF_SPAN);

            if (playerCount >= 3)
            {
                switch (((seat % 4) + 4) % 4)
                {
                    case 0: return new Vec2Micro(offset, -BASELINE_COORD);
                    case 1: return new Vec2Micro(BASELINE_COORD, offset);
                    case 2: return new Vec2Micro(-offset, BASELINE_COORD);
                    default: return new Vec2Micro(-BASELINE_COORD, -offset);
                }
            }
            if (seat % 2 == 0)
            {
                return new Vec2Micro(offset, -BASELINE_COORD);
            }
            return new Vec2Micro(-offset, BASELINE_COORD);
        }

        public static CarromMatchState CreateStandardMatch(
            CarromMode mode,
            int playerCount = 2,
            int freestyleTarget = 120)
        {
            int validPlayers = playerCount == 4 ? 4 : (playerCount == 3 ? 3 : 2);
            var pieces = new List<PieceState>(20);

            const long d = 48_800L;
            const long hx = 42_262L;
            const long hy = 24_400L;

            bool includeQueen = mode != CarromMode.DiscPool;
            pieces.Add(new PieceState
            {
                Id = 0,
                Kind = PieceKind.Queen,
                Radius = QUEEN_RADIUS,
                InvMass = QUEEN_INV_MASS,
                X = 0L,
                Y = 0L,
                Vx = 0L,
                Vy = 0L,
                Pocketed = !includeQueen
            });

            var rack = new (PieceKind kind, long x, long y)[]
            {
                // Inner Ring (6 alternating pieces)
                (PieceKind.White, 0L, -d),
                (PieceKind.Black, hx, -hy),
                (PieceKind.White, hx, hy),
                (PieceKind.Black, 0L, d),
                (PieceKind.White, -hx, hy),
                (PieceKind.Black, -hx, -hy),
                // Outer Ring (12 pieces)
                (PieceKind.White, 0L, -2L * d),
                (PieceKind.Black, hx, -3L * hy),
                (PieceKind.White, 2L * hx, -2L * hy),
                (PieceKind.Black, 2L * hx, 0L),
                (PieceKind.White, 2L * hx, 2L * hy),
                (PieceKind.Black, hx, 3L * hy),
                (PieceKind.White, 0L, 2L * d),
                (PieceKind.Black, -hx, 3L * hy),
                (PieceKind.White, -2L * hx, 2L * hy),
                (PieceKind.Black, -2L * hx, 0L),
                (PieceKind.White, -2L * hx, -2L * hy),
                (PieceKind.Black, -hx, -3L * hy)
            };

            for (int i = 0; i < rack.Length; i++)
            {
                pieces.Add(new PieceState
                {
                    Id = i + 1,
                    Kind = rack[i].kind,
                    Radius = PUCK_RADIUS,
                    InvMass = PUCK_INV_MASS,
                    X = rack[i].x,
                    Y = rack[i].y,
                    Vx = 0L,
                    Vy = 0L,
                    Pocketed = false
                });
            }

            Vec2Micro strikerPos = GetStrikerBaselinePosition(0, validPlayers, 0L);
            pieces.Add(new PieceState
            {
                Id = 99,
                Kind = PieceKind.Striker,
                Radius = STRIKER_RADIUS,
                InvMass = STRIKER_INV_MASS,
                X = strikerPos.X,
                Y = strikerPos.Y,
                Vx = 0L,
                Vy = 0L,
                Pocketed = false
            });

            return new CarromMatchState
            {
                Mode = mode,
                PlayerCount = validPlayers,
                ActiveSeat = 0,
                TurnNumber = 1,
                ShotCount = 0,
                QueenState = includeQueen ? QueenState.OnBoard : QueenState.Removed,
                Team0Score = 0,
                Team1Score = 0,
                Team2Score = 0,
                EliminatedMask = 0,
                FreestyleTarget = freestyleTarget,
                IsFinished = false,
                WinnerTeam = -1,
                TrickShotId = 0,
                TrickParShots = 0,
                TrickMaxShots = 0,
                TrickStarsEarned = 0,
                Pieces = pieces
            };
        }

        public static CarromMatchState CreateTrickShotMatch(TrickShotDefinition def)
        {
            var pieces = new List<PieceState>(def.Pieces.Length + 1);
            bool hasQueen = false;
            for (int i = 0; i < def.Pieces.Length; i++)
            {
                var spec = def.Pieces[i];
                if (spec.Kind == PieceKind.Queen) hasQueen = true;
                pieces.Add(new PieceState
                {
                    Id = i,
                    Kind = spec.Kind,
                    Radius = spec.Kind == PieceKind.Queen ? QUEEN_RADIUS : PUCK_RADIUS,
                    InvMass = PUCK_INV_MASS,
                    X = spec.X,
                    Y = spec.Y,
                    Vx = 0L,
                    Vy = 0L,
                    Pocketed = false
                });
            }

            Vec2Micro strikerPos = GetStrikerBaselinePosition(0, 1, 0L);
            pieces.Add(new PieceState
            {
                Id = 99,
                Kind = PieceKind.Striker,
                Radius = STRIKER_RADIUS,
                InvMass = STRIKER_INV_MASS,
                X = strikerPos.X,
                Y = strikerPos.Y,
                Vx = 0L,
                Vy = 0L,
                Pocketed = false
            });

            return new CarromMatchState
            {
                Mode = CarromMode.TrickShot,
                PlayerCount = 1,
                ActiveSeat = 0,
                TurnNumber = 1,
                ShotCount = 0,
                QueenState = hasQueen && def.RequireQueenCover ? QueenState.OnBoard : QueenState.Removed,
                Team0Score = 0,
                Team1Score = 0,
                Team2Score = 0,
                EliminatedMask = 0,
                FreestyleTarget = 0,
                IsFinished = false,
                WinnerTeam = -1,
                TrickShotId = def.Id,
                TrickParShots = def.ParShots,
                TrickMaxShots = def.MaxShots,
                TrickStarsEarned = 0,
                Pieces = pieces
            };
        }

        public static bool IsStrikerPositionClear(CarromMatchState state, long x, long y)
        {
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Kind == PieceKind.Striker || p.Pocketed) continue;
                long dx = p.X - x;
                long dy = p.Y - y;
                long minDist = STRIKER_RADIUS + p.Radius;
                if (dx * dx + dy * dy < minDist * minDist)
                {
                    return false;
                }
            }
            return true;
        }

        public static long FindNearestValidStrikerSlide(CarromMatchState state, int seat, long desiredSlideMicro)
        {
            long clamped = CarromFixedMath.Clamp(desiredSlideMicro, -SCALE, SCALE);
            Vec2Micro pos0 = GetStrikerBaselinePosition(seat, state.PlayerCount, clamped);
            if (IsStrikerPositionClear(state, pos0.X, pos0.Y)) return clamped;

            const long step = 25_000L;
            for (long k = 1L; k <= 80L; k++)
            {
                long plus = clamped + k * step;
                if (plus <= SCALE)
                {
                    Vec2Micro p = GetStrikerBaselinePosition(seat, state.PlayerCount, plus);
                    if (IsStrikerPositionClear(state, p.X, p.Y)) return plus;
                }
                long minus = clamped - k * step;
                if (minus >= -SCALE)
                {
                    Vec2Micro p = GetStrikerBaselinePosition(seat, state.PlayerCount, minus);
                    if (IsStrikerPositionClear(state, p.X, p.Y)) return minus;
                }
            }
            // Fine sweep fallback for tightly packed baselines where 25k gaps miss a legal pocket window
            const long fineStep = 2_500L;
            for (long k = 1L; k <= 800L; k++)
            {
                long plus = clamped + k * fineStep;
                if (plus <= SCALE)
                {
                    Vec2Micro p = GetStrikerBaselinePosition(seat, state.PlayerCount, plus);
                    if (IsStrikerPositionClear(state, p.X, p.Y)) return plus;
                }
                long minus = clamped - k * fineStep;
                if (minus >= -SCALE)
                {
                    Vec2Micro p = GetStrikerBaselinePosition(seat, state.PlayerCount, minus);
                    if (IsStrikerPositionClear(state, p.X, p.Y)) return minus;
                }
            }
            return clamped;
        }

        private static bool IsSpotClearForReturn(
            List<PieceState> pieces,
            int ignoreId,
            long x,
            long y,
            long radius)
        {
            long limit = BOARD_HALF - radius - 2_000L;
            if (x < -limit || x > limit || y < -limit || y > limit) return false;
            for (int i = 0; i < pieces.Count; i++)
            {
                PieceState p = pieces[i];
                if (p.Id == ignoreId || p.Kind == PieceKind.Striker || p.Pocketed) continue;
                long dx = p.X - x;
                long dy = p.Y - y;
                long minDist = radius + p.Radius + 800L;
                if (dx * dx + dy * dy < minDist * minDist) return false;
            }
            return true;
        }

        private static void PlacePieceAtCenterSpiral(List<PieceState> pieces, PieceState piece)
        {
            piece.Vx = 0L;
            piece.Vy = 0L;
            piece.Pocketed = false;

            if (IsSpotClearForReturn(pieces, piece.Id, 0L, 0L, piece.Radius))
            {
                piece.X = 0L;
                piece.Y = 0L;
                return;
            }

            const long ringStep = 26_000L;
            for (long ring = 1L; ring <= 32L; ring++)
            {
                long r = ring * ringStep;
                for (int dir = 0; dir < 12; dir++)
                {
                    long cx = CarromFixedMath.MulFix(r, Cos12[dir]);
                    long cy = CarromFixedMath.MulFix(r, Sin12[dir]);
                    if (IsSpotClearForReturn(pieces, piece.Id, cx, cy, piece.Radius))
                    {
                        piece.X = cx;
                        piece.Y = cy;
                        return;
                    }
                }
            }

            piece.X = 0L;
            piece.Y = 0L;
        }

        public static ShotRejectReason ValidateShot(CarromMatchState state, ShotCommand cmd)
        {
            if (state.IsFinished) return ShotRejectReason.MatchFinished;
            if (cmd.Seat != state.ActiveSeat || (state.EliminatedMask & (1 << (cmd.Seat & 3))) != 0)
                return ShotRejectReason.WrongSeat;
            if (cmd.StrikerSlideMicro < -SCALE || cmd.StrikerSlideMicro > SCALE)
                return ShotRejectReason.SlideOutOfRange;
            if (cmd.PowerMicro < 0L || cmd.PowerMicro > SCALE)
                return ShotRejectReason.PowerOutOfRange;
            if (cmd.AimDirXMicro == 0L && cmd.AimDirYMicro == 0L)
                return ShotRejectReason.ZeroAimVector;

            int seatBit = 1 << (cmd.Seat & 3);
            if (cmd.UseBoricPowder && (state.PowderUsedMask & seatBit) != 0)
                return ShotRejectReason.BoostAlreadyUsed;
            if (cmd.UsePowerShot && (state.PowerShotUsedMask & seatBit) != 0)
                return ShotRejectReason.BoostAlreadyUsed;
            if (cmd.UseProSight && (state.ProSightUsedMask & seatBit) != 0)
                return ShotRejectReason.BoostAlreadyUsed;

            Vec2Micro strikerPos = GetStrikerBaselinePosition(cmd.Seat, state.PlayerCount, cmd.StrikerSlideMicro);
            if (!IsStrikerPositionClear(state, strikerPos.X, strikerPos.Y))
                return ShotRejectReason.StrikerOverlapsPiece;

            return ShotRejectReason.None;
        }

        public static bool CanSeatUsePowder(CarromMatchState state, int seat)
        {
            return state != null && !state.IsFinished && (state.PowderUsedMask & (1 << (seat & 3))) == 0;
        }

        public static bool CanSeatUsePowerShot(CarromMatchState state, int seat)
        {
            return state != null && !state.IsFinished && (state.PowerShotUsedMask & (1 << (seat & 3))) == 0;
        }

        public static bool CanSeatUseProSight(CarromMatchState state, int seat)
        {
            return state != null && !state.IsFinished && (state.ProSightUsedMask & (1 << (seat & 3))) == 0;
        }

        public static string ComputeStateHash(CarromMatchState state)
        {
            CarromHash64 h = CarromHash64.Create();
            h.WriteInt32((int)state.Mode);
            h.WriteInt32(state.PlayerCount);
            h.WriteInt32(state.ActiveSeat);
            h.WriteInt32(state.TurnNumber);
            h.WriteInt32(state.ShotCount);
            h.WriteInt32((int)state.QueenState);
            h.WriteInt32(state.Team0Score);
            h.WriteInt32(state.Team1Score);
            h.WriteInt32(state.IsFinished ? 1 : 0);
            h.WriteInt32(state.WinnerTeam);
            h.WriteInt32(state.TrickStarsEarned);
            if (state.PlayerCount == 3 || state.EliminatedMask != 0)
            {
                h.WriteInt32(state.Team2Score);
                h.WriteInt32(state.EliminatedMask);
            }
            h.WriteInt32(state.Pieces.Count);
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                h.WriteInt32(p.Id);
                h.WriteInt32((int)p.Kind);
                h.WriteInt32(p.Pocketed ? 1 : 0);
                h.WriteInt64(p.X);
                h.WriteInt64(p.Y);
                h.WriteInt64(p.Vx);
                h.WriteInt64(p.Vy);
            }
            return h.ToHex();
        }

        private static int CountRemaining(CarromMatchState state, PieceKind kind)
        {
            int count = 0;
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Kind == kind && !p.Pocketed) count++;
            }
            return count;
        }

        private static bool ReturnOnePocketedPiece(CarromMatchState state, PieceKind kind)
        {
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Kind == kind && p.Pocketed)
                {
                    PlacePieceAtCenterSpiral(state.Pieces, p);
                    return true;
                }
            }
            return false;
        }

        private static bool ReturnQueenToBoard(CarromMatchState state)
        {
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Kind == PieceKind.Queen)
                {
                    PlacePieceAtCenterSpiral(state.Pieces, p);
                    state.QueenState = QueenState.OnBoard;
                    return true;
                }
            }
            return false;
        }

        private static int GetTeamScore(CarromMatchState state, int team)
        {
            if (team == 0) return state.Team0Score;
            if (team == 1) return state.Team1Score;
            return state.Team2Score;
        }

        private static void AddTeamScore(CarromMatchState state, int team, int delta)
        {
            int next = Math.Max(0, GetTeamScore(state, team) + delta);
            if (team == 0) state.Team0Score = next;
            else if (team == 1) state.Team1Score = next;
            else state.Team2Score = next;
        }

        private static bool IsQueenPendingForTeam(CarromMatchState state, int team)
        {
            return (team == 0 && state.QueenState == QueenState.PendingCoverTeam0)
                || (team == 1 && state.QueenState == QueenState.PendingCoverTeam1)
                || (team == 2 && state.QueenState == QueenState.PendingCoverTeam2);
        }

        private static void SetQueenPendingForTeam(CarromMatchState state, int team)
        {
            state.QueenState = team == 0
                ? QueenState.PendingCoverTeam0
                : team == 1
                    ? QueenState.PendingCoverTeam1
                    : QueenState.PendingCoverTeam2;
        }

        private static void SetQueenCoveredForTeam(CarromMatchState state, int team)
        {
            state.QueenState = team == 0
                ? QueenState.CoveredTeam0
                : team == 1
                    ? QueenState.CoveredTeam1
                    : QueenState.CoveredTeam2;
        }

        private static bool IsQueenCovered(CarromMatchState state)
        {
            return state.QueenState == QueenState.CoveredTeam0
                || state.QueenState == QueenState.CoveredTeam1
                || state.QueenState == QueenState.CoveredTeam2;
        }

        private static bool IsQueenPending(CarromMatchState state)
        {
            return state.QueenState == QueenState.PendingCoverTeam0
                || state.QueenState == QueenState.PendingCoverTeam1
                || state.QueenState == QueenState.PendingCoverTeam2;
        }

        private static bool ReturnOneFirstAvailable(CarromMatchState state)
        {
            return ReturnOnePocketedPiece(state, PieceKind.White)
                || ReturnOnePocketedPiece(state, PieceKind.Black);
        }

        private static int ResolveFreeForAllWinnerTeam(CarromMatchState state, int tieBreakerTeam)
        {
            int bestTeam = -1;
            int bestScore = -1;
            for (int t = 0; t < 3; t++)
            {
                if ((state.EliminatedMask & (1 << t)) != 0) continue;
                int sc = GetTeamScore(state, t);
                if (bestTeam == -1 || sc > bestScore)
                {
                    bestScore = sc;
                    bestTeam = t;
                }
            }
            if (tieBreakerTeam >= 0 && tieBreakerTeam < 3
                && (state.EliminatedMask & (1 << tieBreakerTeam)) == 0
                && GetTeamScore(state, tieBreakerTeam) == bestScore)
            {
                return tieBreakerTeam;
            }
            return bestTeam >= 0 ? bestTeam : 0;
        }

        private static TrajectoryFrame CaptureFrame(CarromMatchState state, int substep)
        {
            var arr = new PieceFramePos[state.Pieces.Count];
            for (int i = 0; i < state.Pieces.Count; i++)
            {
                PieceState p = state.Pieces[i];
                arr[i] = new PieceFramePos { Id = p.Id, X = p.X, Y = p.Y, Pocketed = p.Pocketed };
            }
            return new TrajectoryFrame { Substep = substep, Positions = arr };
        }

        public struct LiveSubstepEvents
        {
            public bool HadPieceImpact;
            public long MaxImpactSpeed;
            public long ImpactX;
            public long ImpactY;
            public bool HadWallBounce;
            public long WallImpactSpeed;
            public long WallX;
            public long WallY;
            public int PocketStartIdx;
            public int PocketEndIdx;
        }

        public class CarromLiveShotSim
        {
            public ShotCommand Cmd;
            public bool Active;
            public int Substep;
            public int PieceCollisions;
            public int WallBounces;
            public long MaxImpactSpeed;
            public readonly List<PocketEvent> PocketEvents = new List<PocketEvent>(16);

            public void Reset(ShotCommand cmd)
            {
                Cmd = cmd;
                Active = true;
                Substep = 0;
                PieceCollisions = 0;
                WallBounces = 0;
                MaxImpactSpeed = 0L;
                PocketEvents.Clear();
            }
        }

        /// <summary>
        /// Zero-allocation incremental shot starter. Shares 100% bit-exact fixed-point math
        /// with `ExecuteShot` and the TypeScript authoritative server while eliminating the
        /// synchronous 3,360-substep release freeze on mobile WebGL.
        /// </summary>
        public static ShotRejectReason BeginLiveShot(CarromMatchState state, ShotCommand cmd, CarromLiveShotSim sim)
        {
            ShotRejectReason reject = ValidateShot(state, cmd);
            if (reject != ShotRejectReason.None)
            {
                if (sim != null) sim.Active = false;
                return reject;
            }

            sim.Reset(cmd);
            int seatBit = 1 << (cmd.Seat & 3);
            if (cmd.UseBoricPowder)
            {
                state.PowderUsedMask |= seatBit;
                state.PowderTurnsRemaining = 2;
            }
            if (cmd.UsePowerShot)
            {
                state.PowerShotUsedMask |= seatBit;
            }
            if (cmd.UseProSight)
            {
                state.ProSightUsedMask |= seatBit;
            }

            PieceState striker = state.Pieces[state.Pieces.Count - 1];
            Vec2Micro strikerPos = GetStrikerBaselinePosition(cmd.Seat, state.PlayerCount, cmd.StrikerSlideMicro);
            striker.X = strikerPos.X;
            striker.Y = strikerPos.Y;
            striker.Pocketed = false;

            long aimMagSq = cmd.AimDirXMicro * cmd.AimDirXMicro + cmd.AimDirYMicro * cmd.AimDirYMicro;
            long aimMag = CarromFixedMath.ISqrt64(aimMagSq);
            long dirX = (cmd.AimDirXMicro * SCALE) / aimMag;
            long dirY = (cmd.AimDirYMicro * SCALE) / aimMag;

            long launchSpeed = MIN_LAUNCH_SPEED + CarromFixedMath.MulFix(MAX_LAUNCH_SPEED - MIN_LAUNCH_SPEED, cmd.PowerMicro);
            if (cmd.UsePowerShot)
            {
                launchSpeed = CarromFixedMath.MulFix(launchSpeed, POWER_SHOT_SPEED_NUM);
            }
            striker.Vx = CarromFixedMath.MulFix(dirX, launchSpeed);
            striker.Vy = CarromFixedMath.MulFix(dirY, launchSpeed);
            return ShotRejectReason.None;
        }

        /// <summary>
        /// Advances ONE deterministic 240Hz fixed-point physics substep with zero heap allocations.
        /// Returns true if any piece is still moving and substeps remain; false when settled.
        /// </summary>
        public static bool StepLiveSubstep(CarromMatchState state, CarromLiveShotSim sim, out LiveSubstepEvents ev)
        {
            ev = default;
            if (sim == null || !sim.Active || sim.Substep >= MAX_SIM_SUBSTEPS)
            {
                return false;
            }

            sim.Substep++;
            int step = sim.Substep;
            int n = state.Pieces.Count;
            ev.PocketStartIdx = sim.PocketEvents.Count;

            // 1. Integrate positions
            for (int i = 0; i < n; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Pocketed) continue;
                p.X += p.Vx / SUBSTEPS_PER_SEC;
                p.Y += p.Vy / SUBSTEPS_PER_SEC;
            }

            // 2. Pocket capture before wall clamp
            for (int i = 0; i < n; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Pocketed) continue;
                for (int k = 0; k < 4; k++)
                {
                    long dx = p.X - Pockets[k].X;
                    long dy = p.Y - Pockets[k].Y;
                    if (dx * dx + dy * dy <= POCKET_RADIUS_SQ)
                    {
                        p.Pocketed = true;
                        p.Vx = 0L;
                        p.Vy = 0L;
                        p.X = Pockets[k].X;
                        p.Y = Pockets[k].Y;
                        sim.PocketEvents.Add(new PocketEvent { Substep = step, PieceId = p.Id, Kind = p.Kind, PocketIndex = k });
                        break;
                    }
                }
            }

            // 3. Cushion wall bounces
            for (int i = 0; i < n; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Pocketed) continue;
                long limit = BOARD_HALF - p.Radius;
                if (p.X < -limit)
                {
                    p.X = -limit;
                    if (p.Vx < 0L)
                    {
                        long spd = -p.Vx;
                        p.Vx = -CarromFixedMath.MulFix(p.Vx, RESTITUTION_WALL);
                        sim.WallBounces++;
                        if (spd > ev.WallImpactSpeed) { ev.HadWallBounce = true; ev.WallImpactSpeed = spd; ev.WallX = p.X; ev.WallY = p.Y; }
                    }
                }
                else if (p.X > limit)
                {
                    p.X = limit;
                    if (p.Vx > 0L)
                    {
                        long spd = p.Vx;
                        p.Vx = -CarromFixedMath.MulFix(p.Vx, RESTITUTION_WALL);
                        sim.WallBounces++;
                        if (spd > ev.WallImpactSpeed) { ev.HadWallBounce = true; ev.WallImpactSpeed = spd; ev.WallX = p.X; ev.WallY = p.Y; }
                    }
                }
                if (p.Y < -limit)
                {
                    p.Y = -limit;
                    if (p.Vy < 0L)
                    {
                        long spd = -p.Vy;
                        p.Vy = -CarromFixedMath.MulFix(p.Vy, RESTITUTION_WALL);
                        sim.WallBounces++;
                        if (spd > ev.WallImpactSpeed) { ev.HadWallBounce = true; ev.WallImpactSpeed = spd; ev.WallX = p.X; ev.WallY = p.Y; }
                    }
                }
                else if (p.Y > limit)
                {
                    p.Y = limit;
                    if (p.Vy > 0L)
                    {
                        long spd = p.Vy;
                        p.Vy = -CarromFixedMath.MulFix(p.Vy, RESTITUTION_WALL);
                        sim.WallBounces++;
                        if (spd > ev.WallImpactSpeed) { ev.HadWallBounce = true; ev.WallImpactSpeed = spd; ev.WallX = p.X; ev.WallY = p.Y; }
                    }
                }
            }

            // 4. Iterative circle-circle solver
            for (int iter = 0; iter < SOLVER_ITERS; iter++)
            {
                for (int i = 0; i < n - 1; i++)
                {
                    PieceState a = state.Pieces[i];
                    if (a.Pocketed) continue;
                    for (int j = i + 1; j < n; j++)
                    {
                        PieceState b = state.Pieces[j];
                        if (b.Pocketed) continue;

                        long dx = b.X - a.X;
                        long dy = b.Y - a.Y;
                        long minDist = a.Radius + b.Radius;
                        long distSq = dx * dx + dy * dy;

                        if (distSq < minDist * minDist)
                        {
                            long dist = CarromFixedMath.ISqrt64(distSq);
                            long nx, ny;
                            if (dist == 0L)
                            {
                                nx = SCALE;
                                ny = 0L;
                                dist = 1L;
                            }
                            else
                            {
                                nx = (dx * SCALE) / dist;
                                ny = (dy * SCALE) / dist;
                            }

                            long invSum = a.InvMass + b.InvMass;
                            long pen = minDist - dist;
                            if (pen > POS_SLOP)
                            {
                                long corrMag = CarromFixedMath.MulFix(pen - POS_SLOP, POS_CORRECTION_NUM);
                                long corrUnit = (corrMag * SCALE) / invSum;
                                long corrA = CarromFixedMath.MulFix(corrUnit, a.InvMass);
                                long corrB = CarromFixedMath.MulFix(corrUnit, b.InvMass);
                                a.X -= CarromFixedMath.MulFix(corrA, nx);
                                a.Y -= CarromFixedMath.MulFix(corrA, ny);
                                b.X += CarromFixedMath.MulFix(corrB, nx);
                                b.Y += CarromFixedMath.MulFix(corrB, ny);
                            }

                            long rvx = b.Vx - a.Vx;
                            long rvy = b.Vy - a.Vy;
                            long vn = (rvx * nx + rvy * ny) / SCALE;
                            if (vn < 0L)
                            {
                                long jNum = -CarromFixedMath.MulFix(SCALE + RESTITUTION_PIECE, vn);
                                long jScalar = (jNum * SCALE) / invSum;
                                long impX = CarromFixedMath.MulFix(jScalar, nx);
                                long impY = CarromFixedMath.MulFix(jScalar, ny);

                                a.Vx -= CarromFixedMath.MulFix(impX, a.InvMass);
                                a.Vy -= CarromFixedMath.MulFix(impY, a.InvMass);
                                b.Vx += CarromFixedMath.MulFix(impX, b.InvMass);
                                b.Vy += CarromFixedMath.MulFix(impY, b.InvMass);

                                if (iter == 0)
                                {
                                    sim.PieceCollisions++;
                                    long impact = -vn;
                                    if (impact > sim.MaxImpactSpeed) sim.MaxImpactSpeed = impact;
                                    if (impact > ev.MaxImpactSpeed)
                                    {
                                        ev.HadPieceImpact = true;
                                        ev.MaxImpactSpeed = impact;
                                        ev.ImpactX = (a.X + b.X) / 2L;
                                        ev.ImpactY = (a.Y + b.Y) / 2L;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // 5. Post-solver pocket capture + wall clamp
            for (int i = 0; i < n; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Pocketed) continue;
                bool dropped = false;
                for (int k = 0; k < 4; k++)
                {
                    long dx = p.X - Pockets[k].X;
                    long dy = p.Y - Pockets[k].Y;
                    if (dx * dx + dy * dy <= POCKET_RADIUS_SQ)
                    {
                        p.Pocketed = true;
                        p.Vx = 0L;
                        p.Vy = 0L;
                        p.X = Pockets[k].X;
                        p.Y = Pockets[k].Y;
                        sim.PocketEvents.Add(new PocketEvent { Substep = step, PieceId = p.Id, Kind = p.Kind, PocketIndex = k });
                        dropped = true;
                        break;
                    }
                }
                if (dropped) continue;
                long limit = BOARD_HALF - p.Radius;
                if (p.X < -limit) p.X = -limit;
                else if (p.X > limit) p.X = limit;
                if (p.Y < -limit) p.Y = -limit;
                else if (p.Y > limit) p.Y = limit;
            }

            // 6. Powder friction + viscous drag + sleep stop
            long activeFriction = state.PowderTurnsRemaining > 0
                ? FRICTION_DECEL_POWDER_PER_SUBSTEP
                : FRICTION_DECEL_PER_SUBSTEP;
            bool anyMoving = false;
            for (int i = 0; i < n; i++)
            {
                PieceState p = state.Pieces[i];
                if (p.Pocketed) continue;
                long vx = (p.Vx * DRAG_NUM) / DRAG_DEN;
                long vy = (p.Vy * DRAG_NUM) / DRAG_DEN;
                long speedSq = vx * vx + vy * vy;
                if (speedSq <= SLEEP_SPEED_SQ)
                {
                    p.Vx = 0L;
                    p.Vy = 0L;
                }
                else
                {
                    long speed = CarromFixedMath.ISqrt64(speedSq);
                    long newSpeed = speed - activeFriction;
                    if (newSpeed <= SLEEP_SPEED)
                    {
                        p.Vx = 0L;
                        p.Vy = 0L;
                    }
                    else
                    {
                        p.Vx = (vx * newSpeed) / speed;
                        p.Vy = (vy * newSpeed) / speed;
                        anyMoving = true;
                    }
                }
            }

            ev.PocketEndIdx = sim.PocketEvents.Count;
            if (!anyMoving || sim.Substep >= MAX_SIM_SUBSTEPS)
            {
                sim.Active = false;
                return false;
            }
            return true;
        }

        public static ShotOutcome FinalizeLiveShot(
            CarromMatchState state,
            CarromLiveShotSim sim,
            List<TrajectoryFrame> trajectory = null)
        {
            sim.Active = false;
            int n = state.Pieces.Count;
            for (int i = 0; i < n; i++)
            {
                state.Pieces[i].Vx = 0L;
                state.Pieces[i].Vy = 0L;
            }

            PieceState striker = state.Pieces[n - 1];
            ShotCommand cmd = sim.Cmd;
            var pocketEvents = new List<PocketEvent>(sim.PocketEvents);
            int substepsSimulated = sim.Substep;
            int pieceCollisions = sim.PieceCollisions;
            int wallBounces = sim.WallBounces;
            long maxImpactSpeed = sim.MaxImpactSpeed;

            state.ShotCount++;
            if (state.PowderTurnsRemaining > 0)
            {
                state.PowderTurnsRemaining--;
            }

            // ==================== RULES EVALUATION ====================
            int activeTeam = GetTeamForSeat(cmd.Seat, state.PlayerCount);
            PieceKind ownKind = activeTeam == 0 ? PieceKind.White : PieceKind.Black;

            bool strikerFouled = false;
            int whitePocketed = 0;
            int blackPocketed = 0;
            bool queenPocketedThisShot = false;

            for (int i = 0; i < pocketEvents.Count; i++)
            {
                PocketEvent ev = pocketEvents[i];
                if (ev.Kind == PieceKind.Striker) strikerFouled = true;
                else if (ev.Kind == PieceKind.White) whitePocketed++;
                else if (ev.Kind == PieceKind.Black) blackPocketed++;
                else if (ev.Kind == PieceKind.Queen) queenPocketedThisShot = true;
            }

            int ownPocketed = activeTeam == 0 ? whitePocketed : blackPocketed;
            bool queenCoveredThisShot = false;
            bool queenReturnedToCenter = false;
            int penaltyPiecesReturned = 0;
            bool extraTurnAwarded = false;

            if (state.PlayerCount == 3 && state.Mode != CarromMode.TrickShot)
            {
                int anyPuckCount = whitePocketed + blackPocketed;
                if (state.Mode == CarromMode.DiscPool)
                {
                    if (strikerFouled)
                    {
                        AddTeamScore(state, activeTeam, -1);
                        if (ReturnOneFirstAvailable(state)) penaltyPiecesReturned++;
                    }
                    else if (anyPuckCount > 0)
                    {
                        AddTeamScore(state, activeTeam, anyPuckCount);
                        extraTurnAwarded = true;
                    }
                    int pucksLeft = CountRemaining(state, PieceKind.White) + CountRemaining(state, PieceKind.Black);
                    if (pucksLeft == 0)
                    {
                        state.IsFinished = true;
                        state.WinnerTeam = ResolveFreeForAllWinnerTeam(state, activeTeam);
                    }
                }
                else if (state.Mode == CarromMode.ClassicQueen)
                {
                    bool wasPendingOwn = IsQueenPendingForTeam(state, activeTeam);
                    if (strikerFouled)
                    {
                        if (queenPocketedThisShot || wasPendingOwn)
                        {
                            if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                        }
                        if (ReturnOneFirstAvailable(state)) penaltyPiecesReturned++;
                        AddTeamScore(state, activeTeam, -1);
                    }
                    else
                    {
                        if (anyPuckCount > 0) AddTeamScore(state, activeTeam, anyPuckCount);
                        if (wasPendingOwn)
                        {
                            if (anyPuckCount > 0)
                            {
                                SetQueenCoveredForTeam(state, activeTeam);
                                AddTeamScore(state, activeTeam, 3);
                                queenCoveredThisShot = true;
                                extraTurnAwarded = true;
                            }
                            else
                            {
                                if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                            }
                        }
                        else if (queenPocketedThisShot)
                        {
                            if (anyPuckCount > 0)
                            {
                                SetQueenCoveredForTeam(state, activeTeam);
                                AddTeamScore(state, activeTeam, 3);
                                queenCoveredThisShot = true;
                                extraTurnAwarded = true;
                            }
                            else
                            {
                                SetQueenPendingForTeam(state, activeTeam);
                                extraTurnAwarded = true;
                            }
                        }
                        else if (anyPuckCount > 0)
                        {
                            extraTurnAwarded = true;
                        }
                    }

                    int pucksLeft = CountRemaining(state, PieceKind.White) + CountRemaining(state, PieceKind.Black);
                    if (state.QueenState == QueenState.OnBoard && pucksLeft == 0)
                    {
                        if (ReturnOneFirstAvailable(state))
                        {
                            penaltyPiecesReturned++;
                            if (!strikerFouled && anyPuckCount > 0) AddTeamScore(state, activeTeam, -1);
                        }
                        extraTurnAwarded = false;
                    }
                    else if (IsQueenPending(state) && pucksLeft == 0)
                    {
                        if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                        if (ReturnOneFirstAvailable(state))
                        {
                            penaltyPiecesReturned++;
                            if (!strikerFouled && anyPuckCount > 0) AddTeamScore(state, activeTeam, -1);
                        }
                        extraTurnAwarded = false;
                    }

                    int pucksRemainingAfter = CountRemaining(state, PieceKind.White) + CountRemaining(state, PieceKind.Black);
                    if (IsQueenCovered(state) && pucksRemainingAfter == 0)
                    {
                        state.IsFinished = true;
                        state.WinnerTeam = ResolveFreeForAllWinnerTeam(state, activeTeam);
                    }
                }
                else if (state.Mode == CarromMode.Freestyle)
                {
                    bool anyPuckPocketed = anyPuckCount > 0;
                    int shotPuckPoints = whitePocketed * 10 + blackPocketed * 20;
                    bool wasPendingOwn = IsQueenPendingForTeam(state, activeTeam);

                    if (strikerFouled)
                    {
                        if (queenPocketedThisShot || wasPendingOwn)
                        {
                            if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                        }
                        if (ReturnOneFirstAvailable(state)) penaltyPiecesReturned++;
                        AddTeamScore(state, activeTeam, -10);
                    }
                    else
                    {
                        if (shotPuckPoints > 0) AddTeamScore(state, activeTeam, shotPuckPoints);
                        if (wasPendingOwn)
                        {
                            if (anyPuckPocketed)
                            {
                                SetQueenCoveredForTeam(state, activeTeam);
                                queenCoveredThisShot = true;
                                AddTeamScore(state, activeTeam, 50);
                                extraTurnAwarded = true;
                            }
                            else
                            {
                                if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                            }
                        }
                        else if (queenPocketedThisShot)
                        {
                            if (anyPuckPocketed)
                            {
                                SetQueenCoveredForTeam(state, activeTeam);
                                queenCoveredThisShot = true;
                                AddTeamScore(state, activeTeam, 50);
                                extraTurnAwarded = true;
                            }
                            else
                            {
                                SetQueenPendingForTeam(state, activeTeam);
                                extraTurnAwarded = true;
                            }
                        }
                        else if (anyPuckPocketed)
                        {
                            extraTurnAwarded = true;
                        }
                    }

                    int totalRemaining =
                        CountRemaining(state, PieceKind.White) +
                        CountRemaining(state, PieceKind.Black) +
                        CountRemaining(state, PieceKind.Queen);
                    if (state.Team0Score >= state.FreestyleTarget
                        || state.Team1Score >= state.FreestyleTarget
                        || state.Team2Score >= state.FreestyleTarget
                        || totalRemaining == 0)
                    {
                        state.IsFinished = true;
                        state.WinnerTeam = ResolveFreeForAllWinnerTeam(state, activeTeam);
                    }
                }
            }
            else if (state.Mode == CarromMode.DiscPool)
            {
                if (strikerFouled)
                {
                    if (ReturnOnePocketedPiece(state, ownKind)) penaltyPiecesReturned++;
                }
                else if (ownPocketed > 0)
                {
                    extraTurnAwarded = true;
                }

                int whiteLeft = CountRemaining(state, PieceKind.White);
                int blackLeft = CountRemaining(state, PieceKind.Black);
                state.Team0Score = 9 - whiteLeft;
                state.Team1Score = 9 - blackLeft;

                if (whiteLeft == 0 && blackLeft == 0)
                {
                    state.IsFinished = true;
                    state.WinnerTeam = strikerFouled ? 1 - activeTeam : activeTeam;
                }
                else if (whiteLeft == 0)
                {
                    state.IsFinished = true;
                    state.WinnerTeam = 0;
                }
                else if (blackLeft == 0)
                {
                    state.IsFinished = true;
                    state.WinnerTeam = 1;
                }
            }
            else if (state.Mode == CarromMode.ClassicQueen)
            {
                bool wasPendingOwn =
                    (activeTeam == 0 && state.QueenState == QueenState.PendingCoverTeam0) ||
                    (activeTeam == 1 && state.QueenState == QueenState.PendingCoverTeam1);

                if (strikerFouled)
                {
                    if (queenPocketedThisShot || wasPendingOwn)
                    {
                        if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                    }
                    if (ReturnOnePocketedPiece(state, ownKind)) penaltyPiecesReturned++;
                }
                else
                {
                    if (wasPendingOwn)
                    {
                        if (ownPocketed > 0)
                        {
                            state.QueenState = activeTeam == 0 ? QueenState.CoveredTeam0 : QueenState.CoveredTeam1;
                            queenCoveredThisShot = true;
                            extraTurnAwarded = true;
                        }
                        else
                        {
                            if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                        }
                    }
                    else if (queenPocketedThisShot)
                    {
                        if (ownPocketed > 0)
                        {
                            state.QueenState = activeTeam == 0 ? QueenState.CoveredTeam0 : QueenState.CoveredTeam1;
                            queenCoveredThisShot = true;
                            extraTurnAwarded = true;
                        }
                        else
                        {
                            state.QueenState = activeTeam == 0 ? QueenState.PendingCoverTeam0 : QueenState.PendingCoverTeam1;
                            extraTurnAwarded = true;
                        }
                    }
                    else if (ownPocketed > 0)
                    {
                        extraTurnAwarded = true;
                    }
                }

                PieceKind oppKind = activeTeam == 0 ? PieceKind.Black : PieceKind.White;
                int ownLeft = CountRemaining(state, ownKind);
                int oppLeft = CountRemaining(state, oppKind);

                if (state.QueenState == QueenState.OnBoard)
                {
                    if (ownLeft == 0)
                    {
                        if (ReturnOnePocketedPiece(state, ownKind)) penaltyPiecesReturned++;
                        extraTurnAwarded = false;
                    }
                    if (oppLeft == 0)
                    {
                        if (ReturnOnePocketedPiece(state, oppKind)) penaltyPiecesReturned++;
                        extraTurnAwarded = false;
                    }
                }
                else if (state.QueenState == QueenState.PendingCoverTeam0 || state.QueenState == QueenState.PendingCoverTeam1)
                {
                    if (oppLeft == 0)
                    {
                        if (ReturnOnePocketedPiece(state, oppKind)) penaltyPiecesReturned++;
                    }
                    ownLeft = CountRemaining(state, ownKind);
                    if (ownLeft == 0)
                    {
                        if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                        if (ReturnOnePocketedPiece(state, ownKind)) penaltyPiecesReturned++;
                        extraTurnAwarded = false;
                    }
                }

                int whiteLeft = CountRemaining(state, PieceKind.White);
                int blackLeft = CountRemaining(state, PieceKind.Black);
                bool team0HasQueen = state.QueenState == QueenState.CoveredTeam0;
                bool team1HasQueen = state.QueenState == QueenState.CoveredTeam1;
                int qBonus0 = team0HasQueen ? 3 : 0;
                int qBonus1 = team1HasQueen ? 3 : 0;
                state.Team0Score = (9 - whiteLeft) + qBonus0;
                state.Team1Score = (9 - blackLeft) + qBonus1;

                // Classic Queen: a team must clear ALL 9 of its own coins (0 remaining) AND the Queen must be covered.
                if ((team0HasQueen || team1HasQueen) && (whiteLeft == 0 || blackLeft == 0))
                {
                    state.IsFinished = true;
                    if (whiteLeft == 0 && blackLeft == 0)
                        state.WinnerTeam = strikerFouled ? 1 - activeTeam : activeTeam;
                    else
                        state.WinnerTeam = whiteLeft == 0 ? 0 : 1;

                    if (state.WinnerTeam == 0)
                        state.Team0Score = 9 + blackLeft + (team0HasQueen ? 3 : 0);
                    else
                        state.Team1Score = 9 + whiteLeft + (team1HasQueen ? 3 : 0);
                }
            }
            else if (state.Mode == CarromMode.Freestyle)
            {
                bool anyPuckPocketed = whitePocketed + blackPocketed > 0;
                int shotPuckPoints = whitePocketed * 10 + blackPocketed * 20;
                bool wasPendingOwn =
                    (activeTeam == 0 && state.QueenState == QueenState.PendingCoverTeam0) ||
                    (activeTeam == 1 && state.QueenState == QueenState.PendingCoverTeam1);

                if (strikerFouled)
                {
                    if (queenPocketedThisShot || wasPendingOwn)
                    {
                        if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                    }
                    if (ReturnOnePocketedPiece(state, PieceKind.White))
                        penaltyPiecesReturned++;
                    else if (ReturnOnePocketedPiece(state, PieceKind.Black))
                        penaltyPiecesReturned++;

                    if (activeTeam == 0) state.Team0Score = Math.Max(0, state.Team0Score - 10);
                    else state.Team1Score = Math.Max(0, state.Team1Score - 10);
                }
                else
                {
                    if (activeTeam == 0) state.Team0Score += shotPuckPoints;
                    else state.Team1Score += shotPuckPoints;

                    if (wasPendingOwn)
                    {
                        if (anyPuckPocketed)
                        {
                            state.QueenState = activeTeam == 0 ? QueenState.CoveredTeam0 : QueenState.CoveredTeam1;
                            queenCoveredThisShot = true;
                            if (activeTeam == 0) state.Team0Score += 50;
                            else state.Team1Score += 50;
                            extraTurnAwarded = true;
                        }
                        else
                        {
                            if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                        }
                    }
                    else if (queenPocketedThisShot)
                    {
                        if (anyPuckPocketed)
                        {
                            state.QueenState = activeTeam == 0 ? QueenState.CoveredTeam0 : QueenState.CoveredTeam1;
                            queenCoveredThisShot = true;
                            if (activeTeam == 0) state.Team0Score += 50;
                            else state.Team1Score += 50;
                            extraTurnAwarded = true;
                        }
                        else
                        {
                            state.QueenState = activeTeam == 0 ? QueenState.PendingCoverTeam0 : QueenState.PendingCoverTeam1;
                            extraTurnAwarded = true;
                        }
                    }
                    else if (anyPuckPocketed)
                    {
                        extraTurnAwarded = true;
                    }
                }

                int totalRemaining =
                    CountRemaining(state, PieceKind.White) +
                    CountRemaining(state, PieceKind.Black) +
                    CountRemaining(state, PieceKind.Queen);

                if (state.Team0Score >= state.FreestyleTarget || state.Team1Score >= state.FreestyleTarget || totalRemaining == 0)
                {
                    state.IsFinished = true;
                    if (state.Team0Score > state.Team1Score) state.WinnerTeam = 0;
                    else if (state.Team1Score > state.Team0Score) state.WinnerTeam = 1;
                    else state.WinnerTeam = activeTeam;
                }
            }
            else if (state.Mode == CarromMode.TrickShot)
            {
                bool anyTargetPocketed = whitePocketed + blackPocketed > 0;
                bool wasPending = state.QueenState == QueenState.PendingCoverTeam0;

                if (strikerFouled)
                {
                    if (queenPocketedThisShot || wasPending)
                    {
                        if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                    }
                    if (ReturnOnePocketedPiece(state, PieceKind.White)) penaltyPiecesReturned++;
                    else if (ReturnOnePocketedPiece(state, PieceKind.Black)) penaltyPiecesReturned++;
                }
                else if (state.QueenState != QueenState.Removed)
                {
                    if (wasPending)
                    {
                        if (anyTargetPocketed)
                        {
                            state.QueenState = QueenState.CoveredTeam0;
                            queenCoveredThisShot = true;
                        }
                        else
                        {
                            if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                        }
                    }
                    else if (queenPocketedThisShot)
                    {
                        if (anyTargetPocketed)
                        {
                            state.QueenState = QueenState.CoveredTeam0;
                            queenCoveredThisShot = true;
                        }
                        else
                        {
                            state.QueenState = QueenState.PendingCoverTeam0;
                        }
                    }
                }

                // Guard Queen Trick Shots against unwinnable 0-puck state before Queen is covered (mirrors ClassicQueen)
                int pucksLeftTrick = CountRemaining(state, PieceKind.White) + CountRemaining(state, PieceKind.Black);
                if (state.QueenState == QueenState.OnBoard && pucksLeftTrick == 0)
                {
                    if (ReturnOneFirstAvailable(state)) penaltyPiecesReturned++;
                }
                else if (state.QueenState == QueenState.PendingCoverTeam0 && pucksLeftTrick == 0)
                {
                    if (ReturnQueenToBoard(state)) queenReturnedToCenter = true;
                    if (ReturnOneFirstAvailable(state)) penaltyPiecesReturned++;
                }

                int remainingTargets =
                    CountRemaining(state, PieceKind.White) +
                    CountRemaining(state, PieceKind.Black) +
                    CountRemaining(state, PieceKind.Queen);

                int totalTargets = state.Pieces.Count - 1;
                state.Team0Score = totalTargets - remainingTargets;

                bool queenResolved =
                    state.QueenState == QueenState.Removed || state.QueenState == QueenState.CoveredTeam0;

                if (remainingTargets == 0 && queenResolved)
                {
                    state.IsFinished = true;
                    state.WinnerTeam = 0;
                    if (state.ShotCount <= state.TrickParShots) state.TrickStarsEarned = 3;
                    else if (state.ShotCount <= state.TrickParShots + 1) state.TrickStarsEarned = 2;
                    else state.TrickStarsEarned = 1;
                }
                else if (state.ShotCount >= state.TrickMaxShots)
                {
                    state.IsFinished = true;
                    state.WinnerTeam = 2;
                    state.TrickStarsEarned = 0;
                }
                extraTurnAwarded = !state.IsFinished;
            }

            if (!state.IsFinished)
            {
                if (!extraTurnAwarded)
                {
                    AdvanceToNextActiveSeat(state);
                }
                state.TurnNumber++;
                long safeSlide = FindNearestValidStrikerSlide(state, state.ActiveSeat, 0L);
                Vec2Micro nextPos = GetStrikerBaselinePosition(state.ActiveSeat, state.PlayerCount, safeSlide);
                striker.X = nextPos.X;
                striker.Y = nextPos.Y;
                striker.Pocketed = false;
            }
            else
            {
                striker.Pocketed = false;
            }

            return new ShotOutcome
            {
                Accepted = true,
                RejectReason = ShotRejectReason.None,
                SubstepsSimulated = substepsSimulated,
                PieceCollisions = pieceCollisions,
                WallBounces = wallBounces,
                MaxImpactSpeed = maxImpactSpeed,
                PocketEvents = pocketEvents,
                StrikerFouled = strikerFouled,
                QueenPocketedThisShot = queenPocketedThisShot,
                QueenCoveredThisShot = queenCoveredThisShot,
                QueenReturnedToCenter = queenReturnedToCenter,
                PenaltyPiecesReturned = penaltyPiecesReturned,
                ExtraTurnAwarded = extraTurnAwarded,
                NextSeat = state.ActiveSeat,
                MatchFinished = state.IsFinished,
                WinnerTeam = state.WinnerTeam,
                StateHash = ComputeStateHash(state),
                Trajectory = trajectory
            };
        }

        public static ShotOutcome ExecuteShot(
            CarromMatchState state,
            ShotCommand cmd,
            bool recordTrajectory = false)
        {
            var sim = new CarromLiveShotSim();
            ShotRejectReason reject = BeginLiveShot(state, cmd, sim);
            if (reject != ShotRejectReason.None)
            {
                return new ShotOutcome
                {
                    Accepted = false,
                    RejectReason = reject,
                    NextSeat = state.ActiveSeat,
                    MatchFinished = state.IsFinished,
                    WinnerTeam = state.WinnerTeam,
                    StateHash = ComputeStateHash(state)
                };
            }

            List<TrajectoryFrame> trajectory = recordTrajectory ? new List<TrajectoryFrame>() : null;
            if (trajectory != null) trajectory.Add(CaptureFrame(state, 0));

            while (true)
            {
                bool running = StepLiveSubstep(state, sim, out _);
                if (trajectory != null && (sim.Substep % 2 == 0 || !running))
                {
                    trajectory.Add(CaptureFrame(state, sim.Substep));
                }
                if (!running) break;
            }

            return FinalizeLiveShot(state, sim, trajectory);
        }
    }
}
