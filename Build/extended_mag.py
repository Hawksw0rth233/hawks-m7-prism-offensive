"""Build the 45-round SpearXL magazine. Arguments: base mod folder, output folder, source asset folder."""

import json, uuid, sys
from pathlib import Path
from copy import copy
import UnityPy
import numpy as np

base, dest, SRC = map(Path, sys.argv[1:])
out = dest / "bundles"
out.mkdir(parents=True, exist_ok=True)
old, new = "hawks_prism_longmag", "hawks_prism_extendedmag"


env = UnityPy.load((base / "bundles" / f"{old}.bundle").read_bytes())
bun = next(iter(env.files.values()))
cab = next(iter(bun.files))
newcab = "CAB-" + uuid.uuid5(uuid.NAMESPACE_URL, new).hex
sf = bun.files[cab]
objects = sf.objects
art = UnityPy.load((base / "bundles/hawks_prism_art.bundle").read_bytes())

from PIL import Image
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import struct
from scipy.spatial.transform import Rotation


class Glb:
    def __init__(self, pattern):
        (self.file,) = SRC.glob(pattern + "_1P.glb")
        with self.file.open("rb") as stream:
            size = struct.unpack("<5I", stream.read(20))[3]
            self.doc = json.loads(stream.read(size))
            stream.read(8)
            self.buffer = stream.read()
        self.world = {}

        def visit(i, parent):
            node = self.doc["nodes"][i]
            tr = np.eye(4)
            tr[:3, :3] = Rotation.from_quat(
                node.get("rotation", [0, 0, 0, 1])
            ).as_matrix() @ np.diag(node.get("scale", [1, 1, 1]))
            tr[:3, 3] = node.get("translation", [0, 0, 0])
            world = parent @ tr
            self.world[node.get("name", "")] = world
            for child in node.get("children", []):
                visit(child, world)

        for i in self.doc["scenes"][0]["nodes"]:
            visit(i, np.eye(4))

    def array(self, i):
        a = self.doc["accessors"][i]
        v = self.doc["bufferViews"][a["bufferView"]]
        n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}[a["type"]]
        dt = np.dtype(
            {
                5126: "<f4",
                5121: "u1",
                5120: "i1",
                5122: "<i2",
                5123: "<u2",
                5125: "<u4",
            }[a["componentType"]]
        )
        return np.ndarray(
            (a["count"], n),
            dt,
            self.buffer,
            a.get("byteOffset", 0) + v.get("byteOffset", 0),
            (v.get("byteStride", dt.itemsize * n), dt.itemsize),
        ).copy()

    def primitives(self):
        joints = [self.doc["nodes"][i]["name"] for i in self.doc["skins"][0]["joints"]]
        for prim in self.doc["meshes"][0]["primitives"]:
            a = {k: self.array(i) for k, i in prim["attributes"].items()}
            ji = a["JOINTS_0"][np.arange(len(a["POSITION"])), a["WEIGHTS_0"].argmax(1)]
            yield self.doc["materials"][prim["material"]]["name"], a, self.array(
                prim["indices"]
            ).reshape(-1, 3), np.array(joints)[ji]


