# Wave Function Collapse (Unity)

This project now includes a lightweight Wave Function Collapse (WFC) generator that instantiates prefabs on a grid using directional neighbor rules.

## How to set it up
- Create a tile set asset: `Assets > Create > Wave Function Collapse > Tile Set`.
- For each tile, set a unique `id`, assign a prefab (or leave empty to spawn cubes), adjust `weight` for relative frequency, and list allowed neighbor ids for each direction. Leaving a list empty means "allow any tile" for that direction.
- Add the `WaveFunctionCollapseGenerator` component to a GameObject in your scene and assign the `TileSet`.
- Configure `width`, `height`, `tileSpacing`, optional `seed`, and an optional parent transform for the generated tiles.
- Use the component's context menu action **Generate Wave Function Collapse** or let it auto-run on `Start`.

## Notes
- Neighbor rules are directional: if TileA allows TileB to the North, TileB should also allow TileA to the South if you want two-way compatibility.
- If generation fails (no valid solution), adjust the neighbor constraints or try a different seed.

## Quick start tiles
- In the Unity Editor, run `Wave Function Collapse > Create Basic 3D Tile Set` (also available via `Assets > Create > Wave Function Collapse > Basic 3D Tile Set`). This creates simple cube-based prefabs (ground, wall, pillar, path) and a ready-to-use tile set at `Assets/WaveFunctionCollapse/Generated/Basic3DTileSet.asset`.
- Assign this tile set to the `WaveFunctionCollapseGenerator` to try the system immediately. Adjust the generated prefabs, colors, or neighbor lists to fit your style.

## Path tile tips
- The generator has an optional guard (`Avoid Path 2x2`) that retries generation to reduce 2x2 solid blocks of the `Path` tile. You can rename the path tile via `Path Tile Id` if you use a different id.
- Increase `Max Attempts` if your path rules are tight and you want more retries before failing.
