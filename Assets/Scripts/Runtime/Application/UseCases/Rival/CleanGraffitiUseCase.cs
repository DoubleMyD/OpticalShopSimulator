using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    /// <summary>
    /// Cleans graffiti tags off the shop exterior with sponge in Morning Phase,
    /// removing the 1.25x customer patience decay multiplier and -5 XP checkout penalty (GDD Section 8).
    /// </summary>
    public class CleanGraffitiUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IDomainEventBus _eventBus;
        private readonly IAudioPort _audioPort;

        public CleanGraffitiUseCase(
            IRivalShopRepository rivalRepository,
            IDomainEventBus eventBus,
            IAudioPort audioPort = null)
        {
            _rivalRepository = rivalRepository;
            _eventBus = eventBus;
            _audioPort = audioPort;
        }

        public Result<int> Execute(bool cleanAll = false)
        {
            var rival = _rivalRepository.GetRivalShop();

            if (!rival.Attacks.HasGraffiti && rival.Attacks.GraffitiCount == 0)
            {
                return Result.Failure<int>("No exterior wall graffiti to clean.");
            }

            if (cleanAll)
            {
                rival.Attacks.CleanAllGraffiti();
            }
            else
            {
                rival.Attacks.CleanGraffitiTag();
            }

            _audioPort?.PlayCue(SoundCueId.GraffitiScrub, 0.7f);

            _rivalRepository.SaveRivalShop(rival);

            _eventBus?.Publish(new GraffitiCleanedDomainEvent(rival.Attacks.GraffitiCount));

            return Result.Success(rival.Attacks.GraffitiCount);
        }
    }
}
