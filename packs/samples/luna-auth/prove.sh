#!/usr/bin/env bash
LUNA_REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"   # the ArchitectLuna repo; build it first: dotnet build ArchitectLuna.slnx
# Proves the luna-auth pack end to end:
#   1. payroll.yaml (Mediator, clean architecture, Minimal API): apply, write the sample's own logic,
#      build (no warnings), test (the pack's generated AccessTests too), run the Api and check every
#      access rule with curl and development tokens: no token 401, wrong role 403, right role 200/201,
#      anonymous 200, health anonymous, bad key / expired / wrong audience 401, Swagger's bearer scheme,
#      IUserContext reading the signed-in user, and the Api refusing a development key outside Development.
#   2. The same spec with apiStyle controllers + vertical-slice: apply, build, test, and curl the
#      per-action rules (ActionAccess convention).
#   3. The same spec with the wolverine adapter: apply, build, test.
#   4. validate on bad-key.yaml and bad-value.yaml must fail with readable errors.
# Exits non-zero on the first failure. Needs: the CLI snapshot, the .NET SDK, python3, curl.
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LUNA="${LUNA:-dotnet $LUNA_REPO/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll}"
WORK="${WORK:-/tmp/luna-auth/prove}"
PORT="${PORT:-5103}"
BASE="http://127.0.0.1:${PORT}"
export Authentication__Development__SigningKey="prove-sh-development-signing-key-0123456789"
API_PID=""

say() { printf '\n== %s\n' "$*"; }
fail() { printf 'FAIL: %s\n' "$*" >&2; exit 1; }
stop_api() {
  if [[ -n "$API_PID" ]] && kill -0 "$API_PID" 2>/dev/null; then
    kill "$API_PID" 2>/dev/null || true
    wait "$API_PID" 2>/dev/null || true
  fi
  API_PID=""
}
trap stop_api EXIT

mint() { python3 "$HERE/mint-token.py" "$@"; }

# check <label> <expected status> <method> <path> [token] [json body]: response body in $WORK/body.json
check() {
  local label="$1" expected="$2" method="$3" path="$4" token="${5:-}" body="${6:-}"
  local args=(-s -o "$WORK/body.json" -D "$WORK/headers.txt" -w '%{http_code}' -X "$method" "$BASE$path")
  [[ -n "$token" ]] && args+=(-H "Authorization: Bearer $token")
  [[ -n "$body" ]] && args+=(-H 'Content-Type: application/json' -d "$body")
  local status
  status="$(curl "${args[@]}")"
  if [[ "$status" != "$expected" ]]; then
    cat "$WORK/body.json" >&2 || true
    fail "$label: $method $path answered $status, expected $expected"
  fi
  printf '  ok  %-62s %s %s -> %s\n' "$label" "$method" "$path" "$status"
}

# expect_json <python expression over `d`, the last body>: fails when it isn't true
expect_json() {
  python3 - "$WORK/body.json" "$1" <<'PY' || fail "body check failed: $1"
import json, sys
d = json.load(open(sys.argv[1]))
if not eval(sys.argv[2]):
    print(json.dumps(d, indent=2), file=sys.stderr)
    sys.exit(1)
PY
}

# region <file> <region name> < content: replaces a protected region's content with stdin
region() {
  BODY="$(cat)" python3 -c '
import os, re, sys
path, name, body = sys.argv[1], sys.argv[2], os.environ["BODY"]
text = open(path).read()
pattern = re.compile(r"(// <architect:region name=\"" + re.escape(name) + r"\">\n)(.*?)(\s*// </architect:region>)", re.S)
if not pattern.search(text):
    sys.exit(f"no region {name} in {path}")
open(path, "w").write(pattern.sub(lambda m: m.group(1) + body.rstrip("\n") + m.group(3), text, count=1))
' "$1" "$2"
}

