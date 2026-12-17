# Password Safe: Password Safe Oauth Proxy

Client: `PasswordSafeClient`. Source: BeyondTrust Password Safe API, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| POST | `api/public/v3/auth/connect/token` | `PasswordSafeClient.SignInAsync` | `AuthenticationTests.PasswordSafe_OAuth_SignIn_ObtainsAToken` |
