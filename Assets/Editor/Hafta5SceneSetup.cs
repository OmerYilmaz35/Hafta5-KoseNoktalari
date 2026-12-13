#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Hafta5SceneSetup
{
    [MenuItem("Odev/Hafta 5 - Kose Noktalari Sahnesini Kur")]
    public static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        int obstacleLayer = EnsureLayer("Obstacle");

        GameObject alan = new GameObject("Alan");
        GameObject zemin = GameObject.CreatePrimitive(PrimitiveType.Plane);
        zemin.name = "Zemin";
        zemin.transform.SetParent(alan.transform);
        zemin.transform.position = new Vector3(10f, 0f, 10f);
        zemin.transform.localScale = new Vector3(2f, 1f, 2f);
        SetColor(zemin, new Color(0.85f, 0.85f, 0.85f));

        CreateWall("SirtDuvari", new Vector3(12.5f, 1f, 10f), new Vector3(1f, 2f, 10f), obstacleLayer, alan.transform);
        CreateWall("AltKol", new Vector3(9.5f, 1f, 5.5f), new Vector3(5f, 2f, 1f), obstacleLayer, alan.transform);
        CreateWall("UstKol", new Vector3(9.5f, 1f, 14.5f), new Vector3(5f, 2f, 1f), obstacleLayer, alan.transform);

        Physics.SyncTransforms();

        GameObject wpRoot = new GameObject("Waypoints");
        WaypointGraph graph = wpRoot.AddComponent<WaypointGraph>();
        graph.obstacleMask = 1 << obstacleLayer;
        graph.maxEdgeLength = 8f;

        (string name, Vector3 pos)[] pts =
        {
            ("W0", new Vector3(3f, 0.5f, 3f)),
            ("W1", new Vector3(10f, 0.5f, 3f)),
            ("W2", new Vector3(16f, 0.5f, 3f)),
            ("W3", new Vector3(16f, 0.5f, 10f)),
            ("W4", new Vector3(16f, 0.5f, 17f)),
            ("W5", new Vector3(10f, 0.5f, 17f)),
            ("W6", new Vector3(3f, 0.5f, 17f)),
            ("W7", new Vector3(3f, 0.5f, 10f)),
            ("W8", new Vector3(9f, 0.5f, 10f)),
            ("K1", new Vector3(6f, 0.5f, 4f)),
            ("K2", new Vector3(14f, 0.5f, 4f)),
            ("K3", new Vector3(14f, 0.5f, 16f)),
            ("K4", new Vector3(6f, 0.5f, 16f)),
        };

        Waypoint[] patrol = new Waypoint[8];
        List<GameObject> kObjs = new();
        for (int i = 0; i < pts.Length; i++)
        {
            GameObject go = new GameObject(pts[i].name);
            go.transform.SetParent(wpRoot.transform);
            go.transform.position = pts[i].pos;
            Waypoint wp = go.AddComponent<Waypoint>();
            if (i < 8) patrol[i] = wp;
            else kObjs.Add(go);
        }

        GameObject tFrom = new GameObject("TestBaslangic");
        tFrom.transform.position = new Vector3(6.5f, 0.5f, 13.5f);
        GameObject tTo = new GameObject("TestHedef");
        tTo.transform.position = new Vector3(17.5f, 0.5f, 9.5f);
        graph.testFrom = tFrom.transform;
        graph.testTo = tTo.transform;

        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.position = new Vector3(17.5f, 1f, 9.5f);
        SetColor(player, Color.blue);

        GameObject npc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        npc.name = "NPC";
        npc.transform.position = new Vector3(6.5f, 0.5f, 13.5f);
        SetColor(npc, Color.red);
        NpcWaypointGuard guard = npc.AddComponent<NpcWaypointGuard>();
        guard.graph = graph;
        guard.player = player.transform;
        guard.patrolRoute = patrol;

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.transform.position = new Vector3(10f, 25f, 10f);
            mainCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // Ölçüm 1: K1-K4 kapalı (9 düğüm)
        var sb = new StringBuilder();
        foreach (var k in kObjs) k.SetActive(false);
        MeasureGraph(graph, tFrom.transform.position, tTo.transform.position, "Halka (K1-K4 kapali)", sb);

        // Ölçüm 2: K1-K4 açık (13 düğüm)
        foreach (var k in kObjs) k.SetActive(true);
        MeasureGraph(graph, tFrom.transform.position, tTo.transform.position, "Halka + koseler (13 dugum)", sb);

        Directory.CreateDirectory("Screenshots");
        File.WriteAllText("Screenshots/results.txt", sb.ToString());

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Hafta5_KoseNoktalari.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Hafta5_KoseNoktalari.unity", true) };
        AssetDatabase.SaveAssets();

        if (mainCam != null)
            CaptureCamera(mainCam, "Screenshots/Hafta5_Sahne.png", 1280, 720);

        Debug.Log("[BATCH] Hafta 5 sahnesi ve ölçümleri tamamlandı:\n" + sb);
    }

    static void MeasureGraph(WaypointGraph graph, Vector3 from, Vector3 to, string label, StringBuilder sb)
    {
        graph.BuildEdges();
        int edgeCount = 0;
        foreach (var n in graph.nodes) edgeCount += n.neighbors.Count;
        edgeCount /= 2;

        Waypoint s = graph.Nearest(from);
        Waypoint g = graph.Nearest(to);

        var astar = new GraphAStar { useHeuristic = true };
        var pA = astar.FindPath(s, g);
        int expA = astar.Expanded;

        var dijk = new GraphAStar { useHeuristic = false };
        dijk.FindPath(s, g);
        int expD = dijk.Expanded;

        float len = Vector3.Distance(from, s.transform.position) + Vector3.Distance(g.transform.position, to);
        for (int i = 1; i < pA.Count; i++)
            len += Vector3.Distance(pA[i - 1].transform.position, pA[i].transform.position);

        string pathStr = string.Join(" → ", pA.ConvertAll(w => w.name));
        sb.AppendLine($"{label}|Nodes={graph.nodes.Length}|Edges={edgeCount}|Path={pathStr}|AStarExp={expA}|DijkExp={expD}|Len={len:F1}");
    }

    static void CreateWall(string name, Vector3 pos, Vector3 scale, int layer, Transform parent)
    {
        GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = name;
        w.transform.SetParent(parent);
        w.transform.position = pos;
        w.transform.localScale = scale;
        w.layer = layer;
        SetColor(w, new Color(0.25f, 0.3f, 0.38f));
    }

    static void SetColor(GameObject go, Color c)
    {
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        r.sharedMaterial = new Material(sh) { color = c };
    }

    static void CaptureCamera(Camera cam, string path, int w, int h)
    {
        RenderTexture rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static int EnsureLayer(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing != -1) return existing;
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty sp = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        return 0;
    }
}
#endif
