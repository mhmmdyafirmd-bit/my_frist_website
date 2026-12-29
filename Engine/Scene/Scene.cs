using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectStudio.Engine.Scene;

public sealed class Scene
{
    private readonly List<GameObject> rootObjects = new();

    public string Name { get; set; } = "Untitled Scene";

    public IReadOnlyList<GameObject> RootObjects => rootObjects;

    public GameObject CreateGameObject(string name = "GameObject")
    {
        var gameObject = new GameObject(name);
        rootObjects.Add(gameObject);
        return gameObject;
    }

    public void AddGameObject(GameObject gameObject)
    {
        ArgumentNullException.ThrowIfNull(gameObject);

        if (gameObject.Parent != null)
            throw new InvalidOperationException(
                "GameObject dengan parent tidak dapat ditambahkan sebagai root.");

        if (FindById(gameObject.Id) != null)
            return;

        rootObjects.Add(gameObject);
    }

    public void SetParent(GameObject gameObject, GameObject? parent)
    {
        ArgumentNullException.ThrowIfNull(gameObject);

        if (!Contains(gameObject))
            throw new InvalidOperationException(
                "GameObject tidak terdaftar dalam Scene ini.");

        if (parent != null && !Contains(parent))
            throw new InvalidOperationException(
                "Parent harus terdaftar dalam Scene yang sama.");

        if (parent == gameObject)
            throw new InvalidOperationException(
                "GameObject tidak dapat menjadi parent dirinya sendiri.");

        if (parent == null)
        {
            gameObject.SetParent(null);

            if (!rootObjects.Contains(gameObject))
                rootObjects.Add(gameObject);

            return;
        }

        gameObject.SetParent(parent);
        rootObjects.Remove(gameObject);
    }

    public bool RemoveGameObject(GameObject gameObject)
    {
        ArgumentNullException.ThrowIfNull(gameObject);

        if (!Contains(gameObject))
            return false;

        rootObjects.Remove(gameObject);

        gameObject.SetParent(null);

        RemoveChildren(gameObject);

        return true;
    }

    public GameObject? FindById(Guid id)
    {
        foreach (var root in rootObjects)
        {
            var result = FindRecursive(root, id);

            if (result != null)
                return result;
        }

        return null;
    }

    public IEnumerable<GameObject> GetAllGameObjects()
    {
        foreach (var root in rootObjects)
        {
            foreach (var gameObject in Traverse(root))
                yield return gameObject;
        }
    }

    private bool Contains(GameObject gameObject)
    {
        return ReferenceEquals(FindById(gameObject.Id), gameObject);
    }

    private static GameObject? FindRecursive(GameObject current, Guid id)
    {
        if (current.Id == id)
            return current;

        foreach (var child in current.Children)
        {
            var result = FindRecursive(child, id);

            if (result != null)
                return result;
        }

        return null;
    }

    private static IEnumerable<GameObject> Traverse(GameObject current)
    {
        yield return current;

        foreach (var child in current.Children)
        {
            foreach (var descendant in Traverse(child))
                yield return descendant;
        }
    }

    private static void RemoveChildren(GameObject gameObject)
    {
        foreach (var child in gameObject.Children.ToArray())
        {
            RemoveChildren(child);
            child.SetParent(null);
        }
    }
}
