using System.Text.RegularExpressions;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;
using ArchitectLuna.Templates;
using ArchitectLuna.Templates.RenderModels;

namespace ArchitectLuna.Adapters.Wolverine;

/// <summary>
/// Endpoints (or the feature's controllers), validators, Request/Response DTOs, Result records,
/// and mappings are rendered from the templates shared with every other adapter (see
/// Templates/Shared), so the HTTP surface is the same regardless of backend. Only the
/// Message/Handler shape is Wolverine-specific here: plain message records and static Handle
/// methods — Wolverine's naming-convention dispatch (via IMessageBus.InvokeAsync) needs no
/// framework interface on either.
///
/// File placement follows the <see cref="GenerationContext"/> targets: Message/Result/Handler/
/// Validator/Mappings files go to <see cref="GenerationContext.Application"/>; Request/Response
/// DTOs go to a `Contracts/` subfolder of that same operation slice (never a separate project —
/// see <see cref="GenerationContext"/>'s doc comment); Endpoint files go to
/// <see cref="GenerationContext.Api"/>. For vertical slice these are all the same project, so
/// every file lands in the feature slice; for Clean Architecture Application and Api are
/// genuinely separate projects.
///
/// Handlers return Result&lt;T&gt;; endpoints translate failures via ToProblem() and map success
/// to 201 (Create), 200 (Update/Action/queries), or 204 (Delete). Handler bodies come from the
/// configured <see cref="IPersistenceGenerator"/> — defaults to
/// <see cref="NullPersistenceGenerator"/> (the original NotImplementedException placeholder) when
/// none is supplied, so existing callers are unaffected.
/// </summary>
public sealed class WolverineAdapter : IFrameworkAdapter
{
    private const string AdapterKey = "wolverine";
    private const string DispatcherUsing = "Wolverine";
    private const string DispatcherType = "IMessageBus";
    private const string DispatcherParam = "bus";

    /// <summary>
    /// Appended to a paged query's message fields (never to <see cref="QueryModel.Params"/> —
    /// see <see cref="QueryModel.IsPaged"/>'s doc comment). They default to 1/20 so a request with
    /// no `?page=&amp;pageSize=` binds instead of failing ("Required parameter int PageSize was not
    /// provided" → 500); the persistence generator's paged handler body still clamps bad values.
    /// </summary>
    private static readonly IReadOnlyList<MessageFieldRenderModel> PagingFields = new[]
    {
        new MessageFieldRenderModel { Name = "Page", Type = "int", DefaultValue = "1" },
        new MessageFieldRenderModel { Name = "PageSize", Type = "int", DefaultValue = "20" },
    };

    private readonly TemplateCatalog _templates;
    private readonly IPersistenceGenerator _persistence;

    /// <param name="templates">The templates to render with: the built-in ones, or packs layered over them (plan 020).</param>
    public WolverineAdapter(IPersistenceGenerator? persistence = null, TemplateCatalog? templates = null)
    {
        _templates = templates ?? TemplateCatalog.BuiltIn;
        _persistence = persistence ?? new NullPersistenceGenerator();
    }

    public string Name => AdapterKey;

    public IReadOnlyList<string> RequiredPackages { get; } = new[]
    {
        "WolverineFx",
        // WolverineFx stopped shipping the runtime (Roslyn) compiler in core; without this the
        // generated app compiles fine but throws at startup in the default TypeLoadMode.Dynamic.
        // Program.cs calls opts.UseRuntimeCompilation() explicitly rather than relying on the
        // package's reference-time auto-registration.
        "WolverineFx.RuntimeCompilation",
        // Validation runs as Wolverine middleware (opts.UseFluentValidation() in Program.cs), not
        // by hand in endpoints: a failure throws ValidationException before the handler runs.
        "WolverineFx.FluentValidation",
        "FluentValidation",
        "FluentValidation.DependencyInjectionExtensions",
    };

