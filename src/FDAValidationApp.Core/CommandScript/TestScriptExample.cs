using System;
using System.Collections.Generic;

namespace FDAValidationApp.Core.CommandScript
{
    /// <summary>
    /// Example implementation of a test script for a medical device infusion pump
    /// </summary>
    public class InfusionPumpTestScript : ITestScript
    {
        public string ScriptId => "INFUSION_PUMP_V1.0_TEST_001";
        public string Description => "Comprehensive test script for validating infusion pump operation";

        public IEnumerable<ScriptStep> GetSteps()
        {
            // Power-on self test
            yield return new ScriptStep
            {
                StepNumber = 1,
                Command = "POST",
                Parameters = "",
                ExpectedDuration = TimeSpan.FromSeconds(5),
                ExpectedResponse = "POST_PASS"
            };

            // Set infusion rate
            yield return new ScriptStep
            {
                StepNumber = 2,
                Command = "SET_RATE",
                Parameters = "125.0", // ml/hour
                ExpectedDuration = TimeSpan.FromSeconds(1),
                ExpectedResponse = "RATE_SET_125"
            };

            // Set volume to be infused
            yield return new ScriptStep
            {
                StepNumber = 3,
                Command = "SET_VOLUME",
                Parameters = "1000.0", // ml
                ExpectedDuration = TimeSpan.FromSeconds(1),
                ExpectedResponse = "VOLUME_SET_1000"
            };

            // Start infusion
            yield return new ScriptStep
            {
                StepNumber = 4,
                Command = "START_INFUSION",
                Parameters = "",
                ExpectedDuration = TimeSpan.FromSeconds(2),
                ExpectedResponse = "INFUSION_STARTED"
            };

            // Monitor for a period
            yield return new ScriptStep
            {
                StepNumber = 5,
                Command = "MONITOR_FLOW",
                Parameters = "30", // seconds
                ExpectedDuration = TimeSpan.FromSeconds(30),
                ExpectedResponse = "FLOW_STABLE"
            };

            // Stop infusion
            yield return new ScriptStep
            {
                StepNumber = 6,
                Command = "STOP_INFUSION",
                Parameters = "",
                ExpectedDuration = TimeSpan.FromSeconds(2),
                ExpectedResponse = "INFUSION_STOPPED"
            };

            // Check for air in line
            yield return new ScriptStep
            {
                StepNumber = 7,
                Command = "CHECK_AIR_IN_LINE",
                Parameters = "",
                ExpectedDuration = TimeSpan.FromSeconds(3),
                ExpectedResponse = "NO_AIR_DETECTED"
            };
        }

        public ValidationCriteria GetValidationCriteria()
        {
            return new ValidationCriteria
            {
                MaxAllowedDuration = TimeSpan.FromMinutes(2),
                ExpectedResponses = new Dictionary<string, string>
                {
                    { "POST", "POST_PASS" },
                    { "SET_RATE", "RATE_SET_125" },
                    { "SET_VOLUME", "VOLUME_SET_1000" },
                    { "START_INFUSION", "INFUSION_STARTED" },
                    { "MONITOR_FLOW", "FLOW_STABLE" },
                    { "STOP_INFUSION", "INFUSION_STOPPED" },
                    { "CHECK_AIR_IN_LINE", "NO_AIR_DETECTED" }
                },
                RequiresExactMatch = true
            };
        }
    }
}
