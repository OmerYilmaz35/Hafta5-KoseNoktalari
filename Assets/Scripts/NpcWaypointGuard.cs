using System.Collections.Generic;
using UnityEngine;

// Dosya: Assets/Scripts/NpcWaypointGuard.cs
// Hafta 5 Ödevi: Görev 3 (Gidip gelme / pingPong modu) + Ek Görev (+10: Yol Yumuşatma)
public class NpcWaypointGuard : MonoBehaviour
{
    enum State { Patrol, Chase, Return }

    [Header("Sahne")]
    public WaypointGraph graph;
    public Transform player;
    public Waypoint[] patrolRoute; // devriye sırası: W0 ... W7 (Ping Pong testinde W0, W1, W2)

    [Header("Hareket ve Görüş")]
    public float patrolSpeed = 2f, chaseSpeed = 4f, arriveRadius = 0.2f;
    public float viewDistance = 10f, viewAngle = 120f, loseTime = 3f;

    [Header("Ödev Görev 3 — Gidip Gelme Modu")]
    public bool pingPong = false;  // true: 0 1 2 ... 7 6 5 ... 0 1 ..., false: döngü
    int patrolDir = 1;             // +1 ileri, -1 geri

    [Header("Ek Görev (+10) — Yol Yumuşatma")]
    public bool smoothPath = true;

    State state = State.Patrol;
    int patrolIndex;
    Waypoint heading;
    readonly GraphAStar astar = new();
    readonly List<Vector3> path = new();
    readonly List<Waypoint> pathNodes = new();
    int pathIndex;
    float lastSeenTime = -999f, replanTimer;

    void Update()
    {
        if (graph == null || player == null || patrolRoute == null || patrolRoute.Length == 0)
            return;

        bool sees = CanSeePlayer();
        if (sees) lastSeenTime = Time.time;

        if (state == State.Patrol)
        {
            if (sees) { state = State.Chase; replanTimer = 0f; return; }
            heading = patrolRoute[patrolIndex];
            if (MoveTo(heading.transform.position, patrolSpeed))
            {
                AdvancePatrolIndex();
            }
        }
        else if (state == State.Chase)
        {
            if (Time.time - lastSeenTime > loseTime) { StartReturn(); return; }
            replanTimer -= Time.deltaTime;
            if (replanTimer <= 0f) { PlanTo(player.position); replanTimer = 0.5f; }
            FollowPath(chaseSpeed);
        }
        else // State.Return
        {
            if (sees) { state = State.Chase; replanTimer = 0f; return; }
            if (FollowPath(patrolSpeed)) state = State.Patrol;
        }
    }

    /// <summary>
    /// Görev 3: pingPong açıkken 0 1 2 1 0 1 2..., kapalıyken klasik döngü modu.
    /// </summary>
    void AdvancePatrolIndex()
    {
        if (patrolRoute.Length <= 1) return;

        if (pingPong)
        {
            int next = patrolIndex + patrolDir;
            if (next < 0 || next >= patrolRoute.Length)
                patrolDir = -patrolDir;
            patrolIndex += patrolDir;
        }
        else
        {
            patrolIndex = (patrolIndex + 1) % patrolRoute.Length;
        }
    }

    bool CanSeePlayer()
    {
        Vector3 toPlayer = player.position - transform.position;
        if (toPlayer.magnitude > viewDistance) return false;
        if (Vector3.Angle(transform.forward, toPlayer) > viewAngle / 2f) return false;
        return graph.CanSee(transform.position, player.position);
    }

    void PlanTo(Vector3 target)
    {
        path.Clear();
        pathNodes.Clear();
        pathIndex = 0;

        if (!graph.CanSee(transform.position, target))
        {
            Waypoint start = heading != null ? heading : graph.Nearest(transform.position);
            Waypoint goal = graph.Nearest(target);
            List<Waypoint> nodes = (start != null && goal != null) ? astar.FindPath(start, goal) : null;
            if (nodes != null)
            {
                foreach (Waypoint w in nodes) { path.Add(w.transform.position); pathNodes.Add(w); }
                Debug.Log($"A*: {start.name} → {goal.name}, yol {nodes.Count} düğüm, {astar.Expanded} genişletildi");
            }
        }

        path.Add(target);
        pathNodes.Add(null);

        // Ek görev (+10): 7.2'deki yol yumuşatma — görülebilen en uzak noktaya atla, ara noktaları sil
        if (smoothPath && path.Count > 1)
            SmoothCurrentPath();

        heading = pathNodes.Count > 0 ? pathNodes[0] : null;
    }

    void SmoothCurrentPath()
    {
        var smoothedPts = new List<Vector3>();
        var smoothedNodes = new List<Waypoint>();

        Vector3 current = transform.position;
        int cursor = -1; // -1: NPC'nin kendi konumu

        while (cursor < path.Count - 1)
        {
            int furthest = cursor + 1;
            for (int j = path.Count - 1; j > cursor + 1; j--)
            {
                Vector3 a = new Vector3(current.x, transform.position.y, current.z);
                Vector3 b = new Vector3(path[j].x, transform.position.y, path[j].z);
                if (graph.CanSee(a, b))
                {
                    furthest = j;
                    break;
                }
            }

            smoothedPts.Add(path[furthest]);
            smoothedNodes.Add(pathNodes[furthest]);
            current = path[furthest];
            cursor = furthest;
        }

        path.Clear();
        path.AddRange(smoothedPts);
        pathNodes.Clear();
        pathNodes.AddRange(smoothedNodes);
    }

    void StartReturn()
    {
        int best = 0;
        for (int i = 1; i < patrolRoute.Length; i++)
            if (Dist(patrolRoute[i]) < Dist(patrolRoute[best])) best = i;
        patrolIndex = best;
        PlanTo(patrolRoute[best].transform.position);
        state = State.Return;
    }

    float Dist(Waypoint w) => Vector3.Distance(transform.position, w.transform.position);

    bool FollowPath(float speed)
    {
        if (pathIndex >= path.Count) return true;
        if (MoveTo(path[pathIndex], speed))
        {
            pathIndex++;
            heading = pathIndex < pathNodes.Count ? pathNodes[pathIndex] : null;
        }
        return pathIndex >= path.Count;
    }

    bool MoveTo(Vector3 target, float speed)
    {
        target.y = transform.position.y;
        Vector3 dir = target - transform.position;
        if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        return Vector3.Distance(transform.position, target) < arriveRadius;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = state == State.Chase ? Color.red : state == State.Return ? Color.yellow : Color.green;
        Gizmos.DrawRay(transform.position, transform.forward * viewDistance);

        if (state == State.Patrol && heading != null)
            Gizmos.DrawLine(transform.position, heading.transform.position);

        for (int i = pathIndex; i < path.Count; i++)
            Gizmos.DrawLine(i == pathIndex ? transform.position : path[i - 1], path[i]);
    }
}