    public IReadOnlyList<GeneratedFile> GenerateCommand(GenerationContext context, FeatureModel feature, CommandModel command, ApiStyle apiStyle = ApiStyle.MinimalApi)
    {
        var names = new SliceNames(command.Name, "Command");
        var slice = new SlicePaths(context, feature, command.Name);
        var route = RouteInference.CommandRoute(feature, command, context.ApiVersion);
        var resultsNamespace = $"{context.Application.RootNamespace}.Common.Results";
        var wrappedResultType = CommandResultType(names, command);

        var fields = command.Fields.Select(f => new MessageFieldRenderModel { Name = f.Name, Type = f.Type }).ToList();
        var resultFields = command.ResultFields.Count > 0
            ? command.ResultFields.Select(f => new MessageFieldRenderModel { Name = f.Name, Type = f.Type }).ToList()
            : new List<MessageFieldRenderModel> { new() { Name = "Id", Type = "Guid" } };

        var binding = BindCommand(context, feature, command);

        var messageModel = new MessageRenderModel
        {
            Namespace = slice.ApplicationNamespace,
            ResultsNamespace = resultsNamespace,
            MessageName = names.Message,
            HandlerName = names.Handler,
            ResultName = names.Result,
            ResultType = wrappedResultType,
            Fields = fields,
            ResultFields = resultFields,
            HandlerBody = binding.Body,
            HandlerUsings = binding.Usings.Concat(context.EnumUsings).Concat(new[] { resultsNamespace }).Distinct().ToList(),
            EntityAliases = binding.EntityAliases,
            HasHandlerDependency = binding.DependencyType is not null,
            HandlerDependencyType = binding.DependencyType,
            HandlerDependencyParam = binding.DependencyParam,
            ManagesOwnTransaction = context.MessagingIntegration && binding.DependencyType is not null,
            IsBespoke = command.EntityName is null,
            HandlerOpen = binding.Open?.Invoke($"{binding.DependencyParam}"),
        };

        var (hasRouteId, hasBody, hasResponse, hasValidator) = CommandShape(command);
        var httpMapMethod = command.Kind switch
        {
            CommandKind.Update => "MapPut",
            CommandKind.Delete => "MapDelete",
            _ => "MapPost",
        };

        var dispatchCall = CommandDispatchCall(names, command, wrappedResultType);
        var successExpression = CommandSuccessExpression(command, route, controllers: false);
        var successStatusCode = CommandSuccessStatusCode(command.Kind);

        var hasContractsUsing = (hasBody || hasResponse) && slice.ContractsNamespace != slice.ApplicationNamespace;

        var endpointModel = new CommandEndpointRenderModel
        {
            Namespace = slice.EndpointNamespace,
            ApiRootNamespace = context.Api.RootNamespace,
            MessageNamespace = slice.ApplicationNamespace,
            MessageName = names.Message,
            EndpointName = names.Endpoint,
            Tag = RouteInference.GroupName(feature, command.EntityName),
            ResultType = wrappedResultType,
            Route = route,
            HttpMapMethod = httpMapMethod,
            HasRouteId = hasRouteId,
            HasBody = hasBody,
            HasValidator = hasValidator,
            DispatcherUsing = DispatcherUsing,
            DispatcherType = DispatcherType,
            DispatcherParam = DispatcherParam,
            DispatchCall = dispatchCall,
            ResultsNamespace = resultsNamespace,
            RequestName = hasBody ? names.Request : null,
            ContractsNamespace = slice.ContractsNamespace,
            HasContractsUsing = hasContractsUsing,
            SuccessExpression = successExpression,
            SuccessResponseType = hasResponse ? CommandSuccessResponseType(names, command) : null,
            SuccessStatusCode = successStatusCode,
        };

        var files = new List<GeneratedFile>
        {
            new($"{slice.ApplicationPath}/{names.Message}.cs", RenderAdapter("Message.cs.sbn", messageModel)),
            new($"{slice.ApplicationPath}/{names.Result}.cs", RenderShared("Record.cs.sbn", new RecordRenderModel
            {
                Namespace = slice.ApplicationNamespace,
                RecordName = names.Result,
                Fields = resultFields,
                FromEntityType = ResultFactory.EntityType(context, command.Returns, null, command.ResultFields),
                FromArguments = ResultFactory.Arguments(command.ResultFields),
            })),
            new($"{slice.ApplicationPath}/{names.Handler}.cs", RenderAdapter("Handler.cs.sbn", messageModel)),
        };

        if (hasBody)
        {
            files.Add(new GeneratedFile($"{slice.ContractsPath}/{names.Request}.cs", RenderShared("Record.cs.sbn", new RecordRenderModel
            {
                Namespace = slice.ContractsNamespace,
                RecordName = names.Request,
                Fields = MessageFieldRenderModel.ForRequest(command),
            })));
        }

        if (hasValidator)
        {
            files.Add(ValidatorFile(slice, names, command.Fields));
        }

        if (hasResponse)
        {
            files.Add(new GeneratedFile($"{slice.ContractsPath}/{names.Response}.cs", RenderShared("Record.cs.sbn", new RecordRenderModel
            {
                Namespace = slice.ContractsNamespace,
                RecordName = names.Response,
                Fields = resultFields,
            })));
        }

        if (hasBody || hasResponse)
        {
            files.Add(new GeneratedFile($"{slice.ApplicationPath}/{names.Mappings}.cs", RenderShared("Mappings.cs.sbn", new MappingsRenderModel
            {
                Namespace = slice.ApplicationNamespace,
                ContractsNamespace = slice.ContractsNamespace,
                NeedsContractsUsing = slice.ContractsNamespace != slice.ApplicationNamespace,
                MappingsName = names.Mappings,
                HasRequest = hasBody,
                RequestName = names.Request,
                MessageName = names.Message,
                RequestTakesId = command.Kind == CommandKind.Update,
                ToCommandArgs = string.Join(", ", command.Fields.Select(f =>
                    command.Kind == CommandKind.Update && f.Name == "Id" ? "id" : $"request.{f.Name}")),
                HasResponse = hasResponse,
                ResultName = names.Result,
                ResponseName = names.Response,
                ToResponseArgs = string.Join(", ", resultFields.Select(f => $"result.{f.Name}")),
            })));
        }

        // Controllers style: the HTTP action lives in its route group's controller
        // (GenerateControllers), not in a per-operation file.
        if (apiStyle != ApiStyle.Controllers)
        {
            files.Add(new GeneratedFile($"{slice.EndpointPath}/{names.Endpoint}.cs", RenderShared("CommandEndpoint.cs.sbn", endpointModel)));
        }

        return files;
    }

