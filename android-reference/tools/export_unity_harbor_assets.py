#!/usr/bin/env python3
"""Normalize selected Unity OBJ sources and export self-contained GLB assets for Android."""

from __future__ import annotations

import argparse
from pathlib import Path

import numpy as np
import trimesh


MODELS = {
    "industrial/Models/shipping-container-a.obj": "shipping-container-a.glb",
    "industrial/Models/shipping-container-b.obj": "shipping-container-b.glb",
    "industrial/Models/building-a.obj": "building-a.glb",
    "industrial/Models/water-tower.obj": "water-tower.glb",
    "watercraft/Models/boat-tug-a.obj": "boat-tug-a.glb",
    "watercraft/Models/ship-cargo-a.obj": "ship-cargo-a.glb",
}


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("unity_kenney", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)

    for relative, output_name in MODELS.items():
        source = args.unity_kenney / relative
        scene = trimesh.load(source, force="scene", process=True)
        bounds = scene.bounds
        center = (bounds[0] + bounds[1]) / 2.0
        extent = float(np.max(bounds[1] - bounds[0]))
        if not np.isfinite(extent) or extent <= 0:
            raise ValueError(f"Invalid bounds for {source}")
        transform = np.eye(4)
        transform[:3, 3] = -center
        scene.apply_transform(transform)
        scale = np.eye(4)
        scale[0, 0] = scale[1, 1] = scale[2, 2] = 1.0 / extent
        scene.apply_transform(scale)
        target = args.output / output_name
        target.write_bytes(scene.export(file_type="glb"))
        print(f"{source.name} -> {target.name} ({target.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
