using System.Collections.Generic;
using GeometricFlight.Core;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GeometricFlight.Editor
{
    /// <summary>
    /// Lays the great stadium's blockout into the open Opening scene, once, from the arena room's Synthesis 6: a
    /// dodecagon on 30° lines (apothem 1152 m, centre z 7008), galleries at 20–96 m and 390–470 m, light lines along
    /// the wall's foot and the galleries' lips, a light band at 478 m, glass from 500 to 600 m, a roof rising to a 960 m
    /// crown with a 280 m window, the gate snout around the rail's last 120 m, and the officials' box above the Gate of
    /// Life in the north wall, with the floor lifts and the announcer. Everything it makes is plain boxes, a saved roof
    /// mesh and a lift prefab: after this runs, the stadium is ordinary scene objects to move and resize by hand. It refuses to run again while the stadium
    /// exists, so hand edits are never overwritten.
    /// </summary>
    public static class StadiumBlockout
    {
        private const string RootName = "24_Stadium";
        private const string RoofPath = "Assets/Art/Models/Stadium/StadiumRoof.asset";
        private const float Apothem = 1152f, CentreZ = 7008f, Thickness = 30f;
        private const float WallTop = 500f, GlassTop = 600f, Crown = 960f, CrownApothem = 140f, LightBand = 478f;
        private const float GalleryDepth = 40f;
        private static readonly Vector2 LowerGallery = new Vector2(20f, 96f), UpperGallery = new Vector2(390f, 470f);
        /// <summary>The rail passage's opening through the south wall (it is 74 m wide and 35 m tall), and the gate.</summary>
        private static readonly Vector2 PassageOpening = new Vector2(90f, 48f), GateOpening = new Vector2(160f, 100f);
        private const float SnoutLength = 120f;
        private const string LiftPath = "Assets/Prefabs/Arena/FloorLift.prefab";
        /// <summary>A lift's deck, metres square: room for a construct and the hatch to read from across the floor.</summary>
        private const float LiftSize = 24f;

        private static Material glass, lines, lamp, black;

        [MenuItem("Tools/Axiom/Build Stadium Blockout")]
        public static void Build()
        {
            if (GameObject.Find(RootName) != null)
            {
                EditorUtility.DisplayDialog("Stadium blockout", RootName + " is already in the scene. It's edited by hand "
                    + "now; delete it first to build a fresh one.", "OK");
                return;
            }
            var arena = Object.FindAnyObjectByType<ArenaBounds>(FindObjectsInactive.Include);
            var lessons = Object.FindAnyObjectByType<ArenaLessons>(FindObjectsInactive.Include);
            if (arena == null || lessons == null || !LoadMaterials())
            {
                Debug.LogError("Stadium blockout: open Opening.unity first (it needs the arena, its lessons and the materials).");
                return;
            }

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build stadium blockout");
            var walls = Child(root.transform, "Walls");
            walls.gameObject.AddComponent<LethalSurface>(); // every solid wall kills
            var above = Child(root.transform, "Above the flying space"); // glass, lights and roof, over the ceiling

            for (int k = 0; k < 12; k++) Face(k, walls, above);
            Snout(walls);
            GateOfLife gate = North(walls, above);
            Roof(above);

            Announcer(root.transform, lessons);
            Lifts(root.transform);

            var stadium = root.AddComponent<Stadium>();
            var serialized = new SerializedObject(stadium);
            serialized.FindProperty("arena").objectReferenceValue = arena;
            SetArray(serialized.FindProperty("replaces"), Replaced(arena));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var lessonsSerialized = new SerializedObject(lessons);
            lessonsSerialized.FindProperty("gate").objectReferenceValue = gate;
            lessonsSerialized.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("Stadium blockout built: " + root.transform.GetComponentsInChildren<Transform>().Length + " objects.");
        }

        /// <summary>Adds the floor lifts to a stadium built before they existed.</summary>
        [MenuItem("Tools/Axiom/Add Stadium Lifts")]
        public static void AddLifts()
        {
            GameObject root = GameObject.Find(RootName);
            if (root == null || root.transform.Find("Lifts") != null || !LoadMaterials())
            {
                Debug.LogError("Stadium lifts: open Opening.unity with " + RootName + " and no Lifts under it yet.");
                return;
            }
            Lifts(root.transform);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        private static bool LoadMaterials()
        {
            glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/GridGlass.mat");
            lines = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/LightLineCyan.mat");
            lamp = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/LightColumnWhite.mat");
            black = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Black.mat");
            return glass != null && lines != null && lamp != null && black != null;
        }

        /// <summary>The floor machinery: every lesson wave rises on lifts in place of its portals.</summary>
        private static void Lifts(Transform root)
        {
            var lifts = Child(root, "Lifts").gameObject;
            var serialized = new SerializedObject(lifts.AddComponent<StadiumLifts>());
            serialized.FindProperty("liftPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<FloorLift>(LiftPath) ?? LiftPrefab();
            var waves = Object.FindObjectsByType<ArenaEncounter>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            var portals = Object.FindObjectsByType<ArenaPortalDisplay>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            SetArray(serialized.FindProperty("waves"), waves);
            SetArray(serialized.FindProperty("replaces"), portals);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>One lift, saved as a prefab to edit: a dark opening framed in light, two leaves that slide apart, a
        /// deck that rises flush with the floor and a white work lamp at each corner. Nothing on it collides.</summary>
        private static FloorLift LiftPrefab()
        {
            float h = LiftSize / 2f, rim = 1f, out0 = h + 2f, out1 = h + 3.5f;
            var lift = new GameObject("FloorLift");
            var frame = Child(lift.transform, "Frame");
            Box(frame, "North", -h - rim, h + rim, 0f, 0.2f, h, h + rim, lines, false, edges: false);
            Box(frame, "South", -h - rim, h + rim, 0f, 0.2f, -h - rim, -h, lines, false, edges: false);
            Box(frame, "East", h, h + rim, 0f, 0.2f, -h, h, lines, false, edges: false);
            Box(frame, "West", -h - rim, -h, 0f, 0.2f, -h, h, lines, false, edges: false);
            Box(lift.transform, "Opening", -h, h, 0.02f, 0.06f, -h, h, black, false, edges: false);
            var left = Box(lift.transform, "Leaf left", -h, 0f, 0.08f, 0.4f, -h, h, glass, false);
            var right = Box(lift.transform, "Leaf right", 0f, h, 0.08f, 0.4f, -h, h, glass, false);
            var deck = Box(lift.transform, "Deck", -h + 0.5f, h - 0.5f, -0.9f, 0.1f, -h + 0.5f, h - 0.5f, glass, false);
            var lamps = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sz = (i & 2) == 0 ? -1f : 1f;
                lamps[i] = Box(lift.transform, "Lamp", Mathf.Min(sx * out0, sx * out1), Mathf.Max(sx * out0, sx * out1),
                    0f, 1.5f, Mathf.Min(sz * out0, sz * out1), Mathf.Max(sz * out0, sz * out1), lamp, false, edges: false)
                    .GetComponent<Renderer>();
            }
            var component = lift.AddComponent<FloorLift>();
            var serialized = new SerializedObject(component);
            serialized.FindProperty("leftLeaf").objectReferenceValue = left;
            serialized.FindProperty("rightLeaf").objectReferenceValue = right;
            serialized.FindProperty("deck").objectReferenceValue = deck;
            serialized.FindProperty("leafTravel").floatValue = h;
            SetArray(serialized.FindProperty("lamps"), lamps);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Arena")) AssetDatabase.CreateFolder("Assets/Prefabs", "Arena");
            var saved = PrefabUtility.SaveAsPrefabAsset(lift, LiftPath).GetComponent<FloorLift>();
            Object.DestroyImmediate(lift);
            return saved;
        }

        /// <summary>The 12 faces round the centre: face 0 looks north, face 6 south (the rail's side).</summary>
        private static void Face(int k, Transform walls, Transform above)
        {
            var face = Child(walls, "Face " + k);
            Place(face, k);
            float width = Width(Apothem + Thickness), gallery = Width(Apothem);
            bool south = k == 6, north = k == 0;
            if (!south && !north) Box(face, "Wall", -width / 2f, width / 2f, 0f, WallTop, 0f, Thickness, glass, true);
            else if (south) // an opening for the rail's passage
            {
                Box(face, "Wall left", -width / 2f, -PassageOpening.x / 2f, 0f, WallTop, 0f, Thickness, glass, true);
                Box(face, "Wall right", PassageOpening.x / 2f, width / 2f, 0f, WallTop, 0f, Thickness, glass, true);
                Box(face, "Wall over the passage", -PassageOpening.x / 2f, PassageOpening.x / 2f, PassageOpening.y, WallTop,
                    0f, Thickness, glass, true);
            }

            float gap = south ? 60f : north ? GateOpening.x / 2f + 20f : 0f; // the lower gallery parts round the gate and snout
            if (gap > 0f)
            {
                Box(face, "Lower gallery left", -gallery / 2f, -gap, LowerGallery.x, LowerGallery.y, -GalleryDepth, 0f, glass, true);
                Box(face, "Lower gallery right", gap, gallery / 2f, LowerGallery.x, LowerGallery.y, -GalleryDepth, 0f, glass, true);
            }
            else Box(face, "Lower gallery", -gallery / 2f, gallery / 2f, LowerGallery.x, LowerGallery.y, -GalleryDepth, 0f, glass, true);
            Box(face, "Upper gallery", -gallery / 2f, gallery / 2f, UpperGallery.x, UpperGallery.y, -GalleryDepth, 0f, glass, true);
            for (int s = -1; s <= 1; s++) // the lower gallery stands on visible supports
            {
                float x = s * gallery * 0.3f;
                if (Mathf.Abs(x) < gap + 10f) continue;
                Box(face, "Support", x - 5f, x + 5f, 0f, LowerGallery.x, -GalleryDepth * 0.6f, -GalleryDepth * 0.4f, glass, true,
                    edges: false);
            }

            // Level light lines that read across the floor: the wall's foot and each gallery's lip.
            Strip(face, "Foot light", gallery / 2f, gap, 0f, 6f, 0f);
            Strip(face, "Lower gallery light", gallery / 2f, gap, LowerGallery.y - 4f, LowerGallery.y, -GalleryDepth);
            Strip(face, "Upper gallery light", gallery / 2f, 0f, UpperGallery.y - 4f, UpperGallery.y, -GalleryDepth);

            var high = Child(above, "Face " + k + " above");
            Place(high, k);
            Box(high, "Light band", -width / 2f, width / 2f, LightBand - 4f, LightBand + 4f, -2f, 0f, lamp, false, edges: false);
            Box(high, "Glass band", -width / 2f, width / 2f, WallTop, GlassTop, Thickness * 0.4f, Thickness * 0.6f, glass, false);
            Box(high, "Glass band frame", -width / 2f, width / 2f, GlassTop, GlassTop + 6f, 0f, Thickness, glass, false);
        }

        /// <summary>The rail's last 120 m run inside the stadium, housed in a snout; the passage's own walls are lethal.</summary>
        private static void Snout(Transform walls)
        {
            var snout = Child(walls, "Gate snout");
            Place(snout, 6);
            Box(snout, "Snout left", -55f, -40f, 0f, 38f, -SnoutLength, 0f, glass, true);
            Box(snout, "Snout right", 40f, 55f, 0f, 38f, -SnoutLength, 0f, glass, true);
            Box(snout, "Snout roof", -55f, 55f, 38f, 60f, -SnoutLength, 0f, glass, true);
        }

        /// <summary>The north face: the Gate of Life at the floor, the officials' box above it and a tall window behind
        /// the box framing the beam.</summary>
        private static GateOfLife North(Transform walls, Transform above)
        {
            var face = walls.Find("Face 0");
            float width = Width(Apothem + Thickness);
            float halfGate = GateOpening.x / 2f, halfWindow = 60f, windowFoot = 200f;
            Box(face, "Wall left", -width / 2f, -halfGate, 0f, WallTop, 0f, Thickness, glass, true);
            Box(face, "Wall right", halfGate, width / 2f, 0f, WallTop, 0f, Thickness, glass, true);
            Box(face, "Wall over the gate", -halfGate, halfGate, GateOpening.y, windowFoot, 0f, Thickness, glass, true);
            Box(face, "Window frame left", -halfGate, -halfWindow, windowFoot, WallTop, 0f, Thickness, glass, true);
            Box(face, "Window frame right", halfWindow, halfGate, windowFoot, WallTop, 0f, Thickness, glass, true);
            Box(face, "Window", -halfWindow, halfWindow, windowFoot, WallTop, Thickness * 0.4f, Thickness * 0.6f, glass, true);
            Box(face, "Officials' box", -150f, 150f, 120f, 180f, -50f, 0f, glass, true);

            var gateObject = Child(face, "Gate of Life");
            gateObject.localPosition = new Vector3(0f, GateOpening.y / 2f, 0f);
            var door = Box(gateObject, "Door", -halfGate, halfGate, -GateOpening.y / 2f, GateOpening.y / 2f,
                Thickness * 0.5f - 3f, Thickness * 0.5f + 3f, glass, true);
            var gate = gateObject.gameObject.AddComponent<GateOfLife>();
            var serialized = new SerializedObject(gate);
            serialized.FindProperty("door").objectReferenceValue = door;
            serialized.FindProperty("opening").vector2Value = GateOpening;
            serialized.FindProperty("clearance").floatValue = Thickness + 10f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return gate;
        }

        /// <summary>The public address: the stadium's own voice, with its calls from Assets/Audio/Stadium.</summary>
        private static void Announcer(Transform root, ArenaLessons lessons)
        {
            var announcer = Child(root, "Announcer").gameObject;
            var source = announcer.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // it fills the stadium; the hall is in the clips
            source.volume = 0.5f;
            var serialized = new SerializedObject(announcer.AddComponent<StadiumAnnouncer>());
            serialized.FindProperty("lessons").objectReferenceValue = lessons;
            serialized.FindProperty("flow").objectReferenceValue =
                Object.FindAnyObjectByType<LevelFlow>(FindObjectsInactive.Include);
            foreach (var (field, clip) in new[] { ("arrival", "arrival"), ("clear", "clear"), ("finalRound", "final"),
                         ("complete", "complete"), ("down", "down") })
                serialized.FindProperty(field).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Stadium/announcer_" + clip + ".wav");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Twelve panels from the glass band's top up to the crown window, and a rib up each joint.</summary>
        private static void Roof(Transform above)
        {
            var roof = Child(above, "Roof");
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 centre = new Vector3(0f, 0f, CentreZ);
            for (int k = 0; k < 12; k++)
            {
                Vector3 b0 = Corner(k, -1, Apothem + Thickness, GlassTop), b1 = Corner(k, 1, Apothem + Thickness, GlassTop);
                Vector3 t0 = Corner(k, -1, CrownApothem, Crown), t1 = Corner(k, 1, CrownApothem, Crown);
                // Seen from below and from above: each side has its own vertices, so its normals stay its own.
                int i = vertices.Count;
                vertices.AddRange(new[] { b0 - centre, b1 - centre, t1 - centre, t0 - centre });
                vertices.AddRange(new[] { b0 - centre, b1 - centre, t1 - centre, t0 - centre });
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i + 4, i + 6, i + 5, i + 4, i + 7, i + 6 });

                Vector3 foot = Corner(k, 1, Apothem + Thickness, GlassTop), top = Corner(k, 1, CrownApothem, Crown);
                var rib = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rib.name = "Rib " + k;
                Object.DestroyImmediate(rib.GetComponent<Collider>());
                rib.transform.SetParent(roof, false);
                rib.transform.SetPositionAndRotation((foot + top) / 2f, Quaternion.LookRotation(top - foot));
                rib.transform.localScale = new Vector3(10f, 10f, Vector3.Distance(foot, top));
                Dress(rib, glass, true);
            }
            var mesh = new Mesh { name = "StadiumRoof" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(RoofPath));
            AssetDatabase.CreateAsset(mesh, RoofPath);
            var panels = new GameObject("Roof panels", typeof(MeshFilter), typeof(MeshRenderer));
            panels.transform.SetParent(roof, false);
            panels.transform.position = centre;
            panels.GetComponent<MeshFilter>().sharedMesh = mesh;
            panels.GetComponent<MeshRenderer>().sharedMaterial = glass;
        }

        /// <summary>The skyline buildings standing where the stadium now is, and the old arena's edge columns.</summary>
        private static GameObject[] Replaced(ArenaBounds arena)
        {
            var replaced = new List<GameObject>();
            Transform columns = arena.transform.Find("EdgeColumns");
            if (columns != null) replaced.Add(columns.gameObject);
            Transform skyline = arena.transform.Find("Skyline");
            if (skyline == null) return replaced.ToArray();
            foreach (Transform building in skyline)
            {
                Vector3 p = building.position - new Vector3(0f, 0f, CentreZ), h = building.lossyScale / 2f;
                bool inside = true;
                for (int k = 0; k < 12 && inside; k++)
                {
                    Vector3 n = Outward(k);
                    float reach = Mathf.Abs(h.x * n.x) + Mathf.Abs(h.z * n.z);
                    inside = Vector3.Dot(p, n) - reach < Apothem + Thickness;
                }
                if (inside) replaced.Add(building.gameObject);
            }
            return replaced.ToArray();
        }

        private static Vector3 Outward(int k)
        {
            float a = k * 30f * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>A face's corner: <paramref name="side"/> -1 is its left end, +1 its right, looking out.</summary>
        private static Vector3 Corner(int k, int side, float apothem, float height)
        {
            float a = (k * 30f + side * 15f) * Mathf.Deg2Rad, r = apothem / Mathf.Cos(15f * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(a) * r, height, CentreZ + Mathf.Cos(a) * r);
        }

        /// <summary>A face's width at <paramref name="apothem"/> from the centre.</summary>
        private static float Width(float apothem) => 2f * apothem * Mathf.Tan(15f * Mathf.Deg2Rad);

        /// <summary>A face's frame: the origin on the inner wall plane at the floor, x along the face, z outward.</summary>
        private static void Place(Transform t, int k)
        {
            Vector3 n = Outward(k);
            t.SetPositionAndRotation(new Vector3(0f, 0f, CentreZ) + n * Apothem, Quaternion.LookRotation(n, Vector3.up));
        }

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            if (parent != null) t.SetParent(parent, false);
            return t;
        }

        private static Transform Child(GameObject parent, string name) => Child(parent.transform, name);

        /// <summary>A box spanning x0..x1, y0..y1, z0..z1 in its parent's frame.</summary>
        private static Transform Box(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1,
            Material material, bool solid, bool edges = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            if (!solid) Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localPosition = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            box.transform.localRotation = Quaternion.identity;
            box.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            Dress(box, material, edges);
            return box.transform;
        }

        /// <summary>A cyan light strip across a face, a metre deep in front of z, parted round a centred gap.</summary>
        private static void Strip(Transform face, string name, float halfWidth, float gap, float y0, float y1, float z)
        {
            if (gap <= 0f)
            {
                Box(face, name, -halfWidth, halfWidth, y0, y1, z - 1f, z, lines, false, edges: false);
                return;
            }
            Box(face, name + " left", -halfWidth, -gap, y0, y1, z - 1f, z, lines, false, edges: false);
            Box(face, name + " right", gap, halfWidth, y0, y1, z - 1f, z, lines, false, edges: false);
        }

        private static void Dress(GameObject box, Material material, bool edges)
        {
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!edges) return;
            var lightEdges = box.AddComponent<LightEdges>();
            var serialized = new SerializedObject(lightEdges);
            serialized.FindProperty("material").objectReferenceValue = lines;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedProperty property, Object[] items)
        {
            property.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
