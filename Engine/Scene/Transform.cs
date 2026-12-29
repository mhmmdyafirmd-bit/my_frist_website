using System;
using System.Numerics;

namespace ProjectStudio.Engine.Scene;

public sealed class Transform
{
    public Vector3 Position { get; set; } = Vector3.Zero;

    public Quaternion Rotation { get; set; } = Quaternion.Identity;

    public Vector3 Scale { get; set; } = Vector3.One;

    public Vector3 RotationEuler
    {
        get
        {
            Quaternion q = Quaternion.Normalize(Rotation);

            float sinX = 2f * (q.W * q.X + q.Y * q.Z);
            float cosX = 1f - 2f * (q.X * q.X + q.Y * q.Y);
            float x = MathF.Atan2(sinX, cosX);

            float sinY = 2f * (q.W * q.Y - q.Z * q.X);
            float y = MathF.Abs(sinY) >= 1f
                ? MathF.CopySign(MathF.PI / 2f, sinY)
                : MathF.Asin(sinY);

            float sinZ = 2f * (q.W * q.Z + q.X * q.Y);
            float cosZ = 1f - 2f * (q.Y * q.Y + q.Z * q.Z);
            float z = MathF.Atan2(sinZ, cosZ);

            const float toDegrees = 180f / MathF.PI;

            return new Vector3(
                x * toDegrees,
                y * toDegrees,
                z * toDegrees);
        }
        set => SetRotationEuler(value);
    }

    public Matrix4x4 LocalMatrix =>
        Matrix4x4.CreateScale(Scale) *
        Matrix4x4.CreateFromQuaternion(Rotation) *
        Matrix4x4.CreateTranslation(Position);

    public Vector3 Forward =>
        Vector3.Transform(-Vector3.UnitZ, Rotation);

    public Vector3 Right =>
        Vector3.Transform(Vector3.UnitX, Rotation);

    public Vector3 Up =>
        Vector3.Transform(Vector3.UnitY, Rotation);

    public void Reset()
    {
        Position = Vector3.Zero;
        Rotation = Quaternion.Identity;
        Scale = Vector3.One;
    }

    public void SetRotationEuler(Vector3 degrees)
    {
        const float toRadians = MathF.PI / 180f;

        Rotation = Quaternion.CreateFromYawPitchRoll(
            degrees.Y * toRadians,
            degrees.X * toRadians,
            degrees.Z * toRadians);
    }
}
