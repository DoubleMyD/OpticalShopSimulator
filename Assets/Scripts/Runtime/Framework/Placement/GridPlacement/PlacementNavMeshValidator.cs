using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations.LobbyChair;
using OpticalShop.Domain.Placement;
using UnityEngine;
using UnityEngine.AI;

namespace Blocks.Gameplay.Placement.GridPlacement
{
    /// <summary>
    /// Validates NavMesh reachability from the shop entrance to all required customer destinations
    /// (checkout counter, exam chair, waiting seats, exterior queue point, and optional repair bench)
    /// and ensures placed shelves/decorative fixtures carry carving Box NavMeshObstacles per GDD §§6 &amp; 20.8.
    /// </summary>
    public class PlacementNavMeshValidator : MonoBehaviour
    {
        public const float NavMeshSampleMaxDistance = 2.5f;
        public const float CorridorClearanceInflation = 0.45f;
        public const float BfsGridStep = GridPlacementMath.GridCellSize;
        private const int MaxBfsNodes = 4096;

        private readonly struct Obb2D
        {
            public readonly Vector2 Center;
            public readonly Vector2 AxisX;
            public readonly Vector2 AxisZ;
            public readonly float HalfX;
            public readonly float HalfZ;

            public Obb2D(Vector3 center, Quaternion rotation, Vector3 worldSize, float inflation)
            {
                Center = new Vector2(center.x, center.z);

                Vector3 r = rotation * Vector3.right;
                Vector2 rx = new Vector2(r.x, r.z);
                AxisX = rx.sqrMagnitude > 0.0001f ? rx.normalized : Vector2.right;

                Vector3 f = rotation * Vector3.forward;
                Vector2 fz = new Vector2(f.x, f.z);
                AxisZ = fz.sqrMagnitude > 0.0001f ? fz.normalized : new Vector2(-AxisX.y, AxisX.x);

                float safeX = Mathf.Max(0.25f, Mathf.Abs(worldSize.x));
                float safeZ = Mathf.Max(0.25f, Mathf.Abs(worldSize.z));
                HalfX = (safeX * 0.5f) + inflation;
                HalfZ = (safeZ * 0.5f) + inflation;
            }
        }

        [Header("Required Customer Destinations")]
        [SerializeField] private Transform shopEntrance;
        [SerializeField] private Transform checkoutCounter;
        [SerializeField] private Transform examChair;
        [SerializeField] private Transform[] waitingSeats;
        [SerializeField] private Transform exteriorQueuePoint;
        [SerializeField] private Transform repairBenchApproach;

        public Transform ShopEntrance => shopEntrance;
        public Transform CheckoutCounter => checkoutCounter;
        public Transform ExamChair => examChair;
        public Transform[] WaitingSeats => waitingSeats;
        public Transform ExteriorQueuePoint => exteriorQueuePoint;
        public Transform RepairBenchApproach => repairBenchApproach;

        public void ConfigureDestinations(
            Transform entrance,
            Transform counter,
            Transform exam,
            Transform[] seats,
            Transform queuePoint,
            Transform repairBench = null)
        {
            shopEntrance = entrance;
            checkoutCounter = counter;
            examChair = exam;
            waitingSeats = seats;
            exteriorQueuePoint = queuePoint;
            repairBenchApproach = repairBench;
        }

        public void ResolveSceneDefaults()
        {
            if (shopEntrance == null)
                shopEntrance = FindTransform("/SpawnPoints/CustomerSpawn_1");

            if (checkoutCounter == null)
                checkoutCounter = FindTransform("/DeskStation/AnchorPoints/DeskWaitPoint") ?? FindTransform("/DeskStation");

            if (examChair == null)
                examChair = FindTransform("/SnellenTestStation/Anchors/NpcApproachPos")
                    ?? FindTransform("/SnellenTestStation")
                    ?? FindTransform("/ExamChairStation/Anchors/NpcApproachPos")
                    ?? FindTransform("/ExamChairStation");

            if (exteriorQueuePoint == null)
                exteriorQueuePoint = FindTransform("/DeskStation/AnchorPoints/QueueMarker");

            if (repairBenchApproach == null)
                repairBenchApproach = FindTransform("/RepairWorkbenchStation/Anchors/ApproachPoint");

            if (waitingSeats == null || waitingSeats.Length == 0 || AllNull(waitingSeats))
            {
                var chairs = FindObjectsByType<LobbyChairStation>(FindObjectsInactive.Exclude);
                if (chairs != null && chairs.Length > 0)
                {
                    waitingSeats = new Transform[chairs.Length];
                    for (int i = 0; i < chairs.Length; i++)
                    {
                        waitingSeats[i] = chairs[i] != null ? chairs[i].transform : null;
                    }
                }
                else
                {
                    var fallbackChair = FindTransform("/Environment/Chair");
                    if (fallbackChair != null)
                        waitingSeats = new[] { fallbackChair };
                }
            }
        }

