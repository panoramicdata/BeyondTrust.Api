# BeyondTrust.Api

[![NuGet](https://img.shields.io/nuget/v/BeyondTrust.Api.svg)](https://www.nuget.org/packages/BeyondTrust.Api)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 11.0](https://img.shields.io/badge/.NET-11.0-512BD4.svg)](https://dotnet.microsoft.com/)
[![CI](https://github.com/panoramicdata/BeyondTrust.Api/actions/workflows/ci.yml/badge.svg)](https://github.com/panoramicdata/BeyondTrust.Api/actions/workflows/ci.yml)
[![Codacy Badge](https://app.codacy.com/project/badge/Grade/7abe0e60862546dc9a3668ae42223a8c)](https://app.codacy.com/gh/panoramicdata/BeyondTrust.Api/dashboard)
[![Codacy Coverage](https://app.codacy.com/project/badge/Coverage/7abe0e60862546dc9a3668ae42223a8c)](https://app.codacy.com/gh/panoramicdata/BeyondTrust.Api/dashboard)

> **Need help with APIs or .NET?** Panoramic Data are experts in APIs and .NET, and we can help with your development. [Contact us](https://www.panoramicdata.com/contact-us) or see our [software services](https://www.panoramicdata.com/services/software).

A typed, modern .NET client for the [BeyondTrust REST APIs](https://docs.beyondtrust.com/), built on Refit and
System.Text.Json: Privileged Remote Access (PRA), Remote Support (RS), Password Safe, Endpoint Privilege Management for
Windows, Mac and Linux, Identity Security Insights, Entitle, Workload Credentials and the Pathfinder platform.

Supports .NET 11.0.

BeyondTrust.Api is an independent open-source project by Panoramic Data Limited. It is not made, endorsed or supported
by BeyondTrust Corporation. BeyondTrust, Privileged Remote Access, Remote Support, Password Safe, Endpoint Privilege
Management, Identity Security Insights, Entitle and Pathfinder are trademarks of BeyondTrust Corporation.

> **Under construction.** This package is being built; see [docs/endpoints](docs/endpoints) for progress.

## Installation

```shell
dotnet add package BeyondTrust.Api
```

## Clients

| Client | API | Authentication |
|---|---|---|
| `PraClient` | Privileged Remote Access | OAuth client credentials |
| `RsClient`, `RsRealTimeStateClient` | Remote Support | OAuth client credentials |
| `PasswordSafeClient` | BeyondInsight and Password Safe v3 | PS-Auth API key, or OAuth client credentials |
| `EpmClient` | EPM for Windows and Mac (v1, v2, v3) | OAuth client credentials |
| `EpmLinuxClient` | EPM for Linux | Pathfinder access token |
| `InsightsClient` | Identity Security Insights | Pathfinder access token |
| `WorkloadCredentialsClient` | Workload Credentials | Pathfinder access token |
| `PathfinderClient` | Pathfinder platform | Pathfinder access token |
| `EntitleClient` | Entitle | API token |

## Quick start

```csharp
using BeyondTrust.Api;

using var pra = new PraClient(new PraClientOptions
{
	BaseUrl = "https://access.example.com/",
	ClientId = "<client id>",
	ClientSecret = "<client secret>"
});

var health = await pra.Command.GetHealthAsync(cancellationToken);
```

## Licence

MIT. See [LICENSE](LICENSE).