    public IReadOnlyList<GeneratedFile> GenerateQuery(GenerationContext context, FeatureModel feature, QueryModel query, ApiStyle apiStyle = ApiStyle.MinimalApi)
    {
        var names = new SliceNames(query.Name, "Query");
        var slice = new SlicePaths(context, feature, query.Name);
        var route = RouteInference.QueryRoute(feature, query, context.ApiVersion);
        var resultsNamespace = $"{context.Application.RootNamespace}.Common.Results";

        var parameters = query.Params.Select(p => new MessageFieldRenderModel { Name = p.Name, Type = p.Type }).ToList();
        var resultFields = query.ResultFields.Count > 0
            ? query.ResultFields.Select(f => new MessageFieldRenderModel { Name = f.Name, Type = f.Type }).ToList()
            : parameters;

        if (query.IsPaged)
        {
            parameters = parameters.Concat(PagingFields).ToList();
        }

        // A CRUD list's optional filters, one per link (?customerId=): query string only, like paging.
        parameters = parameters
            .Concat(ListFilters.For(feature, query).Select(f => new MessageFieldRenderModel { Name = f.Name, Type = ListFilters.ParameterType(f), DefaultValue = "null" }))
            .ToList();

        var wrappedResultType = QueryResultType(names, query);

        var binding = BindQuery(context, feature, query);

        var messageModel = new MessageRenderModel
        {
            Namespace = slice.ApplicationNamespace,
            ResultsNamespace = resultsNamespace,
            MessageName = names.Message,
            HandlerName = names.Handler,
            ResultName = names.Result,
            ResultType = wrappedResultType,
            Fields = parameters,
            ResultFields = resultFields,
            HandlerBody = binding.Body,
            HandlerUsings = binding.Usings.Concat(context.EnumUsings).Concat(new[] { resultsNamespace }).Distinct().ToList(),
            EntityAliases = binding.EntityAliases,
            HasHandlerDependency = binding.DependencyType is not null,
            HandlerDependencyType = binding.DependencyType,
            HandlerDependencyParam = binding.DependencyParam,
            ManagesOwnTransaction = context.MessagingIntegration && binding.DependencyType is not null,
            IsBespoke = query.EntityName is null,
            HandlerOpen = binding.Open?.Invoke($"{binding.DependencyParam}"),
        };

        var (isSingleRouteParam, isZeroParam, routeParamName) = QueryShape(query);
        var dispatchCall = QueryDispatchCall(names, query, wrappedResultType);
        var successExpression = QuerySuccessExpression(context, names, query, controllers: false);
        var successResponseType = QuerySuccessResponseType(context, names, query);

        var hasContractsUsing = slice.ContractsNamespace != slice.ApplicationNamespace;

        var endpointModel = new QueryEndpointRenderModel
        {
            Namespace = slice.EndpointNamespace,
            ApiRootNamespace = context.Api.RootNamespace,
            MessageNamespace = slice.ApplicationNamespace,
            MessageName = names.Message,
            EndpointName = names.Endpoint,
            Tag = RouteInference.GroupName(feature, query.EntityName),
            ResultType = wrappedResultType,
            Route = route,
            Params = parameters,
            IsSingleRouteParam = isSingleRouteParam,
            IsZeroParam = isZeroParam,
            RouteParamName = routeParamName,
            RouteParamType = isSingleRouteParam ? query.Params[0].Type : null,
            DispatcherUsing = DispatcherUsing,
            DispatcherType = DispatcherType,
            DispatcherParam = DispatcherParam,
            DispatchCall = dispatchCall,
            ResultsNamespace = resultsNamespace,
            ContractsNamespace = slice.ContractsNamespace,
            HasContractsUsing = hasContractsUsing,
            SuccessExpression = successExpression,
            SuccessResponseType = successResponseType,
            HasValidator = HasValidator(query),
        };

        var files = new List<GeneratedFile>
        {
            new($"{slice.ApplicationPath}/{names.Message}.cs", RenderAdapter("Message.cs.sbn", messageModel)),
            new($"{slice.ApplicationPath}/{names.Result}.cs", RenderShared("Record.cs.sbn", new RecordRenderModel
            {
                Namespace = slice.ApplicationNamespace,
                RecordName = names.Result,
                Fields = resultFields,
                FromEntityType = ResultFactory.EntityType(context, query.Returns, query.EntityName, query.ResultFields),
                FromArguments = ResultFactory.Arguments(query.ResultFields),
            })),
            new($"{slice.ApplicationPath}/{names.Handler}.cs", RenderAdapter("Handler.cs.sbn", messageModel)),
            new($"{slice.ContractsPath}/{names.Response}.cs", RenderShared("Record.cs.sbn", new RecordRenderModel
            {
                Namespace = slice.ContractsNamespace,
                RecordName = names.Response,
                Fields = resultFields,
            })),
            new($"{slice.ApplicationPath}/{names.Mappings}.cs", RenderShared("Mappings.cs.sbn", new MappingsRenderModel
            {
                Namespace = slice.ApplicationNamespace,
                ContractsNamespace = slice.ContractsNamespace,
                NeedsContractsUsing = hasContractsUsing,
                MappingsName = names.Mappings,
                HasRequest = false,
                HasResponse = true,
                ResultName = names.Result,
                ResponseName = names.Response,
                ToResponseArgs = string.Join(", ", resultFields.Select(f => $"result.{f.Name}")),
            })),
        };

        if (HasValidator(query))
        {
            files.Add(ValidatorFile(slice, names, query.Params.Select(p => new FieldModel { Name = p.Name, Type = p.Type, Rules = p.Rules })));
        }

        if (apiStyle != ApiStyle.Controllers)
        {
            files.Add(new GeneratedFile($"{slice.EndpointPath}/{names.Endpoint}.cs", RenderShared("QueryEndpoint.cs.sbn", endpointModel)));
        }

        return files;
    }

