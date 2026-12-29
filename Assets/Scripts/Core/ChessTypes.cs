namespace ChessMaster.Core
{
    public enum PieceType { None, Pawn, Knight, Bishop, Rook, Queen, King }

    public enum PieceColor { White, Black }

    public enum MoveKind { Normal, DoublePawnPush, EnPassant, CastleKingSide, CastleQueenSide }

    public enum GameStatus
    {
        Playing,
        Check,
        Checkmate,
        Stalemate,
        DrawInsufficientMaterial,
        DrawSeventyFiveMoves,
        DrawFivefoldRepetition,
        DrawClaimed
    }

    public readonly struct Piece
    {
        public readonly PieceType Type;
        public readonly PieceColor Color;

        public Piece(PieceType type, PieceColor color)
        {
            Type = type;
            Color = color;
        }

        public bool IsEmpty { get { return Type == PieceType.None; } }

        public static readonly Piece Empty = new Piece(PieceType.None, PieceColor.White);
    }

    /// <summary>Petak diberi nomor 0..63: a1 = 0, h1 = 7, a8 = 56, h8 = 63.</summary>
    public readonly struct Move
    {
        public readonly int From;
        public readonly int To;
        public readonly MoveKind Kind;
        public readonly PieceType Promotion;

        public Move(int from, int to, MoveKind kind = MoveKind.Normal, PieceType promotion = PieceType.None)
        {
            From = from;
            To = to;
            Kind = kind;
            Promotion = promotion;
        }
    }

    public static class Squares
    {
        public static int Index(int file, int rank) { return rank * 8 + file; }
        public static int File(int square) { return square & 7; }
        public static int Rank(int square) { return square >> 3; }
        public static string Name(int square) { return "" + (char)('a' + File(square)) + (Rank(square) + 1); }
        public static PieceColor Opponent(PieceColor c) { return c == PieceColor.White ? PieceColor.Black : PieceColor.White; }
    }
}
