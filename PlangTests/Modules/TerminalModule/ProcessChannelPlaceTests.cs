using Microsoft.VisualStudio.TestTools.UnitTesting;
using PLang.Building.Model;
using PLang.Errors;
using PLang.Errors.Runtime;
using PLang.Modules.TerminalModule;

namespace PLangTests.Modules.TerminalModule
{
	[TestClass]
	public class ProcessChannelPlaceTests
	{
		private static async Task<IError> CallThatFails(bool toTheParent)
		{
			ProcessChannel? caller = null;
			var asked = new ProcessChannel(line => caller!.Receive(line))
			{
				TellsWhereItFailed = toTheParent,
				Verify = (_, _) => Task.FromResult<(string?, string?)>(("caller", null)),
				OnRequest = _ =>
				{
					var goal = new Goal { GoalName = "CodeFails", RelativeGoalPath = "/CodeFails.goal" };
					var step = new GoalStep { Text = "[code] parse the date", LineNumber = 3, Goal = goal };
					return Task.FromResult<(object?, IError?)>((null, new ProgramError("no date here", step, null, Key: "CodeException")));
				}
			};
			caller = new ProcessChannel(line => asked.Receive(line)) { Sign = _ => Task.FromResult("signature") };

			var (_, error) = await caller.Call("CodeFails", null, 10, new GoalStep { Text = "call goal", Goal = new Goal() }, null);
			return error!;
		}

		[TestMethod]
		public async Task TheParentIsToldWhereItFailed()
		{
			var error = (Error)await CallThatFails(toTheParent: true);

			Assert.AreEqual("no date here", error.Message);
			Assert.AreEqual("CodeFails", error.Properties!["FailedGoal"]?.ToString());
			Assert.AreEqual("[code] parse the date", error.Properties["FailedStep"]?.ToString());
			Assert.AreEqual("3", error.Properties["FailedLine"]?.ToString());
		}

		[TestMethod]
		public async Task AnotherCallerIsNot()
		{
			var error = (Error)await CallThatFails(toTheParent: false);

			Assert.IsTrue(error.Properties == null || !error.Properties.ContainsKey("FailedStep"));
		}
	}
}
