using System;
using GeoStory.Core;
using UnityEngine;

// Builds one object of a setting from plain shapes. Each kind is made at its standard
// size, with its feet on the ground at the origin, and then scaled by the placement's
// size. North is +Z and east is +X, as everywhere in the app. The layout, with the
// directions and distances, comes from GeoStory.Core.
public static class SpriteBuilder
{
    private const float WaterLevel = 0.05f;
    private const float LakeLevel = 0.04f;
    private const float TrailLevel = 0.03f;
    private const float WaterOuterMeters = 75f;
    private const float TrailLengthMeters = 50f;
    private const float TrailStartMeters = 2f;

    private static readonly uint[] PineGreens = { 0xFF388E3C, 0xFF2E7D32, 0xFF558B2F };
    private static readonly uint[] WallColours = { 0xFFFFE0B2, 0xFFFFF3E0, 0xFFB3E5FC, 0xFFF8BBD0 };
    private static readonly uint[] RoofColours = { 0xFFC62828, 0xFF5D4037, 0xFF455A64, 0xFFD84315 };
    private static readonly uint[] FlowerColours = { 0xFFF48FB1, 0xFFFFFFFF, 0xFFFFF176, 0xFFCE93D8 };

    private const uint Brown = 0xFF6D4C41;
    private const uint White = 0xFFFFFFFF;
    private const uint Red = 0xFFC62828;
    private const uint GlassBlue = 0xFF90CAF9;

    public static GameObject Build(ShapeFactory factory, Placement placement, Transform parent)
    {
        var root = new GameObject(placement.Kind.ToString());
        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3((float)placement.EastMeters, 0f, (float)placement.NorthMeters);
        var size = (float)placement.Size;
        var variant = placement.Variant;

        switch (placement.Kind)
        {
            case SpriteKind.Pine:
                Scale(root, size);
                Pine(factory, root.transform, variant);
                break;
            case SpriteKind.Cottage:
                Scale(root, size);
                Turn(root, variant);
                Cottage(factory, root.transform, variant);
                break;
            case SpriteKind.Windmill:
                Scale(root, size);
                Turn(root, variant * 7);
                Windmill(factory, root.transform, variant);
                break;
            case SpriteKind.Lighthouse:
                Scale(root, size);
                Lighthouse(factory, root.transform);
                break;
            case SpriteKind.Boat:
                Scale(root, size);
                Turn(root, variant);
                Boat(factory, root.transform);
                break;
            case SpriteKind.LookoutTower:
                Scale(root, size);
                Turn(root, variant);
                LookoutTower(factory, root.transform);
                break;
            case SpriteKind.ClockTower:
                Scale(root, size);
                Turn(root, variant);
                ClockTower(factory, root.transform);
                break;
            case SpriteKind.Fountain:
                Scale(root, size);
                Fountain(factory, root.transform);
                break;
            case SpriteKind.Flower:
                Scale(root, size);
                Flower(factory, root.transform, variant);
                break;
            case SpriteKind.Lake:
                Lake(factory, root, placement);
                break;
            case SpriteKind.Water:
                Water(factory, root, placement);
                break;
            case SpriteKind.Trail:
                Trail(factory, root, placement);
                break;
        }
        return root;
    }

    private static void Scale(GameObject root, float size)
    {
        root.transform.localScale = Vector3.one * size;
    }

    private static void Turn(GameObject root, int degrees)
    {
        root.transform.localRotation = Quaternion.Euler(0f, degrees % 360, 0f);
    }

    private static GameObject Part(ShapeFactory factory, PrimitiveType type, Transform parent,
        float x, float y, float z, float width, float height, float depth, uint colour)
    {
        return factory.Shape(type, type.ToString(), parent, new Vector3(x, y, z),
            new Vector3(width, height, depth), colour);
    }

    private static void Pine(ShapeFactory factory, Transform root, int variant)
    {
        Part(factory, PrimitiveType.Cylinder, root, 0f, 1f, 0f, 0.4f, 1f, 0.4f, Brown);
        Part(factory, PrimitiveType.Sphere, root, 0f, 4.5f, 0f, 2.6f, 5f, 2.6f, PineGreens[variant % PineGreens.Length]);
    }

