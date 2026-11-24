using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;

namespace OpticalShop.Adapters.Repositories
{
    public class InMemoryCustomerRepository : ICustomerRepository
    {
        private readonly Dictionary<Guid, Customer> _activeCustomers = new Dictionary<Guid, Customer>();

        public IReadOnlyList<Customer> GetActiveCustomers()
        {
            return new List<Customer>(_activeCustomers.Values);
        }

        public Customer GetCustomerById(Guid id)
        {
            _activeCustomers.TryGetValue(id, out var customer);
            return customer;
        }

        public void AddCustomer(Customer customer)
        {
            if (customer != null)
            {
                _activeCustomers[customer.Id] = customer;
            }
        }

        public void RemoveCustomer(Guid id)
        {
            _activeCustomers.Remove(id);
        }

        public int ActiveCount => _activeCustomers.Count;
    }
}
