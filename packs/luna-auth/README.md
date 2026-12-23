# luna-auth: sign-in and permissions declared in the spec

`luna-auth` makes a generated Api accept JWT bearer tokens from an OpenID Connect authority
(Entra ID, Auth0, Keycloak, Okta, ...) and decides, per operation, who may call it: anyone, anyone
signed in, or callers with a named policy or roles. You write that in the spec; the pack writes the
`.RequireAuthorization(...)` / `.AllowAnonymous()` on every endpoint (or the per-action rules on every
controller), the policies, the sign-in wiring, Problem Details 401/403 answers, the bearer scheme in
Swagger, development tokens for local runs and tests, and a test that checks the rules against the app.

Use it for any service that sits behind an identity provider. Every operation needs a signed-in caller
unless the spec says otherwise, so a new operation is never open by accident.

## Switch it on

```yaml
packs:
  - source: ./packs/luna-auth          # or git/NuGet/https, see docs/packs.md
```

## The spec keys

| Key | Where | What |
|---|---|---|
| `luna-auth/signin` | top of the spec (required) | authority, audience, claim types, development tokens |
| `luna-auth/policies` | top of the spec | named policies: roles, claims, scopes |
| `luna-auth/default` | top of the spec, a feature, an entity | what the operations there need unless they say otherwise; one rule, or `reads` (queries) and `writes` (commands) apart. An entity's default covers its CRUD operations |
| `luna-auth/requires` | a command or query | what this operation needs |

A rule (`requires`, or a default) is one of:

- `{ anonymous: true }`: anyone, signed in or not
- `{ signedIn: true }`: anyone signed in
- `{ policy: payroll-admin }`, `{ roles: [hr-manager, payroll-admin] }` (any one role), or both (both must hold)

An operation gets the first that says something: its own `luna-auth/requires`, its entity's default
(CRUD operations), its feature's default, the solution's default, then **signed in**.

```yaml
luna-auth/signin:
  authority: https://login.microsoftonline.com/<tenant id>/v2.0   # Auth0: https://<tenant>.auth0.com/  Keycloak: https://<host>/realms/<realm>
  audience: api://payroll            # the Api's app id URI / client id / API identifier
  userIdClaimType: sub               # default sub (Entra ID users often want oid): IUserContext.UserId
  nameClaimType: preferred_username  # default name: User.Identity.Name
  roleClaimType: realm_access.roles  # default roles; a dotted path reads a nested claim (Keycloak realm roles)
  development:                       # optional: development tokens (below)
    issuer: luna-dev                 # default luna-dev

luna-auth/policies:
  payroll-admin:
    description: Runs payroll and manages payslips.
    roles: [payroll-admin]
  payslip-export:
    scopes: [payslips.export]        # all of them, from the scope or scp claim
    claims:
      department: [finance]          # claim type: allowed values (any one); [] = the claim must be there

luna-auth/default: { signedIn: true }

features:
  - name: Payslips
    luna-auth/default: { policy: payroll-admin }
    entities:
      - name: Payslip
        fields: [EmployeeId: string, Period: string, NetCents: long]
    commands:
      - name: ExportPayslips
        kind: action
        fields: [Period: string]
        luna-auth/requires: { policy: payslip-export }
    queries:
      - name: GetMyPayslips
        returns: Payslip
        collection: true
        luna-auth/requires: { signedIn: true }
  - name: Employees
    entities:
      - name: Employee
        luna-auth/default:
          reads: { roles: [hr-manager, payroll-admin] }
          writes: { roles: [hr-manager] }
        fields: [Name: string, UserId: string]
  - name: Calendar
    luna-auth/default: { reads: { anonymous: true } }
    queries:
      - name: GetPayCalendar
        returns: [NextPayDate: DateOnly]
```

The whole sample is [`packs/samples/luna-auth/payroll.yaml`](../samples/luna-auth/payroll.yaml).

## What it generates

In the Api project (`Auth/`, regenerated on every apply; change the spec, not the files):

| File | What |
|---|---|
| `AuthSettings.cs` | the `Authentication` configuration section, with the spec's values as defaults |
| `AuthSetup.cs` | `AddApiAuth`: JWT bearer, policies, claims, Problem Details, Swagger's bearer scheme |
| `AuthPolicies.cs` | a constant per policy (`AuthPolicies.PayrollAdmin`) and their registration |
| `ScopeRequirement.cs` | the scope check (`scope` / `scp` claims, space-separated or one per claim) |
| `UserClaimsTransformation.cs` | copies the configured user id, name, e-mail and role claims to the standard claim types, so `IUserContext.UserId`, `.Email` and `.Roles` return the signed-in user |
| `AuthProblemDetailsHandler.cs` | 401 and 403 as RFC 7807 Problem Details (`code: unauthorized / forbidden`, `traceId`), keeping the `WWW-Authenticate` header |
| `BearerSecurityOperationFilter.cs` | marks protected operations with the bearer scheme in the OpenAPI document |
| `DevelopmentTokens.cs` | with `development`: mints development tokens (tests, local tools) |
| `ActionAccess.cs` | with `apiStyle: controllers`: the `[ActionAccess]` attribute and the convention that applies it |