    /// <summary>
    /// The feature's controllers for the controllers API style: one per route group
    /// (<see cref="RouteInference.ControllerName"/>), so a later entity gets its own controller
    /// nested under the feature's route. Each holds one action per command and query of its group,
    /// with the same URL, verb, success mapping and Problem Details failures as the Minimal API
    /// endpoint of that operation.
    /// </summary>
    public IReadOnlyList<GeneratedFile> GenerateControllers(GenerationContext context, FeatureModel feature)
    {
        var api = context.Api.ForFeature(feature);
        var controllerNamespace = api.RootNamespace;

        return feature.Commands.Select(c => c.EntityName).Concat(feature.Queries.Select(q => q.EntityName))
            .GroupBy(entityName => RouteInference.ControllerName(feature, entityName), StringComparer.Ordinal)
            .Select(group =>
            {
                var usings = new SortedSet<string>(StringComparer.Ordinal);
                var actions = new List<ControllerActionRenderModel>();
                actions.AddRange(feature.Commands
                    .Where(c => RouteInference.ControllerName(feature, c.EntityName) == group.Key)
                    .Select(c => CommandAction(context, feature, c, usings)));
                actions.AddRange(feature.Queries
                    .Where(q => RouteInference.ControllerName(feature, q.EntityName) == group.Key)
                    .Select(q => QueryAction(context, feature, q, usings)));
                usings.Remove(controllerNamespace);

                return new GeneratedFile($"{api.ProjectRoot}/{group.Key}.cs", RenderShared("FeatureController.cs.sbn", new FeatureControllerRenderModel
                {
                    Namespace = controllerNamespace,
                    ApiRootNamespace = context.Api.RootNamespace,
                    ResultsNamespace = $"{context.Application.RootNamespace}.Common.Results",
                    ControllerName = group.Key,
                    RoutePrefix = RouteInference.ControllerBaseRoute(feature, group.First(), context.ApiVersion),
                    RouteTemplate = RouteInference.ControllerRouteTemplate(feature, group.First(), context.ApiVersion),
                    DispatcherUsing = DispatcherUsing,
                    DispatcherType = DispatcherType,
                    DispatcherParam = DispatcherParam,
                    Usings = usings.ToList(),
                    Actions = actions,
                }));
            })
            .ToList();
    }