        public static NavMeshObstacle EnsureCarvingNavMeshObstacle(GameObject target, Vector3 fallbackWorldSize)
        {
            if (target == null)
                return null;

            var obstacle = target.GetComponentInChildren<NavMeshObstacle>(true);
            if (obstacle == null)
            {
                obstacle = target.AddComponent<NavMeshObstacle>();
                ComputeLocalBounds(target, fallbackWorldSize, out Vector3 localCenter, out Vector3 localSize);
                obstacle.center = localCenter;
                obstacle.size = localSize;
            }

            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            obstacle.carvingMoveThreshold = 0.05f;
            obstacle.carvingTimeToStationary = 0f;
            return obstacle;
        }

        public bool ValidateCurrentNavMeshReachability(out string blockedDestination)
        {
            ResolveSceneDefaults();

            if (!TrySampleEntrance(out Vector3 entrancePos))
            {
                blockedDestination = "Shop Entrance";
                return false;
            }

            var destinations = CollectDestinations();
            var path = new NavMeshPath();

            for (int i = 0; i < destinations.Count; i++)
            {
                var (label, target) = destinations[i];
                if (!NavMesh.SamplePosition(target.position, out NavMeshHit destHit, NavMeshSampleMaxDistance, NavMesh.AllAreas))
                {
                    blockedDestination = label;
                    return false;
                }

                bool ok = NavMesh.CalculatePath(entrancePos, destHit.position, NavMesh.AllAreas, path);
                if (!ok || path.status != NavMeshPathStatus.PathComplete)
                {
                    blockedDestination = label;
                    return false;
                }
            }

            blockedDestination = string.Empty;
            return true;
        }

        public bool ValidateCandidateReachability(
            Vector3 candidateCenter,
            Quaternion candidateRotation,
            Vector3 candidateWorldSize,
            out string blockedDestination)
        {
            ResolveSceneDefaults();

            if (!TrySampleEntrance(out Vector3 entrancePos))
            {
                blockedDestination = "Shop Entrance";
                return false;
            }

            var obb = new Obb2D(candidateCenter, candidateRotation, candidateWorldSize, CorridorClearanceInflation);
            if (IsPointInsideObb(entrancePos, obb))
            {
                blockedDestination = "Shop Entrance";
                return false;
            }

            var destinations = CollectDestinations();
            if (destinations.Count == 0)
            {
                blockedDestination = string.Empty;
                return true;
            }

            var path = new NavMeshPath();
            bool hasBounds = false;
            Vector3 boundsMin = Vector3.zero;
            Vector3 boundsMax = Vector3.zero;

            for (int i = 0; i < destinations.Count; i++)
            {
                var (label, target) = destinations[i];
                if (!NavMesh.SamplePosition(target.position, out NavMeshHit destHit, NavMeshSampleMaxDistance, NavMesh.AllAreas))
                {
                    blockedDestination = label;
                    return false;
                }

                if (IsPointInsideObb(destHit.position, obb))
                {
                    blockedDestination = label;
                    return false;
                }

                bool ok = NavMesh.CalculatePath(entrancePos, destHit.position, NavMesh.AllAreas, path);
                if (!ok || path.status != NavMeshPathStatus.PathComplete)
                {
                    blockedDestination = label;
                    return false;
                }

                if (!PathIntersectsObb(path.corners, obb))
                    continue;

                if (!hasBounds)
                {
                    ComputeNavMeshBounds(out boundsMin, out boundsMax);
                    hasBounds = true;
                }

                if (!HasDetourAroundObb(entrancePos, destHit.position, obb, boundsMin, boundsMax))
                {
                    blockedDestination = label;
                    return false;
                }
            }

            blockedDestination = string.Empty;
            return true;
        }

        private bool TrySampleEntrance(out Vector3 entranceNavPos)
        {
            if (shopEntrance != null
                && NavMesh.SamplePosition(shopEntrance.position, out NavMeshHit hit, NavMeshSampleMaxDistance, NavMesh.AllAreas))
            {
                entranceNavPos = hit.position;
                return true;
            }

            entranceNavPos = Vector3.zero;
            return false;
        }