g = Glb("Mag*109*")
# Translation from the source magazine mesh to the Prism magazine pivot, in metres.
off = np.array([-2.3061255443000057e-06, -0.014536811071486855, 0.02439288228063967])
axis = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]])
groups = {}
for mat, a, t, j in g.primitives():
    if mat.startswith("Bullets"):
        u, ix = np.unique(a["POSITION"].round(6), axis=0, return_inverse=True)
        edges = ix.ravel()[t[:, [0, 1, 1, 2]]].reshape(-1, 2)
        _, labels = connected_components(
            coo_matrix((np.ones(len(edges)), edges.T), shape=(len(u),) * 2),
            directed=False,
        )
        cases = sorted(
            [u[labels == k] for k in np.unique(labels) if (labels == k).sum() > 100],
            key=lambda r: -r[:, 1].mean(),
        )
        assert len(cases) == 45
        centers = np.array([(r.min(0) + r.max(0)) / 2 for r in cases])
        anchors = np.column_stack(
            (
                -centers[:, 0] + off[0],
                centers[:, 1] + off[2],
                np.array([r[:, 2].min() for r in cases]) - off[1],
            )
        )
        radius = (cases[0][:, 0].max() - cases[0][:, 0].min()) / 2
        continue
    kinds = np.where(
        j == "Bone01",
        "longMag",
        np.where(j == "mag_follower_point", "longFollower", "longSpring"),
    )
    for kind in np.unique(kinds):
        fs = t[kinds[t[:, 0]] == kind]
        ids, ix = np.unique(fs, return_inverse=True)
        pos = a["POSITION"][ids] @ axis.T + off
        if kind == "longSpring":
            bottom = pos[:, 2].min()
            height = np.ptp(pos[:, 2])
            pos[:, 2] -= bottom
        if kind == "longFollower":
            top = pos[:, 2].max()
        uv = a["TEXCOORD_0"][ids].copy()
        uv[:, 1] = 1 - uv[:, 1]
        norm = a["NORMAL"][ids] @ axis.T
        tang = a["TANGENT"][ids]
        tri = ix.reshape(-1, 3)
        x, y, z = pos[tri].transpose(1, 0, 2)
        if (np.cross(y - x, z - x) * norm[tri[:, 0]]).sum() < 0:
            tri = tri[:, [0, 2, 1]]
        groups.setdefault(kind, []).append(
            (
                np.c_[
                    pos,
                    norm,
                    tang[:, :3] @ axis.T,
                    tang[:, 3],
                    uv,
                    0.605 - pos[:, 1],
                    np.zeros(len(ids)),
                ],
                tri,
            )
        )
# The wider body transitions from two columns to four. Use the deepest loaded row.
lift = (
    np.r_[anchors[0, 1] + radius, np.minimum.accumulate(anchors[:, 1] - radius)]
    - top
    - 0.00025
)
lift -= lift[-1]
assert np.all(np.diff(lift) <= 0)
scale = 1 + lift / height
assert abs(scale[-1] - 1) < 1e-6
(dest / "feed.json").write_text(json.dumps([lift.tolist(), scale.tolist()]))


def vec(x):
    return dict(zip("xyz", map(float, x)))


def bounds(pts):
    lo, hi = pts.min(0), pts.max(0)
    return dict(m_Center=vec((lo + hi) / 2), m_Extent=vec((hi - lo) / 2))


mid = 7600000


def ptr(i):
    return dict(m_FileID=0, m_PathID=i)


extra = []


def clone(obj, pid, t):
    assert pid not in objects
    fresh = copy(obj)
    fresh.path_id = pid
    objects[pid] = fresh
    fresh.save_typetree(t)
    extra.append(ptr(pid))
    return fresh


def donor(kind):
    return next(o for o in objects.values() if o.type.name == kind)


mapping = {}
check = {}
for i, kind in enumerate(["longMag", "longFollower", "longSpring"]):
    src = next(
        o for o in art.objects if o.type.name == "Mesh" and o.peek_name() == kind
    )
    m = src.read_typetree()
    assert len(m["m_SubMeshes"]) == len(groups[kind])
    vv = []
    ii = []
    for sm, (verts, tris) in zip(m["m_SubMeshes"], groups[kind]):
        first = sum(map(len, vv))
        sm.update(
            firstVertex=first,
            vertexCount=len(verts),
            firstByte=sum(x.size for x in ii) * 4,
            indexCount=tris.size,
            baseVertex=0,
            localAABB=bounds(verts[:, :3]),
        )
        vv.append(verts)
        ii.append(tris + first)
    v = np.vstack(vv).astype("<f4")
    m["m_VertexData"].update(m_DataSize=v.tobytes(), m_VertexCount=len(v))
    m["m_IndexFormat"] = 1
    m["m_IndexBuffer"] = np.vstack(ii).astype("<u4").tobytes()
    m["m_LocalAABB"] = bounds(v[:, :3])
    m["m_StreamData"].update(path="", offset=0, size=0)
    clone(donor("Mesh"), mid + i, m)
    mapping[src.path_id] = mid + i
    check[mid + i] = v.tobytes()
    if i == 0:
        size = np.ptp(v[:, :3], axis=0)
        center = (v[:, :3].max(0) + v[:, :3].min(0)) / 2
        pivot = vec([center[0], center[2], -center[1]])
    print(kind, len(v), np.vstack(ii).shape, size)
