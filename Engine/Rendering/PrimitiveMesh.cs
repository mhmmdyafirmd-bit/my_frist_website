using System.Numerics;

namespace ProjectStudio.Engine.Rendering;

public static class PrimitiveMesh
{
    public static MeshData CreateCube(float size = 1.0f)
    {
        if (size <= 0 || !float.IsFinite(size))
            throw new ArgumentOutOfRangeException(nameof(size));

        float h = size / 2.0f;

        return new MeshData
        {
            Name = "Cube",

            Vertices =
            [
                new Vector3(-h, -h, -h),
                new Vector3( h, -h, -h),
                new Vector3( h,  h, -h),
                new Vector3(-h,  h, -h),
                new Vector3(-h, -h,  h),
                new Vector3( h, -h,  h),
                new Vector3( h,  h,  h),
                new Vector3(-h,  h,  h)
            ],

            Triangles =
            [
                0, 2, 1, 0, 3, 2,
                4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4,
                2, 3, 7, 2, 7, 6,
                0, 4, 7, 0, 7, 3,
                1, 2, 6, 1, 6, 5
            ]
        };
    }
}
