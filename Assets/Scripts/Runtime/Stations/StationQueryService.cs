using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Clean station-discovery service replacing the retired StationRegistry singleton
    /// (wayfinder 07). Plain C#, GCR-resolved — StationComponent self-registers here and
    /// the legacy consumers (NPCDispatchHandler, CustomerManager, CustomerQueue) query it.
    ///
    /// Lives next to StationComponent (same assembly) so the service can key on it; the
    /// non-generic IStationQuery surface (Adapters assembly) is what GameCompositionRoot
    /// exposes — Adapters cannot reference Blocks-side types.
    /// Lifecycle/reservation stay on StationComponent; the service only filters on IsReserved
    /// for "available" queries. No phase gating (rides 10), no events (02 rule).
    /// </summary>
    public class StationQueryService
    {
        private readonly Dictionary<Type, List<StationComponent>> _stationsByType = new();
        private readonly List<StationComponent> _allStations = new();

        /// <summary>Called by StationComponent to self-register.</summary>
        public void Register(StationComponent station)
        {
            if (station == null || _allStations.Contains(station)) return;

            var type = station.GetType();
            if (!_stationsByType.TryGetValue(type, out var list))
            {
                list = new List<StationComponent>();
                _stationsByType[type] = list;
            }

            list.Add(station);
            _allStations.Add(station);
        }

        /// <summary>Called by StationComponent OnDestroy to self-unregister.</summary>
        public void Unregister(StationComponent station)
        {
            if (station == null) return;

            var type = station.GetType();
            if (_stationsByType.TryGetValue(type, out var list))
            {
                list.Remove(station);
                if (list.Count == 0) _stationsByType.Remove(type);
            }
            _allStations.Remove(station);
        }

        /// <summary>All registered instances of a given station type.</summary>
        public IEnumerable<StationComponent> GetStationsOfType<T>() where T : StationComponent
        {
            return GetStationsOfType(typeof(T));
        }

        /// <summary>All registered instances of a given station type (non-generic).</summary>
        public IEnumerable<StationComponent> GetStationsOfType(Type type)
        {
            if (type != null && _stationsByType.TryGetValue(type, out var list))
                return list;
            return Enumerable.Empty<StationComponent>();
        }

        /// <summary>Active, enabled, unreserved stations of type T.</summary>
        public IEnumerable<T> GetAvailableStationsOfType<T>() where T : StationComponent
        {
            return GetStationsOfType<T>()
                .OfType<T>()
                .Where(s => s != null && s.enabled && s.gameObject.activeInHierarchy && !s.IsReserved);
        }

        /// <summary>Closest active, enabled, unreserved station of type T to a position.</summary>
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

        /// <summary>Closest active/enabled station of any type to a position (reservation-unfiltered).</summary>
        public StationComponent FindClosestValidStation(Vector3 worldPosition, float maxDistance = 10f)
        {
            StationComponent closest = null;
            float closestDist = maxDistance;

            foreach (var station in _allStations)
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

        /// <summary>Active/enabled stations (hierarchy filter — the registry's misnamed "phase" method).</summary>
        public IEnumerable<StationComponent> GetActiveStations()
        {
            return _allStations.FindAll(s => s != null && s.enabled && s.gameObject.activeInHierarchy);
        }
    }
}