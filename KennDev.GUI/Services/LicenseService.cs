using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using KennDev.VideoTools.Interfaces;
using KennDev.VideoTools.Util;

namespace KennDev.VideoTools.Services
{
    public class LicenseService : ILicenseService
    {
        private readonly HttpClient _httpClient;
        private const string API_URL = "http://localhost:8000"; // Should be configurable
        private const string LICENSE_FILE = "license.dat";

        public LicenseService()
        {
            _httpClient = new HttpClient();
            _httpClient.BaseAddress = new Uri(API_URL);
        }

        public async Task<(bool IsValid, string Message, DateTime? ExpiresAt)> VerifyKeyAsync(string key)
        {
            try
            {
                var hwid = HardwareUtil.GetHWID();
                var payload = new
                {
                    key = key,
                    hwid = hwid
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("/verify", content);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(responseString);
                    var root = doc.RootElement;
                    
                    bool valid = root.GetProperty("valid").GetBoolean();
                    string message = root.GetProperty("message").GetString();
                    
                    DateTime? expiresAt = null;
                    if (root.TryGetProperty("expires_at", out var expiresEl) && expiresEl.ValueKind != JsonValueKind.Null)
                    {
                        expiresAt = expiresEl.GetDateTime();
                    }

                    return (valid, message, expiresAt);
                }
                else
                {
                    return (false, $"Server Error: {response.StatusCode}", null);
                }
            }
            catch (Exception ex)
            {
                return (false, $"Connection Error: {ex.Message}", null);
            }
        }

        public async Task<bool> IsLicenseSavedAndValidAsync()
        {
            var key = GetSavedLicense();
            if (string.IsNullOrEmpty(key)) return false;
            
            var result = await VerifyKeyAsync(key);
            return result.IsValid;
        }

        public void SaveLicense(string key)
        {
            try
            {
                 // Simple text file for now, should be encrypted in production
                 File.WriteAllText(LICENSE_FILE, key);
            }
            catch { }
        }

        public string GetSavedLicense()
        {
            try
            {
                if (File.Exists(LICENSE_FILE))
                {
                    return File.ReadAllText(LICENSE_FILE).Trim();
                }
            }
            catch { }
            return string.Empty;
        }
    }
}
