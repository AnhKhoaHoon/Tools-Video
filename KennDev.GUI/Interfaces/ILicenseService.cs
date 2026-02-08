using System;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Interfaces
{
    public interface ILicenseService
    {
        Task<(bool IsValid, string Message, DateTime? ExpiresAt)> VerifyKeyAsync(string key);
        Task<bool> IsLicenseSavedAndValidAsync();
        void SaveLicense(string key);
        string GetSavedLicense();
    }
}
