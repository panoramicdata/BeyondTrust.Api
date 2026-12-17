# EPM for Linux: Rbp

Client: `EpmLinuxClient`. Source: Endpoint Privilege Management Linux API, docs.beyondtrust.com.

| Method | Path | Client method | Test |
|---|---|---|---|
| GET | `api/pbul/{hostid}/rbp` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/all` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/cmdgrps` |  |  |
| GET | `api/pbul/{hostid}/rbp/cmdgrps (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/cmdgrps` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/cmdgrps/{cmdgrpid}/commands` |  |  |
| GET | `api/pbul/{hostid}/rbp/cmdgrps/{cmdgrpid}/commands (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/cmdgrps/{cmdgrpid}/commands (deprecated)` |  |  |
| GET | `api/pbul/{hostid}/rbp/diff` |  |  |
| GET | `api/pbul/{hostid}/rbp/entitlement` |  |  |
| GET | `api/pbul/{hostid}/rbp/entitlement/raw` |  |  |
| GET | `api/pbul/{hostid}/rbp/export` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/hostgrps` |  |  |
| GET | `api/pbul/{hostid}/rbp/hostgrps (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/hostgrps` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/hostgrps/{hostgrpid}/hosts` |  |  |
| GET | `api/pbul/{hostid}/rbp/hostgrps/{hostgrpid}/hosts (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/hostgrps/{hostgrpid}/hosts (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/import` |  |  |
| POST | `api/pbul/{hostid}/rbp/revert` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/roles` |  |  |
| GET | `api/pbul/{hostid}/rbp/roles (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/roles` |  |  |
| GET | `api/pbul/{hostid}/rbp/roles/{roleid}/cmdgrps` |  |  |
| POST | `api/pbul/{hostid}/rbp/roles/{roleid}/cmdgrps` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/roles/{roleid}/cmdgrps/{cmdgrpid}` |  |  |
| GET | `api/pbul/{hostid}/rbp/roles/{roleid}/hostgrps` |  |  |
| POST | `api/pbul/{hostid}/rbp/roles/{roleid}/hostgrps` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/roles/{roleid}/hostgrps/{hostgrpid}` |  |  |
| GET | `api/pbul/{hostid}/rbp/roles/{roleid}/tmdategrps` |  |  |
| POST | `api/pbul/{hostid}/rbp/roles/{roleid}/tmdategrps` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/roles/{roleid}/tmdategrps/{tmdategrpid}` |  |  |
| GET | `api/pbul/{hostid}/rbp/roles/{roleid}/usergrps` |  |  |
| POST | `api/pbul/{hostid}/rbp/roles/{roleid}/usergrps` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/roles/{roleid}/usergrps/{usergrpid}` |  |  |
| POST | `api/pbul/{hostid}/rbp/roles/duplicate/{roleid}` |  |  |
| GET | `api/pbul/{hostid}/rbp/testsuite/{id}/run` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/tmdategrps` |  |  |
| GET | `api/pbul/{hostid}/rbp/tmdategrps (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/tmdategrps` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/tmdategrps/{tmdategrpid}/tmdates` |  |  |
| GET | `api/pbul/{hostid}/rbp/tmdategrps/{tmdategrpid}/tmdates` |  |  |
| POST | `api/pbul/{hostid}/rbp/tmdategrps/{tmdategrpid}/tmdates (deprecated)` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/transaction` |  |  |
| GET | `api/pbul/{hostid}/rbp/transaction` |  |  |
| POST | `api/pbul/{hostid}/rbp/transaction/begin` |  |  |
| POST | `api/pbul/{hostid}/rbp/transaction/commit` |  |  |
| POST | `api/pbul/{hostid}/rbp/transaction/rollback` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/usergrps` |  |  |
| GET | `api/pbul/{hostid}/rbp/usergrps (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/usergrps` |  |  |
| DELETE | `api/pbul/{hostid}/rbp/usergrps/{usergrpid}/users` |  |  |
| GET | `api/pbul/{hostid}/rbp/usergrps/{usergrpid}/users (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/usergrps/{usergrpid}/users (deprecated)` |  |  |
| POST | `api/pbul/{hostid}/rbp/usergrps/multiple` |  |  |
| GET | `api/pbul/{hostid}/rbp/versions` |  |  |
| GET | `api/pbul/rbp/testsuite` |  |  |
| POST | `api/pbul/rbp/testsuite` |  |  |
| DELETE | `api/pbul/rbp/testsuite/{id}` |  |  |
| GET | `api/pbul/rbp/testsuite/{id}` |  |  |
| PUT | `api/pbul/rbp/testsuite/{id}` |  |  |
| POST | `api/pbul/rbp/testsuite/test` |  |  |
| DELETE | `api/pbul/rbp/testsuite/test/{id}` |  |  |
| PUT | `api/pbul/rbp/testsuite/test/{id}` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/cmdgrps` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/cmdgrps/{cmdgrpid}/commands` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/cmdgrps/{cmdgrpid}/commands` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/cmdgrps/{cmdgrpid}/commands/import` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/cmdgrps/commands/delete` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/cmdgrps/import` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/delete` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/hostgrps` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/hostgrps/{hostgrpid}/hosts` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/hostgrps/{hostgrpid}/hosts` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/hostgrps/{hostgrpid}/hosts/import` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/hostgrps/hosts/delete` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/hostgrps/import` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/roledetail/{id}` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/roles` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/tmdategrps` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/tmdategrps/{tmdategrpid}/tmdates` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/tmdategrps/{tmdategrpid}/tmdates` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/tmdategrps/tmdates/delete` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/usergrps` |  |  |
| GET | `api/v6/pbul/{hostid}/rbp/usergrps/{usergrpid}/users` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/usergrps/{usergrpid}/users` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/usergrps/{usergrpid}/users/import` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/usergrps/import` |  |  |
| POST | `api/v6/pbul/{hostid}/rbp/usergrps/users/delete` |  |  |
| POST | `api/v7/pbul/{hostid}/rbp/delete` |  |  |
| POST | `api/v7/pbul/{hostid}/rbp/import` |  |  |
| POST | `api/v7/pbul/{hostid}/rbp/import/begin` |  |  |
