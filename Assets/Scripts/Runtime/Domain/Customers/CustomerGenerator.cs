using System;
using System.Collections.Generic;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Customers
{
    /// <summary>
    /// Domain Service generating realistic customer profiles, archetypes, and orders
    /// scaled to the current Shop Reputation Level.
    /// </summary>
    public static class CustomerGenerator
    {
        private static readonly Random _random = new Random();

        public static Customer GenerateCustomer(int currentRepLevel)
        {
            var id = Guid.NewGuid();
            var archetype = RollArchetype();
            var request = RollOrderRequest(currentRepLevel);
            var baselinePrescription = RollBaselinePrescription(currentRepLevel, request.RequiresEyeExam);

            return new Customer(id, archetype, request, baselinePrescription);
        }

        private static CustomerArchetype RollArchetype()
        {
            int roll = _random.Next(100);
            if (roll < 35) return CustomerArchetype.Risparmiatore; // 35%
            if (roll < 75) return CustomerArchetype.Standard;      // 40%
            return CustomerArchetype.Professionista;                // 25%
        }

        private static CustomerOrderRequest RollOrderRequest(int repLevel)
        {
            // 80% Glasses, 10% Fashion frame, 10% Repair
            int requestRoll = _random.Next(100);
            if (requestRoll < 10)
            {
                // Walk-in repair
                int taskIndex = _random.Next(3); // 0: Loose Screw, 1: Bent Frame, 2: Broken Arm
                return new CustomerOrderRequest(CustomerRequestType.GlassesRepair, null, null, null, taskIndex);
            }

            bool isFashion = requestRoll < 20; // 10% fashion frame
            var requestType = isFashion ? CustomerRequestType.FashionFrameOnly : CustomerRequestType.PrescriptionGlasses;

            // Frame selection according to unlocked tiers
            var allowedFrames = new List<string> { "frame_plastic" };
            if (repLevel >= 2) allowedFrames.Add("frame_metal");
            if (repLevel >= 4) allowedFrames.Add("frame_acetate");
            string frameId = allowedFrames[_random.Next(allowedFrames.Count)];

            // Lens selection
            string lensId = "lens_clear";
            if (!isFashion)
            {
                var allowedLenses = new List<string> { "lens_clear" };
                if (repLevel >= 3) allowedLenses.Add("lens_bluecut");
                if (repLevel >= 5) allowedLenses.Add("lens_photochromic");
                lensId = allowedLenses[_random.Next(allowedLenses.Count)];
            }

            // Impulse accessory selection (~30% of customers want an add-on)
            string accessoryId = null;
            if (_random.Next(100) < 30)
            {
                var allowedAccessories = new List<string> { "acc_cloth" };
                if (repLevel >= 2) allowedAccessories.Add("acc_spray");
                if (repLevel >= 3) allowedAccessories.Add("acc_case");
                accessoryId = allowedAccessories[_random.Next(allowedAccessories.Count)];
            }

            return new CustomerOrderRequest(requestType, frameId, lensId, accessoryId);
        }

        private static Prescription RollBaselinePrescription(int repLevel, bool requiresEyeExam)
        {
            if (!requiresEyeExam) return null;

            // Diopter sphere from -3.00 to +3.00 in steps of 0.50
            float[] possibleSpheres = { -2.50f, -2.00f, -1.50f, -1.00f, -0.50f, 0.50f, 1.00f, 1.50f, 2.00f, 2.50f };
            float sphereOD = possibleSpheres[_random.Next(possibleSpheres.Length)];
            float sphereOS = possibleSpheres[_random.Next(possibleSpheres.Length)];

            float cylOD = 0f;
            float cylOS = 0f;
            int axisOD = 0;
            int axisOS = 0;

            // Astigmatism unlocked at Rep Level 3+ (GDD Section 7.1)
            if (repLevel >= 3 && _random.Next(100) < 50)
            {
                float[] possibleCyl = { -0.50f, -1.00f, -1.50f };
                cylOD = possibleCyl[_random.Next(possibleCyl.Length)];
                cylOS = possibleCyl[_random.Next(possibleCyl.Length)];
                axisOD = _random.Next(1, 18) * 10; // Discrete 10° detents
                axisOS = _random.Next(1, 18) * 10;
            }

            return new Prescription(sphereOD, sphereOS, cylOD, cylOS, axisOD, axisOS, isMeasured: false, isPerfectFit: false);
        }
    }
}

