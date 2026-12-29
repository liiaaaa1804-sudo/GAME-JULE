using System.Collections.Generic;

namespace ChessMaster.Core
{
    /// <summary>Satu partai catur: giliran, skak, skakmat, pemenang, dan remis.</summary>
    public sealed class ChessGame
    {
        private readonly Dictionary<string, int> repetitions = new Dictionary<string, int>();
        private List<Move> legalMoves;

        public Position Position { get; private set; }
        public GameStatus Status { get; private set; }
        public PieceColor SideToMove { get { return Position.SideToMove; } }
        /// <summary>Berlaku hanya bila Status == Checkmate.</summary>
        public PieceColor Winner { get { return Squares.Opponent(Position.SideToMove); } }
        public bool IsOver { get { return Status != GameStatus.Playing && Status != GameStatus.Check; } }

        public ChessGame(string fen = Position.StartFen)
        {
            Position = Position.FromFen(fen);
            Record();
            Refresh();
        }

        public List<Move> LegalMovesFrom(int square)
        {
            var result = new List<Move>();
            if (IsOver) return result;
            foreach (var m in legalMoves)
                if (m.From == square) result.Add(m);
            return result;
        }

        /// <summary>Menjalankan langkah bila sah. Untuk promosi, isi parameter promotion.</summary>
        public bool TryMove(int from, int to, out Move played, PieceType promotion = PieceType.Queen)
        {
            foreach (var m in LegalMovesFrom(from))
            {
                if (m.To != to || (m.Promotion != PieceType.None && m.Promotion != promotion)) continue;
                played = m;
                Position.Apply(m);
                Record();
                Refresh();
                return true;
            }
            played = default(Move);
            return false;
        }

        /// <summary>Seri yang boleh diklaim pemain: aturan 50 langkah atau posisi berulang 3 kali (FIDE 9.2 dan 9.3).</summary>
        public bool CanClaimDraw
        {
            get { return !IsOver && (Position.HalfmoveClock >= 100 || RepetitionCount() >= 3); }
        }

        public void ClaimDraw()
        {
            if (CanClaimDraw) Status = GameStatus.DrawClaimed;
        }

        private int RepetitionCount()
        {
            int count;
            repetitions.TryGetValue(Position.RepetitionKey(), out count);
            return count;
        }

        private void Record()
        {
            string key = Position.RepetitionKey();
            int count;
            repetitions.TryGetValue(key, out count);
            repetitions[key] = count + 1;
        }

        private void Refresh()
        {
            legalMoves = Position.LegalMoves();
            bool check = Position.IsInCheck(Position.SideToMove);

            if (legalMoves.Count == 0) Status = check ? GameStatus.Checkmate : GameStatus.Stalemate;
            else if (Position.HasInsufficientMaterial()) Status = GameStatus.DrawInsufficientMaterial;
            else if (Position.HalfmoveClock >= 150) Status = GameStatus.DrawSeventyFiveMoves;
            else if (RepetitionCount() >= 5) Status = GameStatus.DrawFivefoldRepetition;
            else Status = check ? GameStatus.Check : GameStatus.Playing;
        }
    }
}
