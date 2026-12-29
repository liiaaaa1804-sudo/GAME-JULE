using ChessMaster.Core;
using UnityEngine;

namespace ChessMaster.View
{
    public static class Materials
    {
        public static Material Solid(Color color, float metallic, float smoothness)
        {
            // Material dasar di Resources memastikan shader Standard ikut masuk ke hasil build.
            Material template = Resources.Load<Material>("PieceBase");
            Material m = template != null ? new Material(template) : new Material(Shader.Find("Standard"));
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        public static Material Overlay(Color color)
        {
            var m = new Material(Shader.Find("Sprites/Default"));
            m.color = color;
            return m;
        }

        public static Mesh ToMesh(MeshData data)
        {
            var mesh = new Mesh();
            var v = new Vector3[data.Vertices.Count];
            var n = new Vector3[v.Length];
            var c = new Color[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = new Vector3(data.Vertices[i].x, data.Vertices[i].y, data.Vertices[i].z);
                n[i] = new Vector3(data.Normals[i].x, data.Normals[i].y, data.Normals[i].z);
                c[i] = Color.white;
            }
            mesh.vertices = v;
            mesh.normals = n;
            mesh.colors = c;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject MeshObject(string name, Mesh mesh, Material material, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
    }

    /// <summary>Pembuat objek bidak catur 3D lengkap dengan Collider.</summary>
    public sealed class PieceFactory
    {
        private readonly Mesh[] meshes = new Mesh[7];
        private readonly Material white;
        private readonly Material black;

        public PieceFactory()
        {
            white = Materials.Solid(new Color(0.93f, 0.91f, 0.85f), 0.05f, 0.62f);
            black = Materials.Solid(new Color(0.07f, 0.07f, 0.085f), 0.35f, 0.72f);
            for (int t = (int)PieceType.Pawn; t <= (int)PieceType.King; t++)
                meshes[t] = Materials.ToMesh(PieceShapes.Build((PieceType)t));
        }

        public GameObject Create(Piece piece, Transform parent)
        {
            var go = Materials.MeshObject(piece.Color + " " + piece.Type, meshes[(int)piece.Type],
                                          piece.Color == PieceColor.White ? white : black, parent);
            if (piece.Type == PieceType.Knight)
                go.transform.localRotation = Quaternion.Euler(0, piece.Color == PieceColor.White ? -60f : 120f, 0);

            float height = PieceShapes.Height(piece.Type);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0, height / 2f, 0);
            box.size = new Vector3(0.62f, height, 0.62f);
            return go;
        }
    }

}
