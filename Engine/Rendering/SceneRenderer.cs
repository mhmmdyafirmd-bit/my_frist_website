using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Imaging;
using ProjectStudio.Engine.Scene;

namespace ProjectStudio.Engine.Rendering;

public sealed class SceneRenderer
{
    public GeometryModel3D? CreateModel(GameObject gameObject)
    {
        ArgumentNullException.ThrowIfNull(gameObject);

        var meshFilter = gameObject.GetComponent<MeshFilter>();
        var meshRenderer = gameObject.GetComponent<MeshRenderer>();

        if (meshFilter?.Mesh == null ||
            meshRenderer == null ||
            !meshRenderer.Visible ||
            !meshRenderer.Enabled ||
            !gameObject.Active)
        {
            return null;
        }

        var meshData = meshFilter.Mesh;

        if (!meshData.IsValid)
            return null;

        var mesh = new MeshGeometry3D();

        foreach (var vertex in meshData.Vertices)
        {
            mesh.Positions.Add(
                new Point3D(vertex.X, vertex.Y, vertex.Z));
        }

        foreach (var index in meshData.Triangles)
        {
            mesh.TriangleIndices.Add(index);
        }

        if (meshData.Normals.Length == meshData.Vertices.Length)
        {
            foreach (var normal in meshData.Normals)
            {
                mesh.Normals.Add(
                    new Vector3D(normal.X, normal.Y, normal.Z));
            }
        }

        if (meshData.UVs.Length == meshData.Vertices.Length &&
            meshRenderer.Material.TextureCoordinate == 0)
        {
            foreach (var uv in meshData.UVs)
            {
                mesh.TextureCoordinates.Add(
                    new System.Windows.Point(uv.X, uv.Y));
            }
        }

        var color = meshRenderer.Material.BaseColor;

        var diffuseColor = Color.FromScRgb(
            Math.Clamp(color.W, 0f, 1f),
            Math.Clamp(color.X, 0f, 1f),
            Math.Clamp(color.Y, 0f, 1f),
            Math.Clamp(color.Z, 0f, 1f));

        Brush materialBrush = new SolidColorBrush(diffuseColor);

        var textureBytes = meshRenderer.Material.BaseColorTexture;

        if (textureBytes is { Length: > 0 } &&
            meshData.UVs.Length == meshData.Vertices.Length &&
            meshRenderer.Material.TextureCoordinate == 0)
        {
            try
            {
                using var stream = new MemoryStream(textureBytes);

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();

                var imageBrush = new ImageBrush(bitmap)
                {
                    Stretch = Stretch.Fill
                };

                imageBrush.Freeze();
                materialBrush = imageBrush;
            }
            catch (Exception)
            {
                // Gunakan warna BaseColor jika tekstur gagal dibaca.
            }
        }

        var material = new DiffuseMaterial(materialBrush);

        var world = GetWorldMatrix(gameObject);

        var transform = new MatrixTransform3D(
            new Matrix3D(
                world.M11, world.M12, world.M13, world.M14,
                world.M21, world.M22, world.M23, world.M24,
                world.M31, world.M32, world.M33, world.M34,
                world.M41, world.M42, world.M43, world.M44));

        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = material,
            BackMaterial = material,
            Transform = transform
        };
    }

    private static System.Numerics.Matrix4x4 GetWorldMatrix(
        GameObject gameObject)
    {
        var world = gameObject.Transform.LocalMatrix;

        for (var parent = gameObject.Parent;
             parent != null;
             parent = parent.Parent)
        {
            world *= parent.Transform.LocalMatrix;
        }

        return world;
    }
}
