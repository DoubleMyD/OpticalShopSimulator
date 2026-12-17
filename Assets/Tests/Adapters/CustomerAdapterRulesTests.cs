using System;
using System.Collections.Generic;
using Blocks.Gameplay.Customers;
using NUnit.Framework;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using DomainCustomerPatience = OpticalShop.Domain.Customers.CustomerPatience;

namespace OpticalShop.Adapters.Tests
{
    public class CustomerAdapterRulesTests
    {
        [SetUp]
        public void SetUp()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [Test]
        public void Given_PatienceDecayCalculator_When_EvaluatedAcrossStates_Then_MatchesGddSection6RatesAndMultipliers()
        {
            // Constants match Domain CustomerPatience (no legacy 2.0x standing or 1.5x graffiti drift)
            Assert.AreEqual(DomainCustomerPatience.SEATED_DECAY_RATE, PatienceDecayCalculator.SeatedDecayRate, 0.0001f);
            Assert.AreEqual(1.25f, PatienceDecayCalculator.GraffitiPenaltyMultiplier, 0.0001f);
            Assert.AreEqual(1.20f, PatienceDecayCalculator.BlockedLaneMultiplier, 0.0001f);
            Assert.AreEqual(2.00f, PatienceDecayCalculator.ClosingTimeAcceleratedMultiplier, 0.0001f);

            // Standing uses archetype base rate directly (1.4 / 2.0 / 2.8 u/s)
            Assert.AreEqual(1.4f, PatienceDecayCalculator.CalculateDecayRate(1.4f, isSeated: false, hasGraffiti: false), 0.0001f);
            Assert.AreEqual(2.0f, PatienceDecayCalculator.CalculateDecayRate(2.0f, isSeated: false, hasGraffiti: false), 0.0001f);
            Assert.AreEqual(2.8f, PatienceDecayCalculator.CalculateDecayRate(2.8f, isSeated: false, hasGraffiti: false), 0.0001f);

            // Seated always uses 1.0 u/s regardless of archetype base rate
            Assert.AreEqual(1.0f, PatienceDecayCalculator.CalculateDecayRate(2.8f, isSeated: true, hasGraffiti: false), 0.0001f);

            // Multiplicative stack: 1.0 * 1.25 * 1.20 * 2.00 = 3.00 u/s
            Assert.AreEqual(
                3.00f,
                PatienceDecayCalculator.CalculateDecayRate(
                    2.8f,
                    isSeated: true,
                    hasGraffiti: true,
                    hasBlockedLanes: true,
                    isClosingGrace: true),
                0.0001f);

            // Cutter freeze overrides all active modifiers to 0
            Assert.AreEqual(
                0f,
                PatienceDecayCalculator.CalculateDecayRate(
                    2.8f,
                    isSeated: true,
                    hasGraffiti: true,
                    hasBlockedLanes: true,
                    isClosingGrace: true,
                    isFrozen: true),
                0.0001f);
        }

        [Test]
        public void Given_CustomerRequestGenerator_When_SampledDeterministically_Then_RetiresLegacyTypesEnforcesLv1RepairExclusionAndProfessionalLensTier()
        {
            var catalog = InMemoryCatalogProvider.CreateDefault();
            var rng = new DefaultRandomProvider(2026);

            for (int i = 0; i < 60; i++)
            {
                var req = CustomerRequestGenerator.Generate(
                    reputationLevel: 1,
                    randomProvider: rng,
                    catalogProvider: catalog);

                Assert.IsTrue(
                    req.Type == RequestType.FrameSale || req.Type == RequestType.RepairJob,
                    $"Unexpected legacy request type '{req.Type}'.");
#pragma warning disable CS0618
                Assert.IsFalse(req.IsFashionFrame, "FashionFrame bypass must be retired.");
#pragma warning restore CS0618

                if (req.Type == RequestType.FrameSale)
                {
                    Assert.IsTrue(req.RequiresExam, "Every optical customer must require Snellen exam.");
                    Assert.AreEqual(0f, req.TargetOD.Cylinder, 0.001f, "Lv1 prescription must be sphere-only.");
                    Assert.AreEqual(0f, req.TargetOS.Cylinder, 0.001f, "Lv1 prescription must be sphere-only.");
                }
                else
                {
                    Assert.AreNotEqual(
                        OpticalShop.Domain.Stations.Repair.RepairTaskType.BrokenArm,
                        req.RepairTaskType,
                        "Broken Arm must not spawn at Rep Level 1.");
                }
            }

            // Professional customer at Rep 5 picks highest unlocked in-stock lens (lens_photochromic)
            var fullStock = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "frame_plastic_square", 5 },
                { "lens_clear", 5 },
                { "lens_bluecut", 5 },
                { "lens_photochromic", 5 }
            };
            var proDomain = CustomerGenerator.GenerateOpticalCustomer(
                snapshottedRepLevel: 5,
                randomProvider: new DefaultRandomProvider(99),
                catalogProvider: catalog,
                getOnHandStock: id => fullStock.TryGetValue(id, out int q) ? q : 0,
                deferOrderUntilFrontDesk: false,
                forcedArchetype: CustomerArchetype.Professionista);

            var projected = CustomerRequestGenerator.CreateFromDomainCustomer(proDomain, catalog: catalog);
            Assert.AreEqual(RequestType.FrameSale, projected.Type);
            Assert.AreEqual("lens_photochromic", projected.LensItemId);
            Assert.IsTrue(projected.RequiresExam);
        }

        [Test]
        public void Given_UiStringKeys_When_CustomerDialogueAndBillboardKeysChecked_Then_AllRegisteredInAllEntries()
        {
            string[] requiredKeys =
            {
                nameof(UiStringKeys.CustomerSpeakerDefault),
                nameof(UiStringKeys.CustomerServiceOptical),
                nameof(UiStringKeys.CustomerServiceRepair),
                nameof(UiStringKeys.CustomerStatusStockAvailableFormat),
                nameof(UiStringKeys.CustomerStatusOutOfStock),
                nameof(UiStringKeys.CustomerStatusRepairFeeFormat),
                nameof(UiStringKeys.CustomerStatusWaitingExterior),
                nameof(UiStringKeys.CustomerStatusWaitingInterior),
                nameof(UiStringKeys.CustomerDialogueDefaultGreeting),
                nameof(UiStringKeys.CustomerDialogueDefaultOptical),
                nameof(UiStringKeys.CustomerDialogueDefaultRepair),
                nameof(UiStringKeys.CustomerChoiceDispatchExam),
                nameof(UiStringKeys.CustomerChoiceDispatchRepair),
                nameof(UiStringKeys.CustomerChoiceNoStockDisabled),
                nameof(UiStringKeys.CustomerChoiceDismissNoStock),
                nameof(UiStringKeys.CustomerChoiceWait),
                nameof(UiStringKeys.CustomerChoiceDismissBusy),
                nameof(UiStringKeys.CustomerTooltipOutOfStockFormat),
                nameof(UiStringKeys.StationDeskGoToExamButton),
                nameof(UiStringKeys.StationDeskGoToRepairButton),
                nameof(UiStringKeys.StationDeskStockAvailable),
                nameof(UiStringKeys.StationDeskCheckStock)
            };

            for (int i = 0; i < requiredKeys.Length; i++)
            {
                Assert.IsTrue(
                    UiStringKeys.TryGetValue(requiredKeys[i], out string val) && !string.IsNullOrWhiteSpace(val),
                    $"UiStringKeys.AllEntries missing key '{requiredKeys[i]}'.");
            }
        }
    }
}
