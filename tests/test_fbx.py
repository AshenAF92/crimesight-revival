"""The .fbx to .glb conversion: the materials keep their names (the plugin finds a model's eyes by them)."""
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


class MaterialNames(unittest.TestCase):
    def test_kept_and_not_merged(self):
        """Two materials that only differ in their name stay apart, each with its own part of the mesh."""
        with tempfile.TemporaryDirectory() as d:
            path = os.path.join(d, "face.fbx")
            with open(path, "w", encoding="utf-8") as f:
                f.write(FBX)
            data = fbx2glb.convert(path, [])
        doc = json.loads(data[20:20 + struct.unpack_from("<I", data, 12)[0]])
        used = [doc["materials"][p["material"]]["name"] for m in doc["meshes"] for p in m["primitives"]]
        self.assertEqual(used, ["EyeWhite", "EyeIris"])


if __name__ == "__main__":
    unittest.main()
