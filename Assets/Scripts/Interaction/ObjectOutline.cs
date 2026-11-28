using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter))]
public class ObjectOutline : MonoBehaviour
{
    [SerializeField] private Material outlineMaterial;

    private GameObject _outlineObject;
    private Mesh _smoothedMesh;

    private void Awake()
    {
        CreateOutlineObject();
        SetOutline(false);
    }

    public void SetOutline(bool active)
    {
        if (_outlineObject != null)
        {
            _outlineObject.SetActive(active);
        }
    }

    private void CreateOutlineObject()
    {
        if (outlineMaterial == null)
        {
            Debug.LogWarning($"Не назначен Outline Material на {name}", this);
            return;
        }

        Mesh sourceMesh = GetComponent<MeshFilter>().sharedMesh;
        if (sourceMesh == null) return;

        
        Mesh meshToUse = sourceMesh;
        if (sourceMesh.isReadable)
        {
            _smoothedMesh = BuildSmoothedMesh(sourceMesh);
            meshToUse = _smoothedMesh;
        }

        _outlineObject = new GameObject("OutlineVisual");
        _outlineObject.transform.SetParent(transform, false); 

        var mf = _outlineObject.AddComponent<MeshFilter>();
        mf.sharedMesh = meshToUse;

        var mr = _outlineObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial = outlineMaterial;
        mr.shadowCastingMode = ShadowCastingMode.Off; 
        mr.receiveShadows = false;
    }

    private Mesh BuildSmoothedMesh(Mesh source)
    {
        Mesh clone = Instantiate(source);
        Vector3[] vertices = clone.vertices;
        Vector3[] normals = clone.normals;
        Vector3 scale = transform.lossyScale;

        Vector3 invScale = new(
            Mathf.Abs(scale.x) > 0.0001f ? 1f / scale.x : 1f,
            Mathf.Abs(scale.y) > 0.0001f ? 1f / scale.y : 1f,
            Mathf.Abs(scale.z) > 0.0001f ? 1f / scale.z : 1f
        );

        var averagedNormals = new Dictionary<(int, int, int), Vector3>();

        for (int i = 0; i < vertices.Length; i++)
        {
            
            Vector3 worldPropNormal = Vector3.Scale(normals[i], invScale).normalized;
            var key = Quantize(vertices[i]);

            if (averagedNormals.TryGetValue(key, out Vector3 sum))
                averagedNormals[key] = sum + worldPropNormal;
            else
                averagedNormals[key] = worldPropNormal;
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldAvg = averagedNormals[Quantize(vertices[i])].normalized;
            normals[i] = Vector3.Scale(worldAvg, scale).normalized;
        }

        clone.normals = normals;
        return clone;
    }

    private static (int, int, int) Quantize(Vector3 v)
    {
        return (
            Mathf.RoundToInt(v.x * 10000f),
            Mathf.RoundToInt(v.y * 10000f),
            Mathf.RoundToInt(v.z * 10000f)
        );
    }

    private void OnDestroy()
    {
        if (_smoothedMesh != null)
        {
            Destroy(_smoothedMesh);
        }
    }
}