# Secure Remote Access (PRA and RS): Command

Client: `PraClient` and `RsClient`. Source: BeyondTrust Privileged Remote Access Command APIs, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| GET | `api/command/v2/appliance` |  |  |
| GET | `api/command/v2/appliance/client-count` |  |  |
| GET | `api/command/v2/client` |  |  |
| GET | `api/command/v2/client/{id}` |  |  |
| GET | `api/command/v2/client/{id}/connections` |  |  |
| POST | `api/command/v2/failover-role` |  |  |
| GET | `api/command/v2/health` | `ISraCommand.GetHealthAsync` | `SraCommandTests.GetHealthAsync_OnPra_SendsTheRequest`, `SraCommandTests.GetHealthAsync_OnRs_SendsTheRequest`, `SraCommandTests.GetHealthAsync_ReadsTheFailoverStatus` |
| GET | `api/command/v2/info` | `ISraCommand.GetInfoAsync` | `SraCommandTests.GetInfoAsync_OnPra_SendsTheRequest`, `SraCommandTests.GetInfoAsync_OnRs_SendsTheRequest`, `SraCommandTests.GetInfoAsync_ReadsTheVersionsAndPermissions` |
| GET | `api/command/v2/openapi.yaml` |  |  |
| DELETE | `api/command/v2/session/{lsid}` |  |  |
| GET | `api/command/v2/session/{lsid}` |  |  |
| PATCH | `api/command/v2/session/{lsid}` |  |  |
| GET | `api/command/v2/user` |  |  |
| POST | `api/command/v2/user/{id}/logout` |  |  |
