using System;
using System.Collections.Generic;
using System.Text;

namespace ChessMaster.Core
{
    /// <summary>Keadaan papan dan seluruh aturan gerak catur (tanpa ketergantungan pada Unity).</summary>
    public sealed class Position
    {
        public const int WhiteKingSide = 1, WhiteQueenSide = 2, BlackKingSide = 4, BlackQueenSide = 8;
        public const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        private static readonly int[,] KnightSteps = { { 1, 2 }, { 2, 1 }, { 2, -1 }, { 1, -2 }, { -1, -2 }, { -2, -1 }, { -2, 1 }, { -1, 2 } };
        private static readonly int[,] KingSteps = { { 1, 0 }, { 1, 1 }, { 0, 1 }, { -1, 1 }, { -1, 0 }, { -1, -1 }, { 0, -1 }, { 1, -1 } };
        private static readonly int[,] RookDirs = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };
        private static readonly int[,] BishopDirs = { { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } };

        private readonly Piece[] board = new Piece[64];

        public PieceColor SideToMove { get; private set; }
        public int CastlingRights { get; private set; }
        /// <summary>Petak yang dilompati pion pada langkah ganda terakhir, atau -1.</summary>
        public int EnPassantSquare { get; private set; }
        public int HalfmoveClock { get; private set; }
        public int FullmoveNumber { get; private set; }

        public Piece this[int square] { get { return board[square]; } }

        private Position() { EnPassantSquare = -1; FullmoveNumber = 1; }

        public Position Clone()
        {
            var p = new Position
            {
                SideToMove = SideToMove,
                CastlingRights = CastlingRights,
                EnPassantSquare = EnPassantSquare,
                HalfmoveClock = HalfmoveClock,
                FullmoveNumber = FullmoveNumber
            };
            Array.Copy(board, p.board, 64);
            return p;
        }

        public static Position FromFen(string fen)
        {
            var parts = fen.Split(' ');
            var p = new Position();
            int file = 0, rank = 7;
            foreach (char c in parts[0])
            {
                if (c == '/') { rank--; file = 0; }
                else if (char.IsDigit(c)) file += c - '0';
                else
                {
                    PieceType type;
                    switch (char.ToLowerInvariant(c))
                    {
                        case 'p': type = PieceType.Pawn; break;
                        case 'n': type = PieceType.Knight; break;
                        case 'b': type = PieceType.Bishop; break;
                        case 'r': type = PieceType.Rook; break;
                        case 'q': type = PieceType.Queen; break;
                        case 'k': type = PieceType.King; break;
                        default: throw new ArgumentException("FEN tidak valid: " + fen);
                    }
                    p.board[Squares.Index(file++, rank)] = new Piece(type, char.IsUpper(c) ? PieceColor.White : PieceColor.Black);
                }
            }
            p.SideToMove = parts[1] == "w" ? PieceColor.White : PieceColor.Black;
            foreach (char c in parts[2])
            {
                if (c == 'K') p.CastlingRights |= WhiteKingSide;
                if (c == 'Q') p.CastlingRights |= WhiteQueenSide;
                if (c == 'k') p.CastlingRights |= BlackKingSide;
                if (c == 'q') p.CastlingRights |= BlackQueenSide;
            }
            if (parts[3] != "-") p.EnPassantSquare = Squares.Index(parts[3][0] - 'a', parts[3][1] - '1');
            if (parts.Length > 4) p.HalfmoveClock = int.Parse(parts[4]);
            if (parts.Length > 5) p.FullmoveNumber = int.Parse(parts[5]);
            return p;
        }

        // ---------------- Deteksi serangan / Check ----------------

        public bool IsInCheck(PieceColor color)
        {
            for (int s = 0; s < 64; s++)
                if (board[s].Type == PieceType.King && board[s].Color == color)
                    return IsSquareAttacked(s, Squares.Opponent(color));
            return false;
        }

        public int KingSquare(PieceColor color)
        {
            for (int s = 0; s < 64; s++)
                if (board[s].Type == PieceType.King && board[s].Color == color) return s;
            return -1;
        }

        public bool IsSquareAttacked(int square, PieceColor by)
        {
            int f = Squares.File(square), r = Squares.Rank(square);

            // Pion menyerang diagonal ke depan, jadi cari di belakang petak sasaran.
            int pawnRank = by == PieceColor.White ? r - 1 : r + 1;
            if (Has(f - 1, pawnRank, PieceType.Pawn, by) || Has(f + 1, pawnRank, PieceType.Pawn, by)) return true;

            for (int i = 0; i < 8; i++)
            {
                if (Has(f + KnightSteps[i, 0], r + KnightSteps[i, 1], PieceType.Knight, by)) return true;
                if (Has(f + KingSteps[i, 0], r + KingSteps[i, 1], PieceType.King, by)) return true;
            }

            return SlidingAttack(f, r, RookDirs, PieceType.Rook, by) || SlidingAttack(f, r, BishopDirs, PieceType.Bishop, by);
        }

