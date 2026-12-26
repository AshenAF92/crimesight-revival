"""The .fbx to .glb conversion: the materials keep their names (the plugin finds a model's eyes by them) and
the face shapes come along."""
import json
import os
import struct
import tempfile
import unittest

import _paths  # noqa: F401
import fbx2glb

FBX = """; FBX 7.4.0 project file
FBXHeaderExtension:  {
	FBXVersion: 7400
}
Objects:  {
	Geometry: 1, "Geometry::face", "Mesh" {
		Vertices: *12 {
			a: 0,0,0,1,0,0,1,1,0,0,1,0
		}
		PolygonVertexIndex: *6 {
			a: 0,1,-3,0,2,-4
		}
		LayerElementMaterial: 0 {
			MappingInformationType: "ByPolygon"
			ReferenceInformationType: "IndexToDirect"
			Materials: *2 {
				a: 0,1
			}
		}
	}
	Model: 2, "Model::face", "Mesh" {
	}
	Material: 3, "Material::EyeWhite", "" {
	}
	Material: 4, "Material::EyeIris", "" {
	}
}
Connections:  {
	C: "OO",2,0
	C: "OO",1,2
	C: "OO",3,2
	C: "OO",4,2
}
"""

SHAPE = FBX.replace("""	Model: 2,""", """	Geometry: 5, "Geometry::Blink", "Shape" {
		Indexes: *2 {
			a: 1,2
		}
		Vertices: *6 {
			a: 0,0,0,0,-100,0
		}
	}
	Deformer: 6, "Deformer::", "BlendShape" {
	}
	Deformer: 7, "SubDeformer::Blink", "BlendShapeChannel" {
	}
	Model: 2,""").replace("""	C: "OO",3,2
""", """	C: "OO",3,2
	C: "OO",5,7
	C: "OO",7,6
	C: "OO",6,1
""")


def convert(text):
    with tempfile.TemporaryDirectory() as d:
        path = os.path.join(d, "face.fbx")
        with open(path, "w", encoding="utf-8") as f:
            f.write(text)
        return fbx2glb.convert(path, [])


def document(data):
    size = struct.unpack_from("<I", data, 12)[0]
    return json.loads(data[20:20 + size]), data[20 + size + 8:]


class MaterialNames(unittest.TestCase):
    def test_kept_and_not_merged(self):
        """Two materials that only differ in their name stay apart, each with its own part of the mesh."""
        doc, _ = document(convert(FBX))
        used = [doc["materials"][p["material"]]["name"] for m in doc["meshes"] for p in m["primitives"]]
        self.assertEqual(used, ["EyeWhite", "EyeIris"])


class FaceShapes(unittest.TestCase):
    def test_come_along(self):
        """Each part of the mesh gets the shape, by its name, with only the vertices that move."""
        doc, data = document(convert(SHAPE))
        mesh = doc["meshes"][0]
        self.assertEqual(mesh["extras"]["targetNames"], ["Blink"])
        for prim in mesh["primitives"]:
            acc = doc["accessors"][prim["targets"][0]["POSITION"]]
            place = doc["accessors"][prim["attributes"]["POSITION"]]
            self.assertEqual((acc["count"], acc["sparse"]["count"]), (place["count"], 1))
            view = lambda part: doc["bufferViews"][acc["sparse"][part]["bufferView"]]["byteOffset"]
            v = struct.unpack_from("<I", data, view("indices"))[0]
            at = struct.unpack_from("<3f", data, doc["bufferViews"][place["bufferView"]]["byteOffset"] + v * 12)
            move = struct.unpack_from("<3f", data, view("values"))
            # the point (1, 1) goes down a hundred units: a metre, or whatever the file's units say, as the points do
            self.assertAlmostEqual(move[1], -100 * at[1], 5)
            self.assertAlmostEqual(move[0], 0, 5)

    def test_accepted_in_a_room(self):
        """The room's check of a model takes them."""
        import modelpack
        try:
            modelpack.check_glb(convert(SHAPE), "model")
        except modelpack.ModelError as e:
            self.assertIn("skeleton", str(e))                 # this one has no bones: the shapes were fine

    def test_none(self):
        doc, _ = document(convert(FBX))
        self.assertNotIn("extras", doc["meshes"][0])
        self.assertTrue(all("targets" not in p for p in doc["meshes"][0]["primitives"]))


if __name__ == "__main__":
    unittest.main()
