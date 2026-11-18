using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NagaTempleTheme
{
    const string ScenePath = "Assets/Temple/Scenes/SacredJungleShivaTemple.unity";
    const string AssetDirectory = "Assets/Temple/NagaTheme/";

    sealed class MeshData
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<int> triangles = new List<int>();

        public void Tube(IReadOnlyList<Vector3> path, float radius, int sides)
        {
            int start = vertices.Count;
            Vector3 previousTangent = Vector3.zero;
            Vector3 previousAcross = Vector3.zero;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 across = i == 0
                    ? Vector3.ProjectOnPlane(Vector3.right, tangent).normalized
                    : Vector3.ProjectOnPlane(Quaternion.FromToRotation(previousTangent, tangent) * previousAcross, tangent).normalized;
                if (across.sqrMagnitude < .001f) across = Vector3.ProjectOnPlane(Vector3.forward, tangent).normalized;
                Vector3 normal = Vector3.Cross(tangent, across).normalized;
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / sides;
                    vertices.Add(path[i] + radius * (across * Mathf.Cos(angle) + normal * Mathf.Sin(angle)));
                }
                previousTangent = tangent;
                previousAcross = across;
            }

            for (int i = 0; i < path.Count - 1; i++)
            for (int side = 0; side < sides; side++)
            {
                int a = start + i * sides + side;
                int b = start + i * sides + (side + 1) % sides;
                int c = a + sides;
                int d = b + sides;
                triangles.AddRange(new[] { a, b, c, b, d, c });
            }
        }

        public void TaperedTube(IReadOnlyList<Vector3> path, float startRadius, float endRadius, int sides)
        {
            int start = vertices.Count;
            Vector3 previousTangent = Vector3.zero;
            Vector3 previousAcross = Vector3.zero;
            for (int i = 0; i < path.Count; i++)
            {
                float t = i / (float)(path.Count - 1);
                float radius = Mathf.Lerp(startRadius, endRadius, Mathf.SmoothStep(0f, 1f, t));
                Vector3 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 across = i == 0
                    ? Vector3.ProjectOnPlane(Vector3.right, tangent).normalized
                    : Vector3.ProjectOnPlane(Quaternion.FromToRotation(previousTangent, tangent) * previousAcross, tangent).normalized;
                if (across.sqrMagnitude < .001f) across = Vector3.ProjectOnPlane(Vector3.forward, tangent).normalized;
                Vector3 normal = Vector3.Cross(tangent, across).normalized;
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / sides;
                    vertices.Add(path[i] + radius * (across * Mathf.Cos(angle) + normal * Mathf.Sin(angle)));
                }
                previousTangent = tangent;
                previousAcross = across;
            }

            for (int i = 0; i < path.Count - 1; i++)
            for (int side = 0; side < sides; side++)
            {
                int a = start + i * sides + side;
                int b = start + i * sides + (side + 1) % sides;
                int c = a + sides;
                int d = b + sides;
                triangles.AddRange(new[] { a, b, c, b, d, c });
            }
        }

        public void Ellipsoid(Vector3 center, Vector3 radii, int rings = 8, int sides = 12)
        {
            int start = vertices.Count;
            for (int ring = 0; ring <= rings; ring++)
            {
                float latitude = Mathf.PI * ring / rings;
                for (int side = 0; side <= sides; side++)
                {
                    float longitude = Mathf.PI * 2f * side / sides;
                    vertices.Add(center + new Vector3(
                        radii.x * Mathf.Sin(latitude) * Mathf.Cos(longitude),
                        radii.y * Mathf.Cos(latitude),
                        radii.z * Mathf.Sin(latitude) * Mathf.Sin(longitude)));
                }
            }

            for (int ring = 0; ring < rings; ring++)
            for (int side = 0; side < sides; side++)
            {
                int a = start + ring * (sides + 1) + side;
                int b = a + sides + 1;
                triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
            }
        }

        public void CobraHood(Vector3 center, float facingSide, float halfWidth, float bottom, float top, float ridgeRadius)
        {
            const int rows = 16;
            const int columns = 18;
            int start = vertices.Count;
            for (int row = 0; row <= rows; row++)
            {
                float v = row / (float)rows;
                float width = Mathf.Lerp(.42f, halfWidth, Mathf.SmoothStep(0f, 1f, Mathf.Sin(v * Mathf.PI * .86f)));
                float y = Mathf.Lerp(bottom, top, v);
                for (int column = 0; column <= columns; column++)
                {
                    float u = column / (float)columns * 2f - 1f;
                    float bulge = Mathf.Sin(v * Mathf.PI) * (.32f + .10f * Mathf.Abs(u));
                    vertices.Add(center + new Vector3(facingSide * u * width, y, -bulge));
                }
            }

            int stride = columns + 1;
            int frontStart = triangles.Count;
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                int a = start + row * stride + column;
                int b = a + stride;
                triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
            int end = triangles.Count;
            int backStart = vertices.Count;
            for (int i = start; i < backStart; i++) vertices.Add(vertices[i]);
            for (int i = frontStart; i < end; i += 3)
                triangles.AddRange(new[] { backStart + triangles[i + 2] - start,
                    backStart + triangles[i + 1] - start, backStart + triangles[i] - start });

            var leftEdge = new List<Vector3>();
            var rightEdge = new List<Vector3>();
            for (int row = 0; row <= rows; row++)
            {
                leftEdge.Add(vertices[start + row * stride]);
                rightEdge.Add(vertices[start + row * stride + columns]);
            }
            Tube(leftEdge, ridgeRadius, 10);
            Tube(rightEdge, ridgeRadius, 10);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    [MenuItem("Temple/Naga Theme/Apply temple-wide carvings")]
    public static void Apply()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the temple scene in Edit mode first.");
        if (GameObject.Find("NAGA TEMPLE • coiled pillars and cobra guardians"))
            throw new InvalidOperationException("The naga temple carvings are already installed.");

        var temple = GameObject.Find("NEW SACRED JUNGLE TEMPLE • 440m architecture");
        if (!temple) throw new InvalidOperationException("The original temple root was not found.");
        AssetDatabase.CreateFolder("Assets/Temple", "NagaTheme");

        var oldStone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/WeatheredStone/04 Neutral grey masonry.mat");
        var darkStone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/WeatheredStone/08 Deep charcoal stone recess.mat");
        var bronze = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/TreasureHunt/Ancient treasure bronze.mat");
        if (!oldStone || !darkStone || !bronze) throw new InvalidOperationException("A temple stone or bronze material is missing.");

        var bodyData = new MeshData();
        var headData = new MeshData();
        var accentData = new MeshData();
        var all = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
            .Where(t => t.gameObject.activeInHierarchy).ToArray();
        var columns = all.Where(t => t.name == "Ancient ring-carved granite pillar" || t.name == "Ring-carved granite column").ToArray();
        var pilasters = all.Where(t => t.name == "Carved tower pilaster" || t.name == "Tower moulded stone pilaster").ToArray();
        if (columns.Length < 200 || pilasters.Length < 150)
            throw new InvalidOperationException($"Expected the temple columns and tiered tower details. Found {columns.Length} columns and {pilasters.Length} pilasters.");

        foreach (var column in columns)
        {
            var renderer = column.GetComponent<Renderer>();
            if (!renderer) continue;
            Bounds bounds = renderer.bounds;
            float radius = Mathf.Clamp(Mathf.Min(bounds.extents.x, bounds.extents.z) * .76f, .82f, 1.04f);
            float bottom = Mathf.Max(bounds.min.y + .35f, 6.55f);
            float height = Mathf.Min(bounds.size.y * .83f, 23f);
            const int steps = 156;
            const float turns = 4.5f;
            var path = new List<Vector3>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float angle = t * turns * Mathf.PI * 2f;
                path.Add(new Vector3(bounds.center.x + Mathf.Cos(angle) * radius,
                    bottom + t * height, bounds.center.z + Mathf.Sin(angle) * radius));
            }
            bodyData.Tube(path, .105f, 7);
            Vector3 head = path[path.Count - 1];
            headData.Ellipsoid(head + Vector3.up * .15f, new Vector3(.23f, .34f, .22f), 7, 10);
            for (int eyeSide = -1; eyeSide <= 1; eyeSide += 2)
                accentData.Ellipsoid(head + new Vector3(eyeSide * .14f, .22f, -.12f), new Vector3(.052f, .06f, .035f), 5, 7);
        }

        foreach (var pilaster in pilasters)
        {
            var renderer = pilaster.GetComponent<Renderer>();
            if (!renderer) continue;
            Bounds b = renderer.bounds;
            if (b.size.y < 1.4f) continue;
            float width = Mathf.Clamp(b.extents.x * .7f, .09f, .24f);
            float depth = Mathf.Max(.07f, b.extents.z + .045f);
            var path = new List<Vector3>(35);
            for (int i = 0; i <= 34; i++)
            {
                float t = i / 34f;
                float angle = t * Mathf.PI * 3f;
                path.Add(new Vector3(b.center.x + Mathf.Sin(angle) * width,
                    b.min.y + .12f + t * (b.size.y - .24f), b.min.z - depth));
            }
            bodyData.Tube(path, .055f, 6);
        }

        AddGateGuardians(bodyData, headData, accentData, -13.48f);

        var root = new GameObject("NAGA TEMPLE • coiled pillars and cobra guardians");
        root.transform.SetParent(temple.transform, false);
        var stone = CloneMaterial(oldStone, "Naga carvings • weathered grey stone", "Assets/Temple/NagaTheme/Naga carvings stone.mat");
        var shadow = CloneMaterial(darkStone, "Naga carvings • shadow in the scales", "Assets/Temple/NagaTheme/Naga carved recesses.mat");
        var bronzeAccent = CloneMaterial(bronze, "Naga eyes • aged bronze", "Assets/Temple/NagaTheme/Naga aged bronze eyes.mat");
        AddMesh(root.transform, "Naga bodies • pillar spirals and tower reliefs", bodyData.ToMesh("NagaBodies"), stone, "Assets/Temple/NagaTheme/NagaBodies.asset");
        AddMesh(root.transform, "Cobra hoods and sculpted heads", headData.ToMesh("NagaHeads"), stone, "Assets/Temple/NagaTheme/NagaHeads.asset");
        AddMesh(root.transform, "Naga eyes and incised scale accents", accentData.ToMesh("NagaDetails"), bronzeAccent, "Assets/Temple/NagaTheme/NagaDetails.asset");
        AddTempleCrest(root.transform, temple.transform, shadow);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the temple scene.");
        Debug.Log($"NAGA_THEME_PASS: added coiled reliefs to {columns.Length} columns, carved serpent reliefs to {pilasters.Length} tower pilasters, and two monumental cobra guardians.");
    }

    public static void AddVisibleGatewayGuardians()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the temple scene in Edit mode first.");
        if (GameObject.Find("VISIBLE NAGA GATE GUARDIANS • front face"))
            throw new InvalidOperationException("Visible naga gateway guardians are already installed.");

        var temple = GameObject.Find("NEW SACRED JUNGLE TEMPLE • 440m architecture");
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga carvings stone.mat");
        var bronze = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga aged bronze eyes.mat");
        if (!temple || !stone || !bronze) throw new InvalidOperationException("The temple or its naga stone materials were not found.");

        var bodies = new MeshData();
        var heads = new MeshData();
        var eyes = new MeshData();
        AddGateGuardians(bodies, heads, eyes, -13.48f);
        var root = new GameObject("VISIBLE NAGA GATE GUARDIANS • front face");
        root.transform.SetParent(temple.transform, false);
        AddMesh(root.transform, "Twin cobra bodies • coiled stone guardians", bodies.ToMesh("GatewayCobraBodies"), stone, "Assets/Temple/NagaTheme/GatewayCobraBodies.asset");
        AddMesh(root.transform, "Twin flared cobra hoods and heads", heads.ToMesh("GatewayCobraHoods"), stone, "Assets/Temple/NagaTheme/GatewayCobraHoods.asset");
        AddMesh(root.transform, "Bronze serpent eyes", eyes.ToMesh("GatewayCobraEyes"), bronze, "Assets/Temple/NagaTheme/GatewayCobraEyes.asset");
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the temple scene.");
        Debug.Log("NAGA_GATE_GUARDIANS_PASS: placed two visible cobras on the front gateway stone face.");
    }

    public static void AddMonumentalGatewayGuardians()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the temple scene in Edit mode first.");
        if (GameObject.Find("GIANT NAGA GUARDIANS • gateway-scale coiled cobras"))
            throw new InvalidOperationException("The monumental gateway cobras are already installed.");

        var oldGuardians = GameObject.Find("VISIBLE NAGA GATE GUARDIANS • front face");
        var temple = GameObject.Find("NEW SACRED JUNGLE TEMPLE • 440m architecture");
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga carvings stone.mat");
        var bronze = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga aged bronze eyes.mat");
        if (!oldGuardians || !temple || !stone || !bronze)
            throw new InvalidOperationException("The temple or the earlier gateway sculpture was not found.");

        var bodies = new MeshData();
        var scalesAndRibs = new MeshData();
        var faces = new MeshData();
        var eyes = new MeshData();
        const float front = -14.28f;
        const float centerX = 12.55f;
        const int segments = 360;
        foreach (int side in new[] { -1, 1 })
        {
            var path = new List<Vector3>(segments + 1);
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 point;
                if (t < .38f)
                {
                    float u = t / .38f;
                    float angle = u * Mathf.PI * 4f;
                    point = new Vector3(side * (centerX + Mathf.Cos(angle) * 1.72f),
                        6.65f + u * 5.05f, front + Mathf.Sin(angle) * 1.02f);
                }
                else if (t < .46f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, (t - .38f) / .08f);
                    point = Vector3.Lerp(new Vector3(side * (centerX + 1.72f), 11.7f, front),
                        new Vector3(side * centerX, 12.3f, front - .28f), u);
                }
                else
                {
                    float u = (t - .46f) / .54f;
                    float bend = Mathf.Sin(u * Mathf.PI * 2f) * .72f;
                    point = new Vector3(side * (centerX + bend), 12.3f + u * 17.2f,
                        front - .28f + .18f * Mathf.Sin(u * Mathf.PI));
                }
                path.Add(point);
            }
            bodies.TaperedTube(path, 1.08f, .82f, 20);

            for (int row = 0; row < 28; row++)
            {
                float u = row / 27f;
                float y = 13.1f + u * 13.5f;
                float bend = Mathf.Sin(u * Mathf.PI * 2f) * .72f;
                for (int scale = -1; scale <= 1; scale++)
                {
                    float stagger = scale == 0 ? 0f : .20f;
                    scalesAndRibs.Ellipsoid(
                        new Vector3(side * (centerX + bend + scale * .46f + stagger), y + stagger, front - 1.25f),
                        new Vector3(.40f, .25f, .14f), 7, 10);
                }
            }

            Vector3 hood = new Vector3(side * centerX, 30.2f, front - .72f);
            scalesAndRibs.CobraHood(hood, side, 3.05f, -3.55f, 3.05f, .17f);
            for (int rib = -3; rib <= 3; rib++)
            {
                var ridge = new List<Vector3>(33);
                for (int step = 0; step <= 32; step++)
                {
                    float v = step / 32f;
                    float width = Mathf.Lerp(.42f, 3.05f, Mathf.SmoothStep(0f, 1f, Mathf.Sin(v * Mathf.PI * .86f)));
                    float spread = rib / 3f * width * .78f;
                    ridge.Add(hood + new Vector3(side * spread,
                        Mathf.Lerp(-3.35f, 2.92f, v), -.08f - .48f * Mathf.Sin(v * Mathf.PI)));
                }
                scalesAndRibs.Tube(ridge, .11f, 8);
            }

            faces.Ellipsoid(hood + new Vector3(0, -.90f, -.38f), new Vector3(1.06f, 1.00f, .86f), 14, 18);
            faces.Ellipsoid(hood + new Vector3(0, -1.55f, -.88f), new Vector3(.72f, .53f, .62f), 12, 16);
            for (int eyeSide = -1; eyeSide <= 1; eyeSide += 2)
            {
                Vector3 eye = hood + new Vector3(eyeSide * .49f, -.72f, -1.12f);
                faces.Ellipsoid(eye, new Vector3(.25f, .25f, .20f), 9, 12);
                eyes.Ellipsoid(eye + new Vector3(0, -.015f, -.17f), new Vector3(.12f, .15f, .07f), 8, 10);
                eyes.Ellipsoid(eye + new Vector3(0, -.015f, -.23f), new Vector3(.035f, .13f, .025f), 7, 8);
            }
            faces.Ellipsoid(hood + new Vector3(0, -1.62f, -1.30f), new Vector3(.44f, .30f, .31f), 10, 14);
        }

        var root = new GameObject("GIANT NAGA GUARDIANS • gateway-scale coiled cobras");
        root.transform.SetParent(temple.transform, false);
        try
        {
            AddMesh(root.transform, "Monumental coiled serpent bodies", bodies.ToMesh("MonumentalCobraBodies"), stone,
                "Assets/Temple/NagaTheme/MonumentalCobraBodies.asset");
            AddMesh(root.transform, "Raised cobra hoods • stone ribs and scales", scalesAndRibs.ToMesh("MonumentalCobraHoods"), stone,
                "Assets/Temple/NagaTheme/MonumentalCobraHoods.asset");
            AddMesh(root.transform, "Sculpted cobra faces", faces.ToMesh("MonumentalCobraFaces"), stone,
                "Assets/Temple/NagaTheme/MonumentalCobraFaces.asset");
            AddMesh(root.transform, "Eyes and carved pupil details", eyes.ToMesh("MonumentalCobraEyes"), bronze,
                "Assets/Temple/NagaTheme/MonumentalCobraEyes.asset");
            oldGuardians.SetActive(false);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the monumental gateway sculptures.");
        }
        catch
        {
            oldGuardians.SetActive(true);
            UnityEngine.Object.DestroyImmediate(root);
            foreach (string name in new[] { "MonumentalCobraBodies", "MonumentalCobraHoods", "MonumentalCobraFaces", "MonumentalCobraEyes" })
                AssetDatabase.DeleteAsset("Assets/Temple/NagaTheme/" + name + ".asset");
            throw;
        }
        Debug.Log("MONUMENTAL_NAGA_GATE_PASS: installed paired 26m coiling cobras with large flared hoods, carved ribs and scales.");
    }

    public static void RefineMonumentalScaleDetail()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the temple scene in Edit mode first.");
        const string folder = AssetDirectory + "RefinedScales";
        if (AssetDatabase.IsValidFolder(folder)) throw new InvalidOperationException("The refined naga scales are already installed.");

        var root = GameObject.Find("GIANT NAGA GUARDIANS • gateway-scale coiled cobras");
        var filter = root ? root.transform.Find("Raised cobra hoods • stone ribs and scales")?.GetComponent<MeshFilter>() : null;
        if (!filter) throw new InvalidOperationException("The large cobra hood mesh was not found.");

        var details = new MeshData();
        const float centerX = 12.55f;
        const float front = -14.28f;
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 hood = new Vector3(side * centerX, 30.2f, front - .72f);
            details.CobraHood(hood, side, 3.05f, -3.55f, 3.05f, .075f);

            for (int rib = -2; rib <= 2; rib++)
            {
                var ridge = new List<Vector3>(33);
                for (int step = 0; step <= 32; step++)
                {
                    float v = step / 32f;
                    float width = Mathf.Lerp(.42f, 3.05f, Mathf.SmoothStep(0f, 1f, Mathf.Sin(v * Mathf.PI * .86f)));
                    float spread = rib / 2f * width * .78f;
                    ridge.Add(hood + new Vector3(side * spread,
                        Mathf.Lerp(-3.35f, 2.92f, v), -.08f - .48f * Mathf.Sin(v * Mathf.PI)));
                }
                details.Tube(ridge, .052f, 8);
            }

            for (int row = 0; row < 36; row++)
            {
                float u = row / 35f;
                float y = 12.9f + u * 14.2f;
                float bodyT = Mathf.Clamp01((y - 12.3f) / 17.2f);
                float bend = Mathf.Sin(bodyT * Mathf.PI * 2f) * .72f;
                for (int scale = -2; scale <= 2; scale++)
                {
                    float stagger = row % 2 == 0 ? 0f : .14f;
                    details.Ellipsoid(
                        new Vector3(side * (centerX + bend + scale * .29f + stagger), y + stagger, front - .28f - 1.00f),
                        new Vector3(.31f, .21f, .06f), 6, 9);
                }
            }
        }

        AssetDatabase.CreateFolder(AssetDirectory.TrimEnd('/'), "RefinedScales");
        var mesh = details.ToMesh("Monumental cobra scales and smoother hoods");
        const string path = "Assets/Temple/NagaTheme/RefinedScales/MonumentalCobraHoods.asset";
        AssetDatabase.CreateAsset(mesh, path);
        Undo.RecordObject(filter, "Refine monumental naga scales");
        filter.sharedMesh = mesh;
        EditorUtility.SetDirty(filter);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the refined snake details.");
    }

    public static void RebuildMonumentalNagaSculptures()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the temple scene in Edit mode first.");
        const string folder = AssetDirectory + "MonumentalRevamp";
        if (AssetDatabase.IsValidFolder(folder)) throw new InvalidOperationException("The monumental cobra revision already exists.");
        var root = GameObject.Find("GIANT NAGA GUARDIANS • gateway-scale coiled cobras");
        if (!root) throw new InvalidOperationException("The monumental gateway naga root was not found.");
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga carvings stone.mat");
        var bronze = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga aged bronze eyes.mat");
        if (!stone || !bronze) throw new InvalidOperationException("Naga stone or bronze material is missing.");

        var bodies = new MeshData();
        var hoods = new MeshData();
        var faces = new MeshData();
        var eyes = new MeshData();
        const float centerX = 12.55f;
        const float front = -14.28f;
        const int segments = 520;
        foreach (int side in new[] { -1, 1 })
        {
            var path = new List<Vector3>(segments + 1);
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 point;
                if (t < .62f)
                {
                    float u = t / .62f;
                    float angle = u * Mathf.PI * 4f;
                    float radius = Mathf.Lerp(3.1f, 2.65f, u) + .12f * Mathf.Sin(angle * .5f);
                    point = new Vector3(side * (centerX + Mathf.Cos(angle) * radius),
                        7.35f + .42f * Mathf.Sin(angle * .5f), front + Mathf.Sin(angle) * radius);
                }
                else if (t < .69f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, (t - .62f) / .07f);
                    Vector3 coilEnd = new Vector3(side * (centerX + 2.65f), 7.35f, front);
                    Vector3 neckBase = new Vector3(side * centerX, 9.65f, front - 2.25f);
                    point = Vector3.Lerp(coilEnd, neckBase, u);
                }
                else
                {
                    float u = (t - .69f) / .31f;
                    float bend = Mathf.Sin(u * Mathf.PI * 2f) * 1.15f;
                    point = new Vector3(side * (centerX + bend), 9.65f + u * 20.55f,
                        front - 2.25f - .48f * Mathf.Sin(u * Mathf.PI));
                }
                path.Add(point);
            }
            bodies.TaperedTube(path, 1.28f, .88f, 24);

            Vector3 hood = new Vector3(side * centerX, 30.2f, front - 2.82f);
            hoods.CobraHood(hood, side, 3.15f, -3.65f, 3.05f, .10f);
            for (int rib = -3; rib <= 3; rib++)
            {
                var ridge = new List<Vector3>(41);
                for (int step = 0; step <= 40; step++)
                {
                    float v = step / 40f;
                    float width = Mathf.Lerp(.42f, 3.15f,
                        Mathf.SmoothStep(0f, 1f, Mathf.Sin(v * Mathf.PI * .86f)));
                    float spread = rib / 3f * width * .78f;
                    ridge.Add(hood + new Vector3(side * spread,
                        Mathf.Lerp(-3.5f, 2.95f, v), -.08f - .48f * Mathf.Sin(v * Mathf.PI)));
                }
                hoods.Tube(ridge, rib == 0 ? .085f : .058f, 8);
            }

            // Wedge-like brow, elongated muzzle and jaw avoid the toy-like round face.
            faces.Ellipsoid(hood + new Vector3(0, -1.08f, -.43f), new Vector3(.78f, .63f, .63f), 12, 18);
            faces.Ellipsoid(hood + new Vector3(0, -1.62f, -.99f), new Vector3(.67f, .34f, .70f), 10, 16);
            faces.Ellipsoid(hood + new Vector3(0, -1.95f, -.78f), new Vector3(.59f, .22f, .58f), 9, 16);
            for (int eyeSide = -1; eyeSide <= 1; eyeSide += 2)
            {
                Vector3 eye = hood + new Vector3(eyeSide * .48f, -.83f, -.91f);
                faces.Ellipsoid(eye, new Vector3(.21f, .19f, .17f), 8, 12);
                var brow = new List<Vector3> {
                    eye + new Vector3(-eyeSide * .20f, .11f, -.05f),
                    eye + new Vector3(0, .23f, -.11f),
                    eye + new Vector3(eyeSide * .20f, .12f, -.04f)
                };
                faces.Tube(brow, .12f, 8);
                eyes.Ellipsoid(eye + new Vector3(0, -.015f, -.15f), new Vector3(.083f, .105f, .045f), 7, 10);
                eyes.Ellipsoid(eye + new Vector3(0, -.015f, -.19f), new Vector3(.021f, .09f, .018f), 6, 8);
            }
            faces.Ellipsoid(hood + new Vector3(0, -1.61f, -1.62f), new Vector3(.065f, .042f, .04f), 6, 8);
            faces.Ellipsoid(hood + new Vector3(0, -1.82f, -1.56f), new Vector3(.065f, .042f, .04f), 6, 8);
        }

        AssetDatabase.CreateFolder(AssetDirectory.TrimEnd('/'), "MonumentalRevamp");
        var bodyFilter = root.transform.Find("Monumental coiled serpent bodies")?.GetComponent<MeshFilter>();
        var hoodFilter = root.transform.Find("Raised cobra hoods • stone ribs and scales")?.GetComponent<MeshFilter>();
        var faceFilter = root.transform.Find("Sculpted cobra faces")?.GetComponent<MeshFilter>();
        var eyeFilter = root.transform.Find("Eyes and carved pupil details")?.GetComponent<MeshFilter>();
        if (!bodyFilter || !hoodFilter || !faceFilter || !eyeFilter) throw new InvalidOperationException("One or more existing naga meshes could not be found.");
        var newMeshes = new[] { bodies.ToMesh("Monumental Cobra Bodies Sculpted"), hoods.ToMesh("Broad Hood Ribs Sculpted"), faces.ToMesh("Cobra Head Sculpted"), eyes.ToMesh("Cobra Eyes Sculpted") };
        var filters = new[] { bodyFilter, hoodFilter, faceFilter, eyeFilter };
        string[] names = { "CobraBodies", "CobraHoods", "CobraFaces", "CobraEyes" };
        for (int i = 0; i < newMeshes.Length; i++)
        {
            string asset = folder + "/" + names[i] + ".asset";
            AssetDatabase.CreateAsset(newMeshes[i], asset);
            Undo.RecordObject(filters[i], "Sculpt monumental cobra guardians");
            filters[i].sharedMesh = newMeshes[i];
            EditorUtility.SetDirty(filters[i]);
        }
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the monumental cobra revision.");
        Debug.Log("MONUMENTAL_NAGA_SCULPT_PASS: replaced bead-like body scales with smooth, thick coils, a stable S-curved rise and sculpted cobra heads.");
    }

    public static void MatchReferenceCobraGate()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the temple scene in Edit mode first.");
        const string folder = AssetDirectory + "ReferenceGateRevision";
        if (AssetDatabase.IsValidFolder(folder)) throw new InvalidOperationException("The reference-style naga revision is already installed.");
        var root = GameObject.Find("GIANT NAGA GUARDIANS • gateway-scale coiled cobras");
        var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga carvings stone.mat");
        var darkStone = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga carved recesses.mat");
        var bronze = AssetDatabase.LoadAssetAtPath<Material>("Assets/Temple/NagaTheme/Naga aged bronze eyes.mat");
        if (!root || !stone || !darkStone || !bronze) throw new InvalidOperationException("Naga root or materials are missing.");

        var bodyData = new MeshData();
        var hoodData = new MeshData();
        var headData = new MeshData();
        var mouthData = new MeshData();
        var goldData = new MeshData();
        const float centerX = 12.55f;
        const float front = -14.28f;
        const int segments = 500;
        foreach (int side in new[] { -1, 1 })
        {
            var path = new List<Vector3>(segments + 1);
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p;
                if (t < .56f)
                {
                    float u = t / .56f;
                    float angle = u * Mathf.PI * 3.25f;
                    float radius = Mathf.Lerp(3.15f, 2.2f, u);
                    p = new Vector3(side * (centerX + Mathf.Cos(angle) * radius),
                        7.1f + u * 1.05f + .18f * Mathf.Sin(angle),
                        front + Mathf.Sin(angle) * radius);
                }
                else if (t < .65f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, (t - .56f) / .09f);
                    p = Vector3.Lerp(new Vector3(side * (centerX - 2.2f), 8.15f, front),
                        new Vector3(side * centerX, 10.5f, front - 2.5f), u);
                }
                else
                {
                    float u = (t - .65f) / .35f;
                    float sBend = Mathf.Sin(u * Mathf.PI * 2f) * 1.7f;
                    p = new Vector3(side * (centerX + sBend), 10.5f + u * 19.7f,
                        front - 2.5f - .35f * Mathf.Sin(u * Mathf.PI));
                }
                path.Add(p);
            }
            bodyData.TaperedTube(path, 1.42f, .95f, 28);

            Vector3 hood = new Vector3(side * centerX, 30.2f, front - 2.95f);
            hoodData.CobraHood(hood, side, 3.15f, -3.55f, 3.0f, .09f);
            // Fine, shallow ribs echo the sculpted fluting in the reference instead of a cage.
            for (int rib = -3; rib <= 3; rib++)
            {
                var ridge = new List<Vector3>(45);
                for (int step = 0; step <= 44; step++)
                {
                    float v = step / 44f;
                    float width = Mathf.Lerp(.42f, 3.15f,
                        Mathf.SmoothStep(0f, 1f, Mathf.Sin(v * Mathf.PI * .86f)));
                    ridge.Add(hood + new Vector3(side * (rib / 3f * width * .78f),
                        Mathf.Lerp(-3.45f, 2.90f, v), -.11f - .49f * Mathf.Sin(v * Mathf.PI)));
                }
                hoodData.Tube(ridge, rib == 0 ? .046f : .026f, 8);
            }

            float yaw = side * 27f * Mathf.Deg2Rad;
            System.Func<Vector3, Vector3> face = o => new Vector3(
                o.x * Mathf.Cos(yaw) + o.z * Mathf.Sin(yaw), o.y,
                -o.x * Mathf.Sin(yaw) + o.z * Mathf.Cos(yaw));
            headData.Ellipsoid(hood + face(new Vector3(0, -1.02f, -.48f)), new Vector3(.82f, .68f, .68f), 14, 20);
            headData.Ellipsoid(hood + face(new Vector3(0, -1.52f, -1.04f)), new Vector3(.76f, .35f, .78f), 12, 18);
            headData.Ellipsoid(hood + face(new Vector3(0, -2.05f, -.82f)), new Vector3(.65f, .24f, .67f), 10, 18);
            mouthData.Ellipsoid(hood + face(new Vector3(0, -1.82f, -1.53f)), new Vector3(.48f, .30f, .045f), 10, 14);
            for (int fangSide = -1; fangSide <= 1; fangSide += 2)
            {
                var fang = new List<Vector3> {
                    hood + face(new Vector3(fangSide * .32f, -1.63f, -1.54f)),
                    hood + face(new Vector3(fangSide * .34f, -1.83f, -1.62f)),
                    hood + face(new Vector3(fangSide * .35f, -2.10f, -1.58f))
                };
                goldData.TaperedTube(fang, .095f, .012f, 8);
            }
            for (int eyeSide = -1; eyeSide <= 1; eyeSide += 2)
            {
                Vector3 eye = hood + face(new Vector3(eyeSide * .48f, -.84f, -.96f));
                headData.Ellipsoid(eye, new Vector3(.23f, .20f, .19f), 9, 12);
                goldData.Ellipsoid(eye + face(new Vector3(0, -.01f, -.17f)), new Vector3(.075f, .11f, .045f), 8, 10);
                goldData.Ellipsoid(eye + face(new Vector3(0, -.01f, -.21f)), new Vector3(.022f, .092f, .018f), 7, 8);
            }
        }

        AssetDatabase.CreateFolder(AssetDirectory.TrimEnd('/'), "ReferenceGateRevision");
        var bodyFilter = root.transform.Find("Monumental coiled serpent bodies")?.GetComponent<MeshFilter>();
        var hoodFilter = root.transform.Find("Raised cobra hoods • stone ribs and scales")?.GetComponent<MeshFilter>();
        var headFilter = root.transform.Find("Sculpted cobra faces")?.GetComponent<MeshFilter>();
        var eyeFilter = root.transform.Find("Eyes and carved pupil details")?.GetComponent<MeshFilter>();
        if (!bodyFilter || !hoodFilter || !headFilter || !eyeFilter) throw new InvalidOperationException("Existing guardian meshes could not be found.");
        Mesh[] meshes = { bodyData.ToMesh("ReferenceGateCoiledSerpents"), hoodData.ToMesh("ReferenceGateCobraHoods"), headData.ToMesh("ReferenceGateHeads"), mouthData.ToMesh("ReferenceGateMouths"), goldData.ToMesh("ReferenceGateBronzeDetails") };
        string[] paths = { folder + "/Bodies.asset", folder + "/Hoods.asset", folder + "/Heads.asset", folder + "/Mouths.asset", folder + "/Accents.asset" };
        for (int i = 0; i < meshes.Length; i++) AssetDatabase.CreateAsset(meshes[i], paths[i]);
        Undo.RecordObjects(new UnityEngine.Object[] { bodyFilter, hoodFilter, headFilter, eyeFilter }, "Match gateway cobras to reference");
        bodyFilter.sharedMesh = meshes[0]; hoodFilter.sharedMesh = meshes[1]; headFilter.sharedMesh = meshes[2]; eyeFilter.sharedMesh = meshes[4];
        var mouth = new GameObject("Open cobra mouths • dark carved interior");
        mouth.transform.SetParent(root.transform, false);
        mouth.AddComponent<MeshFilter>().sharedMesh = meshes[3];
        mouth.AddComponent<MeshRenderer>().sharedMaterial = darkStone;
        mouth.isStatic = true;
        foreach (var f in new[] { bodyFilter, hoodFilter, headFilter, eyeFilter, mouth.GetComponent<MeshFilter>() }) EditorUtility.SetDirty(f);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the reference-style cobra gateway.");
        Debug.Log("REFERENCE_COBRA_GATE: rebuilt pair with intertwined coils, flared hoods, inward-facing open jaws and fangs.");
    }

    public static void FixReliefMeshNormals()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the temple scene in Edit mode first.");
        const string outputDirectory = AssetDirectory + "OutwardNormals/";
        if (AssetDatabase.IsValidFolder(outputDirectory.TrimEnd('/')))
            throw new InvalidOperationException("Corrected naga meshes already exist.");

        var roots = new[] {
            GameObject.Find("NAGA TEMPLE • coiled pillars and cobra guardians"),
            GameObject.Find("VISIBLE NAGA GATE GUARDIANS • front face")
        }.Where(g => g).ToArray();
        var filters = roots.SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true))
            .Where(f => f.sharedMesh).ToArray();
        if (filters.Length != 6) throw new InvalidOperationException($"Expected six naga meshes. Found {filters.Length}.");

        AssetDatabase.CreateFolder(AssetDirectory.TrimEnd('/'), "OutwardNormals");
        var created = new List<string>();
        try
        {
            foreach (var filter in filters)
            {
                var source = filter.sharedMesh;
                var mesh = UnityEngine.Object.Instantiate(source);
                mesh.name = source.name + " Outward normals";
                if (source.name == "GatewayCobraHoods") EnlargeGatewayHoods(mesh);
                int[] indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                    (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
                mesh.triangles = indices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                string path = outputDirectory + source.name + ".asset";
                AssetDatabase.CreateAsset(mesh, path);
                created.Add(path);
                Undo.RecordObject(filter, "Correct naga sculpture normals");
                filter.sharedMesh = mesh;
                EditorUtility.SetDirty(filter);
            }

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the corrected naga meshes.");
        }
        catch
        {
            foreach (var filter in filters)
                if (filter && filter.sharedMesh && created.Contains(AssetDatabase.GetAssetPath(filter.sharedMesh)))
                    filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDirectory + filter.sharedMesh.name.Replace(" Outward normals", "") + ".asset");
            foreach (string path in created) AssetDatabase.DeleteAsset(path);
            AssetDatabase.DeleteAsset(outputDirectory.TrimEnd('/'));
            throw;
        }
        Debug.Log("NAGA_NORMALS_PASS: corrected six relief meshes and enlarged the cobra hoods.");
    }

    static void EnlargeGatewayHoods(Mesh mesh)
    {
        var vertices = mesh.vertices;
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 center = new Vector3(side * 11.3f, 20.15f, -14.03f);
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 delta = vertices[i] - center;
                if (Mathf.Abs(delta.x) < 2.2f && delta.y > -1.45f && delta.y < 2.2f && Mathf.Abs(delta.z) < 1.1f)
                    vertices[i] = center + Vector3.Scale(delta, new Vector3(1.42f, 1.48f, 1f));
            }
        }
        mesh.vertices = vertices;
    }

    static Material CloneMaterial(Material source, string name, string path)
    {
        var material = new Material(source) { name = name };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void AddMesh(Transform parent, string name, Mesh mesh, Material material, string assetPath)
    {
        AssetDatabase.CreateAsset(mesh, assetPath);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        go.isStatic = true;
    }

    static void AddGateGuardians(MeshData bodies, MeshData heads, MeshData accents, float facadeZ)
    {
        foreach (int side in new[] { -1, 1 })
        {
            const int segments = 180;
            var path = new List<Vector3>(segments + 1);
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 point;
                if (t < .40f)
                {
                    float u = t / .40f;
                    float angle = u * Mathf.PI * 4f;
                    point = new Vector3(side * (11.3f + Mathf.Cos(angle) * 1.45f),
                        7.3f + .50f * Mathf.Sin(angle), facadeZ + Mathf.Sin(angle) * .62f);
                }
                else if (t < .48f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, (t - .40f) / .08f);
                    point = Vector3.Lerp(new Vector3(side * 12.75f, 7.3f, facadeZ),
                        new Vector3(side * 11.3f, 7.8f, facadeZ), u);
                }
                else
                {
                    float u = (t - .48f) / .52f;
                    float bend = Mathf.Sin(u * Mathf.PI * 2f) * .8f;
                    point = new Vector3(side * (11.3f + bend), 7.8f + u * 13f, facadeZ - .22f + .12f * Mathf.Sin(u * Mathf.PI));
                }
                path.Add(point);
            }
            bodies.Tube(path, .43f, 12);

            Vector3 hood = new Vector3(side * 11.3f, 20.15f, facadeZ - .55f);
            heads.CobraHood(hood, side, 1.62f, -1f, 1.45f, .105f);
            heads.Ellipsoid(hood + new Vector3(0, -.48f, -.43f), new Vector3(.58f, .58f, .46f), 10, 14);
            for (int eyeSide = -1; eyeSide <= 1; eyeSide += 2)
            {
                accents.Ellipsoid(hood + new Vector3(eyeSide * .34f, -.20f, -.84f), new Vector3(.13f, .12f, .09f), 7, 10);
            }
            heads.Ellipsoid(hood + new Vector3(0, -.63f, -.86f), new Vector3(.33f, .12f, .12f), 7, 10);
        }
    }

    static void AddTempleCrest(Transform parent, Transform temple, Material material)
    {
        var target = temple.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == "Tower crown finial" || t.name == "Ancient crown kalasha");
        if (!target) return;
        var crest = new GameObject("Temple naga crest • paired serpents above the gateway");
        crest.transform.SetParent(parent, false);
        crest.transform.position = new Vector3(0, target.position.y + 1.8f, target.position.z - 1.1f);
        var data = new MeshData();
        for (int side = -1; side <= 1; side += 2)
        {
            var path = new List<Vector3>();
            for (int i = 0; i <= 36; i++)
            {
                float t = i / 36f;
                path.Add(new Vector3(side * (.25f + .8f * t), .15f + 1.65f * t,
                    Mathf.Sin(t * Mathf.PI) * .25f));
            }
            data.Tube(path, .09f, 6);
            data.Ellipsoid(path[path.Count - 1], new Vector3(.19f, .25f, .17f), 7, 9);
        }
        AddMesh(crest.transform, "Twin naga crest sculpture", data.ToMesh("TwinNagaCrest"), material,
            "Assets/Temple/NagaTheme/TwinNagaCrest.asset");
    }
}
