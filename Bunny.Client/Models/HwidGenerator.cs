using Bunny.Shared.Extensions;
using Hardware.Info;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Bunny.Models {
    public static class HwidGenerator {
        public static string GetCurrentHwid() {
            try {
                HardwareInfo hardwareInfo = new();

                hardwareInfo.RefreshBIOSList();
                hardwareInfo.RefreshCPUList();
                hardwareInfo.RefreshMotherboardList();

                string biosID = hardwareInfo.BiosList[0].SoftwareElementID;
                string cpuID = hardwareInfo.CpuList[0].ProcessorId;
                string serialNumber = hardwareInfo.MotherboardList[0].SerialNumber;

                byte[] hwidBytes = SHA256.HashData(Encoding.UTF8.GetBytes(biosID + cpuID + serialNumber));
                return hwidBytes.ByteArrayToString();
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                throw new InvalidOperationException("Unable to generate HWID");
            }
        }
    }
}