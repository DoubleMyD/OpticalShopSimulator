using System;
using System.Collections.Generic;

namespace OpticalShop.Domain.Customers
{
    public enum ShopResourceType
    {
        Counter,
        ExamChair,
        WaitingSeat
    }

    public enum CustomerOccupancyLocation
    {
        None,
        ExteriorQueue,
        InteriorStandAside,
        Counter,
        ExamChair,
        WaitingSeat
    }

    /// <summary>
    /// Tracks dynamic StoreCap (4 -&gt; 6 -&gt; 8 via purchased seating expansions), FIFO exterior overflow queue,
    /// exclusive station resources (1 Counter, 1 Exam Chair, 2/4/6 Waiting Seats), and interior stand-aside waiting
    /// per Master GDD §6 &amp; Decision D10.
    /// </summary>
    public class ShopCapacityTracker
    {
        public const int BASE_STORE_CAP = 4;
        public const int SEATS_PER_EXPANSION = 2;
        public const int MAX_SEATING_EXPANSIONS = 2;
        public const int BASE_WAITING_SEATS = 2;
        public const int COUNTER_CAPACITY = 1;
        public const int EXAM_CHAIR_CAPACITY = 1;

        private readonly HashSet<Guid> _interiorCustomers = new HashSet<Guid>();
        private readonly List<Guid> _exteriorQueue = new List<Guid>();
        private readonly List<Guid> _waitingSeatOccupants = new List<Guid>();
        private readonly Dictionary<Guid, CustomerStateId?> _standAsideTargets = new Dictionary<Guid, CustomerStateId?>();

        public int PurchasedSeatingExpansions { get; private set; }
        public int StoreCap => BASE_STORE_CAP + (SEATS_PER_EXPANSION * PurchasedSeatingExpansions);
        public int WaitingSeatCapacity => BASE_WAITING_SEATS + (SEATS_PER_EXPANSION * PurchasedSeatingExpansions);

        public int InteriorCount => _interiorCustomers.Count;
        public int ExteriorQueueCount => _exteriorQueue.Count;
        public int AvailableInteriorSlots => Math.Max(0, StoreCap - _interiorCustomers.Count);

        public Guid? CounterOccupantId { get; private set; }
        public Guid? ExamChairOccupantId { get; private set; }
        public IReadOnlyList<Guid> ExteriorQueue => _exteriorQueue;
        public IReadOnlyList<Guid> WaitingSeatOccupants => _waitingSeatOccupants;

        public ShopCapacityTracker(int purchasedSeatingExpansions = 0)
        {
            PurchasedSeatingExpansions = ClampExpansions(purchasedSeatingExpansions);
        }

        public static int CalculateStoreCap(int purchasedSeatingExpansions)
        {
            return BASE_STORE_CAP + (SEATS_PER_EXPANSION * ClampExpansions(purchasedSeatingExpansions));
        }

        /// <summary>
        /// Updates purchased seating expansions (0..2) and admits FIFO exterior customers into newly opened slots.
        /// </summary>
        public IReadOnlyList<Guid> SetPurchasedSeatingExpansions(int expansions)
        {
            PurchasedSeatingExpansions = ClampExpansions(expansions);
            var promoted = new List<Guid>();

            while (_interiorCustomers.Count < StoreCap && _exteriorQueue.Count > 0)
            {
                Guid nextId = _exteriorQueue[0];
                _exteriorQueue.RemoveAt(0);
                _interiorCustomers.Add(nextId);
                _standAsideTargets[nextId] = CustomerStateId.LobbyQueuing;
                promoted.Add(nextId);
            }

            return promoted;
        }

        /// <summary>
        /// Admits a newly spawned customer inside if InteriorCount &lt; StoreCap,
        /// otherwise appends them to the FIFO exterior queue.
        /// </summary>
        public CustomerOccupancyLocation RegisterArrival(Guid customerId)
        {
            if (customerId == Guid.Empty)
                return CustomerOccupancyLocation.None;

            if (_interiorCustomers.Contains(customerId))
                return GetCustomerLocation(customerId);

            if (_exteriorQueue.Contains(customerId))
                return CustomerOccupancyLocation.ExteriorQueue;

            if (_interiorCustomers.Count < StoreCap)
            {
                _interiorCustomers.Add(customerId);
                _standAsideTargets[customerId] = CustomerStateId.LobbyQueuing;
                return CustomerOccupancyLocation.InteriorStandAside;
            }

            _exteriorQueue.Add(customerId);
            return CustomerOccupancyLocation.ExteriorQueue;
        }