        private List<(string label, Transform target)> CollectDestinations()
        {
            var list = new List<(string label, Transform target)>(8);
            if (checkoutCounter != null) list.Add(("Checkout Counter", checkoutCounter));
            if (examChair != null) list.Add(("Exam Chair", examChair));
            if (exteriorQueuePoint != null) list.Add(("Exterior Queue Point", exteriorQueuePoint));
            if (repairBenchApproach != null) list.Add(("Repair Bench", repairBenchApproach));

            if (waitingSeats != null)
            {
                for (int i = 0; i < waitingSeats.Length; i++)
                {
                    if (waitingSeats[i] != null)
                        list.Add(($"Waiting Seat {i + 1}", waitingSeats[i]));
                }
            }

            return list;
        }

        private static bool HasDetourAroundObb(
            Vector3 startPos,
            Vector3 destPos,
            Obb2D obb,
            Vector3 boundsMin,
            Vector3 boundsMax)
        {
            var queue = new Queue<Vector3>(128);
            var visited = new HashSet<long>();

            int startGx = GridPlacementMath.WorldToGridCell(startPos.x, BfsGridStep);
            int startGz = GridPlacementMath.WorldToGridCell(startPos.z, BfsGridStep);
            visited.Add(PackCell(startGx, startGz));
            queue.Enqueue(startPos);

            int minGx = GridPlacementMath.WorldToGridCell(boundsMin.x, BfsGridStep) - 1;
            int maxGx = GridPlacementMath.WorldToGridCell(boundsMax.x, BfsGridStep) + 1;
            int minGz = GridPlacementMath.WorldToGridCell(boundsMin.z, BfsGridStep) - 1;
            int maxGz = GridPlacementMath.WorldToGridCell(boundsMax.z, BfsGridStep) + 1;

            int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
            int[] dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

            int iterations = 0;
            while (queue.Count > 0 && iterations < MaxBfsNodes)
            {
                iterations++;
                Vector3 current = queue.Dequeue();

                float distSqToDest = SqrDistanceXZ(current, destPos);
                if (distSqToDest <= 1.25f * 1.25f
                    && !SegmentIntersectsObb(current, destPos, obb)
                    && !NavMesh.Raycast(current, destPos, out _, NavMesh.AllAreas))
                {
                    return true;
                }

                int currGx = GridPlacementMath.WorldToGridCell(current.x, BfsGridStep);
                int currGz = GridPlacementMath.WorldToGridCell(current.z, BfsGridStep);

                for (int dir = 0; dir < dx.Length; dir++)
                {
                    int nx = currGx + dx[dir];
                    int nz = currGz + dz[dir];
                    if (nx < minGx || nx > maxGx || nz < minGz || nz > maxGz)
                        continue;

                    long key = PackCell(nx, nz);
                    if (visited.Contains(key))
                        continue;

                    Vector3 probe = new Vector3(nx * BfsGridStep, current.y, nz * BfsGridStep);
                    if (!NavMesh.SamplePosition(probe, out NavMeshHit nHit, 0.35f, NavMesh.AllAreas))
                        continue;

                    if (SqrDistanceXZ(nHit.position, probe) > 0.35f * 0.35f)
                        continue;

                    if (IsPointInsideObb(nHit.position, obb))
                        continue;

                    if (SegmentIntersectsObb(current, nHit.position, obb))
                        continue;

                    if (NavMesh.Raycast(current, nHit.position, out _, NavMesh.AllAreas))
                        continue;

                    visited.Add(key);
                    queue.Enqueue(nHit.position);
                }
            }

            return false;
        }

        private static void ComputeNavMeshBounds(out Vector3 min, out Vector3 max)
        {
            var tri = NavMesh.CalculateTriangulation();
            if (tri.vertices == null || tri.vertices.Length == 0)
            {
                min = new Vector3(-20f, -5f, -20f);
                max = new Vector3(20f, 5f, 20f);
                return;
            }

            min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (int i = 0; i < tri.vertices.Length; i++)
            {
                min = Vector3.Min(min, tri.vertices[i]);
                max = Vector3.Max(max, tri.vertices[i]);
            }
        }

        private static bool PathIntersectsObb(Vector3[] corners, Obb2D obb)
        {
            if (corners == null || corners.Length == 0)
                return false;

            for (int i = 0; i < corners.Length; i++)
            {
                if (IsPointInsideObb(corners[i], obb))
                    return true;

                if (i + 1 < corners.Length && SegmentIntersectsObb(corners[i], corners[i + 1], obb))
                    return true;
            }

            return false;
        }

