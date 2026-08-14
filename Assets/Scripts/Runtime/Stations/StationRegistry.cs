using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Singleton that tracks all registered StationComponent instances.
    /// Provides queries for station discovery and phase-scoped access.
    /// </summary>
    public class StationRegistry : MonoBehaviour
    {
        public static StationRegistry Instance { get; private set; }

        private readonly Dictionary<System.Type, List<StationComponent>> stationsByType = new();
        private readonly List<StationComponent> allStations = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        /// <summary>
        /// Called by StationComponent to self-register.
        /// </summary>
        public void Register(StationComponent station)
        {
            if (station == null) return;

            // Prevent duplicate entries
            if (allStations.Contains(station)) return;

            var type = station.GetType();
            if (!stationsByType.TryGetValue(type, out var list))
            {
                list = new List<StationComponent>();
                stationsByType[type] = list;
            }

            list.Add(station);
            allStations.Add(station);
        }

        /// <summary>
        /// Called by StationComponent OnDestroy() to self-unregister.
        /// </summary>
        public void Unregister(StationComponent station)
        {
            if (station == null) return;

            var type = station.GetType();
            if (stationsByType.TryGetValue(type, out var list))
            {
                list.Remove(station);
                if (list.Count == 0) stationsByType.Remove(type);
            }
            allStations.Remove(station);
        }

        /// <summary>
        /// Gets all registered instances of a given station type.
        /// Safe against unregistered types.
        /// </summary>
        public IEnumerable<StationComponent> GetStationsOfType(System.Type type)
        {
            if (type == null) return Enumerable.Empty<StationComponent>();

            if (stationsByType.TryGetValue(type, out var list) && list != null)
            {
                return list;
            }

            return Enumerable.Empty<StationComponent>();
        }

        /// <summary>
        /// Gets all registered instances matching the station's concrete type.
        /// </summary>
        public IEnumerable<StationComponent> GetStationsOfType<T>() where T : StationComponent
        {
            return GetStationsOfType(typeof(T));
        }

        /// <summary>
        /// Gets all stations that are valid in the current phase.
        /// </summary>
        public IEnumerable<StationComponent> GetActiveStationsInCurrentPhase()
        {
            return allStations.FindAll(s => s != null && s.enabled && s.gameObject.activeInHierarchy);
        }

        /// <summary>
        /// Convenience: find the closest valid station to a target position.
        /// </summary>
        public StationComponent FindClosestValidStation(Vector3 worldPosition, float maxDistance = 10f)
        {
            StationComponent closest = null;
            float closestDist = maxDistance;

            foreach (var station in allStations)
            {
                if (station == null || !station.enabled || !station.gameObject.activeInHierarchy) continue;

                float dist = Vector3.Distance(worldPosition, station.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = station;
                }
            }

            return closest;
        }

        /// <summary>
        /// Gets all active, enabled, and unreserved stations of type T.
        /// </summary>
        public IEnumerable<T> GetAvailableStationsOfType<T>() where T : StationComponent
        {
            return GetStationsOfType<T>()
                .OfType<T>()
                .Where(s => s != null && s.enabled && s.gameObject.activeInHierarchy && !s.IsReserved);
        }

        /// <summary>
        /// Finds the closest active and unreserved station of type T to a target position.
        /// </summary>
        public T FindClosestAvailableStation<T>(Vector3 position, float maxDistance = 50f) where T : StationComponent
        {
            T closest = null;
            float closestDist = maxDistance;

            foreach (var station in GetAvailableStationsOfType<T>())
            {
                float dist = Vector3.Distance(position, station.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = station;
                }
            }

            return closest;
        }
    }
}
