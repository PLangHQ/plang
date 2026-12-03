using PLang.Attributes;
using PLang.Models;

namespace PLang.Building.Model
{
	public class ErrorHandler
	{
		[DefaultValueAttribute(false)]
		[System.ComponentModel.Description("This will cause the code execution to continue to the next step")]
		public bool IgnoreError { get; set; } = false;

		[DefaultValueAttribute(null)]
		public string? Message { get; set; }
		[DefaultValueAttribute(null)]
		public int? StatusCode { get; set; }

		[DefaultValueAttribute(null)]
		[System.ComponentModel.Description("Key can be defined by user")]
		public string? Key { get; set; }

		[DefaultValueAttribute(null)]
		public GoalToCallInfo? GoalToCall { get; set; }
		
		[DefaultValueAttribute(null)]
		public RetryHandler? RetryHandler { get; set; }
		[DefaultValueAttribute(false)]
		[System.ComponentModel.Description("true when, inside the `on error` clause, the retry comes before the error's goal (`on error retry 3 times, if that fails call X`): every try first, GoalToCall once after the last fails. false when the goal comes first (`on error call X, retry 3 times`): GoalToCall after each failed try")]
		public bool RunRetryBeforeCallingGoalToCall { get; set; }

	}
}
