using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pool d'objets génériques. Les objets sont créés une seule fois puis
/// réutilisés : aucun Instantiate/Destroy pendant une partie.
/// </summary>
public sealed class ObjectPool<T> where T : Component
{
    private readonly Func<T> _factory;
    private readonly Transform _root;
    private readonly Stack<T> _available = new Stack<T>();

    /// <summary>
    /// Construit le pool et préchauffe <paramref name="prewarm"/> objets.
    /// </summary>
    public ObjectPool(Func<T> factory, Transform root, int prewarm)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _root = root;

        for (int i = 0; i < prewarm; i++)
        {
            T item = _factory();
            item.gameObject.SetActive(false);
            _available.Push(item);
        }
    }

    /// <summary>Nombre d'objets disponibles dans le pool.</summary>
    public int CountAvailable => _available.Count;

    /// <summary>Récupère un objet actif (ou en crée un si le pool est vide).</summary>
    public T Get()
    {
        T item;

        if (_available.Count > 0)
            item = _available.Pop();
        else
            item = _factory();

        item.gameObject.SetActive(true);
        return item;
    }

    /// <summary>Rend un objet au pool et le désactive.</summary>
    public void Release(T item)
    {
        if (item == null) return;

        item.gameObject.SetActive(false);

        if (_root != null)
            item.transform.SetParent(_root, false);

        if (!_available.Contains(item))
            _available.Push(item);
    }

    /// <summary>Rend tous les objets connus au pool (utile au redémarrage).</summary>
    public void ReleaseAll(IEnumerable<T> items)
    {
        if (items == null) return;

        foreach (T item in items)
            Release(item);
    }
}