build_clean() {
  local solution="$1"
  local log="$WORK/build-$(basename "$(dirname "$(dirname "$solution")")").log"
  dotnet build "$solution" -nologo -clp:Summary > "$log" 2>&1 || { tail -40 "$log"; fail "build of $solution"; }
  grep -q " 0 Warning(s)" "$log" || { grep -i "warning" "$log" | sort -u | head -20; fail "build of $solution has warnings"; }
  echo "  ok  build: 0 warnings, 0 errors"
}

run_tests() {
  local solution="$1"
  local log="$WORK/test-$(basename "$(dirname "$(dirname "$solution")")").log"
  dotnet test "$solution" -nologo > "$log" 2>&1 || { grep -E "Failed|error|Assert" "$log" | head -30; fail "tests of $solution"; }
  grep -E "^(Passed|Failed)!" "$log" | sed 's/^/  ok  /'
}

start_api() {
  local project="$1"
  ASPNETCORE_ENVIRONMENT=Development dotnet run --no-build --no-launch-profile --project "$project" --urls "$BASE" > "$WORK/api.log" 2>&1 &
  API_PID=$!
  for _ in $(seq 1 60); do
    curl -sf "$BASE/health/live" > /dev/null 2>&1 && return 0
    kill -0 "$API_PID" 2>/dev/null || { cat "$WORK/api.log"; fail "the Api stopped while starting"; }
    sleep 1
  done
  cat "$WORK/api.log"
  fail "the Api didn't start"
}

rm -rf "$WORK"
mkdir -p "$WORK"

# --------------------------------------------------------------------------------------------------
say "1. payroll.yaml: apply"
cp "$HERE/payroll.yaml" "$WORK/payroll.yaml"
sed -i "s#source: ../../luna-auth#source: $HERE/../../luna-auth#" "$WORK/payroll.yaml"
$LUNA apply "$WORK/payroll.yaml" --output "$WORK/main" --no-format | tail -4
SLN="$WORK/main/Payroll"
APP="$SLN/src/Payroll.Application"
F="$APP/Features"

say "1. write the sample's own logic (handler bodies)"
# IUserContext for the handlers, in a file of our own (the handlers' usings are generated).
cat > "$APP/GlobalUsings.cs" <<'CS'
global using Payroll.Application.Common.Abstractions;
CS
# The pay day the calendar answers with, kept in memory like the rest of the sample.
cat > "$APP/Features/Calendar/PayCalendar.cs" <<'CS'
namespace Payroll.Application.Features.Calendar;

/// <summary>The day of the month payroll pays out (the sample's own code).</summary>
public static class PayCalendar
{
    private static int _payDay = 25;

    public static int PayDay
    {
        get => Volatile.Read(ref _payDay);
        set => Volatile.Write(ref _payDay, value);
    }

    public static DateOnly NextPayDate(DateOnly today)
    {
        var thisMonth = new DateOnly(today.Year, today.Month, PayDay);
        return thisMonth >= today ? thisMonth : thisMonth.AddMonths(1);
    }
}
CS

region "$F/Payslips/RunPayroll/RunPayrollHandler.cs" handler-body <<'CS'
        // One payslip per employee for the period.
        var store = _storeFactory.CreateStore();
        var employees = store.GetAll<Employee>();
        foreach (var employee in employees)
        {
            var payslip = new Payslip { Id = Guid.NewGuid(), EmployeeId = employee.UserId, Period = message.Period, NetCents = 2_500_000 };
            store.Save(payslip.Id, payslip);
        }

        return Result<RunPayrollResult>.Success(new RunPayrollResult(employees.Count));
CS
region "$F/Payslips/ExportPayslips/ExportPayslipsHandler.cs" handler-body <<'CS'
        var store = _storeFactory.CreateStore();
        var exported = store.GetAll<Payslip>().Count(payslip => payslip.Period == message.Period);
        return Result<ExportPayslipsResult>.Success(new ExportPayslipsResult(exported));
