using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Economy
{
    public class ItemOrderedDomainEvent : IDomainEvent
    {
        public string ProductId { get; }
        public int Quantity { get; }
        public decimal TotalCost { get; }
        public bool IsOnCredit { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public ItemOrderedDomainEvent(string productId, int quantity, decimal totalCost, bool isOnCredit)
        {
            ProductId = productId;
            Quantity = quantity;
            TotalCost = totalCost;
            IsOnCredit = isOnCredit;
        }
    }

    public class DeliveryArrivedDomainEvent : IDomainEvent
    {
        public int BoxCount { get; }
        public int TotalItemsCount { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public DeliveryArrivedDomainEvent(int boxCount, int totalItemsCount)
        {
            BoxCount = boxCount;
            TotalItemsCount = totalItemsCount;
        }
    }

    public class ItemPlacedOnShelfDomainEvent : IDomainEvent
    {
        public string ProductId { get; }
        public int SlotIndex { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public ItemPlacedOnShelfDomainEvent(string productId, int slotIndex)
        {
            ProductId = productId;
            SlotIndex = slotIndex;
        }
    }
}
