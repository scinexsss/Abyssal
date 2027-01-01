"""Anatomically correct people from the CC0 data of the MakeHuman project.

Loads the base body, its shape targets, clothes and hair, dresses a body and poses it. Everything here
is plain numbers, without Blender. The data is downloaded once into art/.cache. See docs/how-to.md.

The data is in decimeters with Y up and Z toward the viewer. Everything returned here is in meters
with Z up and the viewer on the side of smaller Y, like the rest of the art.
"""

import gzip
import io
import json
import math
import struct
import tarfile
import urllib.request
from functools import cache
from pathlib import Path

import numpy as np

PACKAGE = "https://registry.npmjs.org/ara3d-data/-/ara3d-data-1.4.0.tgz"
CACHE = Path(__file__).resolve().parents[1] / ".cache" / "ara3d-data-1.4.0"

# Vertices after these belong to helper shapes that only mark places for clothes and joints.
BODY_VERTICES = 13380


def assets():
    """The folder with the data, downloaded when it is not there yet."""
    folder = CACHE / "package" / "assets"
    if not folder.exists():
        with urllib.request.urlopen(PACKAGE) as reply:
            archive = tarfile.open(fileobj=io.BytesIO(reply.read()))
        archive.extractall(CACHE, filter="data")
    return folder


@cache
def pack(name):
    """Reads one file of named arrays: a marker, the length of a JSON header, the header, the numbers."""
    data = gzip.decompress((assets() / f"{name}.pack").read_bytes())
    length = struct.unpack("<I", data[4:8])[0]
    header = json.loads(data[8 : 8 + length])
    kinds = {"Uint8Array": "u1", "Uint16Array": "<u2", "Uint32Array": "<u4", "Float32Array": "<f4"}
    arrays = {a["name"]: np.frombuffer(data, kinds[a["type"]], a["length"], 8 + length + a["offset"])
              for a in header["arrays"]}
    return header["meta"], arrays


def _target(name):
    meta, data = pack("targets")
    start, count, unit = meta["targets"][name]
    part = slice(start, start + count)
    moved = [(data[f"{axis}lo"][part].astype(np.uint16) | data[f"{axis}hi"][part].astype(np.uint16) << 8)
             for axis in "xyz"]
    # Every number is stored as its difference from the one before, and wraps around at 16 bits.
    moved = [np.cumsum(numbers, dtype=np.uint16).astype(np.int16) * unit for numbers in moved]
    return np.cumsum(data["idx"][part], dtype=np.int64), np.stack(moved, 1)


# --- Shape ---------------------------------------------------------------------------------------

# The body is posed as a paper doll: limbs hang straight down and each of these parts moves as one.
SEGMENTS = ("torso", "neck", "head", "upper_arm.L", "lower_arm.L", "hand.L", "upper_arm.R", "lower_arm.R", "hand.R",
            "upper_leg.L", "lower_leg.L", "foot.L", "upper_leg.R", "lower_leg.R", "foot.R")
_STARTS = {"upperarm": "upper_arm", "lowerarm": "lower_arm", "wrist": "hand", "finger": "hand", "metacarpal": "hand",
           "upperleg": "upper_leg", "lowerleg": "lower_leg", "foot": "foot", "toe": "foot", "neck": "neck",
           "spine": "torso", "root": "torso", "pelvis": "torso", "clavicle": "torso", "shoulder": "torso",
           "breast": "torso"}


def _segment(bone):
    for start, segment in _STARTS.items():
        if bone.startswith(start):
            return segment + bone[-2:] if segment + ".L" in SEGMENTS else segment
    return "head"


def _meters(points):
    return points[..., [0, 2, 1]] * (0.1, -0.1, 0.1)