    private static void Cottage(ShapeFactory factory, Transform root, int variant)
    {
        Part(factory, PrimitiveType.Cube, root, 0f, 1.2f, 0f, 4f, 2.4f, 4f, WallColours[variant % WallColours.Length]);
        // A cube turned 45 degrees looks like a roof. It is a hair shorter than the
        // walls so that only the top half of its diamond end shows, as a gable.
        var roof = Part(factory, PrimitiveType.Cube, root, 0f, 2.4f, 0f, 3.2f, 3.2f, 3.96f,
            RoofColours[(variant / 4) % RoofColours.Length]);
        roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Part(factory, PrimitiveType.Cube, root, 0f, 0.9f, 2.02f, 0.9f, 1.8f, 0.06f, Brown);
        Part(factory, PrimitiveType.Cube, root, -1.2f, 1.5f, 2.02f, 0.6f, 0.6f, 0.06f, GlassBlue);
        Part(factory, PrimitiveType.Cube, root, 1.2f, 1.5f, 2.02f, 0.6f, 0.6f, 0.06f, GlassBlue);
    }

    private static void Windmill(ShapeFactory factory, Transform root, int variant)
    {
        Part(factory, PrimitiveType.Cylinder, root, 0f, 3.5f, 0f, 3.2f, 3.5f, 3.2f, 0xFFD7CCC8);
        Part(factory, PrimitiveType.Sphere, root, 0f, 7f, 0f, 3.4f, 2.6f, 3.4f, 0xFF8D6E63);
        Part(factory, PrimitiveType.Cube, root, 0f, 0.9f, 1.62f, 0.9f, 1.8f, 0.1f, Brown);
        // The blades turn about the hub on the front of the cap, a quarter turn apart.
        var blades = new GameObject("Blades");
        blades.transform.SetParent(root, false);
        blades.transform.localPosition = new Vector3(0f, 6.4f, 2f);
        blades.transform.localRotation = Quaternion.Euler(0f, 0f, (variant % 8) * 22.5f);
        Part(factory, PrimitiveType.Cube, blades.transform, 0f, 0f, 0f, 0.5f, 9f, 0.12f, 0xFFF5F0E1);
        Part(factory, PrimitiveType.Cube, blades.transform, 0f, 0f, 0f, 9f, 0.5f, 0.12f, 0xFFF5F0E1);
        Part(factory, PrimitiveType.Sphere, blades.transform, 0f, 0f, 0.05f, 0.7f, 0.7f, 0.7f, 0xFF5D4037);
    }

    private static void Lighthouse(ShapeFactory factory, Transform root)
    {
        Part(factory, PrimitiveType.Cylinder, root, 0f, 6f, 0f, 2.4f, 6f, 2.4f, White);
        Part(factory, PrimitiveType.Cylinder, root, 0f, 4.2f, 0f, 2.5f, 0.6f, 2.5f, 0xFFE53935);
        Part(factory, PrimitiveType.Cylinder, root, 0f, 7.6f, 0f, 2.5f, 0.6f, 2.5f, 0xFFE53935);
        Part(factory, PrimitiveType.Cylinder, root, 0f, 12.7f, 0f, 1.6f, 0.7f, 1.6f, 0xFFFFF176);
        Part(factory, PrimitiveType.Sphere, root, 0f, 13.6f, 0f, 2.2f, 1.6f, 2.2f, 0xFFE53935);
    }

    private static void Boat(ShapeFactory factory, Transform root)
    {
        Part(factory, PrimitiveType.Cube, root, 0f, 0.45f, 0f, 1.6f, 0.9f, 5f, 0xFF8D6E63);
        Part(factory, PrimitiveType.Cylinder, root, 0f, 3.1f, 0f, 0.12f, 2.2f, 0.12f, 0xFF4E342E);
        Part(factory, PrimitiveType.Cube, root, 0f, 3.2f, -0.3f, 0.08f, 3.4f, 2.2f, White);
    }

