# Testing

## Unit tests

`BeyondTrust.Api.Test` needs no network and runs in CI on every push and pull request:

```shell
dotnet test --project BeyondTrust.Api.Test/BeyondTrust.Api.Test.csproj
```

Every operation has a test that pins its exact HTTP method, path, query string and body, and one that maps a realistic
response. Token and sign-in requests are answered by a fake authority in the test transport. Skipped tests fail the run
(`failSkips`). `InventoryTests` keeps `docs/endpoints/*.md` and the Refit interfaces in step.

Coverage, as CI collects it:

```shell
dotnet build BeyondTrust.Api.Test/BeyondTrust.Api.Test.csproj
./BeyondTrust.Api.Test/bin/Debug/net11.0/BeyondTrust.Api.Test --coverage --coverage-settings "$PWD/coverage.config" --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
```

The report is written to `BeyondTrust.Api.Test/bin/Debug/net11.0/TestResults/coverage.cobertura.xml`, the file CI
uploads. (`--coverage-settings` must be an absolute path.)

## Integration tests

`BeyondTrust.Api.IntegrationTest` runs against real BeyondTrust instances, one per product. There is no disposable
BeyondTrust to start locally, so use a test or trial instance, never one in production use. Every client the tests
create is read-only (`IsReadOnly`), so the tests only read; even so, use an API account that can only read.

Give each product's settings with `dotnet user-secrets set <key> <value> --project BeyondTrust.Api.IntegrationTest`, or
as environment variables with `__` in place of `:` (`BeyondTrust__Pra__BaseUrl`). Only the products whose tests you run
need settings: a missing setting fails those tests with a message naming it, and nothing is skipped.

| Product | Keys |
|---|---|
| Privileged Remote Access | `BeyondTrust:Pra:BaseUrl`, `BeyondTrust:Pra:ClientId`, `BeyondTrust:Pra:ClientSecret` |
| Remote Support | `BeyondTrust:Rs:BaseUrl`, `BeyondTrust:Rs:ClientId`, `BeyondTrust:Rs:ClientSecret` |
| Password Safe, API key | `BeyondTrust:PasswordSafe:BaseUrl`, `BeyondTrust:PasswordSafe:ApiKey`, `BeyondTrust:PasswordSafe:RunAsUserName`, and `BeyondTrust:PasswordSafe:RunAsPassword` when the API registration requires it |
| Password Safe, OAuth | `BeyondTrust:PasswordSafe:BaseUrl`, `BeyondTrust:PasswordSafe:ClientId`, `BeyondTrust:PasswordSafe:ClientSecret` (a client id selects OAuth) |
| EPM for Windows and Mac | `BeyondTrust:Epm:BaseUrl` (the `.../management-api/` URL), `BeyondTrust:Epm:ClientId`, `BeyondTrust:Epm:ClientSecret` |
| EPM for Linux, Insights, Workload Credentials | `BeyondTrust:Pathfinder:SiteId`, `BeyondTrust:Pathfinder:AccessToken` |
| Pathfinder platform | `BeyondTrust:Pathfinder:AccessToken` |
| Entitle | `BeyondTrust:Entitle:ApiToken`, and `BeyondTrust:Entitle:BaseUrl` for the US or Canada region |

The base URLs:

- PRA and RS: the appliance or cloud site, such as `https://access.example.com/`. The API account is created under
  /login, Management, API Configuration; give it read permissions only.
- Password Safe: the instance's `BeyondTrust` path, such as `https://pws.example.com/BeyondTrust/`.
- EPM: the tenant's management API, such as `https://example-services.pm.beyondtrustcloud.com/management-api/`.
- The Pathfinder clients default to `https://api.beyondtrust.io/`; set `BeyondTrust:<Section>:BaseUrl` (sections
  `EpmLinux`, `Insights`, `WorkloadCredentials`, `Pathfinder`) only to override it.

### Self-signed certificates

An on-premises appliance or Password Safe server often has a self-signed certificate. Rather than turn validation off,
pin it: set `BeyondTrust:<Section>:TrustedServerCertificateThumbprint` (sections `Pra`, `Rs`, `PasswordSafe`, `Epm`) to
the certificate's SHA-256 thumbprint. Hex case and separators (`:`, spaces) are ignored. Other certificates are still
validated normally. To read the thumbprint:

```powershell
$tcp = [Net.Sockets.TcpClient]::new('access.example.com', 443)
$ssl = [Net.Security.SslStream]::new($tcp.GetStream(), $false, { $true })
$ssl.AuthenticateAsClient('access.example.com')
[Security.Cryptography.X509Certificates.X509Certificate2]::new($ssl.RemoteCertificate).GetCertHashString('SHA256')
$ssl.Dispose(); $tcp.Dispose()
```

Check the value against the appliance's own certificate page before trusting it.

CI does not run the integration tests: there is no BeyondTrust instance inside a build, and live verification of this
release is pending.
