# MAMO Character Asset Integration Guide

**IMPORTANT:** No reference images or `.fbx`/`.glb` model for **MAMO** were attached when this repository was generated.
Per project rules:
- **Never** use cube/blocky characters.
- **Never** replace MAMO with a random/unrelated character design.

## How to Install the Authentic MAMO 3D Model

1. Place your rigged humanoid **MAMO** 3D model in this directory as:
   - `Assets/Characters/MAMO/MAMO_Hero.fbx` (preferred for Unity 2022.3 LTS)
   - With textures in `Assets/Characters/MAMO/Textures/` (`Albedo`, `Normal`, `MetallicSmoothness`, `Emission`).
2. `Assets/Editor/BattleArenaSceneBuilder.cs` automatically checks for `Assets/Characters/MAMO/MAMO_Hero.fbx` (or `Assets/Resources/MAMO_Hero.prefab`).
   - When found, it configures the model as **Humanoid**, assigns URP Lit materials preserving your exact colors/clothing textures, attaches `WeaponRightHandSocket`, `ChronoAuraSocket`, and the Animator Controller, and hides the neutral holographic proxy rig.
   - Until your authentic model is supplied, the build pipeline mounts a **neutral translucent sculpted humanoid holographic rig (`MAMO_HolographicRig`)** clearly tagged as awaiting the real MAMO asset — with zero cubes and zero invented costume/character replacement.

## Required Bone / Socket Naming (Optional — Auto-Detected on Humanoid)
- `RightHand` bone → mounts `ChronoCarbine` rifle socket.
- `Spine2` / `Chest` bone → mounts `ChronoAuraSocket` (time-dilation VFX anchor).
- `Head` bone → camera aim reference.
- Height target: **1.78 m**, feet grounded at `Y = 0`.
