using System.Collections.Generic;
using UnityEngine;

/// <summary>Les trois familles d'obstacles.</summary>
public enum ObstacleType
{
    Low,   // bas : à sauter
    High,  // haut : à glisser dessous
    Full   // plein : à éviter en changeant de voie
}

/// <summary>
/// Obstacle du jeu. Il ne décide pas de la mort du joueur : il transmet
/// l'impact au PlayerController, qui gère le bouclier ou le Game Over.
/// </summary>
public sealed class Obstacle : MonoBehaviour
{
    private static readonly Dictionary<ObstacleType, Material> Materials =
        new Dictionary<ObstacleType, Material>();

    private Transform _visual;
    private Renderer _renderer;
    private BoxCollider _collider;
    private bool _broken;

    /// <summary>Construit un obstacle vide (pool).</summary>
    public static Obstacle Build(Transform parent)
    {
        GameObject root = new GameObject("Obstacle");
        root.transform.SetParent(parent, false);

        Obstacle obstacle = root.AddComponent<Obstacle>();

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Visual";
        DisableCollider(visual);
        visual.transform.SetParent(root.transform, false);

        obstacle._visual = visual.transform;
        obstacle._renderer = visual.GetComponent<Renderer>();
        obstacle._collider = root.AddComponent<BoxCollider>();

        return obstacle;
    }

    private static void DisableCollider(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
    }

    /// <summary>Adapte taille, position et couleur selon le type.</summary>
    public void Configure(ObstacleType type)
    {
        _broken = false;

        if (_collider != null) _collider.enabled = true;
        if (_renderer != null) _renderer.enabled = true;

        Vector3 size;
        float centerY;

        switch (type)
        {
            case ObstacleType.Low:
                // Bas : le joueur doit sauter par-dessus.
                size = new Vector3(1.9f, 0.7f, 0.9f);
                centerY = 0.35f;
                break;

            case ObstacleType.High:
                // Haut : le joueur doit glisser dessous.
                size = new Vector3(1.9f, 0.6f, 0.9f);
                centerY = 1.9f;
                break;

            default:
                // Plein : impossible à sauter, il faut changer de voie.
                size = new Vector3(1.9f, 2.6f, 0.9f);
                centerY = 1.3f;
                break;
        }

        _collider.size = size;
        _collider.center = new Vector3(0f, centerY, 0f);

        _visual.localPosition = new Vector3(0f, centerY, 0f);
        _visual.localScale = size;
        _visual.localRotation = Quaternion.identity;
        _renderer.sharedMaterial = GetMaterial(type);
    }

    /// <summary>Transmet l'impact au joueur.</summary>
    public void HitPlayer(PlayerController player)
    {
        if (_broken || player == null) return;
        player.HandleObstacleHit(this);
    }

    /// <summary>Détruit visuellement l'obstacle (bouclier).</summary>
    public void Break()
    {
        _broken = true;

        if (_collider != null) _collider.enabled = false;
        if (_renderer != null) _renderer.enabled = false;
    }

    private static Material GetMaterial(ObstacleType type)
    {
        if (Materials.TryGetValue(type, out Material material))
            return material;

        Color color;

        switch (type)
        {
            case ObstacleType.Low:
                color = new Color(1f, 0.25f, 0.2f);
                break;

            case ObstacleType.High:
                color = new Color(1f, 0.55f, 0.08f);
                break;

            default:
                color = new Color(1f, 0.08f, 0.5f);
                break;
        }

        material = EffectsManager.CreateNeonMaterial(color, 2.8f);
        Materials[type] = material;
        return material;
    }
}
