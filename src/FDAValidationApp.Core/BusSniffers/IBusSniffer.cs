using System;
using System.Collections.Generic;

namespace FDAValidationApp.Core.BusSniffers
{
    /// <summary>
    /// Interface for bus sniffers that capture hardware communications
    /// </summary>
    public interface IBusSniffer
    {
        string ProtocolType { get; }
        event EventHandler<BusMessageReceivedEventArgs> MessageReceived;
        void StartListening();
        void StopListening();
        Task<IEnumerable<BusMessage>> GetMessagesSince(DateTime since);
    }

    /// <summary>
    /// Event arguments for when a bus message is received
    /// </summary>
    public class BusMessageReceivedEventArgs : EventArgs
    {
        public BusMessage Message { get; }

        public BusMessageReceivedEventArgs(BusMessage message)
        {
            Message = message;
        }
    }

    /// <summary>
    /// Represents a message captured from a hardware bus
    /// </summary>
    public class BusMessage
    {
        public DateTime Timestamp { get; set; }
        public string Protocol { get; set; }
        public byte[] Payload { get; set; }
        public string SourceAddress { get; set; }
        public string DestinationAddress { get; set; }
        public bool IsRequest { get; set; }
    }
}
