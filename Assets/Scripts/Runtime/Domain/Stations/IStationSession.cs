using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Stations
{
    /// <summary>
    /// Lifecycle contract for station minigame sessions.
    /// Pure C# interface.
    /// </summary>
    public interface IStationSession
    {
        bool IsActive { get; }
        Result TerminateSession();
    }
}
