using LightInject;
using PLang.Interfaces;
using PLang.Utils;

namespace PLang.Services.LlmService
{
	public interface ILlmServiceFactory
	{
		ILlmService CreateHandler();

		/// <summary>The service the step names (plang, openai, poolside, inception), or the app's own when none is named.</summary>
		ILlmService CreateHandler(string? service);
	}

	public class LlmServiceFactory : BaseFactory, ILlmServiceFactory
	{
		
		public LlmServiceFactory(ServiceContainer container) : base(container)
		{
		}

		public ILlmService CreateHandler()
		{
			var serviceName = GetServiceName(ReservedKeywords.Inject_LLMService);
			return container.GetInstance<ILlmService>(serviceName);
		}

		public ILlmService CreateHandler(string? service)
		{
			if (string.IsNullOrWhiteSpace(service)) return CreateHandler();

			var type = service.Trim().ToLowerInvariant() switch
			{
				"plang" => typeof(PLangLlmService),
				"openai" => typeof(PLang.Services.OpenAi.OpenAiService),
				"poolside" => typeof(PLang.Services.Poolside.PoolsideService),
				"inception" => typeof(PLang.Services.Inception.InceptionService),
				_ => throw new ArgumentException($"The llm service '{service}' is not one of plang, openai, poolside or inception")
			};
			return container.GetInstance<ILlmService>(type.FullName);
		}
	}
}
