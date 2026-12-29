using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectStudio.Engine.Scene;

public class GameObject
{
    private readonly List<Component> components = new();

    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name { get; set; } = "GameObject";

    public bool Active { get; set; } = true;

    public Transform Transform { get; private set; } = new();

    public GameObject? Parent { get; private set; }

    public List<GameObject> Children { get; } = new();

    public IReadOnlyList<Component> Components => components;

    public GameObject(string name = "GameObject")
    {
        Name = name;
    }

    public T AddComponent<T>() where T : Component, new()
    {
        var component = new T();
        AddComponent(component);
        return component;
    }

    public void AddComponent(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);

        if (component.GameObject != null)
            throw new InvalidOperationException(
                "Component sudah terpasang pada GameObject.");

        if (components.Any(existing =>
            existing.GetType() == component.GetType()))
        {
            throw new InvalidOperationException(
                "GameObject sudah memiliki Component dengan tipe tersebut.");
        }

        component.Attach(this);
        components.Add(component);
    }

    public T? GetComponent<T>() where T : Component
    {
        return components.OfType<T>().FirstOrDefault();
    }

    public bool RemoveComponent(Component component)
    {
        if (!components.Remove(component))
            return false;

        component.Detach();
        return true;
    }

    internal void SetParent(GameObject? parent)
    {
        if (Parent == parent)
            return;

        if (parent == this)
            throw new InvalidOperationException(
                "GameObject tidak dapat menjadi parent dirinya sendiri.");

        for (GameObject? current = parent; current != null; current = current.Parent)
        {
            if (current == this)
                throw new InvalidOperationException(
                    "Parent tidak boleh membentuk circular hierarchy.");
        }

        Parent?.Children.Remove(this);

        Parent = parent;

        if (parent != null && !parent.Children.Contains(this))
            parent.Children.Add(this);
    }
}