        private static bool IsPointInsideObb(Vector3 worldPoint, Obb2D obb)
        {
            Vector2 delta = new Vector2(worldPoint.x, worldPoint.z) - obb.Center;
            float localX = Vector2.Dot(delta, obb.AxisX);
            float localZ = Vector2.Dot(delta, obb.AxisZ);
            return Mathf.Abs(localX) <= obb.HalfX && Mathf.Abs(localZ) <= obb.HalfZ;
        }

        private static bool SegmentIntersectsObb(Vector3 worldA, Vector3 worldB, Obb2D obb)
        {
            Vector2 deltaA = new Vector2(worldA.x, worldA.z) - obb.Center;
            Vector2 deltaB = new Vector2(worldB.x, worldB.z) - obb.Center;

            Vector2 a = new Vector2(Vector2.Dot(deltaA, obb.AxisX), Vector2.Dot(deltaA, obb.AxisZ));
            Vector2 b = new Vector2(Vector2.Dot(deltaB, obb.AxisX), Vector2.Dot(deltaB, obb.AxisZ));
            Vector2 d = b - a;

            float tMin = 0f;
            float tMax = 1f;

            if (!ClipAxis(a.x, d.x, -obb.HalfX, obb.HalfX, ref tMin, ref tMax))
                return false;

            if (!ClipAxis(a.y, d.y, -obb.HalfZ, obb.HalfZ, ref tMin, ref tMax))
                return false;

            return tMin <= tMax;
        }

        private static bool ClipAxis(float origin, float dir, float minBound, float maxBound, ref float tMin, ref float tMax)
        {
            if (Mathf.Abs(dir) < 1e-6f)
                return origin >= minBound && origin <= maxBound;

            float inv = 1f / dir;
            float t1 = (minBound - origin) * inv;
            float t2 = (maxBound - origin) * inv;
            if (t1 > t2)
            {
                float tmp = t1;
                t1 = t2;
                t2 = tmp;
            }

            tMin = Mathf.Max(tMin, t1);
            tMax = Mathf.Min(tMax, t2);
            return tMin <= tMax;
        }

        private static long PackCell(int gx, int gz)
        {
            return ((long)gx << 32) ^ (uint)gz;
        }

        private static float SqrDistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return (dx * dx) + (dz * dz);
        }

        private static void ComputeLocalBounds(
            GameObject target,
            Vector3 fallbackWorldSize,
            out Vector3 localCenter,
            out Vector3 localSize)
        {
            var boxColliders = target.GetComponentsInChildren<BoxCollider>(true);
            bool hasBounds = false;
            Bounds localBounds = default;

            for (int i = 0; i < boxColliders.Length; i++)
            {
                var bc = boxColliders[i];
                if (bc == null || bc.isTrigger)
                    continue;

                Vector3 half = bc.size * 0.5f;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 worldCorner = bc.transform.TransformPoint(bc.center + Vector3.Scale(half, new Vector3(sx, sy, sz)));
                            Vector3 localCorner = target.transform.InverseTransformPoint(worldCorner);
                            if (!hasBounds)
                            {
                                localBounds = new Bounds(localCorner, Vector3.zero);
                                hasBounds = true;
                            }
                            else
                            {
                                localBounds.Encapsulate(localCorner);
                            }
                        }
                    }
                }
            }

            if (hasBounds)
            {
                localCenter = localBounds.center;
                localSize = new Vector3(
                    Mathf.Max(0.25f, localBounds.size.x),
                    Mathf.Max(0.5f, localBounds.size.y),
                    Mathf.Max(0.25f, localBounds.size.z));
                return;
            }

            Vector3 scale = target.transform.lossyScale;
            float invX = Mathf.Abs(scale.x) > 0.001f ? 1f / Mathf.Abs(scale.x) : 1f;
            float invY = Mathf.Abs(scale.y) > 0.001f ? 1f / Mathf.Abs(scale.y) : 1f;
            float invZ = Mathf.Abs(scale.z) > 0.001f ? 1f / Mathf.Abs(scale.z) : 1f;

            Vector3 safeFallback = new Vector3(
                Mathf.Max(0.25f, Mathf.Abs(fallbackWorldSize.x)),
                Mathf.Max(0.5f, Mathf.Abs(fallbackWorldSize.y)),
                Mathf.Max(0.25f, Mathf.Abs(fallbackWorldSize.z)));

            localSize = new Vector3(safeFallback.x * invX, safeFallback.y * invY, safeFallback.z * invZ);
            localCenter = new Vector3(0f, localSize.y * 0.5f, 0f);
        }

        private static Transform FindTransform(string hierarchyPath)
        {
            var go = GameObject.Find(hierarchyPath);
            return go != null ? go.transform : null;
        }

        private static bool AllNull(Transform[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null)
                    return false;
            }
            return true;
        }
    }
}
