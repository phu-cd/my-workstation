# Agent security model (M1)

| Spec rule | Implementation | Test |
|---|---|---|
| No arbitrary commands from Profile | Profile has no command fields (closed schema); forbidden names flagged | `invalid/item-installer-command.json`, `top-level-powershell-script.json`, `options-download-url.json` |
| Only trusted sources | Only `winget install --id <pkg> --exact --source winget`; `pkg` comes from the embedded catalog and must match `^[A-Za-z0-9][A-Za-z0-9.+_-]{0,127}$` | `WinGetAdapterTests.Unsafe_package_ids_are_refused`, `CatalogTests` |
| No shell | `ProcessStartInfo.UseShellExecute=false` + `ArgumentList` (no string concatenation, no cmd/powershell) | `Only_winget_is_ever_executed` |
| No silent licence acceptance | `--accept-package-agreements` only after the user ticks the agreement checkbox | `Package_agreements_are_not_accepted_on_the_users_behalf` |
| No self-elevation | `app.manifest` `asInvoker`; installers that need admin trigger the normal UAC prompt; admin apps listed before start | `Admin_requirement_is_shown_before_start` |
| No reboot / uninstall / AV changes | No such code paths; reboot-required is reported only | `Reboot_required_is_success_with_note_and_never_reboots` |
| Timeouts | 30 min per install (kills process tree), 2 min per detection | `Timeout_fails_the_task_as_retryable` |
| Bounded retry | 1 automatic retry for transient errors (network, other installer running); user retries up to 2 total | `Offline_failure_stays_failed_but_user_can_retry_with_a_limit` |
| No secrets in logs | `Redactor` removes passwords/tokens/cookies/Bearer and user names in paths | `RedactionTests` |
| Signature verification | Delegated to WinGet (manifest SHA-256; hash mismatch → hard failure, never retried). Authenticode check of the installer is **not** done by the Agent itself in M1 | `Failure_classification(hash_mismatch)` |

Known gaps: the Agent binary is not code-signed; Authenticode verification of downloaded installers relies on WinGet/SmartScreen.
