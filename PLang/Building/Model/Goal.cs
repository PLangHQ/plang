using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PLang.Attributes;
using PLang.Events;
using PLang.Events.Types;
using PLang.Modules;
using PLang.Runtime;
using System;
using System.Diagnostics;
using System.IO.Abstractions;
using System.Runtime.Serialization;
using static PLang.Modules.BaseBuilder;

namespace PLang.Building.Model
{
	public enum Visibility
	{
		Private = 0, Public = 1
	}

	public class Goal
	{
		public Goal()
		{
			GoalSteps = new List<GoalStep>();
			Injections = new();
			SubGoals = new();
		}

		public Goal(string goalName, List<GoalStep> steps)
		{
			this.GoalName = goalName;
			this.GoalSteps = steps;
			GoalSteps = new List<GoalStep>();
			Injections = new();
			SubGoals = new();
		}

		public string GoalName { get; set; }
		public string? Comment { get; set; }

		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMemberAttribute]
		[System.Text.Json.Serialization.JsonIgnore]
		public string Text { get
			{
				return GetGoalAsString();
			}
		}

		public List<GoalStep> GoalSteps { get; set; }
		public List<string> SubGoals { get; set; }
		public string? Description { get; set; }
		[LlmIgnore]
		public Visibility Visibility { get; set; }
		
		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMemberAttribute]
		[System.Text.Json.Serialization.JsonIgnore]
		public string AppName { get; set; }
		public string GoalFileName { get; set; }

		[LlmIgnore]
		public string PrFileName { get; set; }

		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMemberAttribute]
		[System.Text.Json.Serialization.JsonIgnore]
		[LlmIgnore]
		public string Path { get { return RelativeGoalPath; } }
		[LlmIgnore]
		public string RelativeGoalPath { get; set; }
		[LlmIgnore]
		public string CurrentPath { get; set; }
		[LlmIgnore]
		public string RelativeGoalFolderPath { get; set; }
		[LlmIgnore]
		public string RelativePrPath { get; set; }
		
		[LlmIgnore]
		public string RelativePrFolderPath { get; set; }
		
		[LlmIgnore]
		[IgnoreWhenInstructed]
		public string AbsoluteGoalPath { get; set; }

		[LlmIgnore]
		[IgnoreWhenInstructed]
		public string AbsoluteGoalFolderPath { get; set; }

		[LlmIgnore]
		[IgnoreWhenInstructed]
		public string AbsolutePrFilePath { get; set; }

		[LlmIgnore]
		[IgnoreWhenInstructed]
		public string AbsolutePrFolderPath { get; set; }

		[LlmIgnore]
		[IgnoreWhenInstructed]
		public string AbsoluteAppStartupFolderPath { get; set; }

		[LlmIgnore]
		public string RelativeAppStartupFolderPath { get; set; }
		[LlmIgnore]
		public string BuilderVersion { get; set; }
		public GoalInfo GoalInfo { get; set; }

		[LlmIgnore]
		public List<Injections> Injections { get; set; }

		[LlmIgnore]
		//Signature should be used when goal is deployed
		//this allows for validating the publisher and that code has not changed.
		public string Signature { get; set; }
		
		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMemberAttribute]
		[System.Text.Json.Serialization.JsonIgnore]
		public bool HasChanged { get; set; }

		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMemberAttribute]
		[System.Text.Json.Serialization.JsonIgnore]
		public bool? IsValid { get; set; } = null;

		[LlmIgnore]
		public string Hash { get; set; }

		private Goal? parentGoal;
		[Newtonsoft.Json.JsonIgnore]
		[IgnoreDataMemberAttribute]
		[System.Text.Json.Serialization.JsonIgnore]
		public Goal? ParentGoal {
			get
			{
				// Inside a request the caller is kept per request (GoalRuntimeState), since this
				// Goal object is shared by every engine. The field is the value set when the
				// goal was parsed, or set outside a request.
				var state = GoalRuntimeState.Current;
				if (state != null && state.TryGetParentGoal(this, out var requestParentGoal)) return requestParentGoal;
				return parentGoal;
			}
			set
			{
				if (value?.Hash != null && value?.Hash == Hash) return;

				var state = GoalRuntimeState.Current;
				if (state != null)
				{
					state.SetParentGoal(this, value);
					return;
				}
				parentGoal = value;
			}
		}

		/// <summary>
		/// Sets the parent the goal has in its goal file (the first goal of the file). That is
		/// part of what was parsed, not of a request, so it is never kept per request.
		/// </summary>
		public void SetParsedParentGoal(Goal? value)
		{
			if (value?.Hash != null && value?.Hash == Hash) return;
			parentGoal = value;
		}

		[IgnoreWhenInstructed]
		[LlmIgnore]
		public bool IsSystem { get; set; }

		// The system layer the goal comes from: 0 is the app's own system folder, 1 and up the system folders of the apps
		// above it, SystemLayers.Runtime the runtime's. null for every other goal.
		[IgnoreWhenInstructed]
		[LlmIgnore]
		[Newtonsoft.Json.JsonIgnore]
		[System.Text.Json.Serialization.JsonIgnore]
		public int? SystemLayer { get; set; }


		[IgnoreWhenInstructed]
		[LlmIgnore]
		public int CurrentStepIndex { get; set; }
		public string GetGoalAsString()
		{
			string goal = "";
			if (!string.IsNullOrWhiteSpace(Comment)) goal = $"/ {this.Comment}\n";
			goal += this.GoalName + "\n";
			foreach (var step in GoalSteps)
			{
				if (!string.IsNullOrWhiteSpace(step.Comment)) goal += $"/ {step.Comment}\n";
				goal += "- ".PadLeft(step.Indent, ' ') + step.Text + "\n";
			}
			return goal;
		}



		internal void Deconstruct(out object goal, out object error)
		{
			throw new NotImplementedException();
		}

		public Dictionary<string, string>? IncomingVariablesRequired { get; set; }
		[LlmIgnore]
		public string? DataSourceName { get; set; }
		[LlmIgnore]
		public bool IsSetup { get; set; }
		[LlmIgnore]
		public bool IsEvent { get; set; }

		private RuntimeEvent? runtimeEvent;
		[LlmIgnore]
		public RuntimeEvent Event
		{
			// The event that called the goal, set per request like ParentGoal (GoalRuntimeState):
			// on the shared Goal one request's event would show on another request's goal.
			get
			{
				var state = GoalRuntimeState.Current;
				if (state != null && state.TryGetEvent(this, out var requestEvent)) return requestEvent!;
				return runtimeEvent!;
			}
			set
			{
				var state = GoalRuntimeState.Current;
				if (state != null)
				{
					state.SetEvent(this, value);
					return;
				}
				runtimeEvent = value;
			}
		}

		public static Goal NotFound { get
			{
				return new Goal("NotFound", new());
			}
		}

		public static Goal Builder
		{
			get
			{
				return new Goal("Builder", new());
			}
		}

	}

	

}
