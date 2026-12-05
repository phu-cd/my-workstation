# M0 + M1 — Test report (2026-12-03, built and tested on Linux)

## Results
| Suite | Command | Result |
|---|---|---|
| Schema, fixtures, catalog (ajv) | `pnpm test:schema` | 23/23 pass |
| Web unit (vitest) | `pnpm test:web` | 23/23 pass |
| Agent core (xUnit, mocked winget) | `pnpm test:agent` | 82/82 pass |
| Web E2E (Playwright, Chrome headless, against static `out/`) | `pnpm e2e:web` | 6/6 pass |
| Web typecheck + static export | `pnpm build:web` | OK, 94 pages, 4.8 MB |
| WinForms app cross-compile (net10.0-windows) | `dotnet build apps/windows-agent/src/Agent.App` | OK, 0 warnings |
| Cloudflare | `wrangler deploy --dry-run`, `wrangler dev` (workerd) | OK — routes, trailing slash, 404 page, zip download, security headers |

The E2E "full flow" exports a profile from the real browser UI and feeds it to the Agent CLI (same Agent.Core as the GUI) → accepted (M1-I01).

## §19 MVP release checklist
| Criterion | Status |
|---|---|
| Web usable without account | ✅ verified (E2E) |
| Software Library works | ✅ verified |
| License filter Free/Open Source/Freemium/Paid/Trial | ✅ verified |
| User picks apps | ✅ verified |
| Create, save, edit, export Profile | ✅ verified (incl. reload persistence, duplicate, delete w/ confirm) |
| Profile conforms to Schema 1.0 | ✅ verified by ajv **and** the C# validator on the same fixtures + browser export |
| Agent reads and validates Profile | ✅ core/CLI verified on Linux · ⚠ GUI never launched (no Windows here) |
| Agent shows plan before installing | ⚠ implemented + core tested; GUI not run |
| Agent installs the announced app set | ❌ not verifiable on Linux (needs Windows + winget) |
| Agent detects and skips installed apps | ⚠ logic tested with mocked winget; real `winget list` not run |
| Progress + result report | ⚠ implemented + core tested; GUI not run |
| Logs for troubleshooting | ⚠ implemented (`%LOCALAPPDATA%\MyWorkstation\runs\…`); not run on Windows |
| Tested on clean Windows (M1-A15) | ❌ not done |
| No arbitrary command execution from Profile | ✅ verified (schema, validator, adapter, security tests) |
| User guide and support limits | ✅ download page + AGENT_README.txt |

**Verdict: 8/15 verified, 5 implemented but need Windows, 2 open (real installs, clean-Windows test).**
Not release-ready until M1-A15 / I02 / I03 / I04 are run on clean Windows 10 and 11 VMs.
`.github/workflows/ci.yml` has an `agent-windows-smoke` job that runs real installs on a GitHub Windows runner. That is useful, but it does not replace a clean VM.

## Spec issues found
1. **Licence acceptance vs. silent install.** §7.5 forbids accepting publisher terms for the user, but unattended winget needs `--accept-package-agreements`. Resolved with an explicit checkbox on the confirmation screen; the flag is passed only after the user ticks it.
2. **`supportedByAgent` only after a clean-Windows test** (§15). The 8 apps are enabled as **beta** (`testStatus: pending_clean_windows_test`, shown as such in the UI), so the flow can be tested.
3. **Agent size vs. Cloudflare.** Self-contained WinForms is 44 MB zipped, over the 25 MiB per-file limit. WinForms cannot be trimmed. The site serves a 0.3 MB *lite* build, which needs the .NET 10 Desktop Runtime. The standalone build needs GitHub Releases or R2.
4. **No code signing.** SmartScreen will warn "Unknown publisher" (cost: about $10/mo for Azure Trusted Signing, or an OV certificate).
5. **WinGet dependency.** Windows 10 machines without App Installer, LTSC builds, and locked corporate PCs cannot install. The Agent detects this and blocks with a message, but it does not bootstrap WinGet.
6. **Static hosting vs. `/profiles/[id]`.** Profiles live only in the browser, so the route is `/profiles/edit/?id=…`.
7. **Catalog is embedded in the Agent** (trusted, offline). Adding apps needs a new Agent build. Newer profiles list unknown apps as skipped. M3 option: a signed remote catalog.
8. **Timeouts and elevated installers.** A non-elevated Agent cannot kill an elevated installer. On timeout it stops waiting and marks the task failed/retryable.
9. **Catalog metadata.** WinGet IDs were checked against winget-pkgs. Scope and elevation were checked for the 8 supported apps. Licence names and notes were written from general knowledge and must be verified per §15 before release.
10. **Easy Setup** is in the §8.2 pages but belongs to M2. `/setup` shows it as "Milestone 2" (a label, not a fake button).
11. **Duplicate JSON keys.** The Agent rejects them; the browser's `JSON.parse` keeps the last value. The web never produces such files.

## Cập nhật v0.2.0 — bước chuẩn bị WinGet (2026-12-05, Linux)
| Bộ kiểm thử | Lệnh | Kết quả |
|---|---|---|
| Schema | `pnpm test:schema` | 23/23 pass |
| Web unit | `pnpm test:web` | 23/23 pass |
| Agent core | `pnpm test:agent` | **182/182 pass** (82 cũ + 100 mới: planner, release parser, chữ ký Microsoft, zip an toàn, HRESULT, tham số CLI, locator, `PrereqRunner` với môi trường giả, ghi log/JSON) |
| E2E Playwright | `pnpm e2e:web` | 6/6 pass (kiểm tra thêm nút tải standalone trỏ GitHub Release) |

Kiểm chứng thật trên Linux (không cần Windows): đọc API `releases/latest` của microsoft/winget-cli bằng `WinGetRelease.Parse`; tải `Dependencies.zip` bằng `PrereqEnvironment.DownloadAsync`, SHA-256 khớp `digest`; `ZipSafety` giải nén x64/arm64 (VCLibs ×2, WindowsAppRuntime 1.8); `msixbundle` SHA-256 khớp `digest` và chữ ký trong gói là `CN=Microsoft Corporation, O=Microsoft Corporation`.
**Chưa kiểm chứng:** GUI, PowerShell/Appx, `Get-AuthenticodeSignature` trên `.msixbundle`, cài thật trên Windows (xem W-11).
