# WARNINGS — Các điểm còn vướng sau Milestone 1

Cập nhật: 2026-12-05 (v0.2.0). Các milestone sau phải xử lý hoặc xác nhận lại từng mục dưới đây.

## W-01. Bản Agent standalone (44 MB) — ĐÃ XỬ LÝ (2026-12-05)
- Vượt giới hạn 25 MiB/file của Cloudflare nên không host trên Worker.
- **Quyết định (Owner):** phát hành qua **GitHub Releases**.
- Đã xong: repo public https://github.com/phu-cd/my-workstation, Release [v0.1.0](https://github.com/phu-cd/my-workstation/releases/tag/v0.1.0), trang `/download/` trỏ tới asset standalone.
- Web vẫn phục vụ bản lite (cần .NET 10 Desktop Runtime) trên Cloudflare.

## W-02. Chưa ký số (code signing) — TẠM BỎ QUA
- **Quyết định (Owner):** tạm bỏ qua ở M1.
- Hệ quả: Windows SmartScreen hiện cảnh báo "Unknown publisher"; cần hướng dẫn người dùng bấm "More info → Run anyway".
- Phương án sau: Azure Trusted Signing (~10 USD/tháng) hoặc chứng chỉ OV/EV.

## W-03. Máy không có WinGet — ĐÃ XỬ LÝ trong v0.2.0 (chưa kiểm thử trên Windows thật)
- Báo cáo thực tế (Windows 10 19045, không WinGet): Agent v0.1.0 chỉ báo "Không tìm thấy WinGet", không cài được gì.
- **Quyết định (Owner):** lồng bộ cài hỗ trợ vào bộ cài chuẩn. Agent giờ có **bước 1/2 "Chuẩn bị WinGet"** ngay trong `MyWorkstation.Agent.exe`
  (một tệp duy nhất), chạy khi mở; xong mới mở khóa bước chọn Profile/cài ứng dụng. Chi tiết: [PREREQUISITES.md](PREREQUISITES.md).
- Còn lại / giới hạn: xem W-11.

## W-04. Thông tin giấy phép trong Catalog cần kiểm lại
- **Quyết định (Owner):** OK, kiểm lại trước khi phát hành.
- Tên giấy phép và ghi chú của 85 app được viết từ hiểu biết chung, chưa đối chiếu nguồn chính thức theo §15.
- Việc cần làm: đối chiếu từng app với trang nhà phát hành, ghi nguồn và ngày kiểm.

## W-05. Đồng ý điều khoản nhà phát hành
- Đặc tả cấm Agent tự đồng ý thay người dùng, nhưng WinGet cài im lặng cần `--accept-package-agreements`.
- Giải pháp tạm ở M1: ô xác nhận bắt buộc người dùng tự tick trước khi truyền cờ. Cần xác nhận lại về mặt pháp lý/UX.

## W-06. Chưa kiểm thử trên Windows thật
- M1-A15 (Windows sạch), M1-I02 (3 app), M1-I03 (app đã cài sẵn), M1-I04 (mất mạng/installer lỗi) chưa chạy.
- Giao diện Agent (WinForms) mới được build trên Linux, chưa ai mở thử.
- Việc cần làm: test trên VM Windows 10 và 11 sạch với `packages/profile-schema/examples/valid/m1-three-apps.json`, hoặc chạy CI job Windows.

## W-07. Catalog đóng gói cứng trong Agent
- Thêm/sửa app cần build Agent mới. Milestone sau nên cho Agent tải catalog có ký/checksum từ web.

## W-08. Chỉ 8 app được hỗ trợ cài tự động (beta)
- 7-Zip, VLC, Notepad++, VS Code, Git, ShareX, Everything, PowerToys. Gắn nhãn beta đến khi qua W-06.

## W-09. Lệch so với đặc tả
- Trang sửa Profile là `/profiles/edit/?id=…` thay vì `/profiles/[id]` (static export không tạo trước được trang cho profile chỉ có trong trình duyệt).
- Easy Setup chỉ hiển thị nhãn "Milestone 2".

## W-10. Repo chưa có remote — ĐÃ XỬ LÝ (2026-12-05)
- Remote: https://github.com/phu-cd/my-workstation (public, nhánh `master`).
- CI (`.github/workflows/ci.yml`) chạy trên push/PR; kiểm tra tab Actions sau khi đẩy code.

## W-11. Bước chuẩn bị WinGet — những gì CHƯA được kiểm chứng
- **Chưa chạy trên Windows thật** (hộp phát triển là Linux): phần GUI, `Add-AppxPackage`, `Get-AuthenticodeSignature`, đăng ký alias `winget` và làm mới PATH chỉ được viết theo tài liệu. Logic quyết định/tải/băm/giải nén/xác thực chữ ký giả lập đã có unit test (xem M1_TEST_REPORT).
- Đã kiểm chứng trên Linux: API GitHub trả đúng tài nguyên, digest SHA-256 của `msixbundle` và `Dependencies.zip` khớp, chữ ký trong gói là `CN=Microsoft Corporation, O=Microsoft Corporation`.
- **Giả định cần xác nhận trên Windows:** `Get-AuthenticodeSignature` đọc được chữ ký của `.msixbundle` (Windows 10 1809+ có SIP cho gói AppX). Nếu không đọc được, Agent **dừng** (không bỏ qua kiểm tra) và báo lỗi chữ ký.
- Phải tải ~320 MB (bundle ~207 MB + thư viện ~93 MB); cần Internet tới github.com và ~1 GB trống ở ổ tạm.
- Windows LTSC/Server/IoT: chỉ thử, không đảm bảo. Windows < 10 1809, thiếu dịch vụ AppX, chính sách chặn sideload: bị chặn với thông báo rõ lý do.
- Cài WinGet cho **tài khoản hiện tại** (per-user); không cần quyền quản trị, trừ khi Windows từ chối (0x80070005) → nút "Chạy lại với quyền quản trị".
- Phương án dự phòng dùng module PowerShell `Microsoft.WinGet.Client` từ PowerShell Gallery (cần NuGet provider); tắt bằng `--no-fallback`.
- Mã HRESULT của `Add-AppxPackage` mới phân loại 10 mã phổ biến; mã khác hiện nguyên văn thông báo của Windows.
- Agent vẫn **chưa ký số** (W-02): SmartScreen có thể cảnh báo khi mở.
- GitHub Actions (`ci.yml`) chưa chạy được vì lỗi phía tài khoản/runner của GitHub (job thất bại ngay lập tức, không có runner). Cần kiểm tra Billing/Actions trong cài đặt tài khoản; kiểm thử hiện chạy cục bộ.
