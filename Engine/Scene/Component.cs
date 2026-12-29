using System;

namespace ProjectStudio.Engine.Scene;

public abstract class Component
{
    public GameObject? GameObject { get; private set; }

    public bool Enabled { get; set; } = true;

    internal void Attach(GameObject gameObject)
    {
        if (GameObject != null)
            throw new InvalidOperationException(
                "Component sudah terpasang pada GameObject.");

        GameObject = gameObject;
    }

    internal void Detach()
    {
        GameObject = null;
    }
}