    private static void LookoutTower(ShapeFactory factory, Transform root)
    {
        // Four legs, leaning in towards the top.
        foreach (var x in new[] { -1f, 1f })
        {
            foreach (var z in new[] { -1f, 1f })
            {
                var leg = Part(factory, PrimitiveType.Cylinder, root, x * 1.4f, 3.6f, z * 1.4f,
                    0.25f, 3.6f, 0.25f, 0xFF5D4037);
                leg.transform.localRotation = Quaternion.Euler(-z * 4f, 0f, x * 4f);
            }
        }
        Part(factory, PrimitiveType.Cube, root, 0f, 7.2f, 0f, 3.8f, 0.3f, 3.8f, 0xFF5D4037);
        Part(factory, PrimitiveType.Cube, root, 0f, 8.5f, 0f, 3f, 2.2f, 3f, 0xFF8D6E63);
        Part(factory, PrimitiveType.Cube, root, -0.7f, 8.6f, 1.52f, 0.7f, 0.6f, 0.06f, GlassBlue);
        Part(factory, PrimitiveType.Cube, root, 0.7f, 8.6f, 1.52f, 0.7f, 0.6f, 0.06f, GlassBlue);
        var roof = Part(factory, PrimitiveType.Cube, root, 0f, 9.6f, 0f, 2.7f, 2.7f, 3.5f, Red);
        roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Part(factory, PrimitiveType.Cylinder, root, 0f, 11.2f, 0f, 0.08f, 0.8f, 0.08f, 0xFF4E342E);
        Part(factory, PrimitiveType.Cube, root, 0.5f, 11.7f, 0f, 0.9f, 0.5f, 0.05f, 0xFFFFEB3B);
    }

    private static void ClockTower(ShapeFactory factory, Transform root)
    {
        Part(factory, PrimitiveType.Cube, root, 0f, 4.5f, 0f, 3f, 9f, 3f, 0xFFA1887F);
        Part(factory, PrimitiveType.Cube, root, 0f, 9f, 0f, 3.3f, 0.4f, 3.3f, 0xFF8D6E63);
        var roof = Part(factory, PrimitiveType.Cube, root, 0f, 9.2f, 0f, 2.8f, 2.8f, 3.4f, 0xFF6D4C41);
        roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        // A clock face on each of the four sides.
        for (var side = 0; side < 4; side++)
        {
            var face = new GameObject("Face " + side);
            face.transform.SetParent(root, false);
            face.transform.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
            var dial = Part(factory, PrimitiveType.Cylinder, face.transform, 0f, 7f, 1.52f, 2f, 0.03f, 2f, White);
            dial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(factory, PrimitiveType.Cube, face.transform, 0f, 7.35f, 1.56f, 0.1f, 0.7f, 0.05f, 0xFF3E2723);
            Part(factory, PrimitiveType.Cube, face.transform, 0.25f, 7f, 1.56f, 0.5f, 0.1f, 0.05f, 0xFF3E2723);
        }
    }

    private static void Fountain(ShapeFactory factory, Transform root)
    {
        Part(factory, PrimitiveType.Cylinder, root, 0f, 0.3f, 0f, 4.2f, 0.3f, 4.2f, 0xFFB0BEC5);
        Part(factory, PrimitiveType.Cylinder, root, 0f, 0.3f, 0f, 3.6f, 0.33f, 3.6f, 0xFF4FC3F7);
        Part(factory, PrimitiveType.Cylinder, root, 0f, 1.3f, 0f, 0.5f, 1f, 0.5f, 0xFFB0BEC5);
        Part(factory, PrimitiveType.Cylinder, root, 0f, 2.3f, 0f, 2f, 0.1f, 2f, 0xFFB0BEC5);
        Part(factory, PrimitiveType.Sphere, root, 0f, 2.9f, 0f, 0.8f, 1.4f, 0.8f, 0xFF81D4FA);
    }

    private static void Flower(ShapeFactory factory, Transform root, int variant)
    {
        Part(factory, PrimitiveType.Cylinder, root, 0f, 0.25f, 0f, 0.05f, 0.25f, 0.05f, 0xFF558B2F);
        Part(factory, PrimitiveType.Sphere, root, 0f, 0.55f, 0f, 0.22f, 0.22f, 0.22f, FlowerColours[variant % FlowerColours.Length]);
    }

