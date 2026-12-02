using System.Collections.Generic;
using UnityEngine;

// Makes the plain shapes the scenery is built from. A shape is only a mesh and a
// renderer. Unity's CreatePrimitive would add a collider too, and the physics
// module is left out of the build, which logs an error for every sphere. The
// meshes come from PrimitiveMeshes for the same reason and to get known sizes. One
// material is shared by every shape of the same colour, which keeps memory and
// draw state small when a setting has a hundred objects.
public sealed class ShapeFactory
{
    private readonly Material baseMaterial;
    private readonly Dictionary<uint, Material> materials = new Dictionary<uint, Material>();
    private readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
    private readonly List<Mesh> owned = new List<Mesh>();

    // The scene holds a reference to baseMaterial so the build keeps its shader. A
    // material made from Shader.Find would get a shader that the build left out.
    public ShapeFactory(Material baseMaterial)
    {
        this.baseMaterial = baseMaterial;
    }

    public GameObject Shape(PrimitiveType type, string shapeName, Transform parent,
        Vector3 localPosition, Vector3 scale, uint colour)
    {
        return Shape(MeshOf(type), shapeName, parent, localPosition, scale, colour);
    }

    public GameObject Shape(Mesh mesh, string shapeName, Transform parent,
        Vector3 localPosition, Vector3 scale, uint colour)
    {
        var shape = new GameObject(shapeName);
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = localPosition;
        shape.transform.localScale = scale;
        shape.AddComponent<MeshFilter>().sharedMesh = mesh;
        shape.AddComponent<MeshRenderer>().sharedMaterial = MaterialOf(colour);
        return shape;
    }

    // A mesh made for one setting, destroyed with ReleaseMeshes when the setting is replaced.
    public void Own(Mesh mesh)
    {
        owned.Add(mesh);
    }

    public void ReleaseMeshes()
    {
        foreach (var mesh in owned)
        {
            Object.Destroy(mesh);
        }
        owned.Clear();
    }

    // A colour as 0xAARRGGBB, which is how the layouts hold them.
    public static Color32 ToColor(uint argb)
    {
        return new Color32((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24));
    }

    private Material MaterialOf(uint colour)
    {
        if (!materials.TryGetValue(colour, out var material))
        {
            material = new Material(baseMaterial);
            material.color = ToColor(colour);
            // The default material is shiny, which washes the colours out.
            material.SetFloat("_Glossiness", 0f);
            material.SetFloat("_Metallic", 0f);
            materials[colour] = material;
        }
        return material;
    }

    private Mesh MeshOf(PrimitiveType type)
    {
        if (!meshes.TryGetValue(type, out var mesh))
        {
            mesh = PrimitiveMeshes.Create(type);
            meshes[type] = mesh;
        }
        return mesh;
    }
}