    private ControllerActionRenderModel CommandAction(GenerationContext context, FeatureModel feature, CommandModel command, ISet<string> usings)
    {
        var names = new SliceNames(command.Name, "Command");
        var slice = new SlicePaths(context, feature, command.Name);
        var route = RouteInference.CommandRoute(feature, command, context.ApiVersion);
        var (hasRouteId, hasBody, hasResponse, hasValidator) = CommandShape(command);

        usings.Add(slice.ApplicationNamespace);
        if (hasBody || hasResponse)
        {
            usings.Add(slice.ContractsNamespace);
        }

        var verb = command.Kind switch
        {
            CommandKind.Update => "HttpPut",
            CommandKind.Delete => "HttpDelete",
            _ => "HttpPost",
        };

        var successStatusCode = CommandSuccessStatusCode(command.Kind);
        var produces = new List<string>
        {
            hasResponse ? $"typeof(ApiResponse<{CommandSuccessResponseType(names, command)}>), {successStatusCode}" : successStatusCode,
            hasValidator ? "typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest" : "typeof(ProblemDetails), StatusCodes.Status400BadRequest",
            "typeof(ProblemDetails), StatusCodes.Status404NotFound",
            "typeof(ProblemDetails), StatusCodes.Status409Conflict",
            "typeof(ProblemDetails), StatusCodes.Status500InternalServerError",
        };

        var parameters = (hasRouteId, hasBody) switch
        {
            (true, true) => $"Guid id, {names.Request} request",
            (true, false) => "Guid id",
            (false, true) => $"{names.Request} request",
            _ => string.Empty,
        };

        return new ControllerActionRenderModel
        {
            MethodName = command.Name,
            HttpAttribute = HttpAttribute(verb, RouteInference.ActionRoute(feature, command.EntityName, route, context.ApiVersion)),
            Produces = produces,
            Parameters = parameters,
            Statements = hasBody
                ? new[] { hasRouteId ? "var command = request.ToCommand(id);" : "var command = request.ToCommand();" }
                : Array.Empty<string>(),
            DispatchCall = CommandDispatchCall(names, command, CommandResultType(names, command)),
            SuccessExpression = CommandSuccessExpression(command, route, controllers: true),
        };
    }

