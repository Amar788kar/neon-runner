using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Point d'entrée du jeu. Crée par code la caméra, l'éclairage, le joueur,
/// les managers, la piste et l'interface. Aucun objet à modéliser et
/// aucune référence à glisser dans l'Inspector.
/// </summary>
public sealed class Bootstrap : MonoBehaviour
{
    [Header("Joueur")]
    [SerializeField] private Color defaultPlayerColor = new Color(0.1f, 1f, 1f);

    [Header("Ambiance")]
    [SerializeField] private bool createDirectionalLight = true;
    [SerializeField] private Color fogColor = new Color(0.01f, 0.01f, 0.03f);
    [SerializeField] private float fogDensity = 0.012f;

    private void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;

        SetupEnvironment();

        // 1. Gestionnaire principal (doit exister avant les autres).
        GameManager gameManager = new GameObject("GameManager").AddComponent<GameManager>();

        // 2. Audio (musique + effets générés par code).
        new GameObject("AudioManager").AddComponent<AudioManager>();

        // 3. Caméra et suivi.
        Camera camera = CreateCamera();
        CameraFollow cameraFollow = camera.GetComponent<CameraFollow>();
        if (cameraFollow == null)
            cameraFollow = camera.gameObject.AddComponent<CameraFollow>();

        // 4. Joueur.
        PlayerController player = PlayerController.Create(defaultPlayerColor);

        // 5. Génération de piste.
        SegmentSpawner spawner = new GameObject("SegmentSpawner").AddComponent<SegmentSpawner>();
        spawner.Initialize(player.transform);

        // 6. Effets (traînée, particules, secousse).
        EffectsManager effects = new GameObject("EffectsManager").AddComponent<EffectsManager>();
        effects.Initialize(player.transform, cameraFollow);

        // 7. Boutique (applique le skin sauvegardé).
        ShopManager shop = new GameObject("ShopManager").AddComponent<ShopManager>();
        shop.Initialize(player);

        // 8. Interface construite par code.
        new GameObject("UIManager").AddComponent<UIManager>();

        // 9. Câblage final.
        gameManager.Bind(player, spawner, cameraFollow);
        cameraFollow.SetTarget(player.transform);

        // 10. État de départ.
        gameManager.EnterMenu();
    }

    private void SetupEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.12f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;

        if (!createDirectionalLight) return;
        if (FindObjectOfType<Light>() != null) return;

        GameObject lightGo = new GameObject("Directional Light");
        Light directional = lightGo.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(0.7f, 0.8f, 1f);
        directional.intensity = 0.7f;
        directional.shadows = LightShadows.Soft;

        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private Camera CreateCamera()
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";

            camera = cameraGo.AddComponent<Camera>();
            cameraGo.AddComponent<AudioListener>();
        }

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.005f, 0.008f, 0.02f);
        camera.fieldOfView = 65f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 400f;

        camera.transform.position = new Vector3(0f, 5f, -8f);
        camera.transform.rotation = Quaternion.Euler(15f, 0f, 0f);

        return camera;
    }
}
