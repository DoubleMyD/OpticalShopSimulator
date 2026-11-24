using System;
using OpticalShop.Tests.Customers;
using OpticalShop.Tests.DayCycle;
using OpticalShop.Tests.Economy;
using OpticalShop.Tests.Persistence;
using OpticalShop.Tests.Rival;
using OpticalShop.Tests.Stations;

namespace OpticalShop.Tests
{
    public class TestHarnessRunner
    {
        public static int Main(string[] args)
        {
            Console.WriteLine("================================================================================");
            Console.WriteLine("  OPTICAL SHOP SIMULATOR - CLEAN ARCHITECTURE DOMAIN TEST HARNESS");
            Console.WriteLine("================================================================================");

            int suitesPassed = 0;
            int totalSuites = 6;

            try
            {
                Console.Write("[1/6] Running Day Cycle Domain Tests... ");
                DayCycleDomainTests.RunAll();
                Console.WriteLine("PASSED");
                suitesPassed++;

                Console.Write("[2/6] Running Wallet & Pricing Domain Tests... ");
                WalletAndPricingDomainTests.RunAll();
                Console.WriteLine("PASSED");
                suitesPassed++;

                Console.Write("[3/6] Running Customer FSM & Price Sensitivity Tests... ");
                CustomerFsmAndPriceSensitivityTests.RunAll();
                Console.WriteLine("PASSED");
                suitesPassed++;

                Console.Write("[4/6] Running Station Sessions Domain Tests... ");
                StationSessionsDomainTests.RunAll();
                Console.WriteLine("PASSED");
                suitesPassed++;

                Console.Write("[5/6] Running Rival & Sabotage Domain Tests... ");
                RivalAndSabotageDomainTests.RunAll();
                Console.WriteLine("PASSED");
                suitesPassed++;

                Console.Write("[6/6] Running Persistence & Workbench Safety Tests... ");
                PersistenceAndSafetyTests.RunAll();
                Console.WriteLine("PASSED");
                suitesPassed++;

                Console.WriteLine("================================================================================");
                Console.WriteLine($"  ALL TEST SUITES PASSED ({suitesPassed}/{totalSuites}) - 100% INVARIANTS VALIDATED");
                Console.WriteLine("================================================================================");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAILED!");
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
                Console.WriteLine("================================================================================");
                Console.WriteLine($"  TEST RUN FAILED ({suitesPassed}/{totalSuites} passed)");
                Console.WriteLine("================================================================================");
                return 1;
            }
        }
    }
}
