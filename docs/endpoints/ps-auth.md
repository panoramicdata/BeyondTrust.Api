# Password Safe: Auth

Client: `PasswordSafeClient`. Source: BeyondTrust Password Safe API, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| POST | `api/public/v3/auth/signappin` | `PasswordSafeClient.SignInAsync` | `AuthenticationTests.PasswordSafe_SignIn_OpensTheSessionOnce`, `AuthenticationTests.PasswordSafe_ApiKey_SignsInWithPsAuth_ThenSendsTheSessionCookie` |
| POST | `api/public/v3/auth/signout` | `PasswordSafeClient.SignOutAsync` | `AuthenticationTests.PasswordSafe_SignOut_EndsTheSession_AndTheNextRequestSignsInAgain` |
