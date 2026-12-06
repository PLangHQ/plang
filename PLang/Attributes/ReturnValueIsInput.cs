using System;

namespace PLang.Attributes
{
	/// <summary>
	/// The method reads the variable its result is written to, e.g. the list it adds to. When the step fails, that
	/// variable keeps its value.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method)]
	public class ReturnValueIsInput : Attribute
	{
	}
}
