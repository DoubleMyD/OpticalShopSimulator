using System;
using System.Collections.Generic;
using OpticalShop.Domain.Customers;

namespace OpticalShop.Application.Ports
{
    public interface ICustomerRepository
    {
        IReadOnlyList<Customer> GetActiveCustomers();
        Customer GetCustomerById(Guid id);
        void AddCustomer(Customer customer);
        void RemoveCustomer(Guid id);
        int ActiveCount { get; }
    }
}

