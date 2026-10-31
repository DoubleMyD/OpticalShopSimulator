using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// High-level operations interface for controlling a customer entity in the optical shop.
    /// Used by stations, UI presenters, and workflows to command customer operations cleanly.
    /// </summary>
    public interface ICustomerController
    {
        CustomerRequest Request { get; }
        bool HasRequest { get; }
        bool HasCompletedEyeExam { get; }
        CustomerLifecycleStage LifecycleStage { get; }

        StationComponent AssignedStation { get; }
        StationComponent ReservedDesk { get; }

        void SetRequest(CustomerRequest request);
        void MarkSnellenTestCompleted();

        void DispatchToStation(StationComponent target, bool keepCurrentStation);
        void DispatchToExamChair(SnellenTestStation examChair, bool keepDeskReserved);
        void DispatchToRepairBench(RepairWorkbenchStation bench);
        void ReturnToDeskOrFallback(CustomerDeskStation fallbackDesk = null, Transform queuePoint = null);
        void CompleteStationInteraction(bool success);
        void ReleaseAllStationReservations();
        void AbandonDueToPatience();
    }
}

