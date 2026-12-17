# Secure Remote Access (PRA and RS): Vault

Client: `PraClient` and `RsClient`. Source: BeyondTrust Privileged Remote Access Configuration APIs, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| GET | `api/config/v1/vault/account` |  |  |
| POST | `api/config/v1/vault/account` |  |  |
| GET | `api/config/v1/vault/account-group` |  |  |
| POST | `api/config/v1/vault/account-group` |  |  |
| DELETE | `api/config/v1/vault/account-group/{id}` |  |  |
| GET | `api/config/v1/vault/account-group/{id}` |  |  |
| PATCH | `api/config/v1/vault/account-group/{id}` |  |  |
| GET | `api/config/v1/vault/account-group/{id}/account` |  |  |
| POST | `api/config/v1/vault/account-group/{id}/account` |  |  |
| DELETE | `api/config/v1/vault/account-group/{id}/account/{account_id}` |  |  |
| GET | `api/config/v1/vault/account-group/{id}/account/{account_id}` |  |  |
| GET | `api/config/v1/vault/account-group/{id}/jump-item-association` |  |  |
| PATCH | `api/config/v1/vault/account-group/{id}/jump-item-association` |  |  |
| DELETE | `api/config/v1/vault/account-group/{id}/jump-item-association/jump-item` |  |  |
| POST | `api/config/v1/vault/account-group/{id}/jump-item-association/jump-item` |  |  |
| DELETE | `api/config/v1/vault/account-group/{id}/jump-item-association/shared-jump-group` |  |  |
| POST | `api/config/v1/vault/account-group/{id}/jump-item-association/shared-jump-group` |  |  |
| GET | `api/config/v1/vault/account-group/{id}/user` |  |  |
| POST | `api/config/v1/vault/account-group/{id}/user` |  |  |
| DELETE | `api/config/v1/vault/account-group/{id}/user/{user_id}` |  |  |
| GET | `api/config/v1/vault/account-group/{id}/user/{user_id}` |  |  |
| PATCH | `api/config/v1/vault/account-group/{id}/user/{user_id}` |  |  |
| GET | `api/config/v1/vault/account-policy` |  |  |
| POST | `api/config/v1/vault/account-policy` |  |  |
| DELETE | `api/config/v1/vault/account-policy/{id}` |  |  |
| GET | `api/config/v1/vault/account-policy/{id}` |  |  |
| PATCH | `api/config/v1/vault/account-policy/{id}` |  |  |
| DELETE | `api/config/v1/vault/account/{id}` |  |  |
| GET | `api/config/v1/vault/account/{id}` |  |  |
| PATCH | `api/config/v1/vault/account/{id}` |  |  |
| POST | `api/config/v1/vault/account/{id}/check-in` |  |  |
| POST | `api/config/v1/vault/account/{id}/check-out` |  |  |
| POST | `api/config/v1/vault/account/{id}/force-check-in` |  |  |
| DELETE | `api/config/v1/vault/account/{id}/jump-item-association` |  |  |
| GET | `api/config/v1/vault/account/{id}/jump-item-association` |  |  |
| PATCH | `api/config/v1/vault/account/{id}/jump-item-association` |  |  |
| POST | `api/config/v1/vault/account/{id}/jump-item-association` |  |  |
| DELETE | `api/config/v1/vault/account/{id}/jump-item-association/jump-item` |  |  |
| POST | `api/config/v1/vault/account/{id}/jump-item-association/jump-item` |  |  |
| DELETE | `api/config/v1/vault/account/{id}/jump-item-association/shared-jump-group` |  |  |
| POST | `api/config/v1/vault/account/{id}/jump-item-association/shared-jump-group` |  |  |
| POST | `api/config/v1/vault/account/{id}/rotate` |  |  |
| GET | `api/config/v1/vault/account/{id}/user` |  |  |
| POST | `api/config/v1/vault/account/{id}/user` |  |  |
| DELETE | `api/config/v1/vault/account/{id}/user/{user_id}` |  |  |
| GET | `api/config/v1/vault/account/{id}/user/{user_id}` |  |  |
| PATCH | `api/config/v1/vault/account/{id}/user/{user_id}` |  |  |
| GET | `api/config/v1/vault/endpoint` |  |  |
| POST | `api/config/v1/vault/endpoint/{id}/remote-rdp-jump-item-association` |  |  |
| GET | `api/config/v1/vault/endpoint/{id}/remote-rdp-jump-item-candidates` |  |  |
| POST | `api/config/v1/vault/endpoint/{id}/shell-jump-item-association` |  |  |
| GET | `api/config/v1/vault/endpoint/{id}/shell-jump-item-candidates` |  |  |
