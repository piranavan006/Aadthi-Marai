using UnityEngine;
using UnityEditor;
using System.Text;
using System.IO;

public static class AadthiStretchProbe
{
    [MenuItem("AADTHI MARAI/Diagnose Stretched Mesh")]
    static void Diagnose()
    {
        var report = new StringBuilder("Runtime mesh measurements (world metres)\n");
        Renderer worst = null;
        float largest = 0;
        foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            Mesh mesh = null;
            bool temporary = false;
            if (renderer is SkinnedMeshRenderer skin)
            {
                mesh = new Mesh();
                skin.BakeMesh(mesh);
                temporary = true;
            }
            else if (renderer.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
            if (!mesh || mesh.vertexCount == 0) continue;
            var vertices = mesh.vertices;
            var bounds = new Bounds(renderer.transform.TransformPoint(vertices[0]), Vector3.zero);
            foreach (var vertex in vertices) bounds.Encapsulate(renderer.transform.TransformPoint(vertex));
            float extent = bounds.size.magnitude;
            report.AppendLine(PathOf(renderer.transform) + " | size=" + bounds.size.ToString("F3") + " | scale=" + renderer.transform.lossyScale.ToString("F3"));
            bool character = renderer.GetComponentInParent<AadthiHeroMovement>() != null || PathOf(renderer.transform).Contains("Katana");
            if (character && extent > largest) { largest = extent; worst = renderer; }
            if (temporary) Object.DestroyImmediate(mesh);
        }
        string path = Path.Combine(Application.dataPath, "../AadthiStretchReport.txt");
        File.WriteAllText(path, report.ToString());
        if (worst) { Selection.activeGameObject = worst.gameObject; EditorGUIUtility.PingObject(worst.gameObject); }
        Debug.Log("Stretch report: " + path + " | Largest character mesh: " + (worst ? PathOf(worst.transform) : "none"));
        EditorUtility.DisplayDialog("Stretch diagnostic", "Measured the current visible meshes. Selected the largest character mesh. Report saved as AadthiStretchReport.txt in the project folder.", "OK");
    }
    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;
}
