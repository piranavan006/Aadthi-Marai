using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class TempleCameraCulling : MonoBehaviour
{
    public float jungleDistance = 160f;
    public float templeFoliageDistance = 200f;
    public float templeArchitectureDistance = 800f;
    Camera view;
    float oldFar;
    float[] oldDistances;

    void OnEnable()
    {
        view = GetComponent<Camera>();
        oldFar = view.farClipPlane;
        oldDistances = view.layerCullDistances;
        var distances = new float[32];
        for (int i = 0; i < distances.Length; i++) distances[i] = jungleDistance;
        int foliage = LayerMask.NameToLayer("TempleFoliage");
        int architecture = LayerMask.NameToLayer("TempleArchitecture");
        if (foliage >= 0) distances[foliage] = templeFoliageDistance;
        if (architecture >= 0) distances[architecture] = templeArchitectureDistance;
        view.farClipPlane = Mathf.Max(jungleDistance, templeArchitectureDistance);
        view.layerCullDistances = distances;
    }

    void OnDisable()
    {
        if (!view || oldDistances == null) return;
        view.farClipPlane = oldFar;
        view.layerCullDistances = oldDistances;
    }
}
