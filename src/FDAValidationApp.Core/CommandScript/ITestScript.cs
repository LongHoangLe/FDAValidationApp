using System;

namespace FDAValidationApp.Core.CommandScript
{
    /// <summary>
    /// Interface for test scripts that define medical device operations
    /// </summary>
    public interface ITestScript
    {
        string ScriptId { get; }
        string Description { get; }
        IEnumerable<ScriptStep> GetSteps();
        ValidationCriteria GetValidationCriteria();
    }

    /// <summary>
    /// Represents a single step in a test script
    /// </summary>
    public class ScriptStep
    {
        public int StepNumber { get; set; }
        public string Command { get; set; }
        public string Parameters { get; set; }
        public TimeSpan ExpectedDuration { get; set; }
        public string ExpectedResponse { get; set; }
    }

    /// <summary>
    /// Defines validation criteria for a test script
    /// </summary>
    public class ValidationCriteria
    {
        public TimeSpan MaxAllowedDuration { get; set; }
        public Dictionary<string, string> ExpectedResponses { get; set; }
        public bool RequiresExactMatch { get; set; }
    }
}
