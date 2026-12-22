using System;
using System.Collections.Generic;
using System.Text;
using Emperor.CarromClash.Core;

/// <summary>
/// Standalone C# Parity Runner compiled directly against the REAL Unity C# Core source files
/// (`CarromFixedMath.cs`, `CarromEngine.cs`, `CarromTrickShotCatalog.cs`).
/// Emits canonical JSON matching TypeScript `parityVectors.ts` for bit-exact verification.
/// </summary>
public static class CarromParityRunner
{
    private struct DeterministicRng64
    {
        private ulong _s;

        public DeterministicRng64(ulong seed)
        {
            _s = seed == 0UL ? 0x9e3779b97f4a7c15UL : seed;
        }

        public ulong NextU64()
        {
            ulong x = _s;
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            _s = x;
            return unchecked(x * 0x2545f4914f6cdd1dUL);
        }

        public long NextRange(long minInclusive, long maxInclusive)
        {
            ulong span = (ulong)(maxInclusive - minInclusive) + 1UL;
            return minInclusive + (long)(NextU64() % span);
        }
    }

    private sealed class ShotRecord
    {
        public int ShotIndex;
        public ShotOutcome Outcome;
        public QueenState QueenState;
        public int Team0Score;
        public int Team1Score;
        public int Team2Score;
        public int TrickStarsEarned;
    }

    private sealed class ScenarioReport
    {
        public string Name;
        public string InitialHash;
        public List<ShotRecord> Shots = new List<ShotRecord>();
        public string FinalHash;
    }

    private static ShotRecord RunRecordedShot(CarromMatchState st, int index, ShotCommand cmd)
    {
        ShotOutcome outc = CarromEngine.ExecuteShot(st, cmd, false);
        return new ShotRecord
        {
            ShotIndex = index,
            Outcome = outc,
            QueenState = st.QueenState,
            Team0Score = st.Team0Score,
            Team1Score = st.Team1Score,
            Team2Score = st.Team2Score,
            TrickStarsEarned = st.TrickStarsEarned
        };
    }