CS
region "$F/Payslips/GetMyPayslips/GetMyPayslipsHandler.cs" services <<'CS'
    private readonly IInMemoryStoreFactory _storeFactory;
    private readonly IUserContext _user;

    public GetMyPayslipsHandler(IInMemoryStoreFactory storeFactory, IUserContext user)
    {
        _storeFactory = storeFactory;
        _user = user;
    }
CS
region "$F/Payslips/GetMyPayslips/GetMyPayslipsHandler.cs" handler-body <<'CS'
        // The signed-in user's own payslips: IUserContext.UserId is the token's sub (luna-auth).
        var store = _storeFactory.CreateStore();
        var mine = store.GetAll<Payslip>()
            .Where(payslip => payslip.EmployeeId == _user.UserId)
            .OrderBy(payslip => payslip.Period)
            .Select(GetMyPayslipsResult.From)
            .ToList();
        return Result<IReadOnlyList<GetMyPayslipsResult>>.Success(mine);
CS
region "$F/Calendar/GetPayCalendar/GetPayCalendarHandler.cs" handler-body <<'CS'
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Result<GetPayCalendarResult>.Success(new GetPayCalendarResult(PayCalendar.NextPayDate(today), PayCalendar.PayDay));
CS
region "$F/Calendar/SetPayDay/SetPayDayHandler.cs" handler-body <<'CS'
        PayCalendar.PayDay = message.Day;
        return Result<SetPayDayResult>.Success(new SetPayDayResult(PayCalendar.PayDay));
CS
echo "  ok  5 handler bodies, GetMyPayslips reads IUserContext"

say "1. build and test"
build_clean "$SLN/Payroll.slnx"
run_tests "$SLN/Payroll.slnx"
grep -q "AccessTests" "$SLN/tests/Payroll.Api.Tests/Auth/AccessTests.cs" || fail "no generated AccessTests"

say "1. run the Api (Development, development tokens) and check every rule"
start_api "$SLN/src/Payroll.Api"

ADMIN="$(mint --sub admin-1 --role payroll-admin)"
HR="$(mint --sub hr-1 --role hr-manager)"
EMP1="$(mint --sub emp-1)"
EMP2="$(mint --sub emp-2)"
EXPORTER="$(mint --sub exporter-1 --scope payslips.export --claim department=finance)"
EXPORTER_WRONG_DEPT="$(mint --sub exporter-2 --scope payslips.export --claim department=sales)"
BAD_KEY="$(mint --sub admin-1 --role payroll-admin --key not-the-api-signing-key-0123456789abcdef)"
EXPIRED="$(mint --sub admin-1 --role payroll-admin --expires-in -600)"
WRONG_AUDIENCE="$(mint --sub admin-1 --role payroll-admin --audience someone-else)"

echo " health checks and the anonymous calendar"
check "health checks need no token"                      200 GET /health/live
check "readiness needs no token"                          200 GET /health/ready
check "pay calendar is anonymous (feature reads default)" 200 GET /api/v1/calendar
expect_json "d['payload']['payDay'] == 25"

echo " no token -> 401 Problem Details"
check "my payslips without a token"                       401 GET /api/v1/payslips/mine
expect_json "d['status'] == 401 and d['code'] == 'unauthorized' and d['title'] == 'Authentication is required.' and 'traceId' in d"
grep -qi '^www-authenticate: Bearer' "$WORK/headers.txt" || fail "401 without WWW-Authenticate: Bearer"
grep -qi '^content-type: application/problem+json' "$WORK/headers.txt" || fail "401 isn't application/problem+json"
check "run payroll without a token"                       401 POST /api/v1/payslips/run-payroll "" '{"period":"2026-12"}'
check "list employees without a token"                    401 GET /api/v1/employees

echo " bad tokens -> 401"
check "token signed with another key"                     401 GET /api/v1/payslips "$BAD_KEY"
grep -qi 'error="invalid_token"' "$WORK/headers.txt" || fail "no invalid_token in WWW-Authenticate"
check "expired token"                                     401 GET /api/v1/payslips "$EXPIRED"
check "token for another audience"                        401 GET /api/v1/payslips "$WRONG_AUDIENCE"

echo " employees: entity default, reads hr-manager|payroll-admin, writes hr-manager"
check "an employee can't list employees (403)"            403 GET /api/v1/employees "$EMP1"
expect_json "d['status'] == 403 and d['code'] == 'forbidden'"
check "payroll-admin can't add an employee (403)"         403 POST /api/v1/employees "$ADMIN" '{"name":"Ann","userId":"emp-1"}'
check "hr-manager adds employee emp-1 (201)"              201 POST /api/v1/employees "$HR" '{"name":"Ann","userId":"emp-1"}'
check "hr-manager adds employee emp-2 (201)"              201 POST /api/v1/employees "$HR" '{"name":"Ben","userId":"emp-2"}'
check "payroll-admin lists employees (200)"               200 GET /api/v1/employees "$ADMIN"
expect_json "d['payload']['totalCount'] == 2"

echo " payslips: feature default policy payroll-admin"
check "an employee can't run payroll (403)"               403 POST /api/v1/payslips/run-payroll "$EMP1" '{"period":"2026-12"}'
check "hr-manager can't run payroll (403)"                403 POST /api/v1/payslips/run-payroll "$HR" '{"period":"2026-12"}'
check "payroll-admin runs payroll (200)"                  200 POST /api/v1/payslips/run-payroll "$ADMIN" '{"period":"2026-12"}'
expect_json "d['payload']['count'] == 2"
check "payroll-admin adds a payslip for emp-1 (201)"      201 POST /api/v1/payslips "$ADMIN" '{"employeeId":"emp-1","period":"2026-11","netCents":2400000}'
check "an employee can't list all payslips (403)"         403 GET /api/v1/payslips "$EMP1"
check "payroll-admin lists all payslips (200)"            200 GET /api/v1/payslips "$ADMIN"
expect_json "d['payload']['totalCount'] == 3"

echo " my payslips: signed in, the handler reads IUserContext.UserId"
check "emp-1 reads their own payslips (200)"              200 GET /api/v1/payslips/mine "$EMP1"
expect_json "len(d['payload']) == 2 and all(p['employeeId'] == 'emp-1' for p in d['payload'])"
check "emp-2 reads only theirs (200)"                     200 GET /api/v1/payslips/mine "$EMP2"
expect_json "len(d['payload']) == 1 and d['payload'][0]['employeeId'] == 'emp-2'"

echo " export: policy payslip-export = scope payslips.export + claim department=finance"
check "payroll-admin without the scope can't export (403)" 403 POST /api/v1/payslips/export-payslips "$ADMIN" '{"period":"2026-12"}'
check "scope but department=sales can't export (403)"     403 POST /api/v1/payslips/export-payslips "$EXPORTER_WRONG_DEPT" '{"period":"2026-12"}'
check "finance exporter exports (200)"                    200 POST /api/v1/payslips/export-payslips "$EXPORTER" '{"period":"2026-12"}'
expect_json "d['payload']['exported'] == 2"

echo " pay day: requires roles payroll-admin or hr-manager"
check "an employee can't set the pay day (403)"           403 POST /api/v1/calendar/pay-day "$EMP1" '{"day":20}'
check "hr-manager sets the pay day (200)"                 200 POST /api/v1/calendar/pay-day "$HR" '{"day":20}'
check "the anonymous calendar shows it"                   200 GET /api/v1/calendar
expect_json "d['payload']['payDay'] == 20"

echo " Swagger: the bearer scheme, on protected operations only"
check "swagger document"                                  200 GET /swagger/v1/swagger.json
expect_json "d['components']['securitySchemes']['Bearer']['scheme'] == 'bearer'"
expect_json "'security' in d['paths']['/api/v1/payslips/mine']['get'] and 'security' not in d['paths']['/api/v1/calendar']['get']"
expect_json "'401' in d['paths']['/api/v1/payslips/run-payroll']['post']['responses'] and '403' in d['paths']['/api/v1/payslips/run-payroll']['post']['responses']"
stop_api

