# 009: One controller per resource, validation in the pipeline, Problem Details by default

**Size:** L (adds `IFrameworkAdapter.GenerateController`, a `Core/Generation` change, and touches
both adapters and both API styles). **Asked for by:** Martin, 2026-12-22.

## Goal

1. Controllers style: one controller per feature (resource) holding both commands and queries, not
   one controller per operation.
2. Every controller is an `[ApiController]` whose route starts with `/api/<ControllerName>`.
3. Validation runs in the dispatcher pipeline by default, never by hand in endpoints/controllers:
   Wolverine's FluentValidation middleware, a Mediator pipeline behavior.
4. RFC 7807 Problem Details for every error, in both API styles.

## Design

- **Controller per feature.** `IFrameworkAdapter.GenerateController(context, feature)` renders
  `Templates/Shared/FeatureController.cs.sbn` to `Api/Features/{Feature}/{Feature}Controller.cs`
  (`[ApiController]`, `[Route("api/[controller]")]`, dispatcher as a primary-constructor
  parameter, one action per operation named after it). `GenerateCommand`/`GenerateQuery` emit no
  HTTP file in this style; `GenerationRunner.Produce` calls `GenerateController` once per feature.
  `CommandController`/`QueryController` templates and render models are deleted.
- **Same URLs as Minimal API.** `RouteInference.ControllerActionTemplate` makes each operation's
  existing route relative to `/api/{feature-kebab}`; a route outside the prefix (explicit `route:`)
  stays absolute. A generated `KebabCaseRouteTransformer` (same word-split rule as
  `NamingConventions.ToKebabCase`), registered as a `RouteTokenTransformerConvention`, turns
  `[controller]` into `invoices` / `purchase-orders`.
- **Validation pipeline.** Mediator: `Application/Common/Behaviors/ValidationBehavior.cs`
  (`IPipelineBehavior<,>`), registered once through `AddMediator(options.PipelineBehaviors)`.
  Wolverine: package `WolverineFx.FluentValidation` (pinned 7.3.0) and
  `opts.UseFluentValidation(RegistrationBehavior.ExplicitRegistration)` in `Program.cs` (validators
  stay registered by `AddValidatorsFromAssembly`, so they aren't registered twice). Both throw
  `ValidationException` before the handler runs. Endpoint/controller templates no longer take an
  `IValidator<T>`; `ToValidationErrorResponse`/`ToValidationActionErrorResponse` are removed.
- **Problem Details.** `AddProblemDetails` (adds `traceId`, `correlationId`, `instance`),
  `ProblemDetailsExceptionHandler : IExceptionHandler` replaces `ExceptionHandlingMiddleware`
  (ValidationException → 400 with `errors`, BadHttpRequestException → 400, KeyNotFound → 404,
  UnauthorizedAccess → 403, concurrency → 409, rest → logged 500), `UseExceptionHandler()` +
  `UseStatusCodePages()`. `ToErrorResponse` returns `Results.Problem`/`Results.ValidationProblem`
  with a `code` extension; the controllers' `ToErrorActionResponse` executes that same `IResult`,
  so both styles answer identically. Success keeps the `ApiResponse<T>` envelope. OpenAPI metadata:
  `.ProducesValidationProblem()`/`.ProducesProblem(...)` and `ProducesResponseType(typeof(ProblemDetails))`.

## Not changed

Success envelope shape, routes, handlers, persistence. Foundation files and `Program.cs` are
scaffold-time only, so a solution scaffolded before this change keeps its old error handling and
loses its inline validation calls on the next `apply`; regenerate it from its spec into a new
folder. Its old per-operation controller files are no longer produced (`apply --allow-removals`
removes them).

## Outcome

Shipped as designed. Verified: Core 133 and Template 227 fast tests pass; `samples/billing.yaml`
(Mediator, Minimal API) and the same spec as Wolverine + controllers both build with 0 warnings,
their generated tests pass, and live calls return 400 `application/problem+json` with per-field
`errors` for invalid input, 201 with the envelope for valid input, Problem Details 404 for a
missing invoice, an unknown route and unreadable JSON, on both.
