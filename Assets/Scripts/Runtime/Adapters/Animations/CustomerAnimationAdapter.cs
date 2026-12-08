using System;
using OpticalShop.Adapters.Events;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;
using UnityEngine;

namespace OpticalShop.Adapters.Animations
{
    /// <summary>
    /// Presentation adapter bridging domain customer state and patience events
    /// into Unity Animator parameters (GDD Section 6 & Arch-016).
    /// </summary>
    public class CustomerAnimationAdapter : MonoBehaviour
    {
        [Header("Animator Component")]
        [SerializeField] private Animator _animator;

        [Header("Animator Parameter Names")]
        [SerializeField] private string _isWalkingParam = "IsWalking";
        [SerializeField] private string _isSittingParam = "IsSitting";
        [SerializeField] private string _happyTriggerParam = "HappyReaction";
        [SerializeField] private string _angryTriggerParam = "AngryReaction";
        [SerializeField] private string _isAgitatedParam = "IsAgitated";

        [Header("Target Customer ID")]
        [SerializeField] private string _customerIdString;

        private Guid _customerId;
        private UnityDomainEventBus _eventBus;

        public void BindCustomer(Guid customerId, UnityDomainEventBus eventBus)
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<CustomerStateChangedDomainEvent>(OnCustomerStateChanged);
                _eventBus.Unsubscribe<CustomerPatienceAgitatedDomainEvent>(OnPatienceAgitated);
                _eventBus.Unsubscribe<CustomerPatienceDepletedDomainEvent>(OnPatienceDepleted);
                _eventBus.Unsubscribe<CustomerServedDomainEvent>(OnCustomerServed);
            }

            _customerId = customerId;
            _customerIdString = customerId.ToString();
            _eventBus = eventBus;

            if (_eventBus != null)
            {
                _eventBus.Subscribe<CustomerStateChangedDomainEvent>(OnCustomerStateChanged);
                _eventBus.Subscribe<CustomerPatienceAgitatedDomainEvent>(OnPatienceAgitated);
                _eventBus.Subscribe<CustomerPatienceDepletedDomainEvent>(OnPatienceDepleted);
                _eventBus.Subscribe<CustomerServedDomainEvent>(OnCustomerServed);
            }
        }

        private void Awake()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            if (Guid.TryParse(_customerIdString, out var parsedGuid))
            {
                _customerId = parsedGuid;
            }
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<CustomerStateChangedDomainEvent>(OnCustomerStateChanged);
                _eventBus.Unsubscribe<CustomerPatienceAgitatedDomainEvent>(OnPatienceAgitated);
                _eventBus.Unsubscribe<CustomerPatienceDepletedDomainEvent>(OnPatienceDepleted);
                _eventBus.Unsubscribe<CustomerServedDomainEvent>(OnCustomerServed);
            }
        }

        public void SetWalking(bool isWalking)
        {
            if (_animator != null && !string.IsNullOrEmpty(_isWalkingParam))
            {
                _animator.SetBool(_isWalkingParam, isWalking);
            }
        }

        public void SetSitting(bool isSitting)
        {
            if (_animator != null && !string.IsNullOrEmpty(_isSittingParam))
            {
                _animator.SetBool(_isSittingParam, isSitting);
            }
        }

        public void TriggerHappyReaction()
        {
            if (_animator != null && !string.IsNullOrEmpty(_happyTriggerParam))
            {
                _animator.SetTrigger(_happyTriggerParam);
            }
        }

        public void TriggerAngryReaction()
        {
            if (_animator != null && !string.IsNullOrEmpty(_angryTriggerParam))
            {
                _animator.SetTrigger(_angryTriggerParam);
            }
        }

        public void SetAgitated(bool isAgitated)
        {
            if (_animator != null && !string.IsNullOrEmpty(_isAgitatedParam))
            {
                _animator.SetBool(_isAgitatedParam, isAgitated);
            }
        }

        private void OnCustomerStateChanged(CustomerStateChangedDomainEvent evt)
        {
            if (_customerId != Guid.Empty && evt.CustomerId != _customerId) return;

            switch (evt.NewState)
            {
                case CustomerStateId.LobbyQueuing:
                case CustomerStateId.AtSnellenExam:
                    SetWalking(false);
                    SetSitting(true);
                    SetAgitated(false);
                    break;

                case CustomerStateId.Spawned:
                    SetSitting(false);
                    SetWalking(true);
                    break;

                case CustomerStateId.AtFrontDesk:
                case CustomerStateId.WaitingForGlasses:
                case CustomerStateId.AtCheckoutRegister:
                    SetSitting(false);
                    SetWalking(false);
                    break;

                case CustomerStateId.ExitSatisfied:
                    SetSitting(false);
                    SetWalking(true);
                    TriggerHappyReaction();
                    break;

                case CustomerStateId.ExitAngry:
                    SetSitting(false);
                    SetWalking(true);
                    TriggerAngryReaction();
                    break;
            }
        }

        private void OnPatienceAgitated(CustomerPatienceAgitatedDomainEvent evt)
        {
            if (_customerId != Guid.Empty && evt.CustomerId != _customerId) return;
            SetAgitated(true);
        }

        private void OnPatienceDepleted(CustomerPatienceDepletedDomainEvent evt)
        {
            if (_customerId != Guid.Empty && evt.CustomerId != _customerId) return;
            SetAgitated(true);
            TriggerAngryReaction();
        }

        private void OnCustomerServed(CustomerServedDomainEvent evt)
        {
            if (_customerId != Guid.Empty && evt.CustomerId != _customerId) return;
            if (evt.IsPerfectFit)
            {
                TriggerHappyReaction();
            }
        }
    }
}
