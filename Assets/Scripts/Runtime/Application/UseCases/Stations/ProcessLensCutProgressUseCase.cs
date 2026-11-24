using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Application.UseCases.Stations
{
    public class ProcessLensCutProgressUseCase
    {
        private readonly IAudioPort _audioPort;

        public ProcessLensCutProgressUseCase(IAudioPort audioPort = null)
        {
            _audioPort = audioPort;
        }

        public Result StartCut(LensCutterSession session)
        {
            if (session == null) return Result.Failure("Session cannot be null.");

            var result = session.StartCut();
            if (result.IsFailure)
            {
                if (session.IsShattered)
                {
                    _audioPort?.PlayCue(SoundCueId.CutterShatter);
                }
                return result;
            }

            if (session.ActiveHead != null && session.ActiveHead.IsWornCritical)
            {
                _audioPort?.PlayCue(SoundCueId.CutterScreechWorn);
            }
            else
            {
                _audioPort?.PlayCue(SoundCueId.CutterHumOptimal);
            }

            return Result.Success();
        }

        public void Tick(LensCutterSession session, float deltaTime)
        {
            if (session == null || !session.IsCutting) return;

            session.TickCut(deltaTime);

            if (session.IsCutComplete)
            {
                _audioPort?.PlayCue(SoundCueId.FocusPerfectTone);
            }
        }
    }
}
