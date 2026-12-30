using ProjectStudio.Engine.Scene;

namespace ProjectStudio.Engine.Rendering;

public sealed class MeshRenderer : Component
{
    public MaterialData Material { get; set; } = new();

    public bool Visible { get; set; } = true;

    public bool CastShadows { get; set; } = true;

    public bool ReceiveShadows { get; set; } = true;
}