    public static void Main()
    {
        var reports = new List<ScenarioReport>();

        // 1. Disc Pool 1v1 Full Break + Multi-Turn Exchange
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.DiscPool, 2);
            var rep = new ScenarioReport { Name = "disc_pool_break_sequence", InitialHash = CarromEngine.ComputeStateHash(st) };
            var seq = new (long slide, long dx, long dy, long power)[]
            {
                (150_000L, -140_000L, 990_000L, 950_000L),
                (-200_000L, 220_000L, -975_000L, 820_000L),
                (0L, 450_000L, 890_000L, 760_000L),
                (300_000L, -620_000L, -780_000L, 680_000L),
                (-400_000L, 710_000L, 700_000L, 910_000L)
            };
            for (int i = 0; i < seq.Length && !st.IsFinished; i++)
            {
                long safeSlide = CarromEngine.FindNearestValidStrikerSlide(st, st.ActiveSeat, seq[i].slide);
                rep.Shots.Add(RunRecordedShot(st, i, new ShotCommand
                {
                    Seat = st.ActiveSeat,
                    StrikerSlideMicro = safeSlide,
                    AimDirXMicro = seq[i].dx,
                    AimDirYMicro = seq[i].dy,
                    PowerMicro = seq[i].power
                }));
            }
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 2. Classic Queen Same-Shot Cover
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = false; p.X = 390_000L; p.Y = 390_000L; }
                else if (p.Id == 1) { p.Pocketed = false; p.X = 335_000L; p.Y = 335_000L; }
                else if (p.Id == 3) { p.Pocketed = false; p.X = -250_000L; p.Y = 0L; }
                else if (p.Id == 5) { p.Pocketed = false; p.X = -380_000L; p.Y = 250_000L; }
                else if (p.Id == 2) { p.Pocketed = false; p.X = -250_000L; p.Y = 180_000L; }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }
            var rep = new ScenarioReport { Name = "classic_queen_same_shot_cover", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = -1_000_000L,
                AimDirXMicro = 581_109L,
                AimDirYMicro = 641_109L,
                PowerMicro = 420_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 3. Classic Queen Pending Cover -> Next Shot Cover
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = false; p.X = 310_000L; p.Y = 310_000L; }
                else if (p.Id == 1) { p.Pocketed = false; p.X = -310_000L; p.Y = 310_000L; }
                else if (p.Id == 3) { p.Pocketed = false; p.X = 0L; p.Y = 120_000L; }
                else if (p.Id == 5) { p.Pocketed = false; p.X = -420_000L; p.Y = -250_000L; }
                else if (p.Id == 2) { p.Pocketed = false; p.X = -120_000L; p.Y = -50_000L; }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }
            var rep = new ScenarioReport { Name = "classic_queen_pending_then_cover", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 300_000L,
                AimDirXMicro = 185_609L,
                AimDirYMicro = 616_109L,
                PowerMicro = 420_000L
            }));
            rep.Shots.Add(RunRecordedShot(st, 1, new ShotCommand
            {
                Seat = st.ActiveSeat,
                StrikerSlideMicro = 1_000_000L,
                AimDirXMicro = -556_109L,
                AimDirYMicro = 616_109L,
                PowerMicro = 350_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 4. Classic Queen Pending Cover -> Missed Cover -> Returns To Center
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = false; p.X = 310_000L; p.Y = 310_000L; }
                else if (p.Id == 1) { p.Pocketed = false; p.X = 0L; p.Y = 0L; }
                else if (p.Id == 2) { p.Pocketed = false; p.X = -200_000L; p.Y = 100_000L; }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }
            var rep = new ScenarioReport { Name = "classic_queen_uncovered_return", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 300_000L,
                AimDirXMicro = 185_609L,
                AimDirYMicro = 616_109L,
                PowerMicro = 420_000L
            }));
            rep.Shots.Add(RunRecordedShot(st, 1, new ShotCommand
            {
                Seat = st.ActiveSeat,
                StrikerSlideMicro = 0L,
                AimDirXMicro = -1_000_000L,
                AimDirYMicro = 100_000L,
                PowerMicro = 100_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 5. Striker Foul -> Returns Pocketed Piece to Center Spiral + Passes Turn
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.DiscPool, 2);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 1) { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }
            var rep = new ScenarioReport { Name = "striker_foul_and_return", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 1_000_000L,
                AimDirXMicro = 171_000L,
                AimDirYMicro = -111_000L,
                PowerMicro = 450_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 6. Freestyle Scoring + Cushion Double Bank
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.Freestyle, 2, 120);
            var rep = new ScenarioReport { Name = "freestyle_cushion_bank", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 700_000L,
                AimDirXMicro = -850_000L,
                AimDirYMicro = 526_000L,
                PowerMicro = 1_000_000L
            }));
            rep.Shots.Add(RunRecordedShot(st, 1, new ShotCommand
            {
                Seat = st.ActiveSeat,
                StrikerSlideMicro = CarromEngine.FindNearestValidStrikerSlide(st, st.ActiveSeat, -500_000L),
                AimDirXMicro = 420_000L,
                AimDirYMicro = -907_000L,
                PowerMicro = 880_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 7. 2v2 Teams Full 4-Seat Rotation
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 4);
            var rep = new ScenarioReport { Name = "teams_2v2_4seat_rotation", InitialHash = CarromEngine.ComputeStateHash(st) };
            var dirs = new (long dx, long dy)[]
            {
                (300_000L, 950_000L),
                (-950_000L, 300_000L),
                (-300_000L, -950_000L),
                (950_000L, -300_000L),
                (0L, 1_000_000L)
            };
            for (int i = 0; i < dirs.Length && !st.IsFinished; i++)
            {
                long safeSlide = CarromEngine.FindNearestValidStrikerSlide(st, st.ActiveSeat, 250_000L);
                rep.Shots.Add(RunRecordedShot(st, i, new ShotCommand
                {
                    Seat = st.ActiveSeat,
                    StrikerSlideMicro = safeSlide,
                    AimDirXMicro = dirs[i].dx,
                    AimDirYMicro = dirs[i].dy,
                    PowerMicro = 350_000L
                }));
            }
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 8. Trick-Shot Level 1 (Solved in 1 shot -> 3 Stars)
        {
            var def = CarromTrickShotCatalog.GetById(1);
            var st = CarromEngine.CreateTrickShotMatch(def);
            var rep = new ScenarioReport { Name = "trick_shot_level1_3star", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = -1_000_000L,
                AimDirXMicro = 496_109L,
                AimDirYMicro = 556_109L,
                PowerMicro = 350_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 9. Deterministic 50-Shot Stress Fuzz (ClassicQueen 2v2)
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 4);
            var rep = new ScenarioReport { Name = "stress_fuzz_50_shots_2v2", InitialHash = CarromEngine.ComputeStateHash(st) };
            var rng = new DeterministicRng64(0x2026_0021_c4220a1UL);
            for (int i = 0; i < 50 && !st.IsFinished; i++)
            {
                long desiredSlide = rng.NextRange(-1_000_000L, 1_000_000L);
                long safeSlide = CarromEngine.FindNearestValidStrikerSlide(st, st.ActiveSeat, desiredSlide);
                long dx = rng.NextRange(-1_000_000L, 1_000_000L);
                long dy = rng.NextRange(-1_000_000L, 1_000_000L);
                if (dx == 0L && dy == 0L) dy = 1_000_000L;
                long power = rng.NextRange(150_000L, 1_000_000L);
                rep.Shots.Add(RunRecordedShot(st, i, new ShotCommand
                {
                    Seat = st.ActiveSeat,
                    StrikerSlideMicro = safeSlide,
                    AimDirXMicro = dx,
                    AimDirYMicro = dy,
                    PowerMicro = power
                }));
            }
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 10. Classic Queen: 8 own coins + Covered Queen does NOT end early; clearing 9th own coin wins with 0 coins left!
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
                else if (p.Id == 1) { p.Pocketed = false; p.X = 335_000L; p.Y = 335_000L; }
                else if (p.Id == 3) { p.Pocketed = false; p.X = -335_000L; p.Y = 335_000L; }
                else if (p.Id == 2) { p.Pocketed = false; p.X = -250_000L; p.Y = 0L; }
                else if (p.Id == 4) { p.Pocketed = false; p.X = 120_000L; p.Y = -60_000L; }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }
            st.QueenState = QueenState.CoveredTeam0;
            var rep = new ScenarioReport { Name = "classic_queen_requires_all_9_coins_after_cover", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = -1_000_000L,
                AimDirXMicro = 581_109L,
                AimDirYMicro = 641_109L,
                PowerMicro = 340_000L
            }));
            rep.Shots.Add(RunRecordedShot(st, 1, new ShotCommand
            {
                Seat = st.ActiveSeat,
                StrikerSlideMicro = 1_000_000L,
                AimDirXMicro = -581_109L,
                AimDirYMicro = 641_109L,
                PowerMicro = 340_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 11. Classic Queen: Sinking 9th own coin while Queen is still OnBoard -> foul returns 1 coin to center
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 2);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = false; p.X = -200_000L; p.Y = 120_000L; }
                else if (p.Id == 1) { p.Pocketed = false; p.X = 335_000L; p.Y = 335_000L; }
                else if (p.Id == 2) { p.Pocketed = false; p.X = 0L; p.Y = 0L; }
                else if (p.Id == 4) { p.Pocketed = false; p.X = -250_000L; p.Y = -100_000L; }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }
            var rep = new ScenarioReport { Name = "classic_queen_last_coin_before_queen_foul_return", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = 0,
                StrikerSlideMicro = 0L,
                AimDirXMicro = 296_109L,
                AimDirYMicro = 641_109L,
                PowerMicro = 360_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        // 12. True 3-Player Free-For-All (Seats 0 -> 1 -> 2 -> 0, Queen cover by Seat 2 -> CoveredTeam2 + Team2Score)
        {
            var st = CarromEngine.CreateStandardMatch(CarromMode.ClassicQueen, 3);
            for (int i = 0; i < st.Pieces.Count; i++)
            {
                var p = st.Pieces[i];
                if (p.Kind == PieceKind.Striker) continue;
                if (p.Id == 0) { p.Pocketed = false; p.X = -390_000L; p.Y = -390_000L; }
                else if (p.Id == 1) { p.Pocketed = false; p.X = -335_000L; p.Y = -335_000L; }
                else if (p.Id == 2) { p.Pocketed = false; p.X = 180_000L; p.Y = -120_000L; }
                else if (p.Id == 4) { p.Pocketed = false; p.X = -120_000L; p.Y = 180_000L; }
                else { p.Pocketed = true; p.X = 456_000L; p.Y = 456_000L; }
            }
            var rep = new ScenarioReport { Name = "three_player_ffa_rotation_and_scoring", InitialHash = CarromEngine.ComputeStateHash(st) };
            rep.Shots.Add(RunRecordedShot(st, 0, new ShotCommand
            {
                Seat = st.ActiveSeat,
                StrikerSlideMicro = 250_000L,
                AimDirXMicro = 300_000L,
                AimDirYMicro = 950_000L,
                PowerMicro = 260_000L
            }));
            rep.Shots.Add(RunRecordedShot(st, 1, new ShotCommand
            {
                Seat = st.ActiveSeat,
                StrikerSlideMicro = 250_000L,
                AimDirXMicro = -950_000L,
                AimDirYMicro = 300_000L,
                PowerMicro = 260_000L
            }));
            rep.Shots.Add(RunRecordedShot(st, 2, new ShotCommand
            {
                Seat = st.ActiveSeat,
                StrikerSlideMicro = 1_000_000L,
                AimDirXMicro = -100_000L,
                AimDirYMicro = -995_000L,
                PowerMicro = 420_000L
            }));
            rep.Shots.Add(RunRecordedShot(st, 3, new ShotCommand
            {
                Seat = st.ActiveSeat,
                StrikerSlideMicro = 0L,
                AimDirXMicro = 0L,
                AimDirYMicro = 1_000_000L,
                PowerMicro = 240_000L
            }));
            rep.FinalHash = CarromEngine.ComputeStateHash(st);
            reports.Add(rep);
        }

        Console.WriteLine(SerializeReports(reports));
    }

    private static string SerializeReports(List<ScenarioReport> reports)
    {
        var sb = new StringBuilder();
        sb.Append('[');
        for (int r = 0; r < reports.Count; r++)
        {
            if (r > 0) sb.Append(',');
            var rep = reports[r];
            sb.Append("{\"name\":\"").Append(rep.Name).Append("\",");
            sb.Append("\"initialHash\":\"").Append(rep.InitialHash).Append("\",");
            sb.Append("\"shots\":[");
            for (int s = 0; s < rep.Shots.Count; s++)
            {
                if (s > 0) sb.Append(',');
                var sh = rep.Shots[s];
                var o = sh.Outcome;
                sb.Append("{");
                sb.Append("\"shotIndex\":").Append(sh.ShotIndex).Append(',');
                sb.Append("\"accepted\":").Append(o.Accepted ? "true" : "false").Append(',');
                sb.Append("\"rejectReason\":").Append((int)o.RejectReason).Append(',');
                sb.Append("\"substepsSimulated\":").Append(o.SubstepsSimulated).Append(',');
                sb.Append("\"pieceCollisions\":").Append(o.PieceCollisions).Append(',');
                sb.Append("\"wallBounces\":").Append(o.WallBounces).Append(',');
                sb.Append("\"maxImpactSpeed\":\"").Append(o.MaxImpactSpeed).Append("\",");
                sb.Append("\"pockets\":[");
                for (int k = 0; k < o.PocketEvents.Count; k++)
                {
                    if (k > 0) sb.Append(',');
                    var ev = o.PocketEvents[k];
                    sb.Append("{\"substep\":").Append(ev.Substep)
                      .Append(",\"pieceId\":").Append(ev.PieceId)
                      .Append(",\"kind\":").Append((int)ev.Kind)
                      .Append(",\"pocketIndex\":").Append(ev.PocketIndex).Append('}');
                }
                sb.Append("],");
                sb.Append("\"strikerFouled\":").Append(o.StrikerFouled ? "true" : "false").Append(',');
                sb.Append("\"queenPocketedThisShot\":").Append(o.QueenPocketedThisShot ? "true" : "false").Append(',');
                sb.Append("\"queenCoveredThisShot\":").Append(o.QueenCoveredThisShot ? "true" : "false").Append(',');
                sb.Append("\"queenReturnedToCenter\":").Append(o.QueenReturnedToCenter ? "true" : "false").Append(',');
                sb.Append("\"penaltyPiecesReturned\":").Append(o.PenaltyPiecesReturned).Append(',');
                sb.Append("\"extraTurnAwarded\":").Append(o.ExtraTurnAwarded ? "true" : "false").Append(',');
                sb.Append("\"nextSeat\":").Append(o.NextSeat).Append(',');
                sb.Append("\"queenState\":").Append((int)sh.QueenState).Append(',');
                sb.Append("\"team0Score\":").Append(sh.Team0Score).Append(',');
                sb.Append("\"team1Score\":").Append(sh.Team1Score).Append(',');
                sb.Append("\"team2Score\":").Append(sh.Team2Score).Append(',');
                sb.Append("\"matchFinished\":").Append(o.MatchFinished ? "true" : "false").Append(',');
                sb.Append("\"winnerTeam\":").Append(o.WinnerTeam).Append(',');
                sb.Append("\"trickStarsEarned\":").Append(sh.TrickStarsEarned).Append(',');
                sb.Append("\"stateHash\":\"").Append(o.StateHash).Append("\"");
                sb.Append('}');
            }
            sb.Append("],\"finalHash\":\"").Append(rep.FinalHash).Append("\"}");
        }
        sb.Append(']');
        return sb.ToString();
    }
}