        /// <summary>
        /// Attempts to acquire an exclusive interior station resource.
        /// Releases any previously held resource first to avoid deadlocks; if the requested resource is occupied,
        /// places the customer in interior stand-aside waiting while keeping their desired target state.
        /// </summary>
        public bool TryAcquireResource(Guid customerId, ShopResourceType resource, CustomerStateId? desiredTargetState = null)
        {
            if (!_interiorCustomers.Contains(customerId))
                return false;

            if (IsHoldingResource(customerId, resource))
            {
                _standAsideTargets.Remove(customerId);
                return true;
            }

            ReleaseExclusiveResourceOnly(customerId);

            switch (resource)
            {
                case ShopResourceType.Counter:
                    if (CounterOccupantId == null)
                    {
                        CounterOccupantId = customerId;
                        _standAsideTargets.Remove(customerId);
                        return true;
                    }
                    break;

                case ShopResourceType.ExamChair:
                    if (ExamChairOccupantId == null)
                    {
                        ExamChairOccupantId = customerId;
                        _standAsideTargets.Remove(customerId);
                        return true;
                    }
                    break;

                case ShopResourceType.WaitingSeat:
                    if (_waitingSeatOccupants.Count < WaitingSeatCapacity)
                    {
                        _waitingSeatOccupants.Add(customerId);
                        _standAsideTargets.Remove(customerId);
                        return true;
                    }
                    break;
            }

            _standAsideTargets[customerId] = desiredTargetState;
            return false;
        }

        public void ReleaseResource(Guid customerId)
        {
            if (!_interiorCustomers.Contains(customerId))
                return;

            ReleaseExclusiveResourceOnly(customerId);
            if (!_standAsideTargets.ContainsKey(customerId))
            {
                _standAsideTargets[customerId] = CustomerStateId.LobbyQueuing;
            }
        }

        /// <summary>
        /// Removes a departing customer from the shop or exterior queue and promotes the next
        /// exterior FIFO customer if an interior pool slot opens.
        /// </summary>
        public Guid? ReleaseCustomer(Guid customerId)
        {
            if (_exteriorQueue.Remove(customerId))
                return null;

            if (!_interiorCustomers.Remove(customerId))
                return null;

            ReleaseExclusiveResourceOnly(customerId);
            _standAsideTargets.Remove(customerId);

            if (_interiorCustomers.Count < StoreCap && _exteriorQueue.Count > 0)
            {
                Guid promotedId = _exteriorQueue[0];
                _exteriorQueue.RemoveAt(0);
                _interiorCustomers.Add(promotedId);
                _standAsideTargets[promotedId] = CustomerStateId.LobbyQueuing;
                return promotedId;
            }

            return null;
        }

        public CustomerOccupancyLocation GetCustomerLocation(Guid customerId)
        {
            if (_exteriorQueue.Contains(customerId))
                return CustomerOccupancyLocation.ExteriorQueue;

            if (!_interiorCustomers.Contains(customerId))
                return CustomerOccupancyLocation.None;

            if (CounterOccupantId == customerId)
                return CustomerOccupancyLocation.Counter;

            if (ExamChairOccupantId == customerId)
                return CustomerOccupancyLocation.ExamChair;

            if (_waitingSeatOccupants.Contains(customerId))
                return CustomerOccupancyLocation.WaitingSeat;

            return CustomerOccupancyLocation.InteriorStandAside;
        }

        public bool TryGetStandAsideTarget(Guid customerId, out CustomerStateId? desiredTargetState)
        {
            return _standAsideTargets.TryGetValue(customerId, out desiredTargetState);
        }

        private bool IsHoldingResource(Guid customerId, ShopResourceType resource)
        {
            switch (resource)
            {
                case ShopResourceType.Counter:
                    return CounterOccupantId == customerId;
                case ShopResourceType.ExamChair:
                    return ExamChairOccupantId == customerId;
                case ShopResourceType.WaitingSeat:
                    return _waitingSeatOccupants.Contains(customerId);
                default:
                    return false;
            }
        }

        private void ReleaseExclusiveResourceOnly(Guid customerId)
        {
            if (CounterOccupantId == customerId)
                CounterOccupantId = null;

            if (ExamChairOccupantId == customerId)
                ExamChairOccupantId = null;

            _waitingSeatOccupants.Remove(customerId);
        }

        private static int ClampExpansions(int expansions)
        {
            return Math.Max(0, Math.Min(MAX_SEATING_EXPANSIONS, expansions));
        }
    }
}
