using AngleSharp.Html.Dom;
using IdGen;
using LightInject;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using NBitcoin;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpenAI.Assistants;
using Org.BouncyCastle.Crypto.Prng;
using PLang.Attributes;
using PLang.Building.Model;
using PLang.Building.Parsers;
using PLang.Errors;
using PLang.Errors.Builder;
using PLang.Errors.Runtime;
using PLang.Interfaces;
using PLang.Models;
using PLang.Runtime;
using PLang.Services.DbService;
using PLang.Services.EventSourceService;
using PLang.Services.LlmService;
using PLang.Utils;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using static PLang.Modules.DbModule.Builder;
using static PLang.Modules.DbModule.ModuleSettings;
using static PLang.Modules.DbModule.Program;
using static PLang.Modules.UiModule.Program;
using Instruction = PLang.Building.Model.Instruction;

namespace PLang.Modules.DbModule;

public class Builder : BaseBuilder
{
	private readonly IPLangFileSystem fileSystem;
	private readonly IDbServiceFactory dbFactory;
	private readonly ISettings settings;
	private readonly PLangAppContext appContext;
	private readonly ILlmServiceFactory llmServiceFactory;
	private readonly ITypeHelper typeHelper;
	private readonly ILogger logger;
	private readonly VariableHelper variableHelper;
	private ModuleSettings dbSettings;
	private readonly IGoalParser goalParser;
	private readonly ProgramFactory programFactory;

	public Builder(IPLangFileSystem fileSystem, IDbServiceFactory dbFactory, ISettings settings, PLangAppContext appContext,
		ILlmServiceFactory llmServiceFactory, ITypeHelper typeHelper, ILogger logger,
		VariableHelper variableHelper, ModuleSettings dbSettings, IGoalParser goalParser, ProgramFactory programFactory) : base()
	{
		this.fileSystem = fileSystem;
		this.dbFactory = dbFactory;
		this.settings = settings;
		this.appContext = appContext;
		this.llmServiceFactory = llmServiceFactory;
		this.typeHelper = typeHelper;
		this.logger = logger;
		this.variableHelper = variableHelper;
		this.dbSettings = dbSettings;
		this.goalParser = goalParser;
		this.programFactory = programFactory;

		this.dbSettings.UseInMemoryDataSource = true;
		this.dbSettings.IsBuilder = true;
	}

	public record DbGenericFunction(string Reasoning, string Name,
		List<Parameter>? Parameters = null, List<ReturnValue>? ReturnValues = null,
		List<string>? TableNames = null, Dictionary<string, string>? AffectedColumns = null, string? Warning = null) : GenericFunction(Reasoning, Name, Parameters, ReturnValues);



	public override async Task<(Instruction?, IBuilderError?)> Build(GoalStep goalStep, IBuilderError? previousBuildError = null)
	{
		(var methodsAndTables, var error) = await GetMethodsAndTables(goalStep, previousBuildError);
		if (error != null) return (null, error);

		var dataSource = methodsAndTables!.DataSource;

		if (dataSource == null && goalStep.Goal.IsSetup && goalStep.Goal.GoalName.Equals("Setup"))
		{
			var result = await dbSettings.GetAllDataSourcesForBuilder();
			if (result.Error != null) return (null, result.Error);

			dataSource = result.DataSources.FirstOrDefault(p => p.IsDefault);
			goalStep.Goal.DataSourceName = dataSource.Name;
		}

		if (dataSource == null)
		{
			dataSource = context.DataSource;
		}

		// A step that names no datasource and no table to find one by (`execute sql "vacuum into @path"`) runs on the
		// app's default datasource, as it does at runtime.
		if (dataSource == null)
		{
			var result = await dbSettings.GetAllDataSourcesForBuilder();
			if (result.Error == null) dataSource = result.DataSources.FirstOrDefault(p => p.IsDefault);
		}

		string sqlType = "sqlite";
		string system = "";
		if (dataSource != null)
		{
			sqlType = dataSource.TypeFullName;
		}

		if (methodsAndTables.Tables.Count > 0)
		{
			system += @$"
<dataSourceAndTableInfos>";
			foreach (var table in methodsAndTables.Tables)
			{
				system += $@"
DataSource name: {table.DataSource?.NameInStep ?? dataSource?.NameInStep}
Table name: {table.Name}
Columns: {JsonConvert.SerializeObject(table.Columns)}
----
";
			}
			system += "</dataSourceAndTableInfos>";
		}
		if (dataSource != null)
		{
			system += @$"

Additional json Response explaination:
- Datasource(s) to available: {dataSource.NameInStep}
- TableNames: List of tables defined in sql statement
- AffectedColumns: Dictionary of affected columns with type(primary_key|select|insert|update|delete|create|alter|index|drop|where|order|other), e.g. select name from users where id=1 => 'name':'select', 'id':'where'
- for `IN (@parameter)` statements => The parameter type should be System.Array

Rules:
- You MUST generate valid sql statement for {sqlType}
- Number(int => long) MUST be type System.Int64 unless defined by user.
- Keep ParameterInfo TypeFullName as sql type, e.g. column that is date/time map it to appropriate c# type, e.g. System.DateTime
- string in user sql statement should be replaced with @ parameter in sql statement and added as parameters in ParamterInfo but as strings. Strings are as is in the parameter list.
- EVERY %variable% the user writes in the sql becomes an @parameter in the sql you return and one entry in the parameter list. This holds at every place the %variable% stands, in any clause: where, join, case expression, CTE (with .. as), subquery, window function, select list. A %variable% used many times is the same @parameter every time and is listed once. The sql you return contains no %variable% (a table or column name that is a %variable% is the one exception), and every parameter you list is used in the sql. Copying a long sql: check each %variable% again at the end.
  e.g. `with per as (select case %tab% when 'a' then 1 else 2 end as d) select * from t where server = %name% and %tab% = 'a'` => sql: `with per as (select case @tab when 'a' then 1 else 2 end as d) select * from t where server = @name and @tab = 'a'`, parameters: @tab = %tab%, @name = %name%
- a LIKE pattern in a string is not a %variable%: `like 'a%'` and `like '%a%'` stay as they are";

			system += AppendSystemDependingOnMethod(methodsAndTables, dataSource);
		}
		if (methodsAndTables.Tables.Count > 0)
		{
			system += $@"
- Definition for List<ParameterInfo> => ParameterInfo(string ParameterName, object? VariableNameOrValue, string TypeFullName)
- use <dataSourceAndTableInfos> to build a valid sql for {sqlType}
";

		}
		if (dataSource != null)
		{
			system += $@"
- The main dataSourceName for database operations is: ""{dataSource.NameInStep}"". The dataSourceName is provided by external and MUST NOT be modified. Any variable in datasource name will be provided at later time.

The dataSourceName is provided by external and MUST NOT be changed in any way. Any variable in dataSourceName will be provided at later time and MUST stay as is.
";

			if (dataSource.AttachedDbs.Count > 0)
			{
				system += @"
- Make sure to sort the dataSourceNames in your response so that the table marked as main comes first. For example:
	let say there are 2 data sources, 'marketing' and 'data'
	`select * from main.products p join marketing.hits h on p.id=h.productId`
	then use <dataSourceAndTableInfos> to determine what dataSourceName the products table belongs and sort it as first in dataSourceNames OR as user intends it to be";

				List<string> aliases = ["main"];
				aliases.AddRange(dataSource.AttachedDbs.Select(p =>
				{
					return p.Alias;
				}));

				string strDataSources = string.Join("\", \"", aliases);
				system += $@"
This sql statement will ATTACH in sqlite: ""{strDataSources}"". That means tables in sql statements MUST be prefixed.
'main.' data source should always be listed first in dataSourceNames Parameters (in this case it is '{dataSource.NameInStep}')

<prefix_examples>
`select * from products p join analytics a on p.id=a.productId` => sql = ""SELECT * FROM {aliases[0]}.products p JOIN {aliases[1]}.analytics a ON p.id=a.productId""
</prefix_example>
In this example above we assume 'products' table belongs to the dataSource '{dataSource.NameInStep}' which is referenced as '{aliases[0]}.', and 'analytics.' belongs to the datasource {aliases[1]}.
Use <dataSourceAndTableInfos> to construct the valid sql
";

			}
		}


		AppendToSystemCommand(system);
		var buildResult = await base.BuildWithClassDescription<DbGenericFunction>(goalStep, methodsAndTables.ClassDescription, previousBuildError);
		if (buildResult.BuilderError != null) return buildResult;

		var gf = buildResult.Instruction.Function as DbGenericFunction;

		if (gf == null || gf.Name == "N/A")
		{
			return (null, new StepBuilderError("Could not map step to a function", goalStep, Retry: false));
		}

		if (gf.Name == "ExecutePlang")
		{
			return buildResult;
		}

		// A %variable% the llm left in the sql text is bound as a parameter, and a parameter the sql does
		// not use is reported, so the sql and its parameter list always describe the same statement.
		var (reconciled, sqlVariableError) = SqlVariables.Apply(gf, goalStep.Text);
		if (sqlVariableError != null)
		{
			return (null, new StepBuilderError(sqlVariableError, goalStep, Retry: true));
		}
		if (!ReferenceEquals(reconciled, gf))
		{
			gf = reconciled;
			buildResult.Instruction = buildResult.Instruction with { Function = gf };
		}

		var dataSourceNameParam = gf.GetParameter<string>("dataSourceName");
		if (dataSourceNameParam?.Contains("%variable0%") == true)
		{
			// %variable0% is the runtime's placeholder for the datasource variable and the model has
			// echoed it back. With no datasource in context this fell over on ds.NameInStep; now it is
			// reported as the invalid answer it is and the step builds again.
			var ds = context.DataSource;
			if (ds?.NameInStep != null && !ds.NameInStep.Contains("%variable0%"))
			{
				var updatedParams = gf.Parameters
					.Select(p => p.Name == "dataSourceName" ? p with { Value = ds.NameInStep } : p)
					.ToList();

				gf = gf with { Parameters = updatedParams };
				buildResult.Instruction = buildResult.Instruction with { Function = gf };
				dataSourceNameParam = ds.NameInStep;
			}
			else
			{
				return (null, new StepBuilderError("dataSourceName cannot contain %variable0%. Use the datasource the step names, e.g. users/%userId%, or leave it out when the step names none", goalStep, Retry: true));
			}
		}
		if (dataSourceNameParam?.Contains("%") == true && !VariableHelper.IsVariable(dataSourceNameParam))
		{
			var dsResult = await dbSettings.GetDataSourceForBuilder(dataSourceNameParam, goalStep, false);
			if (dsResult.Error != null) return (null, dsResult.Error);
		}
		else if (string.IsNullOrEmpty(dataSourceNameParam))
		{
			var hasDataSourceName = methodsAndTables.ClassDescription.Methods[0].Parameters.FirstOrDefault(p => p.Name == "dataSourceName");
			if (hasDataSourceName == null)
			{
				return buildResult;
			}

			List<string>? dsNames = gf.GetParameter<List<string>>("dataSourceNames");

			if (dataSource == null && (dsNames == null || dsNames.Count == 0))
			{
				return (null, new StepBuilderError("Missing dataSourceName. Please include it", goalStep));
			}

			if (dsNames?.Count > 0)
			{
				foreach (var dsName in dsNames)
				{
					(_, var error2) = await dbSettings.GetDataSourceForBuilder(dsName, goalStep, false);
					if (error2 != null) return (null, error2);
				}


				dsNames = dsNames.OrderBy(s => s.Equals("main", StringComparison.OrdinalIgnoreCase) ? 0 : 1).ToList();
				int dsIdx = gf.Parameters.FindIndex(p => p.Name == "dataSourceNames");
				if (dsIdx != -1)
				{
					gf.Parameters[dsIdx] = gf.Parameters[dsIdx] with { Value = dsNames };

					buildResult.Instruction = buildResult.Instruction with { Function = gf };
				}

				int sqlIdx = gf.Parameters.FindIndex(p => p.Name == "sql");
				if (sqlIdx != -1)
				{

					var sql = gf.GetParameter<string>("sql");
					// todo: fix this should be done in the builder
					var mainDataSource = dsNames.FirstOrDefault();
					sql = sql.Replace(mainDataSource + ".", "main.");

					gf.Parameters[sqlIdx] = gf.Parameters[sqlIdx] with { Value = sql };

					buildResult.Instruction = buildResult.Instruction with { Function = gf };
				}

			}
			else
			{

				int idx = gf.Parameters.FindIndex(p => p.Name == "dataSourceName");
				if (idx != -1)
				{

					gf.Parameters[idx] = gf.Parameters[idx] with { Value = dataSource.NameInStep ?? dataSource.Name };

					buildResult.Instruction = buildResult.Instruction with { Function = gf };
				}
			}
		}
		/*
		var parameters = gf.GetParameter<List<ParameterInfo>>("sqlParameters");

		if (parameters != null && parameters.Count > 0)
		{
			return await ValidateSqlAndParameters(goalStep, insertAppend, buildResult.Instruction);
		}
		*/

		return buildResult;
	}

	private string AppendSystemDependingOnMethod(MethodsAndTables methodsAndTables, DataSource dataSource)
	{
		string system = "";
		if (methodsAndTables.ContainsMethod("insert"))
		{
			system += @"\n- when user defines to write into come sort of %id%, then choose the method which select id of row back
- ignore on duplicate should set validateAffectedRows=false";
			if (dataSource?.KeepHistory == true)
			{
				system += "\n- YOU MUST include ParameterInfo(\"@id\", \"auto\", \"System.Int64\") in your response AND modify the sql to include that column and parameter";
				system += "\n- Make sure to include @id in sql statement and sqlParameters. Missing @id will cause invalid result.";
				system += "\n- Plang will handle retrieving the inserted id, only create the insert statement, nothing regarding retrieving the last id inserted";
				system += "\n- When user is doing upsert(on conflict update), make sure to return the id of the table on the update sql statement";
				system += "\n- When doing insert with a select statement, e.g. `insert into table (column1, column2) select column1, column2 where id=%id%`, the insert statement needs to contain 'id' column and select statement must contain @auto where the id will be inserted. DO NOT confuse the id from the select and insert statements";
			}
			else
			{
				system += "\n- When user want to do InsertAndSelectIdOfInsertedRow, include the select statment to get the id of inserted row";
			}
		}
		else
		{
			if (!methodsAndTables.ContainsMethod("CreateTable"))
			{
				system += @"
- When generating SQL statements, only include columns that are explicitly specified by the user in their intent or provided variable structure. 
- Do not assume or include all columns from the table schema unless the user requests it. ";
			}
		}
		if (methodsAndTables.ContainsMethod("CreateTable"))
		{
			string autoIncremental = (dataSource.KeepHistory) ? "(NO auto increment)" : "auto incremental";
			system += $"\n- On CreateTable, include primary key, id, not null, {autoIncremental} when not defined by user. It must be long";
		}
		if (methodsAndTables.ContainsMethod("update") || methodsAndTables.ContainsMethod("delete"))
		{
			system += $"\n- When sql statement is missing WHERE statement, give a Warning";
		}
		if (methodsAndTables.ContainsMethod("select"))
		{
			system += @$"
- when user defines select * from XXX, keep the * in sql
- You MUST generate ReturnValues for the select statement, see <select_example>
- when user defines to write the result into a %variable%, then ReturnValues is only 1 item.
- when user defines, write to %variable%, then result is an object

<select_example>
`select * from address where id=%id%, write to %address%` => ReturnValues => VariableName: address
`select name, address, zip from users where id=%id%, write to %user%` => ReturnValues => VariableName: user
`select count(*) as totalCount, sum(amount) as totalAmount, zip from orders where id=%id%, write to %orders%` => ReturnValues => VariableName: orders
`select id as %productId% from products` => sql=""select id as productId from products"", ReturnValues => VariableName: productId
<select_example>
";


		}

		if (methodsAndTables.DataSource?.AttachedDbs.Count > 0)
		{
			system += $@"
sql statement contains multiple datasource. The first datasource is referenced as 'main' in the sql statement and MUST contain the original name({methodsAndTables.DataSource.NameInStep}) in dataSourceNames
<select_example>
`select main.title, analytics.hits from main.products p join analytics.hits h on p.id=h.productId` => main MUST contain the original datasource name in dataSourceNames but MUST keep main in sql statement 
</select_example>

DO NOT CHANGE main. prefix
";
		}

		if (methodsAndTables.ContainsMethod("ExecuteDynamicSql"))
		{
			system += @"
- for dynamic sql, keep dynamic table and columns names in sql statement, e.g. select * from %type%Options, then keep %type% for in the sql statement
";
		}

		if (methodsAndTables.ContainsMethod("SelectOneRow"))
		{
			system += $@"
- when user defines select * from XXX, keep the * in sql
- select statement that retrieves columns and does not write the result into a variable, then each column selected MUST be in ReturnValues where the name of the column is the name of the variable. e.g. `select id from products` => ReturnValues: 'id'
- user might define his variable in the select statement, e.g. `select id as %articleId% from article where id=%id%`, the intent is to write into %articleId%, make sure to adjust the sql to be valid
- Returning 1 mean user want only one row to be returned (limit 1)

<select_example>
`select id from users where id=%id%` => ReturnValues => VariableName:  id
`select price as selectedPrice from products where id=%id%` => ReturnValues => VariableName: selectedPrice
`select postcode as %zip% from address where id=%id%` => ReturnValues => VariableName: zip
<select_example>
";
		}
		return system;
	}

	[Description("DataSource Name can contain variables, e.g. /user/%user.id%, then IsDynamic=true or it can be something string such as 'data', 'analytics', etc. then IsDynamic=false")]
	public record DataSourceName(string Name, bool IsDynamic);

	public record Table(string Name)
	{
		[LlmIgnore]
		public DataSource DataSource { get; set; }
		public string DataSourceName { get; set; }
		public List<ColumnInfo> Columns { get; internal set; }
	}
	[Description("Methods is dictionary(key:value). Key is method name, Value is confidents level(low|medium|high).  Tables that are in the sql statement. DataSourceNames defined by the user.")]
	public record MethodsAndTables(string Reasoning, Dictionary<string, string> Methods, List<Table> Tables, List<DataSourceName>? DataSourceNames = null)
	{
		[LlmIgnore]
		public DataSource? DataSource { get; set; }

		[LlmIgnore]
		public ClassDescription ClassDescription { get; set; }
		/*
					[LlmIgnore]
					public OrderedDictionary<DataSourceName, List<TableInfo>> DataSourceWithTableInfos { get; set; } = new();
		*/
		public bool ContainsMethod(string name)
		{
			return Methods.FirstOrDefault(p => p.Key.Contains(name, StringComparison.OrdinalIgnoreCase) && p.Value == "high").Key != null;
		}
	};