Also: `tests/<Solution>.Api.Tests/Auth/AccessTests.cs` (health checks need no token; every protected
endpoint answers 401 Problem Details without one; with `development`, endpoints with a policy or role
answer 403 to a token without it, a development token gives `IUserContext` the user's id and roles,
and a token signed with another key is refused); one `// Access (luna-auth): ...` line and the
`.RequireAuthorization(...)` / `.AllowAnonymous()` / `.ProducesProblem(401/403)` calls in every
Minimal API endpoint; `[ActionAccess(nameof(Action), ...)]` lines on every controller; and
`services.AddApiAuth(configuration)` in `PackRegistrations.cs`.

## Configuration

Every `luna-auth/signin` value is a default that configuration overrides per environment:

```bash
Authentication__Authority=https://login.microsoftonline.com/<tenant id>/v2.0
Authentication__Audience=api://payroll
Authentication__RoleClaimType=roles          # also UserIdClaimType, NameClaimType, EmailClaimType, RequireHttpsMetadata
```

The Api refuses to start without an authority and audience.

## Development tokens

With `development` in the spec, set a signing key (32+ characters) in the **Development** environment
and the Api trusts tokens signed with it instead of the authority's. Keep it out of committed files; the
Api refuses to start when a key is set in any other environment.

```bash
export ASPNETCORE_ENVIRONMENT=Development
export Authentication__Development__SigningKey="$(python3 -c 'import secrets; print(secrets.token_urlsafe(48))')"
dotnet run --project src/Payroll.Api

# a token for emp-1 with the payroll-admin role (python standard library only):
TOKEN=$(python3 packs/samples/luna-auth/mint-token.py --sub emp-1 --role payroll-admin \
          --issuer luna-dev --audience payroll-api --role-claim realm_access.roles)
curl -H "Authorization: Bearer $TOKEN" http://localhost:5000/api/v1/payslips
```

In C# (tests, tools): `DevelopmentTokens.Create(settings, "emp-1", roles: new[] { "payroll-admin" },
scopes: new[] { "payslips.export" }, claims: new Dictionary<string, object> { ["department"] = "finance" })`
with `settings` from `IOptions<AuthSettings>`; the generated `AccessTests` show it with
`WebApplicationFactory`.

## Reading the user in a handler

Add `IUserContext` (`<App>.Application.Common.Abstractions`) to the handler's `services` region:
`UserId` is the token's user id claim, `Roles` its roles (also nested ones), `Email` its e-mail.

## Packages

`Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.16 (runs on net10.0 and net11.0) and
`Microsoft.Bcl.Cryptography` 10.0.16 (lifts a vulnerable 10.0.2 that `Microsoft.IdentityModel.Tokens`
asks for), both in the Api project.

## Limits

- One sign-in scheme (JWT bearer). Cookies, API keys and several authorities aren't covered.
- Policy names are kebab-case; a role can't contain a comma (ASP.NET joins roles with commas).
- ASP.NET Core places the authentication and authorization middleware itself, ahead of the app's own
  pipeline (the generated `Program.cs` doesn't call them, and packs can't edit it). So a 401/403 has
  no `X-Correlation-ID` header and isn't in Serilog's request log; it still carries the `traceId`.
- `validate` checks every key and value but not policy *names* (map keys) or whether a named policy
  exists; `plan` and `apply` stop with a clear message for both.
- The test file sits in `tests/<Solution>.Api.Tests`, the folder the engine uses today.

## How it was proven

`packs/samples/luna-auth/prove.sh` applies `payroll.yaml` (Mediator, clean architecture, Minimal API,
in-memory), writes the sample's handler bodies (`GetMyPayslips` reads `IUserContext.UserId`), builds
with no warnings, runs the tests (generated `AccessTests` included), starts the Api and checks with curl
and development tokens: health checks and the pay calendar anonymous (200); no token 401 Problem
Details with `WWW-Authenticate: Bearer`; another key, expired, wrong audience 401; wrong role 403 and
right role 200/201 for the feature default, the entity's reads/writes default, a roles requirement and
a scope + claim policy; each employee sees only their own payslips; Swagger shows the bearer scheme on
protected operations only; and the Api refuses to start in Production with a development key. Then it
applies the same spec with `apiStyle: controllers` + `vertical-slice` (build, test, curl the per-action
rules) and with `adapter: wolverine` (build, test), and checks that `validate` refuses
[`bad-key.yaml`](../samples/luna-auth/bad-key.yaml) and [`bad-value.yaml`](../samples/luna-auth/bad-value.yaml).
