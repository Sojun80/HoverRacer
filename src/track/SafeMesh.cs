using Godot;

namespace HoverRacer
{
    /// <summary>
    /// Adds a surface to a mesh. Use this and never ArrayMesh.AddSurfaceFromArrays by itself: C# may clean up the lists
    /// handed to the engine, and those Godot makes up for what's left out, while the engine still reads them, and then the
    /// whole game stops (build 29, flipping through the cars in the menu). Here all three are ours and stay until it's done.
    /// </summary>
    public static class SafeMesh
    {
        public static void Add(ArrayMesh mesh, Vector3[] points, Vector3[] normals, Color[] colors)
        {
            using var arrays = new Godot.Collections.Array();
            var blends = new Godot.Collections.Array<Godot.Collections.Array>();
            using var inside = (Godot.Collections.Array)blends;
            using var lods = new Godot.Collections.Dictionary();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = points;
            if (normals != null) arrays[(int)Mesh.ArrayType.Normal] = normals;
            arrays[(int)Mesh.ArrayType.Color] = colors;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, blends, lods);
        }
    }
}
