using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.DataLayers.SQLServer;
using SV22T1020454.Models.Partner;
using SV22T1020454.Models.Security;

namespace SV22T1020454.BusinessLayers
{
    public static class AccountDataService
    {
        private static readonly IUserAccountRepository accountDB;
        private static readonly IUserAccountRepository customerAccountDB;
        private static readonly ICustomerRepository customerDB;

        static AccountDataService()
        {
            accountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
            customerAccountDB = new CustomerAccountRepository(Configuration.ConnectionString);
            customerDB = new CustomerRepository(Configuration.ConnectionString);
        }

        // =========================
        // Tài khoản ADMIN / EMPLOYEE
        // =========================
        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            return await accountDB.AuthorizeAsync(userName, password);
        }

        public static async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            return await accountDB.ChangePasswordAsync(userName, password);
        }

        // =========================
        // Tài khoản CUSTOMER / SHOP
        // =========================
        public static async Task<UserAccount?> AuthorizeCustomerAsync(string userName, string password)
        {
            return await customerAccountDB.AuthorizeAsync(userName, password);
        }

        public static async Task<bool> ChangeCustomerPasswordAsync(string userName, string password)
        {
            return await customerAccountDB.ChangePasswordAsync(userName, password);
        }

        // Đăng ký tài khoản
        //public static async Task<bool> ValidateCustomerEmailAsync(string email, int id = 0)
        //{
        //    return await customerDB.ValidateEmailAsync(email, id);
        //}

        //public static async Task<int> RegisterCustomerAsync(Customer data, string password)
        //{
        //    return await customerDB.RegisterAsync(data, password);
        //}

        //// Thông tin cá nhân
        //public static async Task<Customer?> GetCustomerAsync(int customerId)
        //{
        //    return await customerDB.GetAsync(customerId);
        //}

        //public static async Task<bool> UpdateCustomerAsync(Customer data)
        //{
        //    return await customerDB.UpdateAsync(data);
        //}
    }
}