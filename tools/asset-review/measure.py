"""Compute local, anonymous XYZ control points from a specified subject region.

Run with mediapipe 0.10.21 in an isolated Python 3.11 environment. Its detector
and mesh models are bundled. Inputs and output must stay in private storage.
No identity lookup, face matching, service calls or retained reference imagery.
"""
from argparse import ArgumentParser
from pathlib import Path

import mediapipe as mp
import numpy as np
from PIL import Image, ImageOps


def main():
    cli = ArgumentParser(description=__doc__)
    cli.add_argument("source", type=Path)
    cli.add_argument("dest", type=Path)
    cli.add_argument("region", type=int, nargs=4, metavar="BOUND")
    args = cli.parse_args()
    with Image.open(args.source) as im:
        pixels = np.asarray(ImageOps.exif_transpose(im).convert("RGB"))
    x, y, right, bottom = args.region
    if not (0 <= x < right <= pixels.shape[1] and 0 <= y < bottom <= pixels.shape[0]):
        cli.error("Expected left, top, right, bottom within the display-oriented reference")
    with mp.solutions.face_mesh.FaceMesh(static_image_mode=True, max_num_faces=2,
                                        refine_landmarks=True, min_detection_confidence=.28) as solver:
        fit = solver.process(np.ascontiguousarray(pixels[y:bottom, x:right]))
    if len(fit.multi_face_landmarks or ()) != 1:
        cli.error("Select a region containing exactly one face")
    points = np.array([[x + p.x * (right - x), y + p.y * (bottom - y), -p.z * (right - x)]
                       for p in fit.multi_face_landmarks[0].landmark])
    with args.dest.open("xb") as out:
        np.save(out, points, allow_pickle=False)


if __name__ == "__main__":
    main()
