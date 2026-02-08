using System;
using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace KennDev.VideoTools.Util
{
    public static class HardwareUtil
    {
        public static string GetHWID()
        {
            try
            {
                string cpuId = GetWMIValue("Win32_Processor", "ProcessorId");
                string diskId = GetWMIValue("Win32_DiskDrive", "SerialNumber");
                string motherboardId = GetWMIValue("Win32_BaseBoard", "SerialNumber");

                string rawId = $"{cpuId}-{diskId}-{motherboardId}";
                
                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawId));
                    StringBuilder builder = new StringBuilder();
                    for (int i = 0; i < bytes.Length; i++)
                    {
                        builder.Append(bytes[i].ToString("x2"));
                    }
                    return builder.ToString();
                }
            }
            catch
            {
                return "UNKNOWN_HWID";
            }
        }

        private static string GetWMIValue(string query, string property)
        {
            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher($"SELECT {property} FROM {query}");
                foreach (ManagementObject obj in searcher.Get())
                {
                    return obj[property]?.ToString()?.Trim() ?? "";
                }
            }
            catch { }
            return "";
        }
    }
}
