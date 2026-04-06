using SV22T1020454.DataLayers.Interfaces;
using SV22T1020454.DataLayers.SQLServer;
using SV22T1020454.Models.Security;

namespace SV22T1020454.BusinessLayers
{
    public static class AccountDataService
    {
        private static readonly IUserAccountRepository accountDB;
        private static readonly IUserAccountRepository customerAccountDB;
      

        static AccountDataService()
        {
            accountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
            customerAccountDB = new CustomerAccountRepository(Configuration.ConnectionString);
           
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

    }
}