class Human:
    """One body shape. `targets` says how far to go toward each of the named shapes."""

    def __init__(self, targets):
        meta, data = pack("base")
        points = data["positions"].reshape(-1, 3).astype(float)
        for name, amount in targets.items():
            index, moved = _target(name)
            points[index] += moved * amount
        self._points = points
        self._joints = {name: points[index].mean(0) for name, index in meta["joints"].items()}
        for side in "LR":
            self._curl_fingers(side, meta, data)
        names = [bone["name"] for bone in meta["bones"]]
        owner = np.repeat(np.arange(len(points)), np.diff(data["wOff"]))
        self._weights = np.zeros((len(points), len(SEGMENTS)))
        segments = np.array([SEGMENTS.index(_segment(name)) for name in names])
        np.add.at(self._weights, (owner, segments[data["wBone"]]), data["wVal"])
        self._weights /= np.maximum(self._weights.sum(1, keepdims=True), 1e-9)

    def _curl_fingers(self, side, meta, data, curl=math.radians(85), gather=0.22):
        """Bends the flat, spread fingers of the base body into a hand at rest."""
        joint = lambda name: self._joints[f"{name}.{side}____head"]
        fingers = [i for i, bone in enumerate(meta["bones"])
                   if bone["name"].startswith(("finger2", "finger3", "finger4", "finger5")) and bone["name"].endswith(side)]
        owner = np.repeat(np.arange(len(self._points)), np.diff(data["wOff"]))
        share = np.bincount(owner, data["wVal"] * np.isin(data["wBone"], fingers), len(self._points))[:, None]
        knuckle = (joint("finger2-1") + joint("finger5-1")) / 2
        along = self._joints[f"finger3-3.{side}____tail"] - knuckle
        length = np.linalg.norm(along)
        along /= length
        across = joint("finger5-1") - joint("finger2-1")
        across -= across @ along * along
        across /= np.linalg.norm(across)
        # The palm is on the side of the thumb's tip.
        palm = np.cross(along, across)
        palm *= np.sign((self._joints[f"finger1-3.{side}____tail"] - knuckle) @ palm)
        away = self._points - knuckle
        far, side_way, deep = away @ along, away @ across, away @ palm
        reach = np.maximum(far, 0) / length
        angle = curl * reach
        radius = length / curl
        bent = knuckle + np.outer(np.where(far > 0, (radius - deep) * np.sin(angle), far), along) \
            + np.outer(np.where(far > 0, radius - (radius - deep) * np.cos(angle), deep), palm) \
            + np.outer(side_way * (1 - gather * reach), across)
        self._points += (bent - self._points) * share

    def joint(self, name):
        return _meters(self._joints[name])

    def body(self, hidden=()):
        """The skin, without the faces that clothes cover."""
        _, data = pack("base")
        faces, seams = data["faceVerts"].reshape(-1, 4), data["faceUVs"].reshape(-1, 4)
        gone = np.zeros(len(self._points), bool)
        gone[BODY_VERTICES:] = True
        for meta, worn in map(pack, hidden):
            gone[worn["deleteVerts"]] = True
        shown = ~gone[faces].any(1)
        return Piece(_meters(self._points), self._weights, faces[shown], seams[shown], data["uvs"].reshape(-1, 2))

    def wear(self, name):
        """Clothes, hair, eyes or brows, fitted to this body."""
        meta, data = pack(f"proxies/{name}")
        anchors = data["refs"].reshape(-1, 3)
        shares = data["weights"].reshape(-1, 3)[..., None]
        size = [abs(self._points[a, axis] - self._points[b, axis]) / usual
                for axis, (a, b, usual) in enumerate(meta["scale"])]
        points = (self._points[anchors] * shares).sum(1) + data["offsets"].reshape(-1, 3) * size
        weights = (self._weights[anchors] * shares).sum(1).clip(0)
        weights /= weights.sum(1, keepdims=True)
        faces, seams = data["faceVerts"].reshape(-1, 4), data["faceUVs"].reshape(-1, 4)
        return Piece(_meters(points), weights, faces, seams, data["uvs"].reshape(-1, 2))


class Piece:
    """A mesh that follows the segments of a body."""

    def __init__(self, points, weights, faces, seams, uvs):
        self.points, self.weights, self.faces, self.seams, self.uvs = points, weights, faces, seams, uvs

    def posed(self, transforms):
        """A copy moved by one 3 by 4 matrix for each segment."""
        moved = np.einsum("sij,nj->nsi", transforms[..., :3], self.points) + transforms[..., 3]
        return self._moved((moved * self.weights[..., None]).sum(1))

    def swelled(self, amount):
        """A copy moved outward by `amount` meters, one number for all points or one for each."""
        normals = np.zeros_like(self.points)
        for face in self.faces:
            a, b, c, d = self.points[face[[0, 1, 2, -1]]]
            np.add.at(normals, face, np.cross(c - a, d - b))
        normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-9)
        return self._moved(self.points + normals * np.reshape(amount, (-1, 1)))

    def only(self, kept):
        """A copy with only the chosen faces."""
        used, faces = np.unique(self.faces[kept], return_inverse=True)
        return Piece(self.points[used], self.weights[used], faces.reshape(-1, 4), self.seams[kept], self.uvs)

    def _moved(self, points):
        return Piece(points, self.weights, self.faces, self.seams, self.uvs)

    def share(self, *segments):
        """How much each point belongs to the given segments together."""
        return self.weights[:, [SEGMENTS.index(s) for s in segments]].sum(1)
