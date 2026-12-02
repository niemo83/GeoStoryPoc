using UnityEngine;

// Spike step 3: builds the lakeside square from Unity's built-in shapes.
// Objects are placed by compass direction (0 = north, 90 = east) and distance,
// like in the Flutter look-around view. Distance 1 is the horizon, which is
// HorizonMeters from the middle of the square. North is +Z and east is +X.
public class LakesideScene : MonoBehaviour
{
    public const float HorizonMeters = 50f;

    private const float EyeHeight = 1.6f;
    private const float LakeAzimuth = 20f;

    // Azimuth in degrees and distance (0 to 1) of each object.
    private static readonly Vector2[] Cottages =
    {
        new Vector2(120f, 0.30f), new Vector2(160f, 0.55f), new Vector2(210f, 0.35f),
        new Vector2(260f, 0.70f), new Vector2(300f, 0.45f),
    };

    private static readonly Vector2[] Pines =
    {
        new Vector2(140f, 0.50f), new Vector2(190f, 0.80f), new Vector2(245f, 0.60f),
        new Vector2(280f, 0.45f), new Vector2(305f, 0.75f), new Vector2(150f, 0.35f),
    };

    private static readonly Color[] WallColours =
    {
        new Color32(0xF5, 0xE6, 0xC8, 0xFF), new Color32(0xC9, 0x7B, 0x63, 0xFF),
        new Color32(0xE0, 0xC0, 0x80, 0xFF), new Color32(0xA9, 0xC5, 0xA0, 0xFF),
        new Color32(0xD8, 0xD0, 0xC0, 0xFF),
    };

    // Referenced from the scene so the build keeps its shader. A shape made
    // while the app runs would otherwise get a shader that the build left out.
    public Material shapeMaterial;

    private Camera viewCamera;

    private void Start()
    {
        viewCamera = Camera.main;
        if (viewCamera != null)
        {
            viewCamera.transform.position = new Vector3(0f, EyeHeight, 0f);
        }

        BuildGround();
        BuildLake();
        for (var i = 0; i < Cottages.Length; i++)
        {
            BuildCottage(Cottages[i].x, Cottages[i].y, i);
        }
        for (var i = 0; i < Pines.Length; i++)
        {
            BuildPine(Pines[i].x, Pines[i].y, i);
        }
        BuildHills();
    }

    // A tall phone screen would otherwise show only a narrow slice of the square.
    private void LateUpdate()
    {
        if (viewCamera == null)
        {
            return;
        }
        var aspect = (float)Screen.width / Screen.height;
        var wanted = 2f * Mathf.Atan(Mathf.Tan(40f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
        viewCamera.fieldOfView = Mathf.Clamp(wanted, 60f, 90f);
    }

    private static Vector3 PositionOf(float azimuthDegrees, float distance)
    {
        var radians = azimuthDegrees * Mathf.Deg2Rad;
        var metres = distance * HorizonMeters;
        return new Vector3(Mathf.Sin(radians) * metres, 0f, Mathf.Cos(radians) * metres);
    }

    private GameObject Shape(PrimitiveType type, string shapeName, Transform parent,
        Vector3 localPosition, Vector3 scale, Color colour)
    {
        var shape = GameObject.CreatePrimitive(type);
        shape.name = shapeName;
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = localPosition;
        shape.transform.localScale = scale;
        var shapeRenderer = shape.GetComponent<Renderer>();
        if (shapeMaterial != null)
        {
            shapeRenderer.sharedMaterial = shapeMaterial;
        }
        shapeRenderer.material.color = colour;
        // The default material is shiny, which washes the colours out.
        shapeRenderer.material.SetFloat("_Glossiness", 0f);
        shapeRenderer.material.SetFloat("_Metallic", 0f);
        // Nothing in the spike collides, so the collider is only a cost.
        Destroy(shape.GetComponent<Collider>());
        return shape;
    }

    private void BuildGround()
    {
        Shape(PrimitiveType.Plane, "Ground", transform, Vector3.zero,
            new Vector3(30f, 1f, 30f), new Color32(0x7C, 0xB3, 0x42, 0xFF));
    }

    private void BuildLake()
    {
        var lake = Shape(PrimitiveType.Cylinder, "Lake", transform,
            PositionOf(LakeAzimuth, 0.45f) + new Vector3(0f, 0.03f, 0f),
            new Vector3(38f, 0.02f, 16f), new Color32(0x4F, 0xA3, 0xD1, 0xFF));
        // The long side runs across the viewer's line of sight.
        lake.transform.rotation = Quaternion.Euler(0f, LakeAzimuth, 0f);
    }

    private void BuildCottage(float azimuth, float distance, int index)
    {
        var root = new GameObject("Cottage " + index);
        root.transform.SetParent(transform, false);
        root.transform.position = PositionOf(azimuth, distance);
        root.transform.rotation = Quaternion.Euler(0f, azimuth + 30f * index, 0f);

        Shape(PrimitiveType.Cube, "Walls", root.transform, new Vector3(0f, 1.2f, 0f),
            new Vector3(4f, 2.4f, 4f), WallColours[index % WallColours.Length]);
        // A cube turned 45 degrees looks like a roof. It is a hair shorter than the
        // walls so that only the top half of its diamond end shows, as a gable.
        var roof = Shape(PrimitiveType.Cube, "Roof", root.transform, new Vector3(0f, 2.4f, 0f),
            new Vector3(3.2f, 3.2f, 3.96f), new Color32(0x8B, 0x3A, 0x3A, 0xFF));
        roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    private void BuildPine(float azimuth, float distance, int index)
    {
        var root = new GameObject("Pine " + index);
        root.transform.SetParent(transform, false);
        root.transform.position = PositionOf(azimuth, distance);
        var size = 0.85f + 0.1f * (index % 4);

        Shape(PrimitiveType.Cylinder, "Trunk", root.transform, new Vector3(0f, size, 0f),
            new Vector3(0.4f * size, size, 0.4f * size), new Color32(0x6D, 0x4C, 0x41, 0xFF));
        var green = index % 2 == 0 ? new Color32(0x2E, 0x7D, 0x32, 0xFF) : new Color32(0x38, 0x8E, 0x3C, 0xFF);
        Shape(PrimitiveType.Sphere, "Canopy", root.transform, new Vector3(0f, 4.5f * size, 0f),
            new Vector3(2.6f * size, 5f * size, 2.6f * size), green);
    }

    // Low rounded hills beyond the horizon, half buried in the ground.
    private void BuildHills()
    {
        for (var i = 0; i < 12; i++)
        {
            var azimuth = i * 30f + (i % 3) * 7f;
            var distance = 1.7f + (i % 2) * 0.2f;
            var colour = i % 2 == 0 ? new Color32(0x9F, 0xB8, 0xAD, 0xFF) : new Color32(0x7F, 0xA3, 0x7A, 0xFF);
            var hill = Shape(PrimitiveType.Sphere, "Hill " + i, transform,
                PositionOf(azimuth, distance) + new Vector3(0f, -4f, 0f),
                new Vector3(55f, 30f, 45f), colour);
            hill.transform.rotation = Quaternion.Euler(0f, azimuth, 0f);
        }
    }
}