    // A flat oval of water with a sandy rim. The long side runs across the line of sight.
    private static void Lake(ShapeFactory factory, GameObject root, Placement placement)
    {
        var length = ChordMeters(placement);
        root.transform.localPosition += new Vector3(0f, LakeLevel, 0f);
        root.transform.localRotation = Quaternion.Euler(0f, (float)placement.AzimuthDegrees, 0f);
        Part(factory, PrimitiveType.Cylinder, root.transform, 0f, -0.01f, 0f, length * 1.06f, 0.02f, length * 0.45f, 0xFFE6D5A8);
        Part(factory, PrimitiveType.Cylinder, root.transform, 0f, 0f, 0f, length, 0.02f, length * 0.42f, 0xFF4FA3D1);
    }

    // The water band: everything beyond the near edge, across the width of the view.
    private static void Water(ShapeFactory factory, GameObject root, Placement placement)
    {
        root.transform.localPosition = new Vector3(0f, WaterLevel, 0f);
        var inner = (float)(placement.Distance * Placement.HorizonMeters);
        var mesh = Sector(inner, WaterOuterMeters, (float)placement.AzimuthDegrees, (float)placement.WidthDegrees);
        factory.Shape(mesh, "Water", root.transform, Vector3.zero, Vector3.one, 0xFF4FB3E8);
        factory.Own(mesh);
    }

    private static void Trail(ShapeFactory factory, GameObject root, Placement placement)
    {
        // About 0.2 m for each degree of the view it covers in the Flutter app.
        var width = (float)placement.WidthDegrees * 0.2f;
        var azimuth = (float)placement.AzimuthDegrees;
        var middle = TrailStartMeters + TrailLengthMeters / 2f;
        root.transform.localPosition = new Vector3(0f, TrailLevel, 0f);
        var strip = Part(factory, PrimitiveType.Cube, root.transform,
            Mathf.Sin(azimuth * Mathf.Deg2Rad) * middle, 0f, Mathf.Cos(azimuth * Mathf.Deg2Rad) * middle,
            width, 0.02f, TrailLengthMeters, 0xFFE6CFA0);
        strip.transform.localRotation = Quaternion.Euler(0f, azimuth, 0f);
    }

    // The width of a lake in metres: the straight line across the stretch of view it covers.
    private static float ChordMeters(Placement placement)
    {
        var radius = (float)(placement.Distance * Placement.HorizonMeters);
        var halfAngle = (float)Math.Min(placement.WidthDegrees, 170.0) / 2f * Mathf.Deg2Rad;
        return 2f * radius * Mathf.Sin(halfAngle);
    }

    // A flat ring segment between two distances, centred on a compass direction.
    private static Mesh Sector(float innerMeters, float outerMeters, float centreDegrees, float widthDegrees)
    {
        const float StepDegrees = 5f;
        var steps = Mathf.Max(1, Mathf.CeilToInt(widthDegrees / StepDegrees));
        var vertices = new Vector3[(steps + 1) * 2];
        var normals = new Vector3[vertices.Length];
        for (var i = 0; i <= steps; i++)
        {
            var angle = (centreDegrees - widthDegrees / 2f + widthDegrees * i / steps) * Mathf.Deg2Rad;
            var direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            vertices[i * 2] = direction * innerMeters;
            vertices[i * 2 + 1] = direction * outerMeters;
        }
        for (var i = 0; i < normals.Length; i++)
        {
            normals[i] = Vector3.up;
        }
        var triangles = new int[steps * 6];
        for (var i = 0; i < steps; i++)
        {
            var inner = i * 2;
            var outer = inner + 1;
            var nextInner = inner + 2;
            var nextOuter = inner + 3;
            // Clockwise seen from above, which is the side Unity draws.
            triangles[i * 6] = inner;
            triangles[i * 6 + 1] = outer;
            triangles[i * 6 + 2] = nextOuter;
            triangles[i * 6 + 3] = inner;
            triangles[i * 6 + 4] = nextOuter;
            triangles[i * 6 + 5] = nextInner;
        }
        var mesh = new Mesh { name = "Water sector" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }
}
