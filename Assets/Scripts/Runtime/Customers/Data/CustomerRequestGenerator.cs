using System;
using Blocks.Gameplay.Stations;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;
using DomainCustomerGenerator = OpticalShop.Domain.Customers.CustomerGenerator;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Adapter projecting Domain CustomerGenerator &amp; Customer aggregates into scene CustomerRequest structs.
    /// Zero UnityEngine.Random calls; retires standalone SnellenTest, AccessoryPurchase, and FashionFrameOnly per GDD §6 &amp; WF-004.
    /// </summary>
    public static class CustomerRequestGenerator
    {
        public static CustomerRequest Generate(
            int reputationLevel,
            IRandomProvider randomProvider = null,
            ICatalogProvider catalogProvider = null,
            Func<string, int> getOnHandStock = null)
        {
            var gcr = GameCompositionRoot.Instance;
            IRandomProvider rng = randomProvider ?? gcr?.RandomProvider ?? new DefaultRandomProvider();
            ICatalogProvider catalog = catalogProvider ?? gcr?.CatalogProvider;
            IInventoryService inventory = gcr?.InventoryPort;
            PricingMatrix pricing = gcr?.PricingRepository?.GetPricingMatrix();

            Func<string, int> stockLookup = getOnHandStock;
            if (stockLookup == null && inventory != null)
            {
                stockLookup = id => inventory.GetOnHandQuantity(id);
            }

            DomainCustomer generated = DomainCustomerGenerator.GenerateCustomer(
                reputationLevel,
                rng,
                catalog,
                stockLookup);

            return CreateFromDomainCustomer(generated, pricing, inventory, catalog);
        }

        public static CustomerRequest CreateFromDomainCustomer(
            DomainCustomer customer,
            PricingMatrix pricing = null,
            IInventoryService inventory = null,
            ICatalogProvider catalog = null)
        {
            if (customer == null)
                return default;

            if (customer.IsRepairCustomer)
            {
                return CustomerRequest.CreateRepairJob(customer.OrderRequest.RepairTask);
            }

            if (!customer.OrderRequest.HasGeneratedOpticalOrder)
            {
                return CustomerRequest.CreatePendingOpticalOrder();
            }

            string frameId = customer.OrderRequest.FrameItemId;
            string lensId = customer.OrderRequest.LensItemId;

            EyeMeasurement targetOd = default;
            EyeMeasurement targetOs = default;
            bool requiresAstigmatism = false;

            if (customer.Prescription != null)
            {
                targetOd = new EyeMeasurement(
                    customer.Prescription.SphereOD,
                    customer.Prescription.CylinderOD,
                    customer.Prescription.AxisOD);
                targetOs = new EyeMeasurement(
                    customer.Prescription.SphereOS,
                    customer.Prescription.CylinderOS,
                    customer.Prescription.AxisOS);
                requiresAstigmatism = Math.Abs(customer.Prescription.CylinderOD) > 0.01f
                                   || Math.Abs(customer.Prescription.CylinderOS) > 0.01f;
            }

            CustomerRequest request = CustomerRequest.CreateFrameSale(
                frameId,
                lensId,
                targetOd,
                targetOs,
                requiresAstigmatism);

            if (inventory != null)
            {
                request.HasAllStock = inventory.GetOnHandQuantity(frameId) >= 1
                                   && inventory.GetOnHandQuantity(lensId) >= 1;
            }

            request.ExpectedRevenue = ResolveExpectedOpticalRevenue(
                frameId,
                lensId,
                customer.OrderRequest.ForceFairPrice,
                pricing,
                catalog);

            return request;
        }

        private static float ResolveExpectedOpticalRevenue(
            string frameId,
            string lensId,
            bool forceFairPrice,
            PricingMatrix pricing,
            ICatalogProvider catalog)
        {
            if (forceFairPrice)
            {
                decimal suggested = 0m;
                if (TryGetCatalogItem(frameId, catalog, out var frameItem))
                    suggested += frameItem.SuggestedRetail;
                if (TryGetCatalogItem(lensId, catalog, out var lensItem))
                    suggested += lensItem.SuggestedRetail;
                if (suggested > 0m)
                    return (float)suggested;
            }

            if (pricing != null)
            {
                return (float)(pricing.GetPrice(frameId) + pricing.GetPrice(lensId));
            }

            decimal fallback = 0m;
            if (TryGetCatalogItem(frameId, catalog, out var fItem))
                fallback += fItem.SuggestedRetail;
            if (TryGetCatalogItem(lensId, catalog, out var lItem))
                fallback += lItem.SuggestedRetail;
            return (float)fallback;
        }

        private static bool TryGetCatalogItem(string itemId, ICatalogProvider catalog, out ProductItem item)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                item = null;
                return false;
            }

            return catalog != null
                ? catalog.TryGetItem(itemId, out item)
                : CatalogRegistry.TryGetItem(itemId, out item);
        }
    }
}
