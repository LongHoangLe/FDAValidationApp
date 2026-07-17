using System;
using System.IO.Ports;
using FDAValidationApp.Core.BusSniffers;

namespace FDAValidationApp.Hardware
{
    /// <summary>
    /// Factory for creating bus sniffer instances based on protocol type
    /// </summary>
    public static class BusSnifferFactory
    {
        public static IBusSniffer CreateSniffer(string protocolType, params object[] parameters)
        {
            return protocolType.ToUpperInvariant() switch
            {
                "CAN" => CreateCanSniffer(parameters),
                "RS232" or "RS-232" => CreateSerialSniffer(parameters),
                "RS485" or "RS-485" => CreateRs485Sniffer(parameters),
                "TCP" or "TCP/IP" => CreateTcpSniffer(parameters),
                _ => throw new NotSupportedException($"Protocol type '{protocolType}' is not supported")
            };
        }

        private static IBusSniffer CreateCanSniffer(object[] parameters)
        {
            string interfaceName = parameters.Length > 0 && parameters[0] is string ? (string)parameters[0] : "can0";
            return new CAN.CanBusSniffer(interfaceName);
        }

        private static IBusSniffer CreateSerialSniffer(object[] parameters)
        {
            if (parameters.Length < 1 || !(parameters[0] is string portName))
                throw new ArgumentException("Serial port name is required for RS-232 sniffer");

            int baudRate = parameters.Length > 1 && parameters[1] is int ? (int)parameters[1] : 9600;
            Parity parity = parameters.Length > 2 && parameters[2] is Parity ? (Parity)parameters[2] : Parity.None;
            int dataBits = parameters.Length > 3 && parameters[3] is int ? (int)parameters[3] : 8;
            StopBits stopBits = parameters.Length > 4 && parameters[4] is StopBits ? (StopBits)parameters[4] : StopBits.One;

            return new RS232.SerialPortSniffer(portName, baudRate, parity, dataBits, stopBits);
        }

        private static IBusSniffer CreateRs485Sniffer(object[] parameters)
        {
            // Placeholder for RS-485 implementation
            throw new NotImplementedException("RS-485 sniffer is not yet implemented");
        }

        private static IBusSniffer CreateTcpSniffer(object[] parameters)
        {
            // Placeholder for TCP/IP implementation
            throw new NotImplementedException("TCP/IP sniffer is not yet implemented");
        }
    }
}