    private ControllerActionRenderModel QueryAction(GenerationContext context, FeatureModel feature, QueryModel query, ISet<string> usings)
    {
        var names = new SliceNames(query.Name, "Query");
        var slice = new SlicePaths(context, feature, query.Name);
        var route = RouteInference.QueryRoute(feature, query, context.ApiVersion);
        var (isSingleRouteParam, isZeroParam, routeParamName) = QueryShape(query);

        usings.Add(slice.ApplicationNamespace);
        usings.Add(slice.ContractsNamespace);

        var parameters = isSingleRouteParam
            ? $"{query.Params[0].Type} {routeParamName}"
            : isZeroParam
                ? string.Empty
                : $"[FromQuery] {names.Message} query";
        var dispatchCall = QueryDispatchCall(names, query, QueryResultType(names, query));

        // [FromQuery] on the whole message never looks in the route, so when part of it is there
        // every value becomes a parameter of its own (ASP.NET Core then binds each from the right place).
        var bindsFromRoute = !isSingleRouteParam && query.Params.Any(p => Regex.IsMatch(route, $@"\{{{p.Name}[}}:?=]", RegexOptions.IgnoreCase));
        if (bindsFromRoute)
        {
            var values = query.Params.Select(p => (p.Type, Name: NamingConventions.ToCamelCase(p.Name), Default: string.Empty))
                .Concat(query.IsPaged ? PagingFields.Select(p => (p.Type, Name: NamingConventions.ToCamelCase(p.Name), Default: $" = {p.DefaultValue}")) : [])
                .ToList();
            parameters = string.Join(", ", values.Select(v => $"{v.Type} {v.Name}{v.Default}"));
            dispatchCall = Dispatch(QueryResultType(names, query), $"new {names.Message}({string.Join(", ", values.Select(v => v.Name))})");
        }

        return new ControllerActionRenderModel
        {
            MethodName = query.Name,
            HttpAttribute = HttpAttribute("HttpGet", RouteInference.ActionRoute(feature, query.EntityName, route, context.ApiVersion)),
            Produces = new[]
            {
                $"typeof(ApiResponse<{QuerySuccessResponseType(context, names, query)}>), StatusCodes.Status200OK",
                HasValidator(query) ? "typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest" : "typeof(ProblemDetails), StatusCodes.Status400BadRequest",
                "typeof(ProblemDetails), StatusCodes.Status404NotFound",
                "typeof(ProblemDetails), StatusCodes.Status500InternalServerError",
            },
            Parameters = parameters,
            Statements = Array.Empty<string>(),
            HasOptionalParameters = bindsFromRoute && query.IsPaged,
            DispatchCall = dispatchCall,
            SuccessExpression = QuerySuccessExpression(context, names, query, controllers: true),
        };
    }

    private static string HttpAttribute(string verb, string template) =>
        template.Length == 0 ? verb : $"{verb}(\"{template}\")";

    /// <summary>A command has a request body only when it has a field to put there; an update's Id comes from the route.</summary>
    private static (bool HasRouteId, bool HasBody, bool HasResponse, bool HasValidator) CommandShape(CommandModel command) =>
        (command.Kind is CommandKind.Update or CommandKind.Delete,
         command.Kind is CommandKind.Update ? command.Fields.Any(f => f.Name != "Id") : command.Kind is not CommandKind.Delete && command.Fields.Count > 0,
         command.Kind is not CommandKind.Delete,
         command.Kind is not CommandKind.Delete && command.Fields.Count > 0);

    /// <summary>Only when a parameter has a rule: a query without rules gets no validator, not even for the default ones.</summary>
    private static bool HasValidator(QueryModel query) => query.Params.Any(p => p.Rules.Count > 0);

    private GeneratedFile ValidatorFile(SlicePaths slice, SliceNames names, IEnumerable<FieldModel> fields) =>
        new($"{slice.ApplicationPath}/{names.Validator}.cs", RenderShared("Validator.cs.sbn", new ValidatorRenderModel
        {
            Namespace = slice.ApplicationNamespace,
            MessageName = names.Message,
            ValidatorName = names.Validator,
            Fields = fields.Select(f => new ValidatorFieldRenderModel { Name = f.Name, Rules = DefaultValidationRules.RulesFor(f) }).ToList(),
        }));

    private static string CommandDispatchCall(SliceNames names, CommandModel command, string wrappedResultType)
    {
        var (hasRouteId, hasBody, _, _) = CommandShape(command);
        return Dispatch(wrappedResultType, hasBody ? "command" : $"new {names.Message}({(hasRouteId ? "id" : string.Empty)})");
    }

    private static string CommandResultType(SliceNames names, CommandModel command) =>
        command.IsCollection ? $"Result<IReadOnlyList<{names.Result}>>" : $"Result<{names.Result}>";

    private static string CommandSuccessResponseType(SliceNames names, CommandModel command) =>
        command.IsCollection ? $"IReadOnlyList<{names.Response}>" : names.Response;

    private static string CommandSuccessExpression(CommandModel command, string route, bool controllers)
    {
        var suffix = controllers ? "ActionResponse" : "Response";
        return command.Kind switch
        {
            CommandKind.Create => $"result.ToCreated{suffix}(value => $\"{route}/{{value.Id}}\", value => value.ToResponse())",
            CommandKind.Update or CommandKind.Action => command.IsCollection
                ? $"result.ToOk{suffix}(value => value.Select(item => item.ToResponse()).ToList())"
                : $"result.ToOk{suffix}(value => value.ToResponse())",
            _ => $"result.ToNoContent{suffix}()",
        };
    }

    private static string CommandSuccessStatusCode(CommandKind kind) => kind switch
    {
        CommandKind.Create => "StatusCodes.Status201Created",
        CommandKind.Update or CommandKind.Action => "StatusCodes.Status200OK",
        _ => "StatusCodes.Status204NoContent",
    };

    private static (bool IsSingleRouteParam, bool IsZeroParam, string? RouteParamName) QueryShape(QueryModel query)
    {
        var isSingleRouteParam = !query.IsPaged && query.Params.Count == 1 && query.Params[0].Name.EndsWith("Id", StringComparison.Ordinal);
        var isZeroParam = !query.IsPaged && query.Params.Count == 0;
        var routeParamName = isSingleRouteParam ? NamingConventions.ToCamelCase(query.Params[0].Name) : null;
        return (isSingleRouteParam, isZeroParam, routeParamName);
    }

    private static string QueryResultType(SliceNames names, QueryModel query) =>
        query.IsPaged
            ? $"Result<PagedResult<{names.Result}>>"
            : query.IsCollection
                ? $"Result<IReadOnlyList<{names.Result}>>"
                : $"Result<{names.Result}>";

    private static string QueryDispatchCall(SliceNames names, QueryModel query, string wrappedResultType)
    {
        var (isSingleRouteParam, isZeroParam, routeParamName) = QueryShape(query);
        return isSingleRouteParam
            ? Dispatch(wrappedResultType, $"new {names.Message}({routeParamName})")
            : isZeroParam
                ? Dispatch(wrappedResultType, $"new {names.Message}()")
                : Dispatch(wrappedResultType, "query");
    }

