# WARNINGS — Các điểm còn vướng sau Milestone 1

Cập nhật: 2026-12-03. Các milestone sau phải xử lý hoặc xác nhận lại từng mục dưới đây.

## W-01. Bản Agent standalone (44 MB) chưa phát hành
- Vượt giới hạn 25 MiB/file của Cloudflare static assets nên chưa được deploy.
- **Quyết định (Owner):** phát hành qua **GitHub Releases** (miễn phí, tối đa 2 GB/file). Repo hoặc release phải public để người dùng tải.
- Việc cần làm: tạo GitHub repo, upload zip standalone lên Release, chạy `STANDALONE_URL=<url> bash scripts/publish-agent.sh`, redeploy web.
- Hiện web chỉ phục vụ bản lite (cần .NET 10 Desktop Runtime).

## W-02. Chưa ký số (code signing) — TẠM BỎ QUA
- **Quyết định (Owner):** tạm bỏ qua ở M1.
- Hệ quả: Windows SmartScreen hiện cảnh báo "Unknown publisher"; cần hướng dẫn người dùng bấm "More info → Run anyway".
- Phương án sau: Azure Trusted Signing (~10 USD/tháng) hoặc chứng chỉ OV/EV.

## W-03. Máy không có WinGet — CHẤP NHẬN
- **Quyết định (Owner):** chấp nhận giới hạn, không tự cài WinGet.
- Windows 10 cũ, LTSC, máy công ty bị khoá thường không có WinGet. Agent phát hiện và chặn kèm thông báo.
- Có thể xem lại ở milestone sau (hướng dẫn cài App Installer, hoặc adapter khác).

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

## W-10. Repo chưa có remote
- Code mới commit cục bộ, chưa đẩy lên GitHub; CI (`.github/workflows/ci.yml`) chưa chạy thật.
