using System.Numerics;

namespace ProjectStudio.Engine.Rendering;

public sealed class MeshData
{
    public string Name { get; set; } = "Mesh";

    public Vector3[] Vertices { get; set; } = [];

    public int[] Triangles { get; set; } = [];

    public Vector3[] Normals { get; set; } = [];

    public Vector2[] UVs { get; set; } = [];

    public bool IsValid =>
        Vertices.Length > 0 &&
        Triangles.Length > 0 &&
        Triangles.Length % 3 == 0 &&
        Triangles.All(index =>
            index >= 0 && index < Vertices.Length);
}
