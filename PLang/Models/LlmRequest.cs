using PLang.Runtime.Startup;
using System.Runtime.Serialization;
using static PLang.Modules.LlmModule.Program;

namespace PLang.Models
{
    public record LlmRequest(string type, List<LlmMessage> promptMessage, string model = "gpt-4.1-mini", bool caching = true)
    {
        public double temperature = 0;
        public double top_p = 0;
        public double frequencyPenalty = 0;
        public double presencePenalty = 0;
        public int maxLength = 4000;
        public string llmResponseType = "json";
        public string? scheme = null;
        public string model = model;
        public List<LlmMessage> promptMessage = promptMessage;

		[Newtonsoft.Json.JsonIgnore]
        [IgnoreDataMember]

        [System.Text.Json.Serialization.JsonIgnore]
        public bool Reload { get; internal set; }
        [Newtonsoft.Json.JsonIgnore]
        [IgnoreDataMember]

        [System.Text.Json.Serialization.JsonIgnore]
        public string? PreviousResult { get; internal set; }
        public string? RawResponse { get; set; }
		public Tools Tools { get; internal set; }

		/// <summary>The address to post to, instead of the service's own. Never written to a file.</summary>
		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMember]
		[System.Text.Json.Serialization.JsonIgnore]
		public string? Url { get; set; }

		/// <summary>The key to send, instead of the one in the settings. Never written to a file.</summary>
		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMember]
		[System.Text.Json.Serialization.JsonIgnore]
		public string? ApiKey { get; set; }

		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMember]
		[System.Text.Json.Serialization.JsonIgnore]
		public LlmUsage? Usage { get; set; }

		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMember]
		[System.Text.Json.Serialization.JsonIgnore]
		public Building.Model.GoalStep? Step { get; set; }
		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMember]
		[System.Text.Json.Serialization.JsonIgnore]
		public Building.Model.Goal? Goal { get; set; }
	}
}