# Keep Prism shaders and their shared reflection data, use the actual 109 texture set.
stem = g.file.stem.removesuffix("_1P")
assets = {o.path_id: o for o in art.objects}
for i, tail in enumerate(["", "_Glass"]):
    src = next(
        o
        for o in art.objects
        if o.type.name == "Material"
        and o.peek_name() == "Mag_68-51-25R_MCX_057_TranAttack_ni" + tail
    )
    mat = src.read_typetree()
    mat["m_Name"] = stem + tail
    mat["m_Shader"]["m_FileID"] = 4
    for idx, (key, value) in enumerate(mat["m_SavedProperties"]["m_TexEnvs"]):
        ref = value["m_Texture"]
        if not ref["m_PathID"]:
            continue
        ref["m_FileID"] = 4
        tag = {
            "_MainTex": "C",
            "_Packed": "MRA",
            "_Zones": "Mask",
            "_NCE": "NCE",
            "_DiamondNCE": "NCE",
            "_Glow": "Emissive",
        }.get(key)
        if not tag:
            continue
        file = next(SRC.rglob(stem + tail + "_" + tag + ".png"), None)
        if not file:
            ref.update(ptr(0))
            continue
        source = assets[ref["m_PathID"]]
        tx = source.read()
        tx.m_Name = file.stem
        tx.set_image(
            Image.open(file).convert("RGBA"),
            target_format=tx.m_TextureFormat,
            mipmap_count=tx.m_MipCount,
        )
        tx.save()
        pid = 7700000 + i * 100 + idx
        obj = copy(donor("Texture2D"))
        obj.path_id = pid
        objects[pid] = obj
        obj.set_raw_data(source.data)
        extra.append(ptr(pid))
        ref.update(ptr(pid))
    clone(donor("Material"), 7800000 + i, mat)
    mapping[src.path_id] = 7800000 + i

names = {
    o.path_id: o.peek_name() for o in objects.values() if o.type.name == "GameObject"
}
parent = objects[objects[7500121].read_typetree()["m_Father"]["m_PathID"]]
pt = parent.read_typetree()
for i in range(31, 46):
    src = 29 if i % 2 else 30
    for prefix, offset, stride in [
        ("patron", 7400000, 2),
        ("PrismCartridge", 7500000, 4),
    ]:
        start = offset + src * stride
        pid = offset + i * stride
        assert names[start] == f"{prefix}_{src:03}"
        for j in range(stride):
            donor = objects[start + j]
            t = donor.read_typetree()
            if j == 0:
                t["m_Name"] = f"{prefix}_{i:03}"
                for n, c in enumerate(t["m_Component"], 1):
                    c["component"] = ptr(pid + n)
            else:
                t["m_GameObject"] = ptr(pid)
            if j == 1:
                assert t["m_Father"] == ptr(parent.path_id) and not t["m_Children"]
                t["m_LocalPosition"] = vec(anchors[i - 1])
                t["m_LocalRotation"] = dict(x=-0.70710678, y=0.0, z=0.0, w=0.70710678)
                pt["m_Children"].append(ptr(pid + 1))
            clone(donor, pid + j, t)
parent.save_typetree(pt)

