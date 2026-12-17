# Implementing endpoints

This is the contract for adding BeyondTrust REST operations to BeyondTrust.Api. The Secure Remote Access Command API's
`api/command/v2/info` and `api/command/v2/health` (`ISraCommand`, `Sra/Models/CommandApiInfo` and `ApplianceHealth`,
`SraClientBase.Command.cs`, `Sra/SraCommandTests`) are the worked example; copy their shape.

## Clients

One library covers several BeyondTrust products. Each product (or host and authentication scheme) has its own client,
and all of them share one core: `BeyondTrustClientBase` (pipeline, Refit settings), `BeyondTrustClientOptions` (base URL,
read-only mode, certificate pinning, timeouts, retries, logging) and the authenticators under `Authentication/`.

| Docs prefix | Client | Folder and namespace | Interface prefix | JSON names | Auth |
|---|---|---|---|---|---|
| `sra-` | `SraClientBase` (both `PraClient` and `RsClient`) | `Sra` | `ISra` | snake_case | OAuth client credentials, Basic |
| `pra-` | `PraClient` | `Pra` | `IPra` | snake_case | as `sra-` |
| `rs-` | `RsClient` (and `RsRealTimeStateClient`, done) | `Rs` | `IRs` | snake_case | as `sra-` |
| `ps-` | `PasswordSafeClient` | `PasswordSafe` | `IPs` | PascalCase | PS-Auth session cookie, or OAuth |
| `epm-` | `EpmClient` | `Epm` | `IEpm` | camelCase | OAuth client credentials, form |
| `epml-` | `EpmLinuxClient` | `EpmLinux` | `IEpmLinux` | camelCase | Pathfinder bearer token |
| `insights-` | `InsightsClient` | `Insights` | `IInsights` | snake_case | Pathfinder bearer token |
| `wlc-` | `WorkloadCredentialsClient` | `WorkloadCredentials` | `IWlc` | camelCase | Pathfinder bearer token |
| `platform-` | `PathfinderClient` | `Pathfinder` | `IPathfinder` | camelCase | Pathfinder bearer token |
| `entitle-` | `EntitleClient` | `Entitle` | `IEntitle` | camelCase | Entitle bearer token |

