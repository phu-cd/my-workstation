My Workstation Agent (M1, beta) — Windows 10 1809+/11, 64-bit
================================================================

Chạy:  MyWorkstation.Agent.exe   (giao diện)
       mw-agent.exe validate|plan|run <profile.json>   (dòng lệnh, chỉ có trong bản "lite")

1. Mở Profile… → chọn tệp *.mwprofile.json đã xuất từ website.
2. Agent kiểm tra Profile, máy tính và ứng dụng đã cài, rồi hiển thị kế hoạch.
3. Xem danh sách, tích "đồng ý điều khoản của nhà phát hành", bấm Cài đặt.
   Ứng dụng cần quyền quản trị sẽ hiện hộp thoại UAC của Windows.
4. Xem tiến độ và báo cáo. "Thử lại tác vụ lỗi" cho các lỗi có thể thử lại (tối đa 2 lần).

Log/báo cáo: %LOCALAPPDATA%\MyWorkstation\runs\<run>\ (agent.log, report.txt, state.json)

Yêu cầu:
- WinGet (App Installer). Có sẵn trên Windows 11; Windows 10 cài "App Installer" từ Microsoft Store.
- Bản "lite": cần .NET 10 Desktop Runtime (x64). Nếu thiếu, Windows sẽ hiện hộp thoại dẫn tới trang tải
  chính thức của Microsoft: https://dotnet.microsoft.com/download/dotnet/10.0
- Bản "standalone": không cần cài thêm gì.

An toàn: Agent không chạy lệnh/script từ Profile, chỉ cài qua WinGet với ID gói nằm trong catalog
được đóng gói sẵn trong Agent, không tự khởi động lại máy, không gỡ ứng dụng, không lưu mật khẩu.
Bản M1 chưa được ký số (code signing) → SmartScreen có thể cảnh báo "Unknown publisher".
