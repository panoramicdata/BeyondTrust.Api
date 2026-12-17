# Remote Support: Real Time State

Client: `RsClient`. Source: Real-time state API, WebSocket, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| GET | `nw` | `RsRealTimeStateClient.ConnectAsync` | `RealTimeStateTests.Connect_AuthenticatesWithAnOAuthToken_AndSubscribesToEveryTable` |
