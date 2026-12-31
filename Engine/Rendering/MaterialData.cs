using System.Numerics;

namespace ProjectStudio.Engine.Rendering;

public sealed class MaterialData
{
    public string Name { get; set; } = "Default Material";

    public Vector4 BaseColor { get; set; } = Vector4.One;

    public float Metallic { get; set; } = 0.0f;

    public float Roughness { get; set; } = 0.5f;

    public bool Transparent { get; set; } = false;

    public string AlphaMode { get; set; } = "OPAQUE";

    public float AlphaCutoff { get; set; } = 0.5f;

    public bool DoubleSided { get; set; } = false;

    public byte[]? BaseColorTexture { get; set; }

    public string? BaseColorTextureMimeType { get; set; }

    public int TextureCoordinate { get; set; } = 0;
}
