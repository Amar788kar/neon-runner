# NEON RUNNER

Jeu de course infinie en 3D, réalisé avec **Unity 2022 LTS**, le **Built-in Render Pipeline** et **C#**.  
Aucun asset externe : tout est construit par code (primitives, matériaux émissifs, audio procédural, interface uGUI).

![Unity](https://img.shields.io/badge/Unity-2022.3%20LTS-000000?logo=unity)
![C%23](https://img.shields.io/badge/C%23-9.0-239120?logo=csharp)
![License](https://img.shields.io/badge/license-MIT-blue)

## Démarrage rapide

1. Ouvrir le dossier `neon-runner` avec **Unity Hub** (Unity 2022.3 LTS).
2. Ouvrir la scène `Assets/NeonRunner/Scenes/Main.unity`.
3. Vérifier dans `Edit > Project Settings > Player > Active Input Handling` que **Input Manager (Old)** ou **Both** est sélectionné.
4. Appuyer sur **Play**.

La scène contient uniquement un GameObject `Bootstrap` avec le composant `Bootstrap`.  
Tout le reste (caméra, lumière, joueur, piste, managers, UI) est créé au démarrage.

## Contrôles

| Action | Clavier |
| --- | --- |
| Voie de gauche | `A` ou `←` |
| Voie de droite | `D` ou `→` |
| Sauter | `Espace` (ou `W` / `↑`) |
| Glisser | `S` ou `↓` |
| Pause / Reprendre | `Échap` |
| Menus / boutique | Souris |

## Contenu

- **Piste infinie** générée par segments recyclés (object pooling intégral).
- **Floating origin** pour éviter les imprécisions de position sur les longues parties.
- **3 voies**, saut et glissade avec `CharacterController`.
- **3 types d'obstacles** : bas (sauter), haut (glisser), plein (changer de voie).
- **Pièces** avec aimant, **3 power-ups** (aimant, bouclier, ralenti).
- **Boutique de 4 skins** avec pièces persistantes (`PlayerPrefs`).
- **Audio 100 % procédural** (`AudioClip.Create`) : musique et 10 effets sonores.
- **UI construite par code** : menu, HUD, pause, Game Over, boutique.
- **Effets néon** : matériaux émissifs, traînée, particules, secousse caméra.

## Structure

```text
Assets/NeonRunner/
├── Scenes/
│   └── Main.unity
└── Scripts/
    ├── Core/
    │   ├── Bootstrap.cs
    │   ├── GameManager.cs
    │   └── ObjectPool.cs
    ├── Player/
    │   ├── CameraFollow.cs
    │   └── PlayerController.cs
    ├── Track/
    │   ├── Coin.cs
    │   ├── Obstacle.cs
    │   ├── PowerUp.cs
    │   ├── SegmentSpawner.cs
    │   └── TrackSegment.cs
    ├── Managers/
    │   ├── AudioManager.cs
    │   ├── EffectsManager.cs
    │   └── ShopManager.cs
    └── UI/
        └── UIManager.cs
```

## Notes techniques

- Les scripts sont commentés en français et n'utilisent **aucune référence manuelle** dans l'Inspector.
- Les fichiers doivent conserver **le nom exact de leur classe** (exigence Unity).
- Aucun `Instantiate`/`Destroy` pendant une partie : les pools sont préchauffés dans `SegmentSpawner.Initialize`.
- Le projet cible le **Built-in Render Pipeline** et l'**ancien Input Manager**. En URP/HDRP, le shader `Standard` serait rose.
- Le meilleur score, le total de pièces, le skin sélectionné et les volumes sont sauvegardés avec `PlayerPrefs`.

## Licence

MIT — voir `LICENSE`.
