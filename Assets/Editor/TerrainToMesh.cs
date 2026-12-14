using UnityEditor;
using UnityEngine;

public class TerrainToMesh
{
    [MenuItem("Tools/Convert Terrain to Mesh")]
    static void Convert()
    {
        Terrain terrain = Selection.activeGameObject?.GetComponent<Terrain>();
        if (terrain == null)
        {
            Debug.LogError("Please select a Terrain object in the Hierarchy first.");
            return;
        }

        TerrainData data = terrain.terrainData;
        int w = data.heightmapResolution;
        int h = data.heightmapResolution;
        Vector3 size = data.size;

        // Reduce resolution slightly so the mesh stays fast and under Unity's vertex limit
        int step = Mathf.Max(1, w / 128);
        int vertW = (w - 1) / step + 1;
        int vertH = (h - 1) / step + 1;

        Vector3[] vertices = new Vector3[vertW * vertH];
        Vector2[] uvs = new Vector2[vertW * vertH];
        int[] triangles = new int[(vertW - 1) * (vertH - 1) * 6];

        float[,] heights = data.GetHeights(0, 0, w, h);

        for (int y = 0; y < vertH; y++)
        {
            for (int x = 0; x < vertW; x++)
            {
                int hx = Mathf.Min(x * step, w - 1);
                int hy = Mathf.Min(y * step, h - 1);
                int i = y * vertW + x;

                vertices[i] = new Vector3(
                    (float)hx / (w - 1) * size.x,
                    heights[hy, hx] * size.y,
                    (float)hy / (h - 1) * size.z
                );
                uvs[i] = new Vector2((float)hx / (w - 1), (float)hy / (h - 1));
            }
        }

        int t = 0;
        for (int y = 0; y < vertH - 1; y++)
        {
            for (int x = 0; x < vertW - 1; x++)
            {
                int i = y * vertW + x;
                triangles[t++] = i;
                triangles[t++] = i + vertW;
                triangles[t++] = i + 1;

                triangles[t++] = i + 1;
                triangles[t++] = i + vertW;
                triangles[t++] = i + vertW + 1;
            }
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        GameObject go = new GameObject(terrain.name + "_Mesh");
        go.transform.position = terrain.transform.position;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = terrain.materialTemplate;

        Selection.activeGameObject = go;
    }
}