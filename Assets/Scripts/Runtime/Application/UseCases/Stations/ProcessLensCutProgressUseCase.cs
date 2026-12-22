using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Application.UseCases.Stations
{
    public class LensShatterResolutionResult
    {
        public bool RetriedWithSpareLens { get; }
        public bool CancelledToStock { get; }
        public string ReturnedFrameId { get; }

        public LensShatterResolutionResult(bool retriedWithSpareLens, bool cancelledToStock, string returnedFrameId)
        {
            RetriedWithSpareLens = retriedWithSpareLens;
            CancelledToStock = cancelledToStock;
            ReturnedFrameId = returnedFrameId;
        }
    }

    public class ProcessLensCutProgressUseCase
    {
        private readonly IAudioPort _audioPort;
        private readonly IDomainEventBus _eventBus;

        public ProcessLensCutProgressUseCase(IAudioPort audioPort = null, IDomainEventBus eventBus = null)
        {
            _audioPort = audioPort;
            _eventBus = eventBus;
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

            _eventBus?.Publish(new LensCutStartedDomainEvent(session.MaterialTier, session.HasStressBar));

            return Result.Success();
        }

        public void StopCutterAudio()
        {
            _audioPort?.StopCue(SoundCueId.CutterHumOptimal);
            _audioPort?.StopCue(SoundCueId.CutterScreechWorn);
        }

        public Result EquipHead(LensCutterSession session, TestinaHead newHead)
        {
            if (newHead == null)
                return Result.Failure("Cutter head cannot be null.");

            if (session != null && session.IsCutting)
                return Result.Failure("Cannot swap cutter head while a cut is in progress.");

            session?.EquipHead(newHead);
            _audioPort?.PlayCue(SoundCueId.CutterHeadSnap);
            return Result.Success();
        }

        public void Tick(LensCutterSession session, float deltaTime)
        {
            Tick(session, deltaTime, isBraking: false);
        }

        public void Tick(LensCutterSession session, float deltaTime, bool isBraking)
        {
            if (session == null || !session.IsCutting) return;

            session.Tick(deltaTime, isBraking);

            if (session.IsShattered)
            {
                StopCutterAudio();
                _audioPort?.PlayCue(SoundCueId.CutterShatter);
            }
            else if (session.IsCutComplete)
            {
                StopCutterAudio();
                _audioPort?.PlayCue(SoundCueId.FocusPerfectTone);
            }
        }

        public Result<LensShatterResolutionResult> ResolveShatter(
            LensCutterSession session,
            bool hasSpareLensInStock,
            Customer customer = null,
            string spareLensId = null)
        {
            if (session == null)
                return Result<LensShatterResolutionResult>.Failure("Session cannot be null.");

            if (!session.IsShattered)
                return Result<LensShatterResolutionResult>.Failure("Session is not in shattered state.");

            if (hasSpareLensInStock)
            {
                var retryResult = session.RetryWithSpareLens(spareLensId);
                if (retryResult.IsFailure)
                    return Result<LensShatterResolutionResult>.Failure(retryResult.Error);

                return Result<LensShatterResolutionResult>.Success(
                    new LensShatterResolutionResult(retriedWithSpareLens: true, cancelledToStock: false, returnedFrameId: null));
            }

            var cancelResult = session.CancelOrderNoSpareLens(out string returnedFrameId);
            if (cancelResult.IsFailure)
                return Result<LensShatterResolutionResult>.Failure(cancelResult.Error);

            customer?.ExitOutOfStock("Lens shattered with no spare lens in stock");
            if (customer != null && _eventBus != null)
            {
                foreach (var ev in customer.DomainEvents)
                {
                    _eventBus.Publish(ev);
                }
                customer.ClearDomainEvents();
            }

            return Result<LensShatterResolutionResult>.Success(
                new LensShatterResolutionResult(retriedWithSpareLens: false, cancelledToStock: true, returnedFrameId: returnedFrameId));
        }
    }
}
