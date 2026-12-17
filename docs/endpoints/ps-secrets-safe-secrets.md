# Password Safe: Secrets Safe Secrets

Client: `PasswordSafeClient`. Source: BeyondTrust Password Safe API, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| GET | `api/public/v3/secrets-safe/folders/{folderId}/secrets` |  |  |
| POST | `api/public/v3/secrets-safe/folders/{folderId}/secrets` |  |  |
| POST | `api/public/v3/secrets-safe/folders/{folderId}/secrets/file` |  |  |
| POST | `api/public/v3/secrets-safe/folders/{folderId}/secrets/text` |  |  |
| POST | `api/public/v3/secrets-safe/folders/{folderId}/upload` |  |  |
| GET | `api/public/v3/secrets-safe/secrets` |  |  |
| DELETE | `api/public/v3/secrets-safe/secrets/{secretId}` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/{secretId}` |  |  |
| PUT | `api/public/v3/secrets-safe/secrets/{secretId}` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/{secretId}/file` |  |  |
| PUT | `api/public/v3/secrets-safe/secrets/{secretId}/file` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/{secretId}/file/download` |  |  |
| DELETE | `api/public/v3/secrets-safe/secrets/{secretId}/shares` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/{secretId}/shares` |  |  |
| DELETE | `api/public/v3/secrets-safe/secrets/{secretId}/shares/{folderId}` |  |  |
| POST | `api/public/v3/secrets-safe/secrets/{secretId}/shares/{folderId}` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/{secretId}/text` |  |  |
| PUT | `api/public/v3/secrets-safe/secrets/{secretId}/text` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/{secretId}/totp/code` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/{secretId}/versions` |  |  |
| POST | `api/public/v3/secrets-safe/secrets/{secretId}/versions/{versionId}/rollback` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/file/{secretId}/versions/{versionId}` |  |  |
| PUT | `api/public/v3/secrets-safe/secrets/move` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/password/{secretId}/versions/{versionId}` |  |  |
| GET | `api/public/v3/secrets-safe/secrets/text/{secretId}/versions/{versionId}` |  |  |
