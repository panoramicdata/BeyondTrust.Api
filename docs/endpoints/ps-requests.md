# Password Safe: Requests

Client: `PasswordSafeClient`. Source: BeyondTrust Password Safe API, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| POST | `api/public/v3/aliases/{aliasId}/requests` |  |  |
| POST | `api/public/v3/managedaccounts/{managedAccountID}/requests/terminate` |  |  |
| POST | `api/public/v3/managedsystems/{managedSystemID}/requests/terminate` |  |  |
| GET | `api/public/v3/requests` |  |  |
| POST | `api/public/v3/requests` |  |  |
| PUT | `api/public/v3/requests/{id}/approve` |  |  |
| PUT | `api/public/v3/requests/{id}/checkin` |  |  |
| PUT | `api/public/v3/requests/{id}/deny` |  |  |
| PUT | `api/public/v3/requests/{id}/rotateoncheckin` |  |  |
| POST | `api/public/v3/users/{userID}/requests/terminate` |  |  |
