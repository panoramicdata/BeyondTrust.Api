# EPM for Linux: Authentication

Client: `EpmLinuxClient`. Source: Endpoint Privilege Management Linux API, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| GET | `api/v1/auth/roles` |  |  |
| GET | `api/v1/auth/roles/{rolename}` |  |  |
| PUT | `api/v1/auth/roles/{rolename}/groups` |  |  |
| PUT | `api/v1/auth/roles/{rolename}/users` |  |  |
| GET | `api/v1/users` |  |  |
| GET | `api/v1/users/{id}` |  |  |
| PUT | `api/v1/users/{id}/roles` |  |  |
| DELETE | `api/v1/users/{id}/roles/{role}` |  |  |
| PUT | `api/v1/users/{id}/roles/{role}` |  |  |
| GET | `api/v1/users/generic_users` |  |  |
| GET | `api/v2/users` |  |  |
| POST | `api/v6/auth/logout` |  |  |
| GET | `api/v6/users/me` |  |  |