echo " a development key outside Development stops the Api"
if ASPNETCORE_ENVIRONMENT=Production timeout 60 dotnet run --no-build --no-launch-profile --project "$SLN/src/Payroll.Api" --urls "$BASE" > "$WORK/production.log" 2>&1; then
  fail "the Api started in Production with a development signing key"
fi
grep -q "Authentication:Development:SigningKey is set outside the Development environment" "$WORK/production.log" \
  || { tail -20 "$WORK/production.log"; fail "no clear message for a development key in Production"; }
echo "  ok  Production + development key: refused at startup with a clear message"

# --------------------------------------------------------------------------------------------------
say "2. controllers + vertical-slice: apply, build, test, curl per-action rules"
sed -e 's/^persistence: in-memory/persistence: in-memory\napiStyle: controllers\narchitecture: vertical-slice/' "$WORK/payroll.yaml" > "$WORK/payroll-controllers.yaml"
$LUNA apply "$WORK/payroll-controllers.yaml" --output "$WORK/controllers" --no-format | tail -2
CSLN="$WORK/controllers/Payroll"
grep -q 'ActionAccess(nameof(GetMyPayslips))' "$CSLN/src/Payroll.Api/Features/Payslips/PayslipsController.cs" || fail "no per-action access on the controller"
build_clean "$CSLN/Payroll.slnx"
run_tests "$CSLN/Payroll.slnx"
start_api "$CSLN/src/Payroll.Api"
check "controllers: payslips without a token"             401 GET /api/v1/payslips
expect_json "d['code'] == 'unauthorized'"
check "controllers: an employee can't list payslips"      403 GET /api/v1/payslips "$EMP1"
check "controllers: payroll-admin lists payslips"         200 GET /api/v1/payslips "$ADMIN"
check "controllers: payroll-admin can't add an employee"  403 POST /api/v1/employees "$ADMIN" '{"name":"Ann","userId":"emp-1"}'
check "controllers: hr-manager adds an employee"          201 POST /api/v1/employees "$HR" '{"name":"Ann","userId":"emp-1"}'
check "controllers: payroll-admin reads employees"        200 GET /api/v1/employees "$ADMIN"
check "controllers: my payslips needs only sign-in (stub)" 500 GET /api/v1/payslips/mine "$EMP1"
check "controllers: calendar is anonymous (stub)"         500 GET /api/v1/calendar
check "controllers: swagger document"                     200 GET /swagger/v1/swagger.json
expect_json "'security' in d['paths']['/api/v1/payslips']['get'] and 'security' not in d['paths']['/api/v1/calendar']['get'] and '403' in d['paths']['/api/v1/employees']['post']['responses']"
stop_api

# --------------------------------------------------------------------------------------------------
say "3. wolverine: apply, build, test"
sed -e 's/^persistence: in-memory/persistence: in-memory\nadapter: wolverine/' "$WORK/payroll.yaml" > "$WORK/payroll-wolverine.yaml"
$LUNA apply "$WORK/payroll-wolverine.yaml" --output "$WORK/wolverine" --no-format | tail -2
build_clean "$WORK/wolverine/Payroll/Payroll.slnx"
run_tests "$WORK/wolverine/Payroll/Payroll.slnx"

# --------------------------------------------------------------------------------------------------
say "4. validate refuses bad specs with readable errors"
for bad in bad-key bad-value; do
  if $LUNA validate "$HERE/$bad.yaml" > "$WORK/$bad.txt" 2>&1; then
    fail "validate accepted $bad.yaml"
  fi
  sed 's/^/  /' "$WORK/$bad.txt"
done
grep -q "Did you mean 'luna-auth/default'" "$WORK/bad-key.txt" || fail "no suggestion for the misspelt key"
grep -q "Did you mean 'audience'" "$WORK/bad-key.txt" || fail "no suggestion for the misspelt signin key"
grep -q "should be one role, without commas" "$WORK/bad-value.txt" || fail "no message for the bad role"

say "luna-auth proven"
