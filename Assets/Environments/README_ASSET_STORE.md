# 🍃 Nature Stylized Environment Pack (Medium-Poly / Commercial Ready)

A production-ready **Medium-Poly Stylized Nature Environment Pack** built specifically for the **Unity Asset Store**. Optimized for mobile, desktop, VR/AR, and console games.

Powered by a **Single 16-Color Palette Atlas (512x512)**, this pack enables rendering dense forests, rocky cliffs, and lush meadows with **maximum performance and minimal draw calls via GPU Instancing**.

---

## 🌟 Key Features

* **18 Unique Hand-Crafted Assets**: Comprehensive coverage across Rocks, Formations, Trees, Stumps, Logs, Bushes, Grass, Mushrooms, and Wildflowers.
* **Medium-Poly Fidelity**: Clean, beveled silhouettes, organic trunk curvature, tiered conifer needle skirts, cloud-cluster canopies, and stratified geological stone planes.
* **Single Shared Texture Atlas**: Entire pack uses 1 material and 1 palette texture (`T_Nature_Palette_Atlas.png`).
* **Ultra-Low Draw Calls**: Renders hundreds or thousands of instances seamlessly using **GPU Instancing**.
* **Zero Rotation Issues**: Native Unity coordinate system (*Y-Up, -Z Forward*), no negative-90 degree transform anomalies.
* **Grounded Pivot Points**: Pivots placed precisely at the base $(X=0, Y=0, Z=0)$ for effortless terrain snapping.
* **Universal Pipeline Compatibility**: Seamlessly compatible with **Universal Render Pipeline (URP)**, **Built-in Render Pipeline**, and **High Definition Render Pipeline (HDRP)**.

---

## 📊 Complete Technical Specifications & Asset Catalog

### 🪨 Kategori A: Rocks & Formations (6 Models)
| Mesh Name | Description | Vertices | Triangles | Dimensions (W × L × H) |
| :--- | :--- | :--- | :--- | :--- |
| `SM_Rock_Small_01.fbx` | Flat river stepping stone / trail pebble | ~96 | ~112 | 0.8m × 0.6m × 0.25m |
| `SM_Rock_Small_02.fbx` | Angular chiseled trail stone | ~44 | ~58 | 0.7m × 0.7m × 0.45m |
| `SM_Rock_Medium_01.fbx` | Slanted hillside boulder with fracture planes | ~96 | ~112 | 1.8m × 1.3m × 1.1m |
| `SM_Rock_Medium_02.fbx` | Riverbank boulder with undercut moss base | ~83 | ~104 | 2.1m × 2.0m × 1.1m |
| `SM_Rock_Boulder_01.fbx` | Large landmark hero boulder / roadblock | ~162 | ~320 | 3.8m × 2.9m × 2.6m |
| `SM_Cliff_Modular_01.fbx`| Modular cliff wall (flat sides for seamless chaining) | ~96 | ~112 | 4.0m × 2.2m × 4.5m |

### 🌲 Kategori B: Trees & Trunks (6 Models)
| Mesh Name | Description | Vertices | Triangles | Dimensions (W × L × H) |
| :--- | :--- | :--- | :--- | :--- |
| `SM_Tree_Pine_01.fbx` | 4-tier stylized mountain conifer | ~113 | ~132 | 4.0m × 4.0m × 5.2m |
| `SM_Tree_Pine_02.fbx` | 6-tier tall slender nordic pine | ~141 | ~168 | 3.0m × 3.0m × 6.8m |
| `SM_Tree_Oak_01.fbx` | Twisted organic oak with 7 cloud-clump canopies | ~340 | ~632 | 4.4m × 4.2m × 5.0m |
| `SM_Tree_Oak_02.fbx` | Ancient sprawling oak with 9 canopy clusters | ~431 | ~802 | 5.4m × 5.2m × 4.6m |
| `SM_Tree_Stump_01.fbx` | Felled stump with annular rings & 5 root spurs | ~96 | ~168 | 1.7m × 1.7m × 0.85m |
| `SM_Log_Fallen_01.fbx` | Hollowed fallen obstacle log with broken branch knots | ~56 | ~96 | 3.6m × 0.8m × 0.65m |

### 🌿 Kategori C: Foliage & Groundcover (6 Models)
| Mesh Name | Description | Vertices | Triangles | Dimensions (W × L × H) |
| :--- | :--- | :--- | :--- | :--- |
| `SM_Bush_Round_01.fbx` | Dense spherical shrub (5 interlocking volumes) | ~210 | ~400 | 1.3m × 1.3m × 1.2m |
| `SM_Bush_Round_02.fbx` | Low oblong spreading shrub | ~210 | ~400 | 1.8m × 1.3m × 0.9m |
| `SM_Grass_Tuft_01.fbx` | Medium stylized meadow grass clump (7 blades) | ~21 | ~35 | 0.9m × 0.9m × 0.8m |
| `SM_Grass_Tuft_02.fbx` | Dense wild meadow grass patch (12 staggered blades)| ~36 | ~60 | 1.2m × 1.2m × 0.95m |
| `SM_Mushroom_Cluster_01.fbx`| Cluster of 5 stylized mushrooms with caps & gills | ~140 | ~195 | 0.7m × 0.6m × 0.45m |
| `SM_Plant_Flower_01.fbx` | Wild forest blooming flower (4 leaves, 5 petals, pistil)| ~59 | ~78 | 0.6m × 0.6m × 0.7m |

---

## 📁 Package Directory Structure

```text
UnityAsset_Nature_Stylized_Pack/
├── Models/
│   ├── Rocks/
│   │   ├── SM_Rock_Small_01.fbx
│   │   ├── SM_Rock_Small_02.fbx
│   │   ├── SM_Rock_Medium_01.fbx
│   │   ├── SM_Rock_Medium_02.fbx
│   │   ├── SM_Rock_Boulder_01.fbx
│   │   └── SM_Cliff_Modular_01.fbx
│   ├── Trees/
│   │   ├── SM_Tree_Pine_01.fbx
│   │   ├── SM_Tree_Pine_02.fbx
│   │   ├── SM_Tree_Oak_01.fbx
│   │   ├── SM_Tree_Oak_02.fbx
│   │   ├── SM_Tree_Stump_01.fbx
│   │   └── SM_Log_Fallen_01.fbx
│   └── Foliage/
│       ├── SM_Bush_Round_01.fbx
│       ├── SM_Bush_Round_02.fbx
│       ├── SM_Grass_Tuft_01.fbx
│       ├── SM_Grass_Tuft_02.fbx
│       ├── SM_Mushroom_Cluster_01.fbx
│       └── SM_Plant_Flower_01.fbx
├── Textures/
│   └── T_Nature_Palette_Atlas.png (512x512 PNG, 16 colors)
├── Showcase/
│   └── Showcase_Banner_1080p.png (Full 1080p Studio Hero Render)
├── Nature_Complete_Commercial_Pack.blend (Master Blender Setup)
└── README_ASSET_STORE.md
```

---

## ⚡ Quick Unity Setup Guide

1. **Importing into Unity**:
   * Drag the `UnityAsset_Nature_Stylized_Pack` folder directly into your project's `Assets/` directory.

2. **Texture Settings** *(Essential)*:
   * Select `Textures/T_Nature_Palette_Atlas.png` in the Project view.
   * In the Inspector, set **Filter Mode** to **`Point (no filter)`**.
   * Set **Compression** to **`None`** or **`High Quality`**.
   * Click **Apply**.

3. **Material Setup**:
   * Create a new Material (e.g., `M_Nature_Stylized`).
   * Select shader:
     * **URP**: `Universal Render Pipeline/Lit`
     * **Built-in**: `Standard`
   * Assign `T_Nature_Palette_Atlas.png` to **Base Map / Albedo**.
   * Set **Smoothness** to `0.15` (Stylized Matte).
   * **Check `Enable GPU Instancing`**.

4. **Collider Recommendations**:
   * **Trees**: `Capsule Collider` centered on trunk.
   * **Rocks & Cliffs**: `Mesh Collider (Convex)` or compound `Box Collider`.
   * **Foliage & Grass**: No colliders, or trigger zones if foliage interaction script is used.