        private bool SlidingAttack(int f, int r, int[,] dirs, PieceType type, PieceColor by)
        {
            for (int d = 0; d < 4; d++)
            {
                int x = f + dirs[d, 0], y = r + dirs[d, 1];
                while (OnBoard(x, y))
                {
                    Piece p = board[Squares.Index(x, y)];
                    if (!p.IsEmpty)
                    {
                        if (p.Color == by && (p.Type == type || p.Type == PieceType.Queen)) return true;
                        break;
                    }
                    x += dirs[d, 0];
                    y += dirs[d, 1];
                }
            }
            return false;
        }

        private static bool OnBoard(int f, int r) { return f >= 0 && f < 8 && r >= 0 && r < 8; }

        private bool Has(int f, int r, PieceType type, PieceColor color)
        {
            if (!OnBoard(f, r)) return false;
            Piece p = board[Squares.Index(f, r)];
            return p.Type == type && p.Color == color;
        }

        // ---------------- Pembangkitan langkah ----------------

        /// <summary>Semua langkah sah: raja sendiri tidak boleh dibiarkan atau menjadi terkena skak.</summary>
        public List<Move> LegalMoves()
        {
            var pseudo = new List<Move>(64);
            for (int s = 0; s < 64; s++)
                if (!board[s].IsEmpty && board[s].Color == SideToMove) AddPseudoMoves(s, pseudo);

            var legal = new List<Move>(pseudo.Count);
            foreach (var m in pseudo)
            {
                Position next = Clone();
                next.Apply(m);
                if (!next.IsInCheck(SideToMove)) legal.Add(m);
            }
            return legal;
        }

        private void AddPseudoMoves(int from, List<Move> moves)
        {
            Piece p = board[from];
            switch (p.Type)
            {
                case PieceType.Pawn: AddPawnMoves(from, moves); break;
                case PieceType.Knight: AddSteps(from, KnightSteps, moves); break;
                case PieceType.Bishop: AddSlides(from, BishopDirs, moves); break;
                case PieceType.Rook: AddSlides(from, RookDirs, moves); break;
                case PieceType.Queen: AddSlides(from, BishopDirs, moves); AddSlides(from, RookDirs, moves); break;
                case PieceType.King: AddSteps(from, KingSteps, moves); AddCastling(from, moves); break;
            }
        }

        private void AddSteps(int from, int[,] steps, List<Move> moves)
        {
            for (int i = 0; i < steps.GetLength(0); i++)
            {
                int f = Squares.File(from) + steps[i, 0], r = Squares.Rank(from) + steps[i, 1];
                if (!OnBoard(f, r)) continue;
                Piece t = board[Squares.Index(f, r)];
                if (t.IsEmpty || t.Color != board[from].Color) moves.Add(new Move(from, Squares.Index(f, r)));
            }
        }

        private void AddSlides(int from, int[,] dirs, List<Move> moves)
        {
            for (int d = 0; d < 4; d++)
            {
                int f = Squares.File(from) + dirs[d, 0], r = Squares.Rank(from) + dirs[d, 1];
                while (OnBoard(f, r))
                {
                    int to = Squares.Index(f, r);
                    Piece t = board[to];
                    if (t.IsEmpty) moves.Add(new Move(from, to));
                    else
                    {
                        if (t.Color != board[from].Color) moves.Add(new Move(from, to));
                        break;
                    }
                    f += dirs[d, 0];
                    r += dirs[d, 1];
                }
            }
        }

        private void AddPawnMoves(int from, List<Move> moves)
        {
            PieceColor color = board[from].Color;
            int dir = color == PieceColor.White ? 1 : -1;
            int startRank = color == PieceColor.White ? 1 : 6;
            int f = Squares.File(from), r = Squares.Rank(from);
            int next = r + dir;
            if (next < 0 || next > 7) return;

            int one = Squares.Index(f, next);
            if (board[one].IsEmpty)
            {
                AddPawnTarget(from, one, moves);
                if (r == startRank)
                {
                    int two = Squares.Index(f, r + 2 * dir);
                    if (board[two].IsEmpty) moves.Add(new Move(from, two, MoveKind.DoublePawnPush));
                }
            }

            for (int df = -1; df <= 1; df += 2)
            {
                if (!OnBoard(f + df, next)) continue;
                int to = Squares.Index(f + df, next);
                if (!board[to].IsEmpty && board[to].Color != color) AddPawnTarget(from, to, moves);
                else if (to == EnPassantSquare && color == SideToMove) moves.Add(new Move(from, to, MoveKind.EnPassant));
            }
        }

        private void AddPawnTarget(int from, int to, List<Move> moves)
        {
            int rank = Squares.Rank(to);
            if (rank == 0 || rank == 7)
            {
                moves.Add(new Move(from, to, MoveKind.Normal, PieceType.Queen));
                moves.Add(new Move(from, to, MoveKind.Normal, PieceType.Rook));
                moves.Add(new Move(from, to, MoveKind.Normal, PieceType.Bishop));
                moves.Add(new Move(from, to, MoveKind.Normal, PieceType.Knight));
            }
            else moves.Add(new Move(from, to));
        }

