using ChessMaster.Core;

namespace ChessMaster.View
{
    /// <summary>Model 3D keenam jenis bidak, dibuat langsung dari kode (ukuran petak = 1).</summary>
    public static class PieceShapes
    {
        public static MeshData Build(PieceType type)
        {
            var m = new MeshData();
            switch (type)
            {
                case PieceType.Pawn: Pawn(m); break;
                case PieceType.Rook: Rook(m); break;
                case PieceType.Knight: Knight(m); break;
                case PieceType.Bishop: Bishop(m); break;
                case PieceType.Queen: Queen(m); break;
                case PieceType.King: King(m); break;
            }
            return m;
        }

        public static float Height(PieceType type)
        {
            switch (type)
            {
                case PieceType.Pawn: return 0.86f;
                case PieceType.Rook: return 0.99f;
                case PieceType.Knight: return 1.18f;
                case PieceType.Bishop: return 1.36f;
                case PieceType.Queen: return 1.58f;
                case PieceType.King: return 1.82f;
                default: return 1f;
            }
        }

        private static void Base(MeshData m, float r)
        {
            m.Lathe(new[] { 0f, 0f, r, 0f, r, 0.07f, r * 0.92f, 0.11f, r * 0.82f, 0.12f, r * 0.82f, 0.16f, r * 0.70f, 0.20f, 0f, 0.20f });
        }

        private static void Pawn(MeshData m)
        {
            Base(m, 0.32f);
            m.Lathe(new[] { 0.21f, 0.19f, 0.15f, 0.30f, 0.11f, 0.44f, 0.10f, 0.52f, 0.19f, 0.55f, 0.19f, 0.58f, 0.09f, 0.61f, 0f, 0.61f });
            m.Sphere(0, 0.71f, 0, 0.15f, 24, 14);
        }

        private static void Rook(MeshData m)
        {
            Base(m, 0.36f);
            m.Lathe(new[] { 0.25f, 0.19f, 0.20f, 0.32f, 0.18f, 0.66f, 0.27f, 0.74f, 0.29f, 0.76f, 0.29f, 0.86f, 0f, 0.86f });
            for (int i = 0; i < 4; i++) m.ArcBlock(0.19f, 0.29f, 0.86f, 0.99f, i * 90 + 12, i * 90 + 68);
        }

        private static void Knight(MeshData m)
        {
            Base(m, 0.36f);
            m.Lathe(new[] { 0.27f, 0.19f, 0.27f, 0.24f, 0.22f, 0.28f, 0f, 0.28f });
            // Siluet kepala kuda, moncong menghadap +X.
            m.Extrude(new[]
            {
                -0.20f, 0.26f,   0.18f, 0.26f,   0.19f, 0.40f,   0.13f, 0.53f,   0.06f, 0.64f,
                 0.16f, 0.66f,   0.29f, 0.63f,   0.36f, 0.68f,   0.36f, 0.79f,   0.27f, 0.86f,
                 0.14f, 0.97f,   0.08f, 1.04f,   0.05f, 1.18f,  -0.03f, 1.06f,  -0.14f, 1.00f,
                -0.22f, 0.86f,  -0.26f, 0.68f,  -0.26f, 0.48f
            }, 0.12f, 0.04f);
            m.Sphere(0.10f, 0.90f, 0.12f, 0.032f, 10, 6);
            m.Sphere(0.10f, 0.90f, -0.12f, 0.032f, 10, 6);
        }

        private static void Bishop(MeshData m)
        {
            Base(m, 0.35f);
            m.Lathe(new[] { 0.23f, 0.19f, 0.13f, 0.38f, 0.10f, 0.68f, 0.20f, 0.72f, 0.20f, 0.76f, 0.11f, 0.79f, 0f, 0.79f });
            m.Lathe(new[] { 0.10f, 0.78f, 0.17f, 0.88f, 0.18f, 0.97f, 0.14f, 1.09f, 0.07f, 1.20f, 0.03f, 1.25f, 0f, 1.25f });
            m.Sphere(0, 1.29f, 0, 0.065f);
            m.Lathe(new[] { 0.165f, 0.925f, 0.19f, 0.94f, 0.165f, 0.955f });
        }

        private static void Queen(MeshData m)
        {
            Base(m, 0.39f);
            m.Lathe(new[] { 0.27f, 0.19f, 0.15f, 0.45f, 0.11f, 0.92f, 0.23f, 0.97f, 0.23f, 1.01f, 0.13f, 1.05f, 0f, 1.05f });
            m.Lathe(new[] { 0.12f, 1.04f, 0.15f, 1.18f, 0.25f, 1.36f, 0.19f, 1.36f, 0.10f, 1.40f, 0f, 1.40f });
            for (int i = 0; i < 8; i++)
            {
                double a = System.Math.PI * 2 * i / 8;
                m.Sphere((float)System.Math.Cos(a) * 0.22f, 1.39f, (float)System.Math.Sin(a) * 0.22f, 0.052f, 10, 8);
            }
            m.Sphere(0, 1.48f, 0, 0.095f);
        }

        private static void King(MeshData m)
        {
            Base(m, 0.40f);
            m.Lathe(new[] { 0.28f, 0.19f, 0.17f, 0.46f, 0.13f, 0.98f, 0.25f, 1.03f, 0.25f, 1.08f, 0.15f, 1.12f, 0f, 1.12f });
            m.Lathe(new[] { 0.14f, 1.11f, 0.22f, 1.36f, 0.23f, 1.41f, 0.12f, 1.47f, 0.07f, 1.50f, 0f, 1.50f });
            m.Box(0, 1.65f, 0, 0.09f, 0.34f, 0.08f);
            m.Box(0, 1.68f, 0, 0.27f, 0.09f, 0.08f);
        }
    }
}
