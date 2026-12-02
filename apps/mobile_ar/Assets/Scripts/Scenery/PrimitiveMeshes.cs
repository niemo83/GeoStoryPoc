using System;
using System.Collections.Generic;
using UnityEngine;

// The three solid shapes the scenery is made of, built here at fixed sizes instead of
// being taken from Unity's own mesh files (whose sizes differ from the old primitives)
// or from CreatePrimitive (which adds a collider). They match Unity's primitives:
// a cube 1 across, a sphere 1 across, and a cylinder 1 across and 2 tall.
// Triangles run clockwise seen from outside, which is the side Unity draws.
public static class PrimitiveMeshes
{
    private const int SphereRings = 12;
    private const int Segments = 24;

    public static Mesh Create(PrimitiveType type)
    {
        switch (type)
        {
            case PrimitiveType.Cube:
                return Cube();
            case PrimitiveType.Sphere:
                return Sphere();
            case PrimitiveType.Cylinder:
                return Cylinder();
            default:
                throw new ArgumentException("No mesh for " + type);
        }
    }

    private static Mesh Cube()
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        var directions = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var normal in directions)
        {
            // Any direction along the face will do for the first side of the quad.
            var along = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up;
            var across = Vector3.Cross(normal, along);
            var first = vertices.Count;
            var centre = normal * 0.5f;
            vertices.Add(centre - along * 0.5f - across * 0.5f);
            vertices.Add(centre + along * 0.5f - across * 0.5f);
            vertices.Add(centre + along * 0.5f + across * 0.5f);
            vertices.Add(centre - along * 0.5f + across * 0.5f);
            for (var i = 0; i < 4; i++)
            {
                normals.Add(normal);
            }
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }
        return Build("Cube", vertices, normals, triangles);
    }

    private static Mesh Sphere()
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        for (var ring = 0; ring <= SphereRings; ring++)
        {
            var theta = Mathf.PI * ring / SphereRings;
            for (var segment = 0; segment <= Segments; segment++)
            {
                var phi = 2f * Mathf.PI * segment / Segments;
                var direction = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                vertices.Add(direction * 0.5f);
                normals.Add(direction);
            }
        }
        var row = Segments + 1;
        for (var ring = 0; ring < SphereRings; ring++)
        {
            for (var segment = 0; segment < Segments; segment++)
            {
                var a = ring * row + segment;
                var b = a + 1;
                var c = a + row;
                var d = c + 1;
                triangles.AddRange(new[] { a, b, d, a, d, c });
            }
        }
        return Build("Sphere", vertices, normals, triangles);
    }

    private static Mesh Cylinder()
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();

        // The side: a smooth tube from y = -1 to y = 1.
        for (var segment = 0; segment <= Segments; segment++)
        {
            var phi = 2f * Mathf.PI * segment / Segments;
            var direction = new Vector3(Mathf.Cos(phi), 0f, Mathf.Sin(phi));
            vertices.Add(direction * 0.5f + Vector3.up);
            vertices.Add(direction * 0.5f + Vector3.down);
            normals.Add(direction);
            normals.Add(direction);
        }
        for (var segment = 0; segment < Segments; segment++)
        {
            var topLeft = segment * 2;
            var bottomLeft = topLeft + 1;
            var topRight = topLeft + 2;
            var bottomRight = topLeft + 3;
            triangles.AddRange(new[] { topLeft, topRight, bottomRight, topLeft, bottomRight, bottomLeft });
        }

        // The two flat ends.
        foreach (var top in new[] { true, false })
        {
            var height = top ? 1f : -1f;
            var normal = top ? Vector3.up : Vector3.down;
            var centre = vertices.Count;
            vertices.Add(new Vector3(0f, height, 0f));
            normals.Add(normal);
            for (var segment = 0; segment <= Segments; segment++)
            {
                var phi = 2f * Mathf.PI * segment / Segments;
                vertices.Add(new Vector3(Mathf.Cos(phi) * 0.5f, height, Mathf.Sin(phi) * 0.5f));
                normals.Add(normal);
            }
            for (var segment = 0; segment < Segments; segment++)
            {
                var rim = centre + 1 + segment;
                triangles.AddRange(top
                    ? new[] { centre, rim + 1, rim }
                    : new[] { centre, rim, rim + 1 });
            }
        }
        return Build("Cylinder", vertices, normals, triangles);
    }

    private static Mesh Build(string name, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
