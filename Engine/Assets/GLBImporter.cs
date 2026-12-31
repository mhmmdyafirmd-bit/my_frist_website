using System;
using System.IO;
using System.Linq;
using System.Numerics;
using ProjectStudio.Engine.Rendering;
using ProjectStudio.Engine.Scene;
using SharpGLTF.Schema2;

using EngineScene = ProjectStudio.Engine.Scene.Scene;

namespace ProjectStudio.Engine.Assets;

public static class GLBImporter
{
    public static GameObject Import(string path, EngineScene scene)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(scene);

        if (!File.Exists(path))
            throw new FileNotFoundException("File GLB tidak ditemukan.", path);

        if (!string.Equals(
            Path.GetExtension(path),
            ".glb",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                "GLBImporter hanya mendukung file .glb.");
        }

        var model = ModelRoot.Load(path);

        var root = scene.CreateGameObject(
            Path.GetFileNameWithoutExtension(path));

        try
        {
            var sourceNodes = model.DefaultScene != null
                ? model.DefaultScene.VisualChildren
                : model.LogicalNodes.Where(node => node.VisualParent == null);

            foreach (var node in sourceNodes)
                ImportNode(node, root, scene);

            return root;
        }
        catch
        {
            scene.RemoveGameObject(root);
            throw;
        }
    }

    private static void ImportNode(
        Node source,
        GameObject parent,
        EngineScene scene)
    {
        var name = string.IsNullOrWhiteSpace(source.Name)
            ? $"Node_{source.LogicalIndex}"
            : source.Name;

        var gameObject = scene.CreateGameObject(name);
        scene.SetParent(gameObject, parent);

        ApplyTransform(gameObject, source.LocalMatrix);

        if (source.Mesh != null)
        {
            for (int i = 0; i < source.Mesh.Primitives.Count; i++)
            {
                var primitive = source.Mesh.Primitives[i];

                if (primitive.DrawPrimitiveType != PrimitiveType.TRIANGLES &&
                    primitive.DrawPrimitiveType != PrimitiveType.TRIANGLE_STRIP &&
                    primitive.DrawPrimitiveType != PrimitiveType.TRIANGLE_FAN)
                {
                    continue;
                }

                ImportPrimitive(
                    primitive,
                    gameObject,
                    scene,
                    i,
                    GetNodeVisibility(source));
            }
        }

        foreach (var child in source.VisualChildren)
            ImportNode(child, gameObject, scene);
    }

    private static void ImportPrimitive(
        MeshPrimitive source,
        GameObject parent,
        EngineScene scene,
        int primitiveIndex,
        bool visible)
    {
        if (!source.VertexAccessors.TryGetValue(
            "POSITION", out var positionAccessor))
        {
            return;
        }

        var vertices = positionAccessor
            .AsVector3Array()
            .ToArray();

        var triangles = source.GetTriangleIndices()
            .SelectMany(t => new[] { t.Item1, t.Item2, t.Item3 })
            .ToArray();

        if (vertices.Length == 0 || triangles.Length == 0)
            return;

        var mesh = new MeshData
        {
            Name = $"{parent.Name}_Mesh_{primitiveIndex}",
            Vertices = vertices,
            Triangles = triangles
        };

        if (source.VertexAccessors.TryGetValue(
            "NORMAL", out var normalAccessor))
        {
            mesh.Normals = normalAccessor
                .AsVector3Array()
                .ToArray();
        }

        if (source.VertexAccessors.TryGetValue(
            "TEXCOORD_0", out var uvAccessor))
        {
            mesh.UVs = uvAccessor
                .AsVector2Array()
                .ToArray();
        }

        if (!mesh.IsValid)
            return;

        var meshObject = scene.CreateGameObject(
            $"{parent.Name}_Primitive_{primitiveIndex}");

        scene.SetParent(meshObject, parent);

        meshObject.AddComponent<MeshFilter>().Mesh = mesh;

        var renderer = meshObject.AddComponent<MeshRenderer>();
        renderer.Visible = visible;
        renderer.Material = ImportMaterial(source.Material);
    }

    private static bool GetNodeVisibility(Node source)
    {
        try
        {
            return source.IsVisible;
        }
        catch (NullReferenceException)
        {
            return true;
        }
    }

    private static MaterialData ImportMaterial(Material? source)
    {
        if (source == null)
            return new MaterialData();

        var baseColorChannel = source.FindChannel("BaseColor");
        var metallicChannel = source.FindChannel("MetallicRoughness");

        var baseColor = baseColorChannel?.Color ?? Vector4.One;

        byte[]? textureBytes = null;
        string? textureMimeType = null;
        int textureCoordinate = 0;

        if (baseColorChannel.HasValue)
        {
            var channel = baseColorChannel.Value;
            var texture = channel.Texture;
            var image = texture?.PrimaryImage ?? texture?.FallbackImage;

            if (image != null)
            {
                var content = image.Content;

                if (!content.IsEmpty && (content.IsPng || content.IsJpg))
                {
                    textureBytes = content.Content.ToArray();
                    textureMimeType = content.MimeType;
                    textureCoordinate = channel.TextureCoordinate;
                }
            }
        }

        float metallic = metallicChannel.HasValue
            ? metallicChannel.Value.GetFactor("MetallicFactor")
            : 1.0f;

        float roughness = metallicChannel.HasValue
            ? metallicChannel.Value.GetFactor("RoughnessFactor")
            : 1.0f;

        return new MaterialData
        {
            Name = string.IsNullOrWhiteSpace(source.Name)
                ? "Imported Material"
                : source.Name,

            BaseColor = baseColor,
            Metallic = Math.Clamp(metallic, 0f, 1f),
            Roughness = Math.Clamp(roughness, 0f, 1f),
            Transparent = source.Alpha.ToString() != "OPAQUE",
            AlphaMode = source.Alpha.ToString().ToUpperInvariant(),
            AlphaCutoff = Math.Clamp(source.AlphaCutoff, 0f, 1f),
            DoubleSided = source.DoubleSided,
            BaseColorTexture = textureBytes,
            BaseColorTextureMimeType = textureMimeType,
            TextureCoordinate = textureCoordinate
        };
    }

    private static void ApplyTransform(
        GameObject gameObject,
        Matrix4x4 matrix)
    {
        if (!Matrix4x4.Decompose(
            matrix,
            out var scale,
            out var rotation,
            out var translation))
        {
            throw new InvalidDataException(
                $"Transform node '{gameObject.Name}' tidak dapat dibaca.");
        }

        gameObject.Transform.Position = translation;
        gameObject.Transform.Rotation = Quaternion.Normalize(rotation);
        gameObject.Transform.Scale = scale;
    }
}
