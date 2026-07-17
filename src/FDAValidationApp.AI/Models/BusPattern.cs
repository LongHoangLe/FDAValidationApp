using System;
using System.Collections.Generic;
using FDAValidationApp.Core.BusSniffers;

namespace FDAValidationApp.AI.Models
{
    /// <summary>
    /// Represents a learned pattern of bus communication for a specific operation
    /// </summary>
    public class BusPattern
    {
        public string PatternId { get; set; }
        public string AssociatedScriptId { get; set; }
        public List<BusMessageSequence> ExpectedSequences { get; set; }
        public Dictionary<string, double> FeatureWeights { get; set; }
        public double AnomalyThreshold { get; set; }

        public BusPattern()
        {
            ExpectedSequences = new List<BusMessageSequence>();
            FeatureWeights = new Dictionary<string, double>();
        }
    }

    /// <summary>
    /// Represents a sequence of bus messages that constitute an expected pattern
    /// </>
    public class BusMessageSequence
    {
        public List<BusMessage> Messages { get; set; }
        public TimeSpan MaxTotalDuration { get; set; }
        public Dictionary<string, Pair<double, double>> PayloadRanges { get; set; } // min, max for each byte position

        public BusMessageSequence()
        {
            Messages = new List<BusMessage>();
            PayloadRanges = new Dictionary<string, Pair<double, double>>();
        }
    }

    /// <summary>
    /// Simple pair class for representing ranges
    /// </summary>
    public class Pair<T1, T2>
    {
        public T1 First { get; set; }
        public T2 Second { get; set; }

        public Pair(T1 first, T2 second)
        {
            First = first;
            Second = second;
        }
    }
}
