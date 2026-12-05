# Bước chuẩn bị WinGet (Prerequisite phase)

Từ **v0.2.0**, `MyWorkstation.Agent.exe` tự đảm bảo WinGet dùng được *trước khi* cho chọn Profile / cài ứng dụng. Không có tệp cài đặt riêng:
mọi thứ nằm trong **một exe**.

## Luồng
1. **Thu thập thông tin máy:** Windows build, kiến trúc, quyền admin, EditionID, dịch vụ AppX, kết nối github.com, dung lượng ổ tạm, `winget --version`, gói `Microsoft.DesktopAppInstaller` đã đăng ký chưa.
2. **Quyết định** (`PrereqPlanner`, hàm thuần, có unit test): `Ready` / `NeedsInstall` / `Blocked`.
   - Chặn: không phải Windows; build < 17763 (Win10 1809); không phải x64/arm64; không có dịch vụ AppX; không có mạng tới github.com; ổ tạm < 1 GB.
   - Cảnh báo: LTSC/Server/IoT. Thông tin: đang chạy với quyền admin.
3. **Đã có gói App Installer nhưng winget không chạy** → đăng ký lại (`Add-AppxPackage -Register`), rồi kiểm tra.
4. **Cài từ nguồn chính thức:** `api.github.com/repos/microsoft/winget-cli/releases/latest` (bỏ qua nếu là prerelease); chỉ chấp nhận URL
   `https://github.com/microsoft/winget-cli/releases/...`; tải `Microsoft.DesktopAppInstaller_8wekyb3d8bbwe.msixbundle` và
   `DesktopAppInstaller_Dependencies.zip` (giới hạn kích thước, kiểm tra điểm đến chuyển hướng là GitHub); đối chiếu **SHA-256** với `digest` của GitHub;
   giải nén chỉ thư mục kiến trúc phù hợp (chống zip-slip/zip-bomb); kiểm tra **Authenticode** từng gói
   (`Valid` và `CN`+`O` đều đúng "Microsoft Corporation"); `Add-AppxPackage -Path bundle -DependencyPath deps` cho người dùng hiện tại.
   Nếu API GitHub bị giới hạn: dùng URL `latest/download` cố định (không có digest nhưng chữ ký vẫn bắt buộc).
5. **Kiểm tra:** làm mới PATH của tiến trình, chạy `winget --version` (thử cả `%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe` và thư mục cài), thử lại tối đa 5 lần cách nhau 3 giây.
6. **Dự phòng** (trừ khi `--no-fallback`; không bao giờ dùng khi lỗi băm/chữ ký/nguồn không tin cậy): module `Microsoft.WinGet.Client` → `Repair-WinGetPackageManager`.
7. Ghi nhật ký + kết quả JSON. GUI chỉ mở khóa các nút khi kết quả là `Ready`/`Installed`; Agent dùng đường dẫn `winget.exe` đã kiểm chứng.

Chỉ cài App Installer cho **người dùng hiện tại**; chỉ yêu cầu quyền admin khi Windows từ chối (0x80070005).

## Dòng lệnh (cùng một exe)
| Lệnh | Việc |
|---|---|
| `MyWorkstation.Agent.exe` | Giao diện (tự chạy bước chuẩn bị) |
| `MyWorkstation.Agent.exe --check [--quiet]` | Chỉ kiểm tra, không thay đổi máy |
| `MyWorkstation.Agent.exe --install-prereqs [--quiet] [--no-fallback]` | Kiểm tra rồi cài nếu thiếu |
| `mw-agent.exe prereqs [--check] [--quiet]` | Giống trên, bản console (có trong gói *lite*) |

Exe là chương trình giao diện (WinExe): để lấy mã thoát trong PowerShell dùng `Start-Process -Wait -PassThru` (xem lệnh mẫu trong báo cáo/README).

**Mã thoát:** 0 sẵn sàng/đã cài · 10 cần cài (chỉ `--check`) · 3 bị chặn (không thể trên máy này) · 4 thất bại, cần quyền admin · 5 đã hủy · 1 thất bại khác · 2 sai tham số.

## Tệp ghi ra
- `%LOCALAPPDATA%\MyWorkstation\setup\prereq-YYYYMMDD-HHMMSS.log` (giữ 20 tệp gần nhất; đã che mật khẩu/đường dẫn người dùng)
- `%LOCALAPPDATA%\MyWorkstation\setup\last-prereq-result.json` — `Status`, `ExitCode`, `Message` (tiếng Việt), `WinGetVersion`, `FailureCode`, `NeedsElevation`, `Issues`, `LogPath`.

## Mã lỗi (`FailureCode`)
`os.too_old`, `arch.unsupported`, `appx.missing`, `network.offline`, `disk.low`, `release.*` (JSON/URL/prerelease/quá lớn), `download.*`, `hash.mismatch`,
`zip.*`, `signature.untrusted`, `install.failed`, `verify.failed`, `unexpected`.

## Giới hạn
Xem [WARNINGS.md → W-11](WARNINGS.md).