    private static string QuerySuccessExpression(GenerationContext context, SliceNames names, QueryModel query, bool controllers)
    {
        var okMethod = controllers ? "ToOkActionResponse" : "ToOkResponse";
        return query.IsPaged
            ? $"result.{okMethod}(value => new {PagedResponseType(context, names)}(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount))"
            : query.IsCollection
                ? $"result.{okMethod}(value => value.Select(item => item.ToResponse()).ToList())"
                : $"result.{okMethod}(value => value.ToResponse())";
    }

    private static string QuerySuccessResponseType(GenerationContext context, SliceNames names, QueryModel query) =>
        query.IsPaged
            ? PagedResponseType(context, names)
            : query.IsCollection
                ? $"IReadOnlyList<{names.Response}>"
                : names.Response;

    private static string PagedResponseType(GenerationContext context, SliceNames names) =>
        $"global::{context.Api.RootNamespace}.Responses.PagedResponse<{names.Response}>";

    /// <summary>The one adapter-specific line of every endpoint/action: sending a message through the dispatcher.</summary>
    private static string Dispatch(string wrappedResultType, string messageExpression) =>
        $"{DispatcherParam}.InvokeAsync<{wrappedResultType}>({messageExpression}, cancellationToken)";

    /// <summary>Standard file/type names derived from one operation name (message suffix is "Command" or "Query").</summary>
    private readonly record struct SliceNames(string OperationName, string MessageSuffix)
    {
        public string Message => $"{OperationName}{MessageSuffix}";
        public string Handler => $"{OperationName}Handler";
        public string Validator => $"{OperationName}Validator";
        public string Endpoint => $"{OperationName}Endpoint";
        public string Result => $"{OperationName}Result";
        public string Request => $"{OperationName}Request";
        public string Response => $"{OperationName}Response";
        public string Mappings => $"{OperationName}Mappings";
    }

    /// <summary>
    /// Where one operation's files live: Application slice, Api slice, and a `Contracts/`
    /// subfolder of the Application slice (docs/requirements/003-improvements.md §2.2-2.3 — DTOs
    /// live inside the owning slice, never in a separate project).
    /// </summary>
    private readonly record struct SlicePaths
    {
        public SlicePaths(GenerationContext context, FeatureModel feature, string operationName)
        {
            var application = context.Application.ForFeature(feature);
            var api = context.Api.ForFeature(feature);
            ApplicationNamespace = $"{application.RootNamespace}.{operationName}";
            ApplicationPath = $"{application.ProjectRoot}/{operationName}";
            EndpointNamespace = $"{api.RootNamespace}.{operationName}";
            EndpointPath = $"{api.ProjectRoot}/{operationName}";
            ContractsNamespace = $"{ApplicationNamespace}.Contracts";
            ContractsPath = $"{ApplicationPath}/Contracts";
        }

        public string ApplicationNamespace { get; }
        public string ApplicationPath { get; }
        public string EndpointNamespace { get; }
        public string EndpointPath { get; }
        public string ContractsNamespace { get; }
        public string ContractsPath { get; }
    }

    private HandlerBinding BindCommand(GenerationContext context, FeatureModel feature, CommandModel command)
    {
        var entity = command.EntityName is null ? null : feature.Entities.FirstOrDefault(e => e.Name == command.EntityName);
        return entity is null ? BindBespoke(context, feature) : _persistence.BindCommandHandler(context, feature, entity, command);
    }

    private HandlerBinding BindQuery(GenerationContext context, FeatureModel feature, QueryModel query)
    {
        var entity = query.EntityName is null ? null : feature.Entities.FirstOrDefault(e => e.Name == query.EntityName);
        return entity is null ? BindBespoke(context, feature) : _persistence.BindQueryHandler(context, feature, entity, query);
    }

    private HandlerBinding BindBespoke(GenerationContext context, FeatureModel feature)
    {
        var binding = _persistence.BindBespokeHandler(context, feature);
        return binding.OpenedInBody($"{binding.DependencyParam}");
    }

    private string RenderAdapter(string templateFileName, object model) => Render(AdapterKey, templateFileName, model);

    private string RenderShared(string templateFileName, object model) => Render("Shared", templateFileName, model);

    private string Render(string folder, string templateFileName, object model)
    {
        return _templates.Render(folder, templateFileName, model);
    }
}