        private void AddCastling(int from, List<Move> moves)
        {
            PieceColor color = board[from].Color;
            int home = color == PieceColor.White ? 0 : 56;
            if (from != home + 4) return;

            PieceColor enemy = Squares.Opponent(color);
            int kingRight = color == PieceColor.White ? WhiteKingSide : BlackKingSide;
            int queenRight = color == PieceColor.White ? WhiteQueenSide : BlackQueenSide;

            if (IsSquareAttacked(from, enemy)) return; // tidak boleh rokade saat skak

            if ((CastlingRights & kingRight) != 0 && IsRook(home + 7, color)
                && board[home + 5].IsEmpty && board[home + 6].IsEmpty
                && !IsSquareAttacked(home + 5, enemy) && !IsSquareAttacked(home + 6, enemy))
                moves.Add(new Move(from, home + 6, MoveKind.CastleKingSide));

            if ((CastlingRights & queenRight) != 0 && IsRook(home, color)
                && board[home + 1].IsEmpty && board[home + 2].IsEmpty && board[home + 3].IsEmpty
                && !IsSquareAttacked(home + 3, enemy) && !IsSquareAttacked(home + 2, enemy))
                moves.Add(new Move(from, home + 2, MoveKind.CastleQueenSide));
        }

        private bool IsRook(int square, PieceColor color)
        {
            return board[square].Type == PieceType.Rook && board[square].Color == color;
        }

        // ---------------- Menjalankan langkah ----------------

        /// <summary>Menjalankan langkah tanpa validasi; gunakan hanya dengan langkah dari LegalMoves().</summary>
        public void Apply(Move m)
        {
            Piece moving = board[m.From];
            bool capture = !board[m.To].IsEmpty || m.Kind == MoveKind.EnPassant;

            HalfmoveClock = (moving.Type == PieceType.Pawn || capture) ? 0 : HalfmoveClock + 1;

            board[m.From] = Piece.Empty;
            board[m.To] = m.Promotion == PieceType.None ? moving : new Piece(m.Promotion, moving.Color);

            if (m.Kind == MoveKind.EnPassant)
                board[Squares.Index(Squares.File(m.To), Squares.Rank(m.From))] = Piece.Empty;

            int home = Squares.Rank(m.From) * 8;
            if (m.Kind == MoveKind.CastleKingSide) { board[home + 5] = board[home + 7]; board[home + 7] = Piece.Empty; }
            if (m.Kind == MoveKind.CastleQueenSide) { board[home + 3] = board[home]; board[home] = Piece.Empty; }

            EnPassantSquare = m.Kind == MoveKind.DoublePawnPush ? (m.From + m.To) / 2 : -1;

            CastlingRights &= ~(RightsLost(m.From) | RightsLost(m.To));

            if (SideToMove == PieceColor.Black) FullmoveNumber++;
            SideToMove = Squares.Opponent(SideToMove);
        }

        private static int RightsLost(int square)
        {
            switch (square)
            {
                case 0: return WhiteQueenSide;
                case 4: return WhiteKingSide | WhiteQueenSide;
                case 7: return WhiteKingSide;
                case 56: return BlackQueenSide;
                case 60: return BlackKingSide | BlackQueenSide;
                case 63: return BlackKingSide;
                default: return 0;
            }
        }

        // ---------------- Remis ----------------

        /// <summary>Kunci posisi untuk aturan pengulangan posisi.</summary>
        public string RepetitionKey()
        {
            var sb = new StringBuilder(80);
            for (int s = 0; s < 64; s++)
                sb.Append(board[s].IsEmpty ? '.' : (char)('A' + (int)board[s].Type + (board[s].Color == PieceColor.White ? 0 : 8)));
            sb.Append((int)SideToMove).Append(',').Append(CastlingRights).Append(',');
            // En passant hanya membedakan posisi bila benar-benar bisa dilakukan.
            bool epPossible = EnPassantSquare >= 0 && LegalMoves().Exists(m => m.Kind == MoveKind.EnPassant);
            sb.Append(epPossible ? EnPassantSquare : -1);
            return sb.ToString();
        }

        public bool HasInsufficientMaterial()
        {
            int knights = 0, lightBishops = 0, darkBishops = 0;
            for (int s = 0; s < 64; s++)
            {
                switch (board[s].Type)
                {
                    case PieceType.Pawn:
                    case PieceType.Rook:
                    case PieceType.Queen: return false;
                    case PieceType.Knight: knights++; break;
                    case PieceType.Bishop:
                        if ((Squares.File(s) + Squares.Rank(s)) % 2 == 0) darkBishops++; else lightBishops++;
                        break;
                }
            }
            if (knights == 0) return lightBishops == 0 || darkBishops == 0;
            return knights == 1 && lightBishops + darkBishops == 0;
        }
    }
}