Do not change the core (anything outside your product's folder and client partial files) without saying so in your
report; every client depends on it.

## Source of truth

- `docs/endpoints/<category>.md` lists every documented operation, one row per path and method: 1,238 rows in 168 files,
  1,223 of them not deprecated. Each file's header names its client and source. Paths in the rows are relative to the
  client's base URL, exactly as they go in the Refit attribute.
- Read the operation's reference page before writing it. docs.beyondtrust.com serves a Cloudflare challenge on HTML pages,
  but the same page with `.md` appended answers plain Markdown. When it exists, the git-ignored `temp/` folder holds the
  downloaded OpenAPI documents (`temp/openapi/*.json`) and reference pages (`temp/docs-md/`): use them first.
- When an operation is implemented, fill its row: `Client method` = `IInterface.Method` (several, comma-separated, when
  more than one method serves the operation), `Test` = `TestClass.TestMethod` of the unit tests that pin it.
  `InventoryTests` checks that each named method exists and that its verb and path match the row (placeholder names are
  ignored; for the XML APIs the literal `action=` or `generate_report=` query value is part of the path), that each test
  exists, and that every Refit method appears in a row.
- Rows marked `(deprecated)` are **not** implemented.
- A few rows are served by the core, not by a Refit method, and are already filled: the real-time state web socket
  (`RsRealTimeStateClient.ConnectAsync`) and Password Safe sign-in and sign-out (`PasswordSafeClient.SignInAsync` and
  `SignOutAsync`). `InventoryTests.NonRefitOperations` lists them. Do not add Refit methods for token or sign-in
  endpoints: the test transport answers those paths itself.
- A category leaves `docs/pending-categories.txt` once every non-deprecated row is filled; from then on `InventoryTests`
  enforces it.
- Where the reference is wrong, follow what the product does, and say so in the method's XML `<remarks>`.

## Layout and naming

- **Interfaces:** one per docs file, `BeyondTrust.Api/<Folder>/Interfaces/I<Prefix><Family>.cs`, namespace
  `BeyondTrust.Api.<Folder>.Interfaces`. `sra-jump-group.md` becomes `ISraJumpGroups`, `ps-managed-accounts.md`
  `IPsManagedAccounts`, `epm-computers.md` `IEpmComputers`. Interface short names must be unique across the library.
- **Client properties:** one partial file per interface, `BeyondTrust.Api/<Client>.<Family>.cs` (the shared PRA and RS
  groups go on `SraClientBase`), with one line: `public ISraJumpGroups JumpGroups => field ??= For<ISraJumpGroups>();`
  plus an XML summary. The property is the family without the prefix. A property must not hide one its base already
  has: a PRA or RS family whose name `SraClientBase` already uses keeps the product (`RsClient.RsCommand`).
- **Models:** `BeyondTrust.Api/<Folder>/Models/`, namespace `BeyondTrust.Api.<Folder>.Models`, one public type per file
  (small enums of one family may share a file). Reuse a model the same product already has; do not duplicate it.
- **Versions:** where a file holds several versions of one operation (EPM's `v1`, `v2` and `v3`), the newest has the plain
  name and older ones carry their version: `GetAsync` (`v3/About`), `GetV2Async` (`v2/About`).

## Interface methods

- Refit attribute paths are relative, with no leading slash: `[Get("api/config/v1/jump-group/{id}")]`. Base URLs carry
  the prefix (`management-api/`, `BeyondTrust/`, `site/{siteId}/epm/linux/`), so never write it in a path.
- Every method returns `Task` or `Task<T>`, takes a **required** `CancellationToken cancellationToken` last, and has **no
  optional parameters** (Sonar S2360). Optional query parameters travel in one nullable options object
  (`[Query] XListOptions? options`; callers pass `null`) whose properties carry `[AliasAs("wire_name")]`, optional body
  fields in the request model. Never return `HttpResponseMessage` or `ApiResponse<T>`.
- Path parameters are escaped as one segment by Refit (`a/b` becomes `a%2Fb`). Name C# parameters in camelCase and use
  the C# name in the attribute's braces.
- The XML Command API and the XML Reporting API select the operation by query: `[Get("api/command?action=get_logged_in_reps")]`,
  `[Get("api/reporting?generate_report=SupportSession")]`. Their other parameters go in a `[Query]` options object.
  Responses are XML: the content serializer reads `text/xml` and `application/xml` with `XmlSerializer` (DTDs refused),
  so their models use `[XmlRoot(..., Namespace = ...)]`, `[XmlElement]` and `[XmlAttribute]` on `{ get; set; }`
  properties, and their tests answer with `TestClient.ReadXmlAsync`. The read-only guard matches paths, not queries:
  every XML action that changes something is documented as a POST, so a read-only client refuses it; keep the
  documented verb.
- Binary downloads (recordings, backups, installers) return `Task<HttpContent>` or `Task<Stream>`, which the caller
  disposes. Uploads derive from `BeyondTrustMultipartRequest` with `BeyondTrustFile` parts.
- XML documentation on every public member: what the operation does, the verb and path in `<c>...</c>`, the permission
  it needs, and anything surprising.

## Read-only mode

- A client with `IsReadOnly` refuses every verb but GET and HEAD before sending anything. A POST that only reads (a search,
  a count, a query with a filter body) goes in the product's `ReadOnlyRouteTable` entry; a GET that acts (starts a
  session, sends a message, rotates or generates a credential) goes in its side-effect list. Add both only with the
  reference's wording as evidence, in your report.
- Test every write with `ShouldBeRefusedWhenReadOnlyAsync` and every allow-listed POST with `ReadWhenReadOnlyAsync`
  (`Support/SideEffectTestKit`).

## Request and response models

- `[JsonPropertyName("wire")]` on **every** property, even when the client's naming style would produce the same name
  (`ApiSurfaceTests` enforces it). Required request fields use the C# `required` modifier; everything else is nullable
  and omitted when `null`.
- Numbers are `int`, `long` or `double` (nullable when the API may omit them); booleans `bool` or `bool?`; timestamps
  `DateTimeOffset?` (ISO 8601 text or epoch seconds are both read); lists `IReadOnlyList<T>` defaulting to `[]`; strings
  `string?`. The `BeyondTrustJson` options already read loose types (`"1"`, `"true"`, quoted numbers, `null` lists), so
  add no converters for those.
- Enums only for small closed sets: first member `Unknown`, and every other member with `[JsonStringEnumMemberName("wire")]`
  (`ApiSurfaceTests` enforces it). The naming style does not apply to enum values: without the attribute a value is
  written, and sent in a query or form, as its C# name. Unrecognised values read as `Unknown`. Prefer `string` where the
  set is open.

## Tests (BeyondTrust.Api.Test, xUnit v3 and AwesomeAssertions)

- One test class per interface in `BeyondTrust.Api.Test/<Folder>/<Interface without I>Tests.cs` (split into partial files
  when it grows; Codacy grades a file down past about 40 total complexity or 300 lines).
- `TestClient` creates any client over a `StubHandler`: `CaptureAsync<TClient>` returns the one API request (and checks
  the client's credential header), `ReadAsync` and `ReadXmlAsync` return what a call read, `ShouldFailAsync` checks an
  error. Token and sign-in requests are answered by the stub's fake authority and kept apart in `AuthorityCalls`, so
  `Calls` holds only API requests. `RecordedCallAssertions.ShouldBe` asserts the method, path (with the base URL's
  prefix), query and body.
- **Every operation** has a test pinning its exact method, path, query and body, and one that maps a realistic response,
  asserting every modelled field. A shared operation (`sra-`) is pinned on both `PraClient` and `RsClient`.
- Each interface has at least one error-path test.
- No skipped tests (`failSkips` is on), no `Thread.Sleep`, no network. Shared JSON goes in constants, repeated assertions
  in a helper, so Codacy finds no duplication.
- Line and branch coverage of what you add is 100%.

## Live verification (BeyondTrust.Api.IntegrationTest)

- Add live tests under `BeyondTrust.Api.IntegrationTest/<Folder>/` with `[Collection(BeyondTrustTestGroup.Name)]` and the
  `BeyondTrustFixture` client for your product. Every fixture client is read-only, so live tests only read.
- Do not run them unless the person you work for says an instance is available; the settings are described in
  `docs/TESTING.md`. **Never** print or commit credentials, and never point a test at an instance in production use.

## Code quality

- Zero warnings (`TreatWarningsAsErrors`), XML docs on all public API, file-scoped namespaces, tabs, CRLF. Files written
  by tools are LF: run `dotnet format whitespace <project>` before building.
- Also build with `-p:CodacyParity=true`, which turns on the Sonar and metrics rules Codacy applies, and fix what it finds.
- Build only the projects you touched: `dotnet build BeyondTrust.Api.Test/BeyondTrust.Api.Test.csproj`, then
  `dotnet test --project BeyondTrust.Api.Test/BeyondTrust.Api.Test.csproj --no-build` (exit code 0 means all passed).