	public async Task<(MethodsAndTables?, IBuilderError?)> GetMethodsAndTables(GoalStep step, IBuilderError? previousBuildError = null)
	{
		string system = @"Determine which <methods> fit best with the user intent for this DbModule. 
This is pre-processing to choose selection of possible <methods>, so you can suggest multiple methods. 
For Select, Insert, Update, Delete, CreateTable and Execute methods, list out the table names that are affected
When a you cannot determine method for the user intentented sql statement, use Execute(when sql is know) or ExecuteDynamicSql(when sql cannot be determined)
When table name is unknown at built time because it is created with variable, use ExecuteDynamicSql, e.g. select * from %tableName%, or select * from %type%Options
When the user points to a sql file (a path ending in .sql), the sql lives in that file and you MUST choose QuerySqlFile for reads or ExecuteSqlFile for writes, never Select, SelectOneRow or any method that takes a sql statement. This holds even when the user asks for one row, a row limit is a parameter of QuerySqlFile. Both take the step's name=value pairs as parameters, e.g. `execute sql/mark.sql, email=%email%` => parameters [{""ParameterName"":""@email"",""VariableNameOrValue"":""%email%""}]

## Scheme explained: 
- Reasoning: explain why you chose method(s)
- Methods: dictionary(key:value). Key is method name, Value is confidents level(low|medium|high)
- TableNames: List of tables that are used in user sql pseudo code
- DataSourceNames: list of datasource names defined by the user. Can be null
";

		var programType = typeHelper.GetRuntimeType(step.ModuleType);
		if (programType == null) return (null, new StepBuilderError($"Could not load type {step.ModuleType}", step));

		var classDescriptionHelper = new ClassDescriptionHelper();
		var (classDescription, error) = classDescriptionHelper.GetClassDescription(programType);
		if (error != null) return (null, error);

		List<object> methodList = new();
		foreach (var method in classDescription.Methods)
		{
			methodList.Add(new
			{
				Method = method.MethodName,
				Description = method.Description,
			});
		}

		system += $"\n<methods>\n{JsonConvert.SerializeObject(methodList)}\n</methods>";
		if (previousBuildError != null)
		{
			system += $"\n\nAdjust your response as last llm request gave this error: {previousBuildError.Message}";
		}
		(var methodsAndTables, error) = await LlmRequest<MethodsAndTables>(system, step);
		if (error != null) return (null, error);

		// lets construction a new class description with only data that is needed
		var classDescResult = GetNewClassDescription(step, classDescription, methodsAndTables);
		if (classDescResult.Error != null) return (null, classDescResult.Error);

		bool methodHasDataSourceName = classDescResult.HasDataSourceName;
		methodsAndTables.ClassDescription = classDescResult.ClassDescription;

		var stepDataSource = context.DataSource;
		if (stepDataSource == null && step.Goal.IsSetup)
		{
			// In an incremental build the goal's 'create data source' step may not have run
			// this session, so context.DataSource is null. Recover the goal's datasource from
			// its known name (Goal.DataSourceName, carried over from the previous build by
			// GoalParser). The top-level 'setup' goal has no such step and defaults to 'data'.
			// Without this, create/alter-table steps in setup goals that use a non-default
			// datasource (e.g. Analytics -> 'analytics', Crawler -> 'crawler') fail to resolve.
			var dsName = !string.IsNullOrEmpty(step.Goal.DataSourceName) ? step.Goal.DataSourceName : "data";
			var dataSourceResult = await dbSettings.GetDataSourceForBuilder(dsName, step, false);
			if (dataSourceResult.Error != null && dataSourceResult.Error.StatusCode != 404) return (null, dataSourceResult.Error);
			if (dataSourceResult.DataSource != null)
			{
				stepDataSource = dataSourceResult.DataSource;
				context.DataSource = stepDataSource;
			}
			else if (dsName.Equals("data", StringComparison.OrdinalIgnoreCase))
			{
				var createDataSourceResult = await dbSettings.CreateDataSource("data", "sqlite", true, true);
				if (createDataSourceResult.Error != null) return (null, new BuilderError(createDataSourceResult.Error));

				stepDataSource = createDataSourceResult.DataSource;
				context.DataSource = stepDataSource;
				step.Goal.DataSourceName = stepDataSource.Name;
			}
		}
		if (methodsAndTables.DataSourceNames == null || methodsAndTables.DataSourceNames.Count == 0)
		{
			// todo: hack with execute sql file
			if (methodsAndTables.ContainsMethod("ExecuteSqlFile") ||
				methodsAndTables.ContainsMethod("ExecuteDynamicSql") ||
				methodsAndTables.ContainsMethod("QueryDynamicSql") ||
				methodsAndTables.ContainsMethod("ExecutePlang") ||
				methodsAndTables.ContainsMethod("SetDataSourceNames")
				|| (methodsAndTables.Tables.Count > 0 && methodsAndTables.Tables[0].Name == "ExecuteDynamicSql"))
			{
				if (stepDataSource != null)
				{
					methodsAndTables.DataSource = stepDataSource;
					methodsAndTables.Tables.ForEach(p => p.DataSource = stepDataSource);
				}
				return (methodsAndTables, null);
			}
		}


		// A transaction step names a datasource and no table: `begin transaction "users/%userId%"` came back with a table
		// "users" now and then, which no datasource has, and the step did not build ("Datasource 'data' has not been built").
		bool transactionStep = methodsAndTables.ContainsMethod("BeginTransaction") || methodsAndTables.ContainsMethod("EndTransaction")
			|| methodsAndTables.ContainsMethod("Rollback");
		if (transactionStep) methodsAndTables.Tables?.Clear();

		if (!methodHasDataSourceName || transactionStep)
		{
			if (stepDataSource != null)
			{
				methodsAndTables.DataSource = stepDataSource;
				methodsAndTables.Tables?.ForEach(p => p.DataSource = stepDataSource);
			}
			return (methodsAndTables, null);
		}



		// tables names are only needed for select, update, delete, insert, etc.
		if (methodsAndTables.Tables == null || methodsAndTables.Tables.Count == 0)
		{
			if (methodsAndTables.ContainsMethod("select") || methodsAndTables.ContainsMethod("update")
				 || methodsAndTables.ContainsMethod("insert") || methodsAndTables.ContainsMethod("delete"))
			{
				return (null, new StepBuilderError("You must provide TableNames", step));
			}
		} 


		List<DataSource> dataSources = new();
		var program = GetProgram(step);
		// A step that lists its datasources names the order itself, and the runtime resolves a table
		// that is in several of them to the first one listed, so the build does the same.
		var datasourcesListedByStep = methodsAndTables.DataSourceNames?.Count > 1;
		if (methodsAndTables.DataSourceNames?.Count > 0)
		{
			foreach (var dsName in methodsAndTables.DataSourceNames)
			{				
				(var dataSource, var dsError) = await dbSettings.GetDataSourceForBuilder(dsName.Name);
				if (dsName.IsDynamic && dsError != null && dsError.StatusCode == 404) continue;
				if (dsError != null) return (null, dsError);

				dataSources.Add(dataSource);
			}
		}
		else
		{
			(dataSources, error) = await dbSettings.GetAllDataSourcesForBuilder();
			if (error != null) return (null, error);

		}

		if (methodsAndTables.Tables != null && methodsAndTables.Tables.Count > 0)
		{
			if (dataSources != null && dataSources.Count > 0)
			{
				var dynamicTables = methodsAndTables.Tables.Where(p => p.Name.Contains("%"));
				if (dynamicTables.Count() > 0)
				{
					methodsAndTables.DataSource = dataSources[0];
					foreach (var dynamicTable in dynamicTables)
					{
						dynamicTable.DataSource = dataSources[0];
					}
				}
			}


			foreach (var dataSource in dataSources)
			{
				
				(var tableInfos, var dsError) = await program.GetDatabaseStructure(dataSource, methodsAndTables.Tables.Select(p => p.Name).ToList());
				if (dsError?.StatusCode == 404) continue;
				if (dsError != null)
				{
					// The step has not said which datasource it means, so every one is searched for the
					// table. One of them being unreachable is not a reason to fail the step: the table
					// is probably in another. A warning, and on to the next, and if no datasource has
					// the table the error below says so and names the ones that were searched.
					//
					// Failing here meant a database that happened to be down, a vpn not connected,
					// stopped a step that had nothing to do with it from building at all.
					logger.LogWarning($"{step.LineNumber}: could not read datasource '{dataSource.Name}' while looking for {string.Join(", ", methodsAndTables.Tables.Select(p => p.Name))}, skipping it: {dsError.Message?.ReplaceLineEndings(" ").Trim().MaxLength(120)}");
					continue;
				}

				foreach (var tableInfo in tableInfos)
				{
					var table = methodsAndTables.Tables.FirstOrDefault(p => p.Name == tableInfo.Name);
					if (table != null)
					{
						if (table.DataSource != null && datasourcesListedByStep) continue;

						if (table.DataSource != null && !methodsAndTables.ContainsMethod("ExecuteByConnectionString"))
						{
							return (null, new StepBuilderError($"At least two datasources have the table '{table.Name}'. They are '{table.DataSource.Name}' and '{dataSource.Name}'", step,
								FixSuggestion: $"Define the datasource you want to use in your step, e.g. {step.Text}, datasource: {dataSource.Name}", Retry: false));
						}
						table.DataSource = dataSource;
						table.DataSourceName = dataSource.NameInStep;
						table.Columns = tableInfo.Columns;
						if (methodsAndTables.DataSource == null)
						{
							methodsAndTables.DataSource = dataSource;
						}
						else if (methodsAndTables.DataSource.LocalPath != dataSource.LocalPath)
						{
							methodsAndTables.DataSource.Attach(dataSource.NameInStep, dataSource.LocalPath);
						}
					}
				}
			}

			var tablesWithMissingDataSource = methodsAndTables.Tables.Where(p => p.DataSource == null).ToList();
			if (tablesWithMissingDataSource.Count > 0)
			{
				// A table couldn't be located by scanning existing datasources. For a
				// create/alter-table step the table does not exist yet, so scanning can never
				// find it — fall back to the current context datasource (e.g. the one set by
				// this setup goal's 'create data source' step). This makes incremental builds
				// resolve create-table steps in goals using a non-default datasource, which
				// previously only worked in a full build (where earlier steps had populated it).
				// Gated to CreateTable so a genuine typo in a select/insert/update still errors.
				// A table an earlier step of this goal creates (`create table products` then `insert into products`
				// in a Setup goal) does not exist yet in the first build of an app, so no datasource has it.
				var createdHere = tablesWithMissingDataSource.All(t => IsCreatedEarlierInGoal(step, t.Name));
				var dataSourceForNew = stepDataSource ?? (methodsAndTables.DataSourceNames?.Count > 0 ? dataSources.FirstOrDefault() : dataSources.FirstOrDefault(p => p.IsDefault) ?? dataSources.FirstOrDefault());
				if (stepDataSource != null && methodsAndTables.ContainsMethod("CreateTable") || createdHere && dataSourceForNew != null)
				{
					var target = stepDataSource ?? dataSourceForNew!;
					foreach (var t in tablesWithMissingDataSource)
					{
						t.DataSource = target;
						t.DataSourceName = target.NameInStep;
					}
					if (methodsAndTables.DataSource == null) methodsAndTables.DataSource = target;
				}
				else
				{
					// The table is looked up in the in memory mirror a Setup goal fills when it is built.
					// A build in a process that never built that Setup goal, one goal from the dev chat
					// say, has an empty mirror for the datasource, and every table is "missing". That
					// is not a typo, it is a datasource that has not been built, and the same builder
					// event that handles an unknown datasource can build the Setup goal and retry.
					var mirrors = appContext.GetOrDefault<Dictionary<string, IDbConnection>>("AnchorMemoryDb", new(StringComparer.OrdinalIgnoreCase)) ?? new(StringComparer.OrdinalIgnoreCase);
					var unbuilt = dataSources.FirstOrDefault(p => p.TypeFullName == typeof(Microsoft.Data.Sqlite.SqliteConnection).ToString()
						&& (!mirrors.TryGetValue(p.Name, out var mirror) || MirrorIsEmpty(mirror)));
					if (unbuilt != null)
					{
						var notBuilt = new StepBuilderError($"Datasource '{unbuilt.Name}' has not been built in this process, so its tables are unknown", step, Key: "DataSourceNotFound", Retry: false);
						notBuilt.Properties = new() { ["DataSourceName"] = unbuilt.Name };
						return (null, notBuilt);
					}

					(var tableSuggestions, error) = await GetTableSuggestions(tablesWithMissingDataSource);
					if (error != null) return (null, error);

					// Naming the table alone leaves the developer guessing where it was looked for.
					// Say which datasources were searched, and where that list came from: the step's
					// own ds:, or every datasource the app has when the step names none.
					var searched = dataSources.Count == 0 ? "none" : string.Join(", ", dataSources.Select(p => $"'{p.Name}'"));
					var source = methodsAndTables.DataSourceNames?.Count > 0
						? $"the datasource named in the step (ds: {string.Join(", ", methodsAndTables.DataSourceNames.Select(p => $"\"{p.Name}\""))})"
						: "every datasource in this app, because the step names no ds:";
					return (null, new StepBuilderError($"Could not find table(s) {string.Join(",", tablesWithMissingDataSource.Select(p => p.Name))} in datasource(s) {searched}, searched because that is {source}. Either the table name is a typo, or the table has not been created yet: a table is created by a goal in Setup/, and a build that skips the setup goals (--goal=, which builds only what it names) never creates it."
						, step, FixSuggestion: tableSuggestions, Retry: false));
				}
			}
		}
		return (methodsAndTables, null);
	}

	private static bool IsCreatedEarlierInGoal(GoalStep step, string tableName)
	{
		if (step.Goal?.GoalSteps == null || string.IsNullOrEmpty(tableName)) return false;
		var pattern = @"\bcreate\s+table\s+(if\s+not\s+exists\s+)?[`""\[]?" + System.Text.RegularExpressions.Regex.Escape(tableName) + @"\b";
		return step.Goal.GoalSteps.TakeWhile(p => p != step)
			.Any(p => System.Text.RegularExpressions.Regex.IsMatch(p.Text ?? "", pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase));
	}

	// The mirror is opened on first use, so it can exist and still hold nothing: that is a
	// datasource whose Setup goal was never built in this process.
	private static bool MirrorIsEmpty(IDbConnection mirror)
	{
		try
		{
			using var command = mirror.CreateCommand();
			command.CommandText = "SELECT count(*) FROM sqlite_master WHERE type IN ('table', 'view')";
			return Convert.ToInt64(command.ExecuteScalar()) == 0;
		}
		catch
		{
			return false;
		}
	}

	private async Task<(string, IBuilderError)> GetTableSuggestions(List<Table> tablesWithMissingDataSource)
	{
		var program = GetProgram(GoalStep);
		var (dataSources, error) = await dbSettings.GetAllDataSourcesForBuilder();
		if (error != null) return (null, error);

		string suggestions = "";
		foreach (var table in tablesWithMissingDataSource)
		{
			foreach (var dataSource in dataSources)
			{
				var schemas = await program.GetDbScheme(dataSource);
				if (schemas.Scheme == null) continue;

				var tables = schemas.Scheme.Where(p => p.StartsWith(table.Name, StringComparison.OrdinalIgnoreCase));
				suggestions += string.Join("\n", tables.Select(p => $" - {p} (DataSource: {dataSource.NameInStep})\n"));
			}
		}

		if (suggestions != "")
		{
			suggestions = "Here are table suggestions:\n" + suggestions;
		}
		return (suggestions, null);
	}

	private (ClassDescription? ClassDescription, bool HasDataSourceName, IBuilderError? Error) GetNewClassDescription(GoalStep step, ClassDescription classDescription, MethodsAndTables? methodsAndTables)
	{
		if (methodsAndTables == null) return (null, false, new StepBuilderError($"No methods to choose from", step));

		bool methodHasDataSourceName = false;
		var newClassDescription = new ClassDescription();

		var selectMethod = methodsAndTables.Methods.FirstOrDefault(p => p.Key == "Select");
		if (selectMethod.Key != null && !methodsAndTables.Methods.ContainsKey("SelectWithMultipleDataSources"))
		{
			methodsAndTables.Methods.Add("SelectWithMultipleDataSources", selectMethod.Value);
		}
		selectMethod = methodsAndTables.Methods.FirstOrDefault(p => p.Key == "SelectOneRow");
		if (selectMethod.Key != null && !methodsAndTables.Methods.ContainsKey("SelectOneRowWithMultipleDataSources"))
		{
			methodsAndTables.Methods.Add("SelectOneRowWithMultipleDataSources", selectMethod.Value);
		}

		foreach (var methodSelection in methodsAndTables.Methods)
		{
			var method = methodSelection.Key;

			var methodInfo = classDescription.Methods.FirstOrDefault(p => p.MethodName.Equals(method));
			if (methodInfo == null) return (null, false, new StepBuilderError($"Method '{method}' does not exist in class", step));

			var so = classDescription.SupportingObjects.FirstOrDefault(p => p.MethodNames.Contains(method));
			if (so != null && newClassDescription.SupportingObjects.FirstOrDefault(p => p == so) == null)
			{
				newClassDescription.SupportingObjects.Add(so);
			}

			newClassDescription.Methods.Add(methodInfo);

			if (methodInfo.Parameters == null) continue;

			var dataSourceName = methodInfo.Parameters.FirstOrDefault(p => p.Name.Equals("dataSourceName"));
			if (dataSourceName == null)
			{
				dataSourceName = methodInfo.Parameters.FirstOrDefault(p => p.Name.Equals("dataSourceNames"));
				if (dataSourceName == null)
				{
					continue;
				}
			}
			methodHasDataSourceName = true;
		}

		return (newClassDescription, methodHasDataSourceName, null);
	}

	private async Task<(DataSource? DataSource, IBuilderError? Error)> GetDataSource(GoalStep step, DbGenericFunction gf, string keyName = "dataSourceName")
	{
		var dataSourceNames = gf.GetParameter<List<string>>(keyName);
		if (dataSourceNames == null)
		{
			dataSourceNames = gf.GetParameter<List<string>>(keyName + "s");
		}
		List<AttachedDb> attachedDbs = new();
		string? dataSourceName = null;
		if (dataSourceNames != null)
		{
			dataSourceName = dataSourceNames[0];
			if (dataSourceNames.Count > 1)
			{
				foreach (var name in dataSourceNames[1..])
				{
					var result = await dbSettings.GetDataSourceForBuilder(name, step, false);
					if (result.Error != null) return (null, result.Error);

					if (result.DataSource != null && !attachedDbs.Any(p => p.Path == result.DataSource.LocalPath))
					{
						attachedDbs.AddRange(new AttachedDb(result.DataSource.Name, result.DataSource.LocalPath));
					}
				}
			}
		}
		else
		{

			dataSourceName = gf.GetParameter<string>(keyName);
		}

		if (string.IsNullOrEmpty(dataSourceName) && step.Goal.IsSetup)
		{
			// A Setup goal without a datasource in its steps: the app's own database, "data", which always exists. The goal records it, the
				// run of the goal sets it as the datasource of the context (a step like CreateTable carries no datasource of its own).
				step.Goal.DataSourceName ??= "data";
				dataSourceName = step.Goal.DataSourceName;
		}

		if (string.IsNullOrEmpty(dataSourceName))
		{
			return (null, new StepBuilderError("No datasource name defined", step, StatusCode: 406));


		}

		if (VariableHelper.IsVariable(dataSourceName))
		{
			return (null, new StepBuilderError($"Cannot validate datasource that is variable: {dataSourceName}", step, StatusCode: 401));
		}

		var (dataSource, error) = await dbSettings.GetDataSourceForBuilder(dataSourceName, step, false);
		if (error != null) return (null, error);

		foreach (var attachDb in attachedDbs)
		{
			dataSource.Attach(attachDb.Alias, attachDb.Path);
		}
		
		return (dataSource, null);
	}

	public async Task<(Instruction, IBuilderError?)> BuilderExecuteSqlFile(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var (dataSource, error) = await GetDataSource(step, gf);
		if (error != null) return (instruction, error);

		var fileName = gf.GetParameter<string>("fileName");
		if (string.IsNullOrEmpty(fileName))
		{
			return (instruction, new StepBuilderError("Filename is empty", step));
		}

		var file = programFactory.GetProgram<Modules.FileModule.Program>(step);
		var readResult = await file.ReadTextFile(fileName);
		if (readResult.Error != null) return (instruction, new BuilderError(readResult.Error));

		(instruction, var parameters, var parameterError) = BindSqlFileParameters(step, instruction, gf, fileName, readResult.Content.ToString()!);
		if (parameterError != null) return (instruction, parameterError);

		var tableAllowList = GenericFunctionHelper.GetParameterValueAsList(gf, "tableAllowList");
		using var program = GetProgram(step);
		var result = await program.Execute(dataSource, readResult.Content.ToString(), tableAllowList, parameters);
		if (result.Error != null)
		{
			logger.LogWarning($"  - ❌ Sql statement got error - {result.Error.Message} - {step.Text} @ {step.RelativeGoalPath}:{step.LineNumber}");
			return (instruction, null);
		}
		logger.LogInformation($"  - ✅ Sql statement validated - {readResult.Content.ToString().MaxLength(30, "...")} - {step.Goal.RelativeGoalPath}:{step.LineNumber}");
		return (instruction, null);

	}

	/// <summary>
	/// Every @name the sql file binds must be in the parameter list, or the query fails when it runs ("Must add values
	/// for the following parameters"). The step writes name=%variable%, and the llm sometimes names the parameter
	/// after the variable instead; that is set right here. A @name the step gives no value for stops the build.
	/// The file is read on every build, so a @name added to the file later is caught too.
	/// </summary>
	public async Task<(Instruction, IBuilderError?)> BuilderQuerySqlFile(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var fileName = gf.GetParameter<string>("fileName");
		if (string.IsNullOrEmpty(fileName) || VariableHelper.ContainsVariable(fileName)) return (instruction, null);

		var file = programFactory.GetProgram<Modules.FileModule.Program>(step);
		var readResult = await file.ReadTextFile(fileName);
		if (readResult.Error != null || readResult.Content == null) return (instruction, null);

		var bound = BindSqlFileParameters(step, instruction, gf, fileName, readResult.Content.ToString()!);
		return (bound.Instruction, bound.Error);
	}

	private (Instruction Instruction, List<ParameterInfo> Parameters, IBuilderError? Error) BindSqlFileParameters(GoalStep step, Instruction instruction, DbGenericFunction gf, string fileName, string sql)
	{
		var parameters = gf.GetParameter<List<ParameterInfo>>("parameters");
		var (matched, missing) = SqlVariables.MatchFileParameters(sql, parameters, step.Text);
		if (missing.Count > 0)
		{
			var names = string.Join(", ", missing.Select(n => "@" + n));
			var example = string.Join(", ", missing.Select(n => $"{n}=%{n}%"));
			return (instruction, matched, new StepBuilderError($"{fileName} uses {names}, and the step gives no value for it. Pass each one as name=value in the step, e.g. {example}",
				step, "SqlFileParameterMissing", Retry: false));
		}

		if (parameters != null && matched.SequenceEqual(parameters)) return (instruction, matched, null);

		var renamed = matched.Where(m => parameters == null || !parameters.Contains(m)).Select(m => m.ParameterName);
		logger.LogInformation($"  - Parameters of {fileName} bound by the name in the step: {string.Join(", ", renamed)} - {step.RelativeGoalPath}:{step.LineNumber}");

		var updated = gf.Parameters.ToList();
		int idx = updated.FindIndex(p => p.Name == "parameters");
		if (idx != -1)
		{
			updated[idx] = updated[idx] with { Value = matched };
		}
		else
		{
			updated.Add(new Parameter("System.Collections.Generic.List`1[PLang.Modules.DbModule.Program+ParameterInfo]", "parameters", matched));
		}
		return (instruction with { Function = gf with { Parameters = updated } }, matched, null);
	}

	public async Task<IBuilderError?> BuilderExecuteDynamicSql(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		string sql = gf.GetParameter<string>("sql");
		var variables = SqlVariables.Find(sql);
		if (variables.Count > 0)
		{
			logger.LogWarning($"  - ⚠️ Dynamic sql will not be validated - {sql}");
			return null;
		}
		else
		{
			return new BuilderError("Sql statement does not contain dynamic variable. DO NOT select ExecuteDynamicSql, u se 'Execute' method");
		}
	}
	public async Task<IBuilderError?> BuilderExecute(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var (dataSource, error) = await GetDataSource(step, gf);
		if (error != null)
		{
			if (error.StatusCode == 401)
			{
				logger.LogWarning("  - ⚠️ Cannot validate sql, dont know datasource as it is a variable.");
				return null;
			}
			return error;
		}


		var sql = gf.GetParameter<string>("sql");
		if (VariableHelper.IsVariable(sql))
		{
			return new StepBuilderError("Do not use the Execute method when the sql is a %variable%. Use ExecuteDynamicSql method.", step);
		}

		var tableAllowList = gf.GetParameter<List<string>>("tableAllowList");
		var parameters = gf.GetParameter<List<ParameterInfo>?>("parameters");

		using var program = GetProgram(step);
		var result = await program.Execute(dataSource, sql, tableAllowList, parameters);
		if (result.Error != null)
		{
			return new BuilderError(result.Error) { Retry = false };
		}
		logger.LogInformation($"  - ✅ Sql statement validated - {sql.MaxLength(30, "...")} - {step.Goal.RelativeGoalPath}:{step.LineNumber}");
		return null;
	}

	public bool IsValidated(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		if (step.Goal.IsSetup || (AppContext.TryGetSwitch("Validate", out bool validate) && validate)) return false;
		if (gf.GetParameter<string>("sql") == null && gf.GetParameter<string>("fileName") == null) return false;
		// the sql file can change without the step changing; BuilderQuerySqlFile reads it on every build
		if (gf.Name == "QuerySqlFile") return false;

		if (instruction.Properties.TryGetValue("IsValidSql", out object? prop))
		{
			if (prop is JObject jObj)
			{
				var isValidSql = jObj.ToObject<ValidSql>();
				if (isValidSql == null) return false;

				var setupGoal = goalParser.GetGoals().FirstOrDefault(p => p.IsSetup && p.RelativePrPath == isValidSql.SetupRelativePrPath);
				if (setupGoal != null)
				{
					if (setupGoal.Hash == isValidSql.SetupHash) return true;
				}
			}
			else if (prop is JArray jArray)
			{
				var validSqls = jArray.ToObject<List<ValidSql>>();
				if (validSqls == null || validSqls.Count == 0) return false;

				foreach (var validSql in validSqls)
				{
					var setupGoal = goalParser.GetGoals().FirstOrDefault(p => p.IsSetup && p.RelativePrPath == validSql.SetupRelativePrPath);
					if (setupGoal != null)
					{
						if (setupGoal.Hash != validSql.SetupHash) return false;
					}
				}
				return true;
			}
		}
		return false;
	}

	public async Task<(Instruction?, IBuilderError?)> SetAsValidated(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		if (step.Goal.IsSetup)
		{
			return (instruction, null);
		}
		if (gf.GetParameter<string>("sql") == null && gf.GetParameter<string>("fileName") == null) return (instruction, null);

		var dataSourceName = gf.GetParameter<string>("dataSourceName");
		if (!string.IsNullOrEmpty(dataSourceName))
		{
			dataSourceName = ModuleSettings.ConvertDataSourceNameInStep(dataSourceName);
			var setupGoal = goalParser.GetGoals().FirstOrDefault(p => p.IsSetup && p.DataSourceName != null && p.DataSourceName.Equals(dataSourceName, StringComparison.OrdinalIgnoreCase));
		
			if (setupGoal == null)
			{
				logger.LogWarning($"  - ℹ️ Could not find setup file for data source '{dataSourceName}' - {step.RelativeGoalPath}:{step.LineNumber}", step);
				return (instruction, null);
			}

			var isValidSql = new ValidSql(setupGoal.Hash, setupGoal.RelativePrPath, dataSourceName, DateTime.Now);
			bool writeInstruction = !instruction.Properties.ContainsKey("IsValidSql");

			instruction.Properties.AddOrReplace("IsValidSql", isValidSql);
		}
		else
		{
			List<ValidSql> validSqls = new();
			var dataSourceNames = gf.GetParameter<List<string>>("dataSourceNames");
			if (dataSourceNames == null || dataSourceNames.Count == 0) return (instruction, null);

			foreach (var dsNameVar in dataSourceNames)
			{
				var dsName = ModuleSettings.ConvertDataSourceNameInStep(dsNameVar);
				if (dsName == null) continue;

				var setupGoal = goalParser.GetGoals().FirstOrDefault(p => p.IsSetup && p.DataSourceName?.Equals(dsName, StringComparison.OrdinalIgnoreCase) == true);
				if (setupGoal == null)
				{
					logger.LogWarning($"  - ℹ️ Could not find setup file for data source '{dsName}' - {step.RelativeGoalPath}:{step.LineNumber}", step);
					return (instruction, null);
				}

				validSqls.Add(new ValidSql(setupGoal.Hash, setupGoal.RelativePrPath, dsName, DateTime.Now));

			}

			instruction.Properties.AddOrReplace("IsValidSql", validSqls);
		}
		return (instruction, null);
	}

	public record ValidSql(string SetupHash, string SetupRelativePrPath, string DataSourceName, DateTime Updated);
	/// <summary>
	/// `where user=%Identity%` built as @Identity with the value "Identity" asks for the text, not the variable, and matches
	/// nothing or the wrong rows. A value that is the name of a %variable% of the step is refused, unless the step also
	/// writes that word as a value ('open', = open). Returns the error, or null.
	/// </summary>
	public static IBuilderError? VariableAsText(GoalStep step, List<ParameterInfo>? parameterInfos)
	{
		foreach (var p in parameterInfos ?? [])
		{
			var value = p.VariableNameOrValue?.ToString()?.Trim();
			if (string.IsNullOrEmpty(value) || value.Contains('%') || !step.Text.Contains($"%{value}%", StringComparison.OrdinalIgnoreCase)) continue;

			var word = Regex.Escape(value);
			if (Regex.IsMatch(step.Text, $@"(['""]{word}['""]|=\s*{word}(?![\w.%]))", RegexOptions.IgnoreCase)) continue;

			return new StepBuilderError($"{p.ParameterName} has the value \"{value}\", which is the text, while the step uses the variable %{value}%. The value must be \"%{value}%\".",
				step, "VariableAsText", Retry: true);
		}
		return null;
	}

	public async Task<(Instruction, IBuilderError?)> BuilderValidate(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var lost = VariableAsText(step, gf.GetParameter<List<ParameterInfo>>("sqlParameters"));
		if (lost != null) return (instruction, lost);

		var (dataSource, error) = await GetDataSource(step, gf);
		if (error != null)
		{
			if (error.StatusCode is 406 or 401) return (instruction, null);
			return (instruction, error);
		}

		if (VariableHelper.IsVariable(dataSource!.Name))
		{
			logger.LogWarning($"  - ⚠️ Cannot validate sql, dont know datasource as it is a variable: {dataSource.Name}");
			return (instruction, null);
		}

		List<string> MethodsToValidate = ["Select", "SelectOneRow", "SelectWithMultipleDataSources", "SelectOneRowWithMultipleDataSources", "Update", "InsertOrUpdate", "InsertOrUpdateAndSelectIdOfRow", "Insert", "InsertAndSelectIdOfInsertedRow", "Delete"];
		if (!MethodsToValidate.Contains(gf.Name)) return (instruction, null);

		var dataSourceName = gf.GetParameter<string?>("dataSourceName");
		if (!string.IsNullOrEmpty(dataSourceName) && dataSourceName.Contains("%variable0%"))
		{
			return (instruction, new StepBuilderError("dataSourceName cannot contain %variable0%", step));
		}

		var sql = GenericFunctionHelper.GetParameterValueAsString(gf, "sql");
		if (string.IsNullOrEmpty(sql)) return (instruction, new StepBuilderError("sql statement is missing", step));



		if (gf.Name.Contains("select", StringComparison.OrdinalIgnoreCase) && (gf.ReturnValues == null || gf.ReturnValues.Count == 0))
		{
			if (gf.Name.Contains("insert", StringComparison.OrdinalIgnoreCase))
			{
				return (instruction, new StepBuilderError("When selecting id back after insert/update statement you MUST have ReturnValues. According to user intent, is it enough to just do insert/update without selecting id?", step));
			}
			return (instruction, new StepBuilderError("Select statement MUST have ReturnValues", step));
		}

		if (gf.TableNames?.FirstOrDefault(p => p.Contains("%")) != null)
		{
			return (instruction, null);
		}

		if (gf.TableNames?.Any(p => p.Contains(".")) == true)
		{
			// when database is attached, the table name are prefixed. 
			// to validate, we need remove the prefix.
			foreach (var tableName in gf.TableNames)
			{
				if (tableName.Contains("."))
				{
					var newName = tableName.Substring(tableName.IndexOf(".") + 1);
					sql = sql.Replace(tableName, newName);
				}
			}
		}


		(var validSql, dataSourceName, error) = await IsValidSql(sql, dataSource, step);
		if (error == null)
		{
			var dataSourceNameToSet = ModuleSettings.IsSameDataSourceName(dataSource.Name, dataSourceName) ? dataSource.NameInStep : dataSourceName;
			if (dataSourceNameToSet?.Contains("%variable0%") == true) return (instruction, new StepBuilderError("datasource cannot be users/%variable0%", step));

			var updatedParams = gf.Parameters
				.Select(p => p.Name == "dataSourceName" ? p with { Value = dataSourceNameToSet } : p)
				.ToList();

			gf = gf with { Parameters = updatedParams };
			instruction = instruction with { Function = gf };

			logger.LogInformation($"  - ✅ Sql statement validated - {sql.MaxLength(30, "...")} - {step.Goal.RelativeGoalPath}:{step.LineNumber}");
			WarnOnColumnNotInSql(step, gf, sql, dataSourceName);
			WarnOnPropertyOfSingleColumn(step, gf, sql);

			var setupFile = ModuleSettings.FindSetupGoal(goalParser.GetGoals(), dataSource.Name);
			// `usage` is built in, no setup file of the app creates it
			if (setupFile == null && !PLang.Runtime.UsageCounter.DataSourceName.Equals(dataSource.Name, StringComparison.OrdinalIgnoreCase))
			{
				return (instruction, new StepBuilderError($"Could not find setup file matching data source: '{dataSource.Name}'", step));
			}

			return (instruction, null);
		}

		var dataSourceNameForTable = gf.GetParameter<string>("dataSourceName");
		if (dataSourceNameForTable?.Contains("%variable0%") == true) return (instruction, new StepBuilderError("datasource cannot be users/%variable0%", step));

		var (dataSourceForTable, rError) = await dbSettings.GetDataSourceForBuilder(dataSourceNameForTable, step, false);
		if (rError != null) return (instruction,  rError);

		using var program = GetProgram(step);
		var tableStructure = await program.GetDatabaseStructure(dataSourceForTable, gf.TableNames);

		bool retry = error.Retry;
		string info = "";
		if (tableStructure.TablesAndColumns != null && tableStructure.TablesAndColumns.Any())
		{
			retry = true;
			info = $"Use <table_info> to rebuild a valid sql.\n<table_info>{JsonConvert.SerializeObject(tableStructure.TablesAndColumns)}<table_info>";
		}
		if (tableStructure.Error != null)
		{
			info = tableStructure.Error.Message;
		}

		// An unbuilt datasource is not a bad sql. The key and the name travel with the wrapped
		// error so the builder event that builds the Setup goal sees it.
		if (error.Key == "DataSourceNotFound")
		{
			var unbuilt = new StepBuilderError($@"Could not validate sql: {sql}.
Reason:{error.Message}", step, Key: error.Key, FixSuggestion: info, Retry: false);
			unbuilt.Properties = (error as Error)?.Properties;
			return (instruction, unbuilt);
		}

		return (instruction, new StepBuilderError($@"Could not validate sql: {sql}.
Reason:{error.Message}", step,
			FixSuggestion: info, LlmBuilderHelp: info, Retry: retry));



	}
	public async Task<IBuilderError?> BuilderEndTransaction(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var program = GetProgram(step);
		var error = await program.EndTransaction();
		if (error != null) return new StepBuilderError(error, step);

		return null;
	}
	public async Task<IBuilderError?> BuilderBeginTransaction(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var dataSourceNames = gf.GetParameter<List<string>>("dataSourceNames");
		if (dataSourceNames == null || dataSourceNames.Count == 0) return null;

		var program = GetProgram(step);
		var error = await program.UseDataSourceForBuild(dataSourceNames);
		if (error != null) return new StepBuilderError(error, step);
		return null;
	}
	public async Task<IBuilderError?> BuilderRollback(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var program = GetProgram(step);
		await program.Rollback();
		return null;
	}
	public async Task<IBuilderError?> BuilderCreateTable(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		if (!step.Goal.IsSetup) return new StepBuilderError("Create table can only be in a setup file", step,
			FixSuggestion: @"Move the create statement into a setup file");

		var sql = gf.GetParameter<string>("sql");
		if (string.IsNullOrEmpty(sql)) return new StepBuilderError("sql is empty, cannot create table", step);

		// The steps of a goal are built at the same time, so `create table` can be checked before the `create datasource`
		// step of its setup file has made its datasource the context's: the table went into the default datasource's
		// in memory database, and every step on users/%userId% then failed with "has not been built in this process".
		// A setup file that creates a datasource creates its tables in it.
		var created = step.Goal.GoalSteps
			.Select(s => Regex.Match(s.Text ?? "", @"^\s*create\s+data\s*source\s+[""']?([^""',\s]+)", RegexOptions.IgnoreCase))
			.FirstOrDefault(m => m.Success)?.Groups[1].Value;
		DataSource? dataSource;
		IBuilderError? error;
		if (!string.IsNullOrEmpty(created) && gf.GetParameter<List<string>>("dataSourceNames") == null)
		{
			(dataSource, error) = await dbSettings.GetDataSourceForBuilder(created, step, false);
			if (error?.StatusCode == 404)
			{
				// its create datasource step is still being built; checked again in a moment
				await Task.Delay(500);
				return new StepBuilderError($"The datasource \"{created}\" of this setup file is not created yet", step, Retry: true);
			}
		}
		else
		{
			(dataSource, error) = await GetDataSource(step, gf);
		}
		if (error != null)
		{
			if (error.StatusCode != 404) return error;

			(var dataSources, error) = await dbSettings.GetAllDataSourcesForBuilder();
			if (error != null || dataSources.Count > 0) return error;

			(dataSource, var rError) = await dbSettings.CreateDataSource("data", setAsDefaultForApp: true, keepHistoryEventSourcing: true);
			if (rError != null) return new StepBuilderError(rError, step);
		}

		if (dataSource.ConnectionString.Contains("Mode=Memory;"))
		{
			using var program = GetProgram(step);
			(_, var rError) = await program.ExecuteRaw(dataSource, sql);

			if (rError != null) return new StepBuilderError(rError, step);
			logger.LogInformation($"  - ✅ Sql statement validated - {sql.MaxLength(30, "...")} - {step.Goal.RelativeGoalPath}:{step.LineNumber}");
		}

		return AddDataSourceToContext(dataSource, step);
	}

	private IBuilderError? AddDataSourceToContext(DataSource main, GoalStep step)
	{
		var dataSource = context.DataSource;
		if (dataSource != null)
		{
			if (dataSource.Transaction != null)
			{
				dataSource.Transaction.Commit();
				dataSource.Transaction.Connection?.Close();
				dataSource.Transaction = null;
				dataSource.AttachedDbs.Clear();
			}
		}
		context.DataSource = main;

		return null;
	}

	private Program GetProgram(GoalStep step)
	{
		var program = programFactory.GetProgram<Program>(step);

		return program;
	}

	public async Task<IBuilderError?> BuilderSetDataSourceNames(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var (dataSource, error) = await GetDataSource(step, gf, "dataSourceNames");
		if (dataSource != null)
		{
			return AddDataSourceToContext(dataSource, step);
		}

		if (error?.StatusCode == 401)
		{
			var name = gf.GetParameter<List<string>>("dataSourceNames")[0];
			logger.LogWarning($"  - ℹ️ {name} is a variable, cannot validate datasource. This just means that I can only validate when you run your app");
			return null;
		}
		return error;
	}

	public async Task<(Instruction, IBuilderError?)> BuilderInsertAndSelectIdOfInsertedRow(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		return await BuilderInsert(step, instruction, gf);
	}
	public async Task<(Instruction, IBuilderError?)> BuilderInsertOrUpdateAndSelectIdOfRow(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		return await BuilderInsert(step, instruction, gf);
	}
	public async Task<(Instruction, IBuilderError?)> BuilderInsertOrUpdate(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		return await BuilderInsert(step, instruction, gf);
	}
	private static readonly Regex SqlExpressionRegex = new(@"%\s*\|\||\|\|\s*%|\b(substr|substring|lower|upper|trim|ltrim|rtrim|coalesce|ifnull|nullif|replace|length|round|abs|instr|printf|format|concat|cast|date|datetime|time|strftime|julianday|unixepoch|json_\w+)\s*\(",
		RegexOptions.IgnoreCase);

	/// <summary>
	/// `insert into notes, text=%prefix% || substr(%body%, 1, 10)` built as text=@text with the value
	/// "%prefix% || substr(%body%, 1, 10)" stored the sql expression as text. A parameter value that mixes a %variable%
	/// with sql (|| or a function call) belongs in the sql, with a @parameter for each variable.
	/// </summary>
	private static IBuilderError? SqlExpressionAsValue(GoalStep step, List<ParameterInfo>? parameterInfos)
	{
		foreach (var p in parameterInfos ?? [])
		{
			if (p.VariableNameOrValue is not string value || !VariableHelper.ContainsVariable(value) || VariableHelper.IsVariable(value.Trim())) continue;
			var unquoted = Regex.Replace(value, "\"[^\"]*\"|'[^']*'", "''");
			if (!SqlExpressionRegex.IsMatch(unquoted)) continue;

			var names = VariableHelper.GetVariablesInText(value).Select(v => "@" + v.Trim('%').Replace(".", "")).Distinct();
			return new StepBuilderError($"{p.ParameterName} holds the sql expression `{value}` as its value, so it would be stored as that text. Write the expression into the sql with a parameter for each variable ({string.Join(", ", names)}), e.g. values (@id, @prefix || substr(@body, 1, 10)) with @prefix=%prefix% and @body=%body%",
				step, "SqlExpressionAsValue", Retry: true);
		}
		return null;
	}

	public async Task<(Instruction, IBuilderError?)> BuilderInsert(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		var expressionError = SqlExpressionAsValue(step, gf.GetParameter<List<ParameterInfo>>("sqlParameters"));
		if (expressionError != null) return (instruction, expressionError);

		var (dataSource, error) = await GetDataSource(step, gf);
		if (error != null) return (instruction, error);

		if (dataSource!.KeepHistory == false) return (instruction, null);

		var parameterInfos = gf.GetParameter<List<ParameterInfo>>("sqlParameters");
		if (parameterInfos == null)
		{
			return (instruction, new StepBuilderError("No parameters included. It needs at least to have @id", step));
		}
		var sql = gf.GetParameter<string>("sql");

		var hasId = parameterInfos.FirstOrDefault(p => p.ParameterName == "@id") != null && Regex.IsMatch(sql, @"@id\b");
		if (hasId || parameterInfos.Count == 0) return (instruction, null);

		return (instruction, new StepBuilderError($"No @id provided in either sqlParameters or sql statement. @id MUST be provided in both. This is required for this datasource: {dataSource.Name}", step,
			FixSuggestion: @"Examples:
`- insert into users, write to %id%` => sql = ""insert into users (id) values (@id)"", sqlParameter must contain,  ParameterInfo(""@id"", ""auto"", ""System.Int64"")


"));


	}

	public async Task<(Instruction, IBuilderError?)> BuilderCreateDataSource(GoalStep step, Instruction instruction, DbGenericFunction gf)
	{
		if (!step.Goal.IsSetup) return (instruction, new StepBuilderError("Create data source can only be in a setup file", step,
			FixSuggestion: $"Move this step, {step.Text} to Setup.goal file or into a Setup file under a setup folder", Retry: false));

		var prevStep = step.PreviousStep;
		while (prevStep != null)
		{
			(var function, var instructionError) = prevStep.GetFunction(fileSystem);
			if (instructionError != null)
			{
				logger.LogError(instructionError.ToString());
			}
			else
			{
				if (function!.Name == gf.Name)
				{
					return (instruction, new StepBuilderError("Only one Create data source can exist in each setup file.", step, Retry: false,
						FixSuggestion: $"When having multiple data sources, create a folder called 'setup', then create a new .goal file for each data source. Each setup file should contain the create statements for that data source"));
				}
			}
			prevStep = prevStep.PreviousStep;
		}

		var (dataSource, error) = await GetDataSource(step, gf, "name");
		if (error != null && error.StatusCode != 404) return (instruction, error);

		(var dataSources, error) = await dbSettings.GetAllDataSourcesForBuilder();
		if (error != null) return (null, error);

		var dbTypeParam = gf.GetParameter<string>("databaseType", "sqlite");
		var dataSourceName = gf.GetParameter<string>("name", "data");

		var setAsDefaultForApp = gf.GetParameter<bool?>("setAsDefaultForApp", dataSources.Count == 0);


		if (setAsDefaultForApp == null)
		{
			if (dataSource != null)
			{
				setAsDefaultForApp = dataSource.IsDefault;
			}
			else
			{
				setAsDefaultForApp = dataSources.Count == 0;
			}
		}

		var keepHistoryEventSourcing = gf.GetParameter<bool?>("keepHistoryEventSourcing", true);
		if (keepHistoryEventSourcing == null)
		{
			if (dataSource != null)
			{
				keepHistoryEventSourcing = dataSource.KeepHistory;
			}
			else
			{
				keepHistoryEventSourcing = true;
			}
		}

		var parameters = gf.Parameters;
		var setDefaultIdx = parameters.FindIndex(p => p.Name == "setAsDefaultForApp");
		if (setDefaultIdx == -1)
		{
			var pi = new Parameter(setAsDefaultForApp.GetType().FullName, "setAsDefaultForApp", setAsDefaultForApp);
			parameters.Add(pi);
		}
		else
		{
			var setDefaultParam = parameters[setDefaultIdx];

			setDefaultParam = setDefaultParam with { Value = setAsDefaultForApp };
			parameters[setDefaultIdx] = setDefaultParam;
		}
		var keepHistoryIdx = parameters.FindIndex(p => p.Name == "keepHistoryEventSourcing");
		if (keepHistoryIdx == -1)
		{
			var pi = new Parameter(setAsDefaultForApp.GetType().FullName, "keepHistoryEventSourcing", setAsDefaultForApp);
			parameters.Add(pi);
		}
		else
		{
			var keepHistoryParam = parameters[keepHistoryIdx];

			keepHistoryParam = keepHistoryParam with { Value = keepHistoryEventSourcing };
			parameters[keepHistoryIdx] = keepHistoryParam;
		}

		gf = gf with { Parameters = parameters };
		instruction = instruction with { Function = gf };

		(var createdDataSource, var rError) = await dbSettings.CreateOrUpdateDataSource(dataSourceName, dbTypeParam, setAsDefaultForApp.Value, keepHistoryEventSourcing.Value);
		if (rError != null) return (instruction, new StepBuilderError(rError, step, false));

		if (dataSource != null)
		{
			createdDataSource = createdDataSource with { ConnectionString = dataSource.ConnectionString };
		}
		createdDataSource.NameInStep = dataSourceName;
		step.Goal.DataSourceName = createdDataSource.Name;

		step.RunOnce = GoalHelper.RunOnce(step.Goal);

		error = AddDataSourceToContext(createdDataSource, step);
		return (instruction, error);

	}

	public bool HasNoSqlValidation()
	{
		var obj = AppContext.GetData(ReservedKeywords.ParametersAtAppStart);
		if (obj != null && obj is string[] args)
		{
			if (args.Any(p => p.Equals("--nosql"))) return true;
		}
		return false;
	}


	private static readonly Regex StepVariableOrQuote = new(@"%[^%]*%|'[^']*'|""[^""]*""", RegexOptions.Compiled);
	private static readonly Regex Word = new(@"[A-Za-z_][A-Za-z0-9_]*", RegexOptions.Compiled);

	// A column of the step's table that the step names, outside its %variables% and quoted text, but
	// that the sql never mentions, was dropped by the llm: the sql validates and the value is lost
	// without a word. The primary key is left out, a step names it to read the id back.
	private void WarnOnColumnNotInSql(GoalStep step, DbGenericFunction gf, string sql, string anchorKey)
	{
		if (gf.TableNames == null || gf.TableNames.Count == 0) return;
		if (Regex.IsMatch(sql, @"(^|[\s,.])\*(\s|,|$)")) return;

		var stepWords = new HashSet<string>(Word.Matches(StepVariableOrQuote.Replace(step.Text, " ")).Select(m => m.Value), StringComparer.OrdinalIgnoreCase);
		var sqlWords = new HashSet<string>(Word.Matches(sql).Select(m => m.Value), StringComparer.OrdinalIgnoreCase);

		foreach (var table in gf.TableNames)
		{
			var tableName = table.Contains('.') ? table.Substring(table.IndexOf('.') + 1) : table;
			var missing = GetMirrorColumns(anchorKey, tableName)
				.Where(c => !c.IsPrimaryKey && !c.Name.Equals(tableName, StringComparison.OrdinalIgnoreCase))
				.Where(c => stepWords.Contains(c.Name) && !sqlWords.Contains(c.Name))
				.Select(c => $"'{c.Name}'")
				.ToList();
			if (missing.Count == 0) continue;

			var columns = missing.Count == 1 ? $"the column {missing[0]}" : $"the columns {string.Join(", ", missing)}";
			logger.LogWarning($"{StepLocation(step)} names {columns} of {tableName}, but the sql does not use it: {sql.ReplaceLineEndings(" ")}. Reword the step or check the .pr.");
		}
	}

	private List<(string Name, bool IsPrimaryKey)> GetMirrorColumns(string anchorKey, string tableName)
	{
		var columns = new List<(string, bool)>();
		var anchors = appContext.GetOrDefault<Dictionary<string, IDbConnection>>("AnchorMemoryDb", new(StringComparer.OrdinalIgnoreCase));
		var anchor = anchors?.FirstOrDefault(kvp => kvp.Key.Equals(anchorKey, StringComparison.OrdinalIgnoreCase)).Value;
		if (anchor == null) return columns;
		try
		{
			using var cmd = anchor.CreateCommand();
			cmd.CommandText = $"PRAGMA table_info(\"{tableName.Replace("\"", "\"\"")}\")";
			using var reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				columns.Add((reader["name"]?.ToString() ?? "", Convert.ToInt64(reader["pk"]) > 0));
			}
		}
		catch (Exception ex)
		{
			logger.LogDebug($"Could not read the columns of {tableName}: {ex.Message}");
		}
		return columns;
	}

	// SelectOneRow gives the value itself when the sql selects one column, so a later %v.name% reads
	// a property of that value and is empty at runtime, without an error.
	private void WarnOnPropertyOfSingleColumn(GoalStep step, DbGenericFunction gf, string sql)
	{
		if (gf.Name != "SelectOneRow" && gf.Name != "SelectOneRowWithMultipleDataSources") return;
		if (gf.ReturnValues == null || gf.ReturnValues.Count != 1 || step.Goal == null) return;

		var selected = SelectedColumns(sql);
		if (selected == null || selected.Count != 1) return;
		var column = selected[0];
		if (column == "*" || column.EndsWith(".*") || column.Contains("json", StringComparison.OrdinalIgnoreCase)) return;

		var variableName = gf.ReturnValues[0].VariableName.Trim('%');
		if (string.IsNullOrEmpty(variableName)) return;
		var propertyRead = new Regex($@"%{Regex.Escape(variableName)}[.\[][^%]*%", RegexOptions.IgnoreCase);

		foreach (var laterStep in step.Goal.GoalSteps.Where(s => s.LineNumber > step.LineNumber))
		{
			var match = propertyRead.Match(laterStep.Text);
			if (!match.Success) continue;
			logger.LogWarning($"{StepLocation(laterStep)} reads {match.Value}, but %{variableName}% is the value of the one column selected with return 1 row on line {step.LineNumber}: write %{variableName}%.");
			return;
		}
	}

	// The select list of the outermost select, split on its top level commas; null when it cannot be read.
	internal static List<string>? SelectedColumns(string sql)
	{
		var start = Regex.Match(sql, @"^\s*select\s+(distinct\s+)?", RegexOptions.IgnoreCase);
		if (!start.Success) return null;

		var columns = new List<string>();
		int depth = 0, from = start.Length;
		char? quote = null;
		for (int i = start.Length; i < sql.Length; i++)
		{
			var c = sql[i];
			if (quote != null) { if (c == quote) quote = null; continue; }
			if (c == '\'' || c == '"') { quote = c; continue; }
			if (c == '(') depth++;
			else if (c == ')') depth--;
			else if (depth == 0 && c == ',')
			{
				columns.Add(sql.Substring(from, i - from).Trim());
				from = i + 1;
			}
			else if (depth == 0 && Regex.IsMatch(sql.Substring(i), @"^\sfrom\s", RegexOptions.IgnoreCase))
			{
				columns.Add(sql.Substring(from, i - from).Trim());
				return columns;
			}
		}
		columns.Add(sql.Substring(from).Trim());
		return columns;
	}

	private static string StepLocation(GoalStep step)
	{
		return $"{(step.Goal?.RelativeGoalPath ?? step.RelativeGoalPath ?? "").TrimStart('/', '\\')}:{step.LineNumber}";
	}

	private async Task<(bool IsValid, string DataSourceName, IBuilderError? Error)> IsValidSql(string sql, DataSource dataSource, GoalStep step)
	{



		// Sql is validated by running it against an in memory sqlite mirror of the schema.
		// Only sqlite can be mirrored, so for any other provider the sql is taken as written.
		if (dataSource.TypeFullName != typeof(Microsoft.Data.Sqlite.SqliteConnection).ToString())
		{
			return (true, dataSource.Name, null);
		}

		var anchors = appContext.GetOrDefault<Dictionary<string, IDbConnection>>("AnchorMemoryDb", new(StringComparer.OrdinalIgnoreCase)) ?? new(StringComparer.OrdinalIgnoreCase);
		if (!anchors.ContainsKey(dataSource.Name))
		{
			// A build of one goal has no mirror for a datasource a Setup goal creates, so the name
			// and the key go with the error and a builder event can build that Setup goal and retry.
			var notFound = new StepBuilderError($"Data source name '{dataSource.Name}' does not exists.", step, Key: "DataSourceNotFound", Retry: false,
			 FixSuggestion: $@"Choose datasource name from one of there: {string.Join(", ", anchors.Select(p => p.Key))}");
			notFound.Properties = new() { ["DataSourceName"] = dataSource.Name };
			return (false, dataSource.Name, notFound);
		}


		// Only the %variables% of the sql itself: a % inside a string literal is text. `like '%' || @q || '%'` was read
		// as the variable "' || @q || '", which threw and failed the step.
		foreach (var occurrence in SqlVariables.Find(sql).OrderByDescending(o => o.Index))
		{
			sql = sql.Substring(0, occurrence.Index) + "?" + sql.Substring(occurrence.Index + occurrence.Length);
		}


		var anchor = anchors
			.FirstOrDefault(kvp => kvp.Key.Equals(dataSource.Name, StringComparison.OrdinalIgnoreCase));
		if (anchor.Key == null)
		{
			return (false, dataSource.Name, new StepBuilderError($"Could not find data source {dataSource.Name} to validate sql", step));
		}


		IDbConnection connection = (dataSource.Transaction != null) ?
				dataSource.Transaction.Connection :
				anchor.Value;
		

		try
		{
			

			AttachDb(connection, dataSource, step);

			var cmd = connection.CreateCommand();

			cmd.CommandText = sql;
			cmd.Prepare();

			return (true, anchor.Key, null);
		}
		catch (Exception ex)
		{
			string errorInfo = "Error(s) while trying to valid the sql.\n";
			errorInfo += $"\tDataSource: {anchor.Key} - Error Message:{ex.Message}\n";

			return (false, dataSource.Name, new StepBuilderError(errorInfo, Step: step));
		} finally
		{
			try
			{
				DetachDb(connection, dataSource, step);
			} catch (Exception ex)
			{
				int i = 0;
			}
		}

	}


	private void AttachDb(IDbConnection connection, DataSource dataSource, GoalStep step)
	{
		if (dataSource.AttachedDbs.Count == 0) return;
		if (dataSource.AttachedDbs.FirstOrDefault(p => !p.IsAttached) == null) return;

		string attach = "";
		for (int i = 0; i < dataSource.AttachedDbs.Count; i++)
		{
			if (dataSource.AttachedDbs[i].IsAttached) continue;

			var alias = dataSource.AttachedDbs[i].Alias;
			
			if (string.Equals(alias, "main", StringComparison.OrdinalIgnoreCase) ||
				string.Equals(alias, "temp", StringComparison.OrdinalIgnoreCase))
				throw new InvalidOperationException($"Invalid alias: {alias}");

		
			attach +=  $"ATTACH DATABASE '{dataSource.AttachedDbs[i].Path}' AS {alias};\n";
			dataSource.AttachedDbs[i].IsAttached = true;
		}
		var cmd = connection.CreateCommand();
		cmd.CommandText = attach;
		cmd.ExecuteNonQuery();

	}

	private void DetachDb(IDbConnection connection, DataSource dataSource, GoalStep step)
	{
		if (dataSource.AttachedDbs.Count == 0 || dataSource.IsInTransaction) return;

		string detach = "";
		for (int i = 0; i < dataSource.AttachedDbs.Count; i++)
		{
			var alias = dataSource.AttachedDbs[i].Alias;

			if (string.Equals(alias, "main", StringComparison.OrdinalIgnoreCase) ||
				string.Equals(alias, "temp", StringComparison.OrdinalIgnoreCase))
				throw new InvalidOperationException($"Invalid alias: {alias}");

			detach += $";\nDETACH DATABASE \"{alias}\";";
			dataSource.AttachedDbs[i].IsAttached = false;

		}
		var cmd = connection.CreateCommand();
		cmd.CommandText = detach;
		cmd.ExecuteNonQuery();

		dataSource.AttachedDbs.Clear();
		
	}





}

