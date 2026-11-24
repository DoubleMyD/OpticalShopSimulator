using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.Rival
{
    public class OvernightRivalTurnResult
    {
        public float RivalVitalityAfterRecovery { get; }
        public bool GraffitiSpawned { get; }
        public bool BouncerSpawned { get; }

        public OvernightRivalTurnResult(float rivalVitalityAfterRecovery, bool graffitiSpawned, bool bouncerSpawned)
        {
            RivalVitalityAfterRecovery = rivalVitalityAfterRecovery;
            GraffitiSpawned = graffitiSpawned;
            BouncerSpawned = bouncerSpawned;
        }
    }

    /// <summary>
    /// Evaluates competitor end-of-day progression during the Night-to-Morning transition.
    /// Handles +5% daily vitality natural recovery and rolls for overnight incoming attacks
    /// (graffiti tags, rival bouncer) conditioned on rival vitality state (GDD Section 8 & 9).
    /// </summary>
    public class ProcessOvernightRivalTurnUseCase
    {
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IRandomProvider _randomProvider;
        private readonly IDomainEventBus _eventBus;

        public ProcessOvernightRivalTurnUseCase(
            IRivalShopRepository rivalRepository,
            IRandomProvider randomProvider,
            IDomainEventBus eventBus)
        {
            _rivalRepository = rivalRepository;
            _randomProvider = randomProvider;
            _eventBus = eventBus;
        }

        public Result<OvernightRivalTurnResult> Execute()
        {
            var rival = _rivalRepository.GetRivalShop();

            if (rival.IsAcquired)
            {
                return Result.Success(new OvernightRivalTurnResult(rival.Vitality, false, false));
            }

            // 1. Daily Natural Recovery (+5% up to 100%)
            rival.ApplyDailyNaturalRecovery();

            bool graffitiSpawned = false;
            bool bouncerSpawned = false;

            // 2. Incoming Attack Rolls based on State
            float graffitiChance = 0f;
            float bouncerChance = 0f;

            switch (rival.State)
            {
                case RivalVitalityState.FullOperations:
                    graffitiChance = 0.40f;
                    bouncerChance = 0.25f;
                    break;

                case RivalVitalityState.Distressed:
                    graffitiChance = 0.20f;
                    bouncerChance = 0.10f;
                    break;

                case RivalVitalityState.Boarded:
                case RivalVitalityState.Condemned:
                    // Sabotage disabled per GDD Section 9
                    graffitiChance = 0f;
                    bouncerChance = 0f;
                    break;
            }

            // Roll graffiti
            if (graffitiChance > 0f && _randomProvider.NextFloat() < graffitiChance)
            {
                int tags = _randomProvider.NextInt(1, 3);
                rival.Attacks.ApplyGraffiti(tags);
                graffitiSpawned = true;
                _eventBus?.Publish(new IncomingAttackTriggeredDomainEvent(
                    IncomingAttackType.Graffiti,
                    $"Rival vandals applied {tags} graffiti tags overnight. Customer patience penalty 1.5x active."));
            }

            // Roll bouncer (only if not already present)
            if (bouncerChance > 0f && !rival.Attacks.HasRivalBouncer && _randomProvider.NextFloat() < bouncerChance)
            {
                rival.Attacks.DeployBouncer();
                bouncerSpawned = true;
                _eventBus?.Publish(new IncomingAttackTriggeredDomainEvent(
                    IncomingAttackType.RivalBouncer,
                    "Rival bouncer stationed outside the shop! Customer spawn rate cut by 50%."));
            }

            _rivalRepository.SaveRivalShop(rival);

            _eventBus?.PublishAll(rival.DomainEvents);
            rival.ClearDomainEvents();

            return Result.Success(new OvernightRivalTurnResult(
                rival.Vitality,
                graffitiSpawned,
                bouncerSpawned
            ));
        }
    }
}
