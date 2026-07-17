using System;

namespace FDAValidationApp.Core.Models
{
    /// <summary>
    /// Information about a medical device being validated
    /// </summary>
    public class DeviceInfo
    {
        public string DeviceId { get; set; }
        public string Manufacturer { get; set; }
        public string ModelNumber { get; set; }
        public string SerialNumber { get; set; }
        public string FirmwareVersion { get; set; }
        public DeviceType Type { get; set; }
        public DateTime LastCalibrationDate { get; set; }
        public bool IsCalibrated => LastCalibrationDate > DateTime.Now.AddMonths(-12);

        public enum DeviceType
        {
            InfusionPump,
            Ventilator,
            PatientMonitor,
            Defibrillator,
            ECGMachine,
            Ultrasound,
            Other
        }
    }
}
