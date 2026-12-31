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

        var materialData = meshRenderer.Material;
        var color = materialData.BaseColor;

        string alphaMode =
            materialData.AlphaMode.ToUpperInvariant();

        float baseAlpha = Math.Clamp(color.W, 0f, 1f);

        float diffuseAlpha = alphaMode switch
        {
            "OPAQUE" => 1f,
            "MASK" => baseAlpha >= materialData.AlphaCutoff ? 1f : 0f,
            _ => baseAlpha
        };

        var diffuseColor = Color.FromScRgb(
            diffuseAlpha,
            Math.Clamp(color.X, 0f, 1f),
            Math.Clamp(color.Y, 0f, 1f),
            Math.Clamp(color.Z, 0f, 1f));

        Brush materialBrush = new SolidColorBrush(diffuseColor);

        var textureBytes = materialData.BaseColorTexture;

        if (textureBytes is { Length: > 0 } &&
            meshData.UVs.Length == meshData.Vertices.Length &&
            materialData.TextureCoordinate == 0)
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

                var tintedBitmap = CreateTintedBitmap(
                    bitmap,
                    color,
                    alphaMode,
                    materialData.AlphaCutoff);

                var imageBrush = new ImageBrush(tintedBitmap)
                {
                    Stretch = Stretch.Fill
                };

                imageBrush.Freeze();
                materialBrush = imageBrush;
            }
            catch (Exception)
            {
                materialBrush = new SolidColorBrush(diffuseColor);
            }
        }

        var materialGroup = new MaterialGroup();

        materialGroup.Children.Add(new DiffuseMaterial(materialBrush));

        float metallic = Math.Clamp(materialData.Metallic, 0f, 1f);
        float roughness = Math.Clamp(materialData.Roughness, 0f, 1f);

        if (metallic > 0.001f)
        {
            var specularColor = Color.FromRgb(
                (byte)(diffuseColor.R * metallic),
                (byte)(diffuseColor.G * metallic),
                (byte)(diffuseColor.B * metallic));

            var specularMaterial = new SpecularMaterial(
                new SolidColorBrush(specularColor),
                2.0 + (1.0 - roughness) * 126.0);

            materialGroup.Children.Add(specularMaterial);
        }

        materialGroup.Freeze();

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
            Material = materialGroup,
            BackMaterial = materialGroup,
            Transform = transform
        };
    }

    private static BitmapSource CreateTintedBitmap(
        BitmapSource source,
        System.Numerics.Vector4 tint,
        string alphaMode,
        float alphaCutoff)
    {
        var converted = new FormatConvertedBitmap(
            source,
            PixelFormats.Bgra32,
            null,
            0);

        int width = converted.PixelWidth;
        int height = converted.PixelHeight;
        int stride = width * 4;

        byte[] pixels = new byte[height * stride];
        converted.CopyPixels(pixels, stride, 0);

        float red = Math.Clamp(tint.X, 0f, 1f);
        float green = Math.Clamp(tint.Y, 0f, 1f);
        float blue = Math.Clamp(tint.Z, 0f, 1f);
        float alpha = Math.Clamp(tint.W, 0f, 1f);

        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = (byte)(pixels[i] * blue);
            pixels[i + 1] = (byte)(pixels[i + 1] * green);
            pixels[i + 2] = (byte)(pixels[i + 2] * red);

            float textureAlpha = pixels[i + 3] / 255f;
            float combinedAlpha = textureAlpha * alpha;

            if (alphaMode == "OPAQUE")
            {
                pixels[i + 3] = 255;
            }
            else if (alphaMode == "MASK")
            {
                pixels[i + 3] =
                    combinedAlpha >= alphaCutoff ? (byte)255 : (byte)0;
            }
            else
            {
                pixels[i + 3] =
                    (byte)Math.Clamp(
                        combinedAlpha * 255f,
                        0f,
                        255f);
            }
        }

        var result = BitmapSource.Create(
            width,
            height,
            converted.DpiX,
            converted.DpiY,
            PixelFormats.Bgra32,
            null,
            pixels,
            stride);

        result.Freeze();
        return result;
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
