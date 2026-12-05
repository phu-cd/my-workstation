My Workstation Agent 0.2 (beta) — Windows 10 1809+/11, 64-bit
================================================================

Chạy:  MyWorkstation.Agent.exe   (giao diện — một tệp duy nhất)
       mw-agent.exe validate|plan|run|prereqs <profile.json>   (dòng lệnh, chỉ có trong bản "lite")

BƯỚC 1/2 — CHUẨN BỊ WINGET (tự động khi mở Agent)
  Agent cần WinGet (App Installer) để cài ứng dụng. Khi mở, Agent tự kiểm tra:
  - Đã có WinGet chạy được  → mở khóa ngay, không tải gì.
  - Chưa có                  → hỏi xác nhận, rồi tải App Installer + thư viện đi kèm (~320 MB) từ
                               https://github.com/microsoft/winget-cli (chính thức của Microsoft),
                               kiểm tra mã băm SHA-256 và chữ ký số "Microsoft Corporation", cài cho tài khoản
                               Windows hiện tại (không cần quyền quản trị), rồi kiểm tra "winget --version".
  - Lỗi / không thể          → nêu rõ lý do tiếng Việt + nút "Thử lại" (và "Chạy lại với quyền quản trị" nếu cần).
  Không thể cài trên: Windows cũ hơn 10 1809, máy không có dịch vụ cài gói AppX, mất Internet, ổ tạm < 1 GB.
  Windows LTSC/Server/IoT: Agent vẫn thử nhưng không đảm bảo.
  Nhật ký: %LOCALAPPDATA%\MyWorkstation\setup\prereq-*.log ; kết quả: last-prereq-result.json

BƯỚC 2/2 — CÀI ỨNG DỤNG
1. Mở Profile… → chọn tệp *.mwprofile.json đã xuất từ website.
2. Agent kiểm tra Profile, máy tính và ứng dụng đã cài, rồi hiển thị kế hoạch.
3. Xem danh sách, tích "đồng ý điều khoản của nhà phát hành", bấm Cài đặt.
   Ứng dụng cần quyền quản trị sẽ hiện hộp thoại UAC của Windows.
4. Xem tiến độ và báo cáo. "Thử lại tác vụ lỗi" cho các lỗi có thể thử lại (tối đa 2 lần).

Dòng lệnh / chạy im lặng (cùng một tệp exe):
  MyWorkstation.Agent.exe --check                       chỉ kiểm tra WinGet (không cài)
  MyWorkstation.Agent.exe --install-prereqs --quiet     kiểm tra rồi cài WinGet nếu thiếu
  Tùy chọn: --no-fallback (không dùng module Microsoft.WinGet.Client làm dự phòng)
  Mã thoát: 0 sẵn sàng/đã cài · 10 cần cài (chỉ --check) · 3 không thể cài trên máy này
            4 cần quyền quản trị · 5 đã hủy · 1 lỗi khác · 2 sai tham số

Log/báo cáo cài ứng dụng: %LOCALAPPDATA%\MyWorkstation\runs\<run>\ (agent.log, report.txt, state.json)

Bản tải:
- "standalone" (khuyên dùng): một tệp exe, không cần cài .NET.
- "lite": nhỏ hơn nhiều nhưng cần .NET 10 Desktop Runtime (x64):
  https://dotnet.microsoft.com/download/dotnet/10.0

An toàn: Agent không chạy lệnh/script từ Profile, chỉ cài qua WinGet với ID gói nằm trong catalog
được đóng gói sẵn trong Agent, không tự khởi động lại máy, không gỡ ứng dụng, không lưu mật khẩu.
Bước WinGet chỉ tải từ github.com/microsoft/winget-cli, đối chiếu SHA-256 và từ chối gói không do Microsoft ký.
Bản này chưa được ký số (code signing) → SmartScreen có thể cảnh báo "Unknown publisher".