cloned = {x["m_PathID"] for x in extra}
for o in list(objects.values()):
    if o.path_id in cloned:
        continue
    kind = o.type.name
    if kind not in (
        "MeshFilter",
        "MeshRenderer",
        "Transform",
        "BoxCollider",
        "LODGroup",
        "MonoBehaviour",
        "AssetBundle",
        "Mesh",
        "Texture2D",
        "GameObject",
    ):
        continue
    t = o.read_typetree()
    if kind in ("MeshFilter", "MeshRenderer"):
        refs = [t["m_Mesh"]] if kind == "MeshFilter" else t["m_Materials"]
        for ref in refs:
            if ref["m_FileID"] == 4 and ref["m_PathID"] in mapping:
                ref.update(ptr(mapping[ref["m_PathID"]]))
    elif kind == "Transform":
        n = names.get(t["m_GameObject"]["m_PathID"], "")
        if n.startswith("prism_longSpring"):
            t["m_LocalPosition"] = vec([0, 0, bottom])
            t["m_LocalScale"] = vec([1, 1, 1])
        elif n.startswith("prism_longFollower"):
            t["m_LocalPosition"] = vec([0, 0, 0])
        elif n.startswith(("patron_", "PrismCartridge_")):
            t["m_LocalPosition"] = vec(anchors[int(n[-3:]) - 1])
            t["m_LocalRotation"] = dict(x=-0.70710678, y=0.0, z=0.0, w=0.70710678)
        else:
            continue
    elif kind == "BoxCollider":
        t["m_Size"] = vec(size)
        t["m_Center"] = vec(center)
    elif kind == "LODGroup":
        t["m_Size"] = float(size.max())
        t["m_LocalReferencePoint"] = pivot
    elif kind == "MonoBehaviour":
        t["pivotPosition"] = pivot

    elif kind == "GameObject" and t["m_Name"] == old:
        t["m_Name"] = new
    elif kind == "AssetBundle":
        t["m_Name"] = t["m_AssetBundleName"] = new + ".bundle"
        addr, rec = t["m_Container"][0]
        assert rec["preloadIndex"] + rec["preloadSize"] == len(t["m_PreloadTable"])
        t["m_PreloadTable"] += extra
        rec["preloadSize"] += len(extra)
        t["m_Container"] = [(addr.replace(old, new), rec)]
    elif kind in ("Mesh", "Texture2D") and t.get("m_StreamData", {}).get("path"):
        stream = t["m_StreamData"]
        stream["path"] = stream["path"].replace(cab, newcab)
    else:
        continue
    o.save_typetree(t)
bun.files = {k.replace(cab, newcab): v for k, v in bun.files.items()}
target = out / (new + ".bundle")
target.write_bytes(bun.save(packer="lz4"))
verify = UnityPy.load(target.read_bytes())
assert any(addr.endswith("/" + new + ".prefab") for addr in verify.container)
nodes = {
    o.peek_name(): o.read().m_Component[0].component.read()
    for o in verify.objects
    if o.type.name == "GameObject"
}
for i in range(1, 46):
    seat = nodes[f"patron_{i:03}"]
    visual = nodes[f"PrismCartridge_{i:03}"]
    assert seat.m_LocalPosition == visual.m_LocalPosition
    assert seat.m_LocalScale.x == 0 and visual.m_LocalScale.x == 1
    assert (
        visual.m_Father.read().m_Children.count(
            visual.m_GameObject.read().m_Component[0].component
        )
        == 1
    )
assert (
    sum(
        o.type.name == "MeshFilter" and o.read().m_Mesh.path_id == mid
        for o in verify.objects
    )
    == 2
)
manifest = json.loads((base / "bundles.json").read_text(encoding="utf-8-sig"))
rows = manifest["manifest"]
rows[:] = [r for r in rows if r["key"] != target.name]
rows.append(dict(next(r for r in rows if r["key"] == old + ".bundle"), key=target.name))
(dest / "bundles.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")

for o in verify.objects:
    if o.path_id in check:
        assert o.read_typetree()["m_VertexData"]["m_DataSize"] == check[o.path_id]
    if 7700000 <= o.path_id < 7800000:
        assert o.read().image.width > 0
for i, a in enumerate(anchors, 1):
    tr = nodes[f"PrismCartridge_{i:03}"].m_LocalPosition
    assert np.allclose([tr.x, tr.y, tr.z], a), (i, tr, a)
print(
    "Verified 45 paired anchors, 46 feed states, all three source meshes and local maps"
)
