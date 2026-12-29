using System.Collections.Generic;
using ChessMaster.Core;
using UnityEngine;

namespace ChessMaster.View
{
    /// <summary>Papan 8x8 beserta penanda petak pilihan, tujuan langkah, skak, dan langkah terakhir.</summary>
    public sealed class BoardView
    {
        private readonly Transform root;
        private readonly List<GameObject> markers = new List<GameObject>();
        private readonly Mesh plate, dot, ring;
        private readonly Material selected, target, capture, check, lastMove, hover;
        private readonly GameObject hoverMarker;

        public static Vector3 WorldPosition(int square)
        {
            return new Vector3(Squares.File(square) - 3.5f, 0f, Squares.Rank(square) - 3.5f);
        }

        public BoardView(Transform parent)
        {
            root = new GameObject("Board").transform;
            root.SetParent(parent, false);

            var light = Materials.Solid(new Color(0.80f, 0.79f, 0.75f), 0f, 0.45f);
            var dark = Materials.Solid(new Color(0.23f, 0.23f, 0.25f), 0.1f, 0.45f);
            var frame = Materials.Solid(new Color(0.055f, 0.05f, 0.05f), 0.2f, 0.55f);
            var trim = Materials.Solid(new Color(0.78f, 0.62f, 0.30f), 0.75f, 0.65f);
            var floor = Materials.Solid(new Color(0.085f, 0.095f, 0.12f), 0f, 0.15f);

            for (int s = 0; s < 64; s++)
            {
                bool isDark = (Squares.File(s) + Squares.Rank(s)) % 2 == 0; // a1 gelap
                var tile = Cube("Square " + Squares.Name(s), WorldPosition(s) + new Vector3(0, -0.1f, 0),
                                new Vector3(1f, 0.2f, 1f), isDark ? dark : light, true);
                tile.AddComponent<SquareRef>().Square = s;
            }

            Cube("Trim", new Vector3(0, -0.14f, 0), new Vector3(8.16f, 0.2f, 8.16f), trim, false);
            Cube("Frame", new Vector3(0, -0.22f, 0), new Vector3(9.1f, 0.3f, 9.1f), frame, false);
            Cube("Table", new Vector3(0, -0.6f, 0), new Vector3(60f, 0.4f, 60f), floor, false);

            var square = new MeshData();
            square.Box(0, 0, 0, 0.98f, 0.01f, 0.98f);
            plate = Materials.ToMesh(square);
            var disc = new MeshData();
            disc.Lathe(new[] { 0f, 0.01f, 0.17f, 0.01f, 0.17f, 0f });
            dot = Materials.ToMesh(disc);
            var hoop = new MeshData();
            hoop.ArcBlock(0.39f, 0.48f, 0f, 0.012f, 0f, 360f, 40);
            ring = Materials.ToMesh(hoop);

            selected = Materials.Overlay(new Color(1f, 0.80f, 0.15f, 0.65f));
            target = Materials.Overlay(new Color(0.15f, 0.85f, 0.45f, 0.85f));
            capture = Materials.Overlay(new Color(1f, 0.35f, 0.15f, 0.90f));
            check = Materials.Overlay(new Color(0.95f, 0.08f, 0.08f, 0.70f));
            lastMove = Materials.Overlay(new Color(0.25f, 0.55f, 1f, 0.38f));
            hover = Materials.Overlay(new Color(1f, 1f, 1f, 0.22f));

            hoverMarker = Materials.MeshObject("Hover", plate, hover, root);
            hoverMarker.SetActive(false);
        }

        private GameObject Cube(string name, Vector3 position, Vector3 size, Material material, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        private void Mark(int square, Mesh mesh, Material material, float height)
        {
            var go = Materials.MeshObject("Marker", mesh, material, root);
            go.transform.localPosition = WorldPosition(square) + new Vector3(0, height, 0);
            markers.Add(go);
        }

        public void SetHover(int square)
        {
            hoverMarker.SetActive(square >= 0);
            if (square >= 0) hoverMarker.transform.localPosition = WorldPosition(square) + new Vector3(0, 0.022f, 0);
        }

        public void Refresh(ChessGame game, int selectedSquare, List<Move> moves, bool hasLastMove, Move last)
        {
            foreach (var m in markers) Object.Destroy(m);
            markers.Clear();

            if (hasLastMove)
            {
                Mark(last.From, plate, lastMove, 0.006f);
                Mark(last.To, plate, lastMove, 0.006f);
            }
            if (game.Position.IsInCheck(game.SideToMove))
                Mark(game.Position.KingSquare(game.SideToMove), plate, check, 0.010f);
            if (selectedSquare >= 0)
            {
                Mark(selectedSquare, plate, selected, 0.014f);
                foreach (var m in moves)
                {
                    bool takes = !game.Position[m.To].IsEmpty || m.Kind == MoveKind.EnPassant;
                    Mark(m.To, takes ? ring : dot, takes ? capture : target, 0.018f);
                }
            }
        }
    }
}
