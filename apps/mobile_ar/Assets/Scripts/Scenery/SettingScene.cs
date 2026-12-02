using GeoStory.Core;
using UnityEngine;

// The scenery around the viewer, drawn from plain shapes. Show builds the setting
// for a square: the ground, the ring of hills and every object the layout names,
// laid out like the Flutter look-around view. The middle of the square is the
// origin, north is +Z and east is +X, and the horizon is 50 m away.
public class SettingScene : MonoBehaviour
{
    private const float EyeHeight = 1.6f;
    private const int HillCount = 12;
    private const float GroundHalfMeters = 150f;

    // Referenced from the scene so the build keeps its shader (see ShapeFactory).
    public Material shapeMaterial;

    private Camera viewCamera;
    private ShapeFactory factory;
    private GameObject current;

    public SceneSetting Setting { get; private set; }

    public int Seed { get; private set; }

    private void Start()
    {
        viewCamera = Camera.main;
        if (viewCamera != null)
        {
            viewCamera.transform.position = new Vector3(0f, EyeHeight, 0f);
        }
        if (current == null)
        {
            Show(SceneSetting.LakesideVillage, 0);
        }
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

    // Replaces whatever is showing. The same setting and seed always look the same.
    public void Show(SceneSetting setting, int seed)
    {
        if (factory == null)
        {
            factory = new ShapeFactory(shapeMaterial);
        }
        if (current != null)
        {
            current.SetActive(false);
            Destroy(current);
            factory.ReleaseMeshes();
        }

        Setting = setting;
        Seed = seed;
        var layout = SettingLayouts.For(setting, seed);
        current = new GameObject("Setting " + setting);
        current.transform.SetParent(transform, false);

        BuildGround(layout);
        BuildHills(layout);
        foreach (var placement in layout.Placements)
        {
            SpriteBuilder.Build(factory, placement, current.transform);
        }
    }

    private void BuildGround(SettingLayout layout)
    {
        // The Flutter ground fades from one colour at the horizon to another beside
        // the viewer. Flat ground gets the colour in between.
        var top = ShapeFactory.ToColor(layout.GroundTop);
        var bottom = ShapeFactory.ToColor(layout.GroundBottom);
        var middle = Color32.Lerp(top, bottom, 0.5f);
        var argb = (uint)(middle.a << 24 | middle.r << 16 | middle.g << 8 | middle.b);
        // Built here because Unity's own plane mesh is not laid out like the old
        // primitive one, and it came out facing away.
        var mesh = FlatSquare(GroundHalfMeters);
        factory.Shape(mesh, "Ground", current.transform, Vector3.zero, Vector3.one, argb);
        factory.Own(mesh);
    }

    // A flat square at ground level, seen from above.
    private static Mesh FlatSquare(float halfMeters)
    {
        var mesh = new Mesh { name = "Ground" };
        mesh.vertices = new[]
        {
            new Vector3(-halfMeters, 0f, -halfMeters), new Vector3(-halfMeters, 0f, halfMeters),
            new Vector3(halfMeters, 0f, halfMeters), new Vector3(halfMeters, 0f, -halfMeters),
        };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        // Clockwise seen from above, which is the side Unity draws.
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }

    // Low rounded hills beyond the horizon, half buried in the ground. The near row
    // and the far row take the two hill colours of the setting.
    private void BuildHills(SettingLayout layout)
    {
        var height = (float)(layout.HillHeight / 0.1);
        for (var i = 0; i < HillCount; i++)
        {
            var azimuth = i * 30f + (i % 3) * 7f + (float)layout.HillPhaseDegrees;
            var near = i % 2 == 0;
            var radians = azimuth * Mathf.Deg2Rad;
            var metres = (near ? 1.7f : 1.9f) * (float)Placement.HorizonMeters;
            var hill = factory.Shape(PrimitiveType.Sphere, "Hill " + i, current.transform,
                new Vector3(Mathf.Sin(radians) * metres, -4f * height, Mathf.Cos(radians) * metres),
                new Vector3(55f, 30f * height, 45f), near ? layout.NearHills : layout.FarHills);
            hill.transform.rotation = Quaternion.Euler(0f, azimuth, 0f);
        }
    }
}
