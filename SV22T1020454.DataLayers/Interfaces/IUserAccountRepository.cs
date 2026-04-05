using SV22T1020454.Models.Security;

namespace SV22T1020454.DataLayers.Interfaces
{
    public interface IUserAccountRepository
    {
        Task<UserAccount?> AuthorizeAsync(string userName, string password);
        Task<bool> ChangePasswordAsync(string userName, string password);
    }
}