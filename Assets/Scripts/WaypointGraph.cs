using System.Collections.Generic;
using UnityEngine;

// Dosya: Assets/Scripts/WaypointGraph.cs
public class WaypointGraph : MonoBehaviour
{
    public LayerMask obstacleMask;         // Obstacle katmanı
    public float maxEdgeLength = 8f;       // bundan uzun kenar kurma
    [HideInInspector] public Waypoint[] nodes;

    [Header("Deney Aracı (9.1 & Ödev Görev 2)")]
    public Transform testFrom;             // TestBaslangic (6.5, 0.5, 13.5)
    public Transform testTo;               // TestHedef (17.5, 0.5, 9.5)
    public bool testHeuristic = true;      // false: Dijkstra

    void Awake() => BuildEdges();

    [ContextMenu("Kenarları Kur")]
    public void BuildEdges()
    {
        nodes = GetComponentsInChildren<Waypoint>(); // hiyerarşi sırasıyla: W0..W8, K1..K4
        int directedEdges = 0;

        foreach (Waypoint a in nodes)
        {
            a.neighbors.Clear();
            foreach (Waypoint b in nodes)
            {
                if (a == b) continue;
                float dist = Vector3.Distance(a.transform.position, b.transform.position);
                if (dist <= maxEdgeLength && CanSee(a.transform.position, b.transform.position))
                {
                    a.neighbors.Add(b);
                    directedEdges++;
                }
            }
        }

        Debug.Log($"[WaypointGraph] Düğüm: {nodes.Length} | Yönsüz Kenar: {directedEdges / 2}");
    }

    // İki nokta arasında engel yok mu? (3. haftadaki görüş hattı)
    public bool CanSee(Vector3 from, Vector3 to)
    {
        return !Physics.Linecast(from, to, obstacleMask);
    }

    // Bir konuma görünen en yakın düğüm
    public Waypoint Nearest(Vector3 pos)
    {
        Waypoint best = null;
        float bestDist = float.MaxValue;
        foreach (Waypoint w in nodes)
        {
            float d = Vector3.Distance(pos, w.transform.position);
            if (d < bestDist && CanSee(pos, w.transform.position))
            {
                best = w;
                bestDist = d;
            }
        }
        return best;
    }

    [ContextMenu("A* Testi")]
    public void TestPath()
    {
        if (testFrom == null || testTo == null)
        {
            Debug.LogWarning("testFrom ve testTo alanlarını atayın.");
            return;
        }

        BuildEdges();
        Waypoint s = Nearest(testFrom.position);
        Waypoint g = Nearest(testTo.position);
        var astar = new GraphAStar { useHeuristic = testHeuristic };
        List<Waypoint> p = (s != null && g != null) ? astar.FindPath(s, g) : null;
        if (p == null) { Debug.Log("Yol yok"); return; }

        // Uzunluk: başlangıç -> ilk düğüm + düğümler arası + son düğüm -> hedef
        float len = Vector3.Distance(testFrom.position, s.transform.position)
                  + Vector3.Distance(g.transform.position, testTo.position);
        for (int i = 1; i < p.Count; i++)
            len += Vector3.Distance(p[i - 1].transform.position, p[i].transform.position);

        string algo = testHeuristic ? "A*" : "Dijkstra";
        Debug.Log($"[{algo}] {string.Join(" → ", p.ConvertAll(w => w.name))} | " +
                  $"genişletilen: {astar.Expanded} | uzunluk: {len:F1} m");
    }
}
