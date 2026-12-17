# Password Safe: Sessions

Client: `PasswordSafeClient`. Source: BeyondTrust Password Safe API, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| POST | `api/public/v3/managedaccounts/{managedAccountID}/sessions/lock` |  |  |
| POST | `api/public/v3/managedaccounts/{managedAccountID}/sessions/terminate` |  |  |
| POST | `api/public/v3/managedsystems/{managedSystemID}/sessions/lock` |  |  |
| POST | `api/public/v3/managedsystems/{managedSystemID}/sessions/terminate` |  |  |
| POST | `api/public/v3/requests/{requestId}/sessions` |  |  |
| GET | `api/public/v3/sessions` |  |  |
| GET | `api/public/v3/sessions/{id}` |  |  |
| POST | `api/public/v3/sessions/{sessionID}/lock` |  |  |
| POST | `api/public/v3/sessions/{sessionID}/terminate` |  |  |
| POST | `api/public/v3/sessions/admin` |  |  |
