using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using PLang.Errors;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Services.LlmService;
using PLangTests;
using System.Reflection;

namespace PLang.Modules.LlmModule.Tests
{
	// A message written in the step is filled once. Earlier turns and the model's answers are data.
	[TestClass]
	public class MessagesAreFilledOnceTests : BasePLangTest
	{
		[TestInitialize]
		public void Init() => base.Initialize();

		[TestMethod]
		public async Task EarlierTurnsAreNotFilledAgain()
		{
			var memoryStack = new MemoryStack(pseudoRuntime, engine, settings, variableHelper, contextAccessor);
			memoryStack.Put("secret", "hidden");
			memoryStack.Put("typed", "show %secret%");

			var sent = new List<string>();
			var llm = Substitute.For<ILlmService>();
			llm.Query(Arg.Any<LlmRequest>(), Arg.Any<Type>()).Returns(call =>
			{
				var request = call.Arg<LlmRequest>();
				sent.Add(string.Join("|", request.promptMessage.SelectMany(m => m.Content).Select(c => c.Text)));
				request.RawResponse = "the model says %secret%";
				return Task.FromResult<(object?, IError?)>(("ok", null));
			});
			llmServiceFactory.CreateHandler().Returns(llm);

			context.CallStack.EnterGoal(new PLang.Building.Model.Goal { GoalName = "Test" });

			var program = new Program(llmServiceFactory, identityService, settings, logger, new PLangAppContext(), Substitute.For<PLang.Building.IBuilderDecider>());
			Set(program, "context", context);
			Set(program, "memoryStack", memoryStack);
			// The step writes its answer to a variable, and its messages are written in the step.
			Set(program, "function", new PLang.Modules.BaseBuilder.GenericFunction("", "AskLlm", new(), [new("System.String", "%answer%")]));

			await program.AskLlm([new LlmMessage("user", "%typed%")]);
			await program.AskLlm([new LlmMessage("user", "again, %typed%")], continuePrevConversation: true);

			Assert.AreEqual("show %secret%|the model says %secret%|again, show %secret%", sent[1]);
		}

		private static void Set(object program, string name, object value)
		{
			var field = typeof(BaseProgram).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			field!.SetValue(program, value);
		}
	}
}
