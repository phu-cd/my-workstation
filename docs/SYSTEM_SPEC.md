# My Workstation
## Đặc tả hệ thống, mục tiêu và kế hoạch triển khai theo Milestone

**Phiên bản:** 1.0  
**Trạng thái:** Tài liệu nền để giao cho AI Coding Agent triển khai  
**Định hướng:** MVP không yêu cầu tài khoản, tập trung tạo Profile và triển khai cài đặt bằng Windows Agent.

---

# 1. Tổng quan dự án

## 1.1. Tên và định vị

**My Workstation — Set up once. Work anywhere.**

My Workstation giúp người dùng chuẩn bị môi trường làm việc trên máy tính Windows mới hoặc máy tính đang sử dụng. Người dùng chọn các ứng dụng và tiện ích cần thiết, lưu thành một Profile, sau đó dùng Windows Agent để cài đặt theo danh sách đó.

## 1.2. Phạm vi phiên bản đầu tiên

Milestone 1 phải chứng minh được luồng cốt lõi:

1. Người dùng mở Web Dashboard.
2. Không cần đăng ký hoặc đăng nhập.
3. Người dùng duyệt, tìm kiếm và lọc Software Library.
4. Người dùng chọn ứng dụng muốn cài.
5. Người dùng tạo và lưu Profile trên trình duyệt.
6. Người dùng tải Windows Agent.
7. Agent đọc Profile được xuất từ Web.
8. Agent kiểm tra môi trường máy tính, lập kế hoạch cài đặt và thực hiện cài đặt.
9. Agent hiển thị tiến độ, kết quả thành công/thất bại và cho phép thử lại tác vụ phù hợp.

**Không triển khai trong Milestone 1:** tài khoản người dùng, Google OAuth, đồng bộ đám mây, khôi phục cấu hình chuyên sâu, quản lý phiên đăng nhập, USB Portable, đồng bộ Chrome, cài đặt tự động mọi loại phần mềm, thanh toán hoặc hệ thống quản trị phức tạp.

## 1.3. Nguyên tắc sản phẩm

- **Không cần tài khoản ở MVP:** người dùng có thể sử dụng ngay.
- **Profile-first:** Profile là đơn vị mô tả môi trường làm việc cần cài đặt.
- **Một định dạng Profile dùng chung:** Web, Windows Agent và các phương thức triển khai về sau cùng sử dụng một Profile Schema.
- **Free-first, User-choice, Transparent licensing:** ưu tiên phần mềm miễn phí nhưng vẫn liệt kê ứng dụng trả phí; người dùng tự quyết định.
- **Không tự ý thay thế:** nếu ứng dụng trả phí có lựa chọn miễn phí tương đương, chỉ hiển thị gợi ý thay thế, không tự đổi lựa chọn.
- **Nguồn chính thức:** ưu tiên cài đặt từ nhà phát hành, kho ứng dụng hoặc trình quản lý gói đáng tin cậy.
- **An toàn:** không tải/chạy tệp thực thi từ nguồn không xác minh; không lưu mật khẩu, cookie hoặc phiên đăng nhập.
- **Triển khai theo khả năng:** mỗi ứng dụng phải khai báo rõ cách cài đặt, nền tảng hỗ trợ và giới hạn.
- **Có thể tiếp tục:** tác vụ cài đặt cần có trạng thái và khả năng tiếp tục sau lỗi hoặc khi Agent được mở lại.

---

# 2. Mục tiêu sản phẩm và tiêu chí thành công

## 2.1. Product Goal

Giúp người dùng tạo được một danh sách ứng dụng phù hợp với công việc và cài đặt danh sách đó trên máy Windows thông qua một Agent đơn giản, dễ hiểu và đáng tin cậy.

## 2.2. MVP Goal

Khi hoàn thành Milestone 1, một người dùng mới có thể:

- Truy cập Website mà không cần tài khoản.
- Tìm thấy ứng dụng trong danh mục.
- Lọc theo loại ứng dụng, giấy phép, nền tảng và nhóm công việc.
- Tạo Profile mới, đặt tên và thêm/bớt ứng dụng.
- Xuất Profile thành tệp JSON có phiên bản.
- Tải và mở Windows Agent.
- Nạp Profile vào Agent.
- Xem danh sách ứng dụng, xác nhận trước khi cài.
- Cài đặt các ứng dụng được Agent hỗ trợ.
- Theo dõi tiến độ và xem báo cáo kết quả.

## 2.3. Chỉ số nghiệm thu MVP

Các tiêu chí tối thiểu:

| Nhóm | Tiêu chí |
|---|---|
| Truy cập | Website dùng được mà không cần đăng nhập |
| Software Library | Có tìm kiếm, danh mục và bộ lọc giấy phép |
| Profile | Tạo, sửa, xóa, lưu cục bộ và xuất JSON |
| Trao đổi dữ liệu | Agent đọc được Profile đã xuất từ Web |
| Agent | Chạy trên Windows 10/11 64-bit theo phiên bản được công bố |
| Lập kế hoạch | Kiểm tra ứng dụng đã cài, tránh cài trùng khi có thể |
| Cài đặt | Cài được nhóm ứng dụng MVP đã kiểm thử |
| Tiến độ | Hiển thị trạng thái từng tác vụ |
| Báo cáo | Hiển thị thành công, thất bại, bỏ qua và lý do |
| An toàn | Không thực thi lệnh tùy ý lấy trực tiếp từ Profile |

Không đặt mục tiêu “cài được mọi phần mềm” trong MVP. Chỉ công bố hỗ trợ đối với ứng dụng đã có installer adapter và đã kiểm thử.

---

# 3. Phạm vi hệ thống

## 3.1. Các thành phần

### A. Web Dashboard

Chức năng:

- Trang giới thiệu ngắn và nút bắt đầu.
- Software Library.
- Tìm kiếm, lọc và xem chi tiết ứng dụng.
- Easy Setup theo nhóm nghề.
- Custom Setup để tự chọn ứng dụng.
- Profile Builder.
- Lưu Profile trong trình duyệt.
- Xuất Profile JSON.
- Tải Windows Agent và hướng dẫn sử dụng.

### B. Windows Agent

Chức năng:

- Mở và chạy trên Windows.
- Nhập Profile JSON.
- Kiểm tra tính hợp lệ của Profile.
- Kiểm tra môi trường hệ thống.
- Phát hiện ứng dụng đã cài khi có thể.
- Tạo kế hoạch cài đặt.
- Yêu cầu người dùng xác nhận.
- Thực thi cài đặt bằng adapter đã định nghĩa.
- Hiển thị tiến độ.
- Ghi log và báo cáo kết quả.
- Cho phép thử lại tác vụ thất bại.

### C. Software Catalog

Là nguồn dữ liệu mô tả ứng dụng. Ở MVP có thể lưu dưới dạng JSON tĩnh trong dự án Web hoặc cơ sở dữ liệu nhẹ; cần thiết kế để chuyển sang API/Database sau này mà không phải thay đổi Profile Schema.

### D. Profile Schema

Là hợp đồng dữ liệu chung giữa Web và Agent. Không để Web và Agent tự định nghĩa hai cấu trúc Profile khác nhau.

## 3.2. Sơ đồ kiến trúc logic

```mermaid
flowchart TD
    U[Người dùng] --> WEB[Web Dashboard]
    WEB --> LIB[Software Library]
    WEB --> PB[Profile Builder]
    LIB --> PB
    PB --> PS[Profile JSON]
    PS -->|Tải xuống / Chuyển tệp| AG[Windows Agent]
    AG --> VAL[Profile Validator]
    VAL --> INS[System Inspector]
    INS --> PLAN[Installation Planner]
    PLAN --> CONF[User Confirmation]
    CONF --> ENG[Installation Engine]
    ENG --> ADP[Application Adapters]
    ADP --> PKG[WinGet / Official Installer / Portable Package]
    ENG --> LOG[Task Log & Report]
```

## 3.3. Ranh giới trách nhiệm

- Web chịu trách nhiệm giúp người dùng lựa chọn và mô tả mong muốn.
- Profile JSON là dữ liệu trung gian độc lập với giao diện.
- Agent chịu trách nhiệm kiểm tra máy, quyết định cách triển khai dựa trên adapter tin cậy và thực hiện tác vụ.
- Software Catalog không được chứa chuỗi lệnh PowerShell tùy ý để Agent thực thi.
- Agent không được tin tưởng mù quáng vào Profile JSON. Mọi dữ liệu đầu vào phải được kiểm tra.

---

# 4. Trải nghiệm người dùng

## 4.1. Luồng chính

```mermaid
flowchart TD
    A[Mở My Workstation] --> B[Chọn cách thiết lập]
    B --> C{Chọn phương thức}
    C -->|Easy Setup| D[Chọn nhóm nghề và cấp độ]
    C -->|Custom Setup| E[Tự tìm và chọn ứng dụng]
    D --> F[Xem danh sách đề xuất]
    F --> G[Điều chỉnh ứng dụng]
    E --> G
    G --> H[Tạo Profile]
    H --> I[Đặt tên và lưu]
    I --> J[Xuất Profile JSON]
    J --> K[Tải / Mở Windows Agent]
    K --> L[Nạp Profile]
    L --> M[Kiểm tra và lập kế hoạch]
    M --> N[Xác nhận cài đặt]
    N --> O[Theo dõi tiến độ]
    O --> P[Báo cáo kết quả]
```

## 4.2. Easy Setup

Easy Setup là phương thức gợi ý nhanh. Hỗ trợ chọn một hoặc nhiều nhóm nghề:

1. Office — Dân văn phòng.
2. Design — Thiết kế/UI-UX.
3. Graphics — Đồ họa/sáng tạo.
4. IT — Developer/System Admin.

Người dùng chọn cấp độ:

- **Essential:** các công cụ cơ bản, thiết yếu.
- **Professional:** bộ công cụ làm việc đầy đủ hơn.
- **Advanced:** thêm công cụ chuyên sâu và tiện ích nâng cao.

Quy tắc:

- Cho phép chọn nhiều nhóm nghề.
- Khi kết hợp nhiều nhóm, tự loại bỏ ứng dụng trùng theo `app_id`.
- Mỗi mục có nhãn Core, Recommended hoặc Optional.
- Người dùng được thêm/bớt ứng dụng trước khi tạo Profile.
- Không tự động cài toàn bộ chỉ vì ứng dụng xuất hiện trong preset.
- Các preset chỉ là dữ liệu cấu hình, không viết cứng trong giao diện.

## 4.3. Custom Setup

Người dùng tự chọn ứng dụng từ Software Library.

Các nhóm tài nguyên:

- Desktop App.
- Website / Web Service.
- Chrome Extension.
- System Utility.

Lưu ý cho MVP:

- Agent chỉ cài Desktop App và một số System Utility có adapter hỗ trợ.
- Website/Web Service chỉ được lưu vào Profile như bookmark hoặc danh sách tham khảo; Agent chưa tự đăng nhập.
- Chrome Extension được lưu trong Profile nhưng ở MVP chỉ hiển thị hướng dẫn mở Chrome Web Store hoặc trang chính thức. Không tuyên bố Agent có thể âm thầm cài extension.
- Không cho Website điều khiển trực tiếp máy tính hoặc chạy lệnh cài đặt.

## 4.4. Profile Builder

Thông tin Profile:

- Tên Profile.
- Mô tả tùy chọn.
- Nhóm nghề.
- Cấp độ.
- Danh sách ứng dụng.
- Ngày tạo và ngày cập nhật.
- Phiên bản Schema.

Thao tác:

- Tạo Profile.
- Đổi tên.
- Thêm/bớt ứng dụng.
- Xem chi tiết ứng dụng.
- Nhân bản Profile.
- Xóa Profile.
- Xuất Profile JSON.

Trong MVP, lưu Profile bằng cơ chế lưu trữ cục bộ của trình duyệt. Cần cảnh báo người dùng rằng xóa dữ liệu trình duyệt có thể làm mất Profile nếu chưa xuất tệp sao lưu.

---

# 5. Software Library — đặc tả dữ liệu và hành vi

## 5.1. Nguyên tắc giấy phép

Sử dụng các loại giấy phép:

| Mã | Nhãn hiển thị | Ý nghĩa |
|---|---|---|
| `free` | Miễn phí | Có thể sử dụng miễn phí theo điều kiện nhà phát hành |
| `open_source` | Mã nguồn mở | Có giấy phép mã nguồn mở; cần ghi rõ giấy phép cụ thể |
| `freemium` | Miễn phí có giới hạn | Có gói miễn phí và tính năng/gói trả phí |
| `paid` | Trả phí | Cần mua bản quyền hoặc thuê bao |
| `trial` | Dùng thử | Chỉ miễn phí trong thời gian hoặc điều kiện dùng thử |

Một ứng dụng có thể có nhiều thuộc tính bổ sung. Ví dụ: mã nguồn mở nhưng có bản thương mại. Không suy luận rằng Open Source luôn đồng nghĩa với mọi tính năng đều miễn phí.

## 5.2. Bộ lọc

Tối thiểu:

- Loại tài nguyên.
- Nhóm danh mục.
- Nhóm nghề.
- Giấy phép.
- Nền tảng.
- Phương thức cài đặt.
- Có hỗ trợ cài tự động hay không.
- Có hỗ trợ portable hay không.
- Có yêu cầu quyền quản trị hay không.

Bổ sung khi dữ liệu có sẵn:

- Nhà phát hành.
- Dung lượng tải xuống.
- Yêu cầu RAM/CPU.
- Trạng thái tương thích Windows.
- Có yêu cầu tài khoản hay không.
- Ngày xác minh thông tin.
- Mức độ phổ biến.

## 5.3. Thẻ ứng dụng

Mỗi thẻ nên hiển thị:

- Tên và biểu tượng.
- Mô tả ngắn.
- Danh mục.
- Nhãn giấy phép.
- Nền tảng hỗ trợ.
- Trạng thái tương thích/cài đặt.
- Nút thêm vào Profile.
- Nhãn đã chọn nếu ứng dụng đã có trong Profile.

Chi tiết ứng dụng:

- Nhà phát hành.
- Trang chủ chính thức.
- Trang tải chính thức.
- Loại giấy phép và ghi chú chi phí.
- Phương thức cài đặt.
- Yêu cầu hệ thống.
- Có cần quyền quản trị hay không.
- Khả năng hỗ trợ bởi Agent.
- Ngày xác minh metadata.

## 5.4. Ưu tiên miễn phí nhưng không loại bỏ phần mềm trả phí

- Mặc định có thể sắp xếp ứng dụng miễn phí lên trước.
- Paid và Trial vẫn xuất hiện nếu phù hợp với nhóm nghề.
- Người dùng có thể lọc chỉ miễn phí hoặc chỉ trả phí.
- Không tự động chọn ứng dụng trả phí trong preset nếu chưa có lựa chọn rõ ràng của người dùng.
- Không tự thay Microsoft 365 bằng LibreOffice hoặc WPS Office.
- Có thể gợi ý lựa chọn thay thế, nhưng người dùng quyết định.

## 5.5. Chi phí

Thiết kế dữ liệu để hỗ trợ:

- Miễn phí.
- Thanh toán một lần.
- Thuê bao tháng.
- Thuê bao năm.
- Có gói miễn phí và gói trả phí.
- Dùng thử.

Giá thay đổi theo khu vực và thời điểm. Không hardcode giá nếu chưa có nguồn xác minh. Nếu chưa có dữ liệu giá, hiển thị “Kiểm tra tại nhà phát hành”.

## 5.6. Danh mục khởi đầu

Danh sách sau là dữ liệu khởi tạo, không mặc định tất cả ứng dụng đều được Agent hỗ trợ cài tự động. Trước khi phát hành cần xác minh trang chủ, nguồn tải, giấy phép và phương thức cài đặt.

### Office

- LibreOffice.
- Microsoft 365.
- WPS Office.
- Adobe Acrobat Reader.
- Foxit PDF Reader.
- Notepad++.
- Obsidian.
- Notion.
- Microsoft To Do.
- UniKey hoặc EVKey.
- 7-Zip.
- ShareX.
- PowerToys.
- Everything.
- Ditto.
- Google Drive for desktop.
- OneDrive.
- Zalo.
- Telegram.
- Zoom.
- Microsoft Teams.

### Design

- Figma.
- Canva.
- GIMP.
- Krita.
- Inkscape.
- Blender.
- Paint.NET.
- Photopea (Website).
- Behance (Website).
- Dribbble (Website).
- Pinterest (Website).
- Unsplash (Website).
- Pexels (Website).
- Google Fonts (Website).
- Coolors (Website).

### Graphics

- Adobe Photoshop.
- Adobe Illustrator.
- Adobe Lightroom.
- Adobe Premiere Pro.
- Adobe After Effects.
- DaVinci Resolve.
- Blender.
- Audacity.
- OBS Studio.
- HandBrake.
- FFmpeg.
- VLC.

### IT

- Visual Studio Code.
- Visual Studio.
- Git.
- GitHub Desktop.
- Node.js.
- Python.
- Docker Desktop.
- Postman.
- DBeaver.
- Windows Terminal.
- PowerShell 7.
- PuTTY.
- WinSCP.
- FileZilla.
- Unity Hub.
- Godot.
- HWiNFO.
- CPU-Z.
- GPU-Z.
- CrystalDiskInfo.
- Rufus.
- Ventoy.
- Tailscale.
- WireGuard.

### Chrome Extensions

- Bitwarden.
- Google Translate.
- DeepL.
- Dark Reader.
- LanguageTool.
- GoFullPage.
- OneTab.
- JSON Viewer.
- React Developer Tools.
- Vue DevTools.
- Wappalyzer.
- WhatFont.
- ColorZilla.

### Dịch vụ và công cụ Việt Nam

Có thể bổ sung ở các phiên bản sau: Sapo, MISA AMIS, MISA meInvoice, VNPT Invoice, FPT.eInvoice, KiotViet, Haravan, Nhanh.vn, Viettel SInvoice và các phần mềm chữ ký số. Các mục này thường cần tài khoản, trình duyệt, driver hoặc USB Token nên không đưa vào nhóm cài đặt tự động mặc định.

---

# 6. Profile Schema — hợp đồng dữ liệu Web/Agent

## 6.1. Yêu cầu

- Có trường `schemaVersion`.
- Có `profileId` duy nhất.
- Dùng `app_id` ổn định, không dùng tên hiển thị làm khóa.
- Chỉ chứa dữ liệu cần thiết để mô tả mong muốn cài đặt.
- Không chứa mật khẩu, cookie, access token hoặc lệnh thực thi tùy ý.
- Có thể mở rộng mà không phá vỡ Profile cũ.
- Agent phải từ chối schema không hỗ trợ và thông báo rõ lý do.

## 6.2. JSON mẫu

```json
{
  "schemaVersion": "1.0",
  "profileId": "profile-office-001",
  "name": "Workstation Office",
  "description": "Môi trường làm việc văn phòng",
  "createdAt": "2026-12-03T10:00:00Z",
  "updatedAt": "2026-12-03T10:00:00Z",
  "occupations": ["office"],
  "tier": "professional",
  "platform": {
    "os": "windows",
    "architecture": ["x64"]
  },
  "items": [
    {
      "appId": "7zip",
      "resourceType": "desktop_app",
      "selected": true,
      "install": true,
      "options": {}
    },
    {
      "appId": "figma",
      "resourceType": "web_service",
      "selected": true,
      "install": false,
      "options": {}
    }
  ]
}
```

## 6.3. Quy tắc trường

- `schemaVersion`: phiên bản cấu trúc dữ liệu.
- `profileId`: định danh Profile.
- `name`: tên do người dùng đặt.
- `occupations`: một hoặc nhiều nhóm nghề.
- `tier`: `essential`, `professional` hoặc `advanced`.
- `platform`: nền tảng mục tiêu.
- `items`: danh sách lựa chọn.
- `appId`: khóa tham chiếu đến Software Catalog.
- `resourceType`: loại tài nguyên.
- `selected`: người dùng đã chọn mục này.
- `install`: người dùng muốn Agent cài mục này hay không.
- `options`: cấu hình hợp lệ được adapter hỗ trợ; mặc định rỗng.

Không đưa `downloadUrl`, `installerCommand`, `powershellScript` hoặc `shellCommand` không được kiểm soát vào Profile để Agent chạy trực tiếp.

## 6.4. Xử lý phiên bản

- Agent phải kiểm tra `schemaVersion`.
- Chỉ chấp nhận phiên bản được hỗ trợ.
- Có thể xây dựng bộ chuyển đổi schema trong tương lai.
- Profile lỗi phải được thông báo theo trường cụ thể, không làm Agent thoát đột ngột.

---

# 7. Windows Agent — đặc tả kỹ thuật

## 7.1. Nền tảng và công nghệ

Đề xuất:

- C#.
- .NET phiên bản LTS đang được hỗ trợ tại thời điểm triển khai.
- Windows 10/11 x64 cho MVP.
- Giao diện desktop gọn nhẹ.
- Tách lõi xử lý khỏi giao diện để có thể kiểm thử tự động.
- Có thể dùng WinGet làm phương thức cài đặt ưu tiên khi package tồn tại và đã được xác minh.

Agent cần đóng gói thành bộ cài hoặc bản phát hành có hướng dẫn rõ ràng. Không yêu cầu người dùng cài môi trường phát triển.

## 7.2. Các module

| Module | Trách nhiệm |
|---|---|
| Profile Loader | Đọc tệp Profile |
| Profile Validator | Kiểm tra schema và dữ liệu |
| Catalog Resolver | Đối chiếu `appId` với catalog tin cậy |
| System Inspector | Kiểm tra Windows, kiến trúc, quyền, dung lượng |
| Installed App Detector | Phát hiện ứng dụng đã cài |
| Installation Planner | Lập kế hoạch và thứ tự cài |
| Installation Engine | Điều phối các tác vụ |
| Installer Adapters | Tích hợp WinGet hoặc installer chính thức |
| Task Manager | Theo dõi trạng thái, retry, resume |
| Log & Report | Ghi log và tổng hợp kết quả |

## 7.3. Luồng hoạt động

```mermaid
flowchart TD
    A[Khởi động Agent] --> B[Nạp Profile]
    B --> C[Validate Schema]
    C -->|Không hợp lệ| X[Thông báo lỗi]
    C -->|Hợp lệ| D[Kiểm tra hệ thống]
    D --> E[Kiểm tra ứng dụng đã cài]
    E --> F[Lập kế hoạch]
    F --> G[Hiển thị danh sách và yêu cầu xác nhận]
    G -->|Hủy| H[Kết thúc không cài]
    G -->|Đồng ý| I[Thực thi lần lượt]
    I --> J[Cập nhật trạng thái và log]
    J --> K{Còn tác vụ?}
    K -->|Có| I
    K -->|Không| L[Báo cáo kết quả]
```

## 7.4. Trạng thái tác vụ

- `pending`
- `checking`
- `ready`
- `running`
- `completed`
- `failed`
- `skipped`
- `cancelled`

Mỗi tác vụ nên lưu:

- `taskId`.
- `appId`.
- `status`.
- `startedAt`.
- `completedAt`.
- `exitCode` nếu có.
- `errorCode`.
- `errorMessage`.
- `retryCount`.
- `logPath`.

Không retry vô hạn. Chỉ cho phép retry lỗi được xác định là có thể thử lại.

## 7.5. Installer Adapter

Mỗi ứng dụng được Agent hỗ trợ cần khai báo adapter. Adapter mô tả cách kiểm tra, cài đặt và xác minh.

Ví dụ cấu trúc khái niệm:

```json
{
  "appId": "7zip",
  "installMethod": "winget",
  "packageId": "7zip.7zip",
  "supportedOs": ["windows-10", "windows-11"],
  "architecture": ["x64"],
  "requiresAdmin": false,
  "detection": {
    "type": "registry_or_package"
  },
  "verification": {
    "type": "installed_version"
  }
}
```

Các phương thức cài đặt được phép trong MVP:

1. WinGet với `packageId` đã xác minh.
2. Tải installer từ nguồn chính thức qua danh sách URL tin cậy do ứng dụng phát hành quản lý.
3. Chạy installer với tham số đã được kiểm thử và định nghĩa trong adapter.
4. Giải nén portable package từ nguồn đã xác minh, nếu adapter hỗ trợ.

Không hỗ trợ:

- Chạy lệnh tùy ý do Profile cung cấp.
- Tải và chạy tệp từ URL bất kỳ.
- Bỏ qua cảnh báo bảo mật của Windows.
- Tự ý nâng quyền quản trị.
- Tự động chấp nhận điều khoản bản quyền thay người dùng nếu nhà phát hành yêu cầu xác nhận.
- Tắt antivirus hoặc cơ chế bảo vệ hệ thống.

## 7.6. Quyền quản trị

- Agent chạy quyền người dùng bình thường mặc định.
- Chỉ yêu cầu quyền quản trị khi một ứng dụng cụ thể cần.
- Hiển thị rõ ứng dụng nào cần quyền quản trị trước khi bắt đầu.
- Nếu cần nâng quyền, dùng cơ chế UAC chuẩn của Windows.
- Không giữ quyền quản trị cho toàn bộ phiên nếu không cần.

## 7.7. An toàn và độ tin cậy

- Xác minh chữ ký số của installer khi có.
- Chỉ dùng nguồn tải chính thức hoặc package manager tin cậy.
- Ghi log nhưng không ghi thông tin bí mật.
- Không lưu mật khẩu hoặc dữ liệu đăng nhập.
- Không chạy script nhận từ Website/Profile.
- Có giới hạn thời gian chờ cho từng tác vụ.
- Xử lý trường hợp mất mạng, thiếu dung lượng, installer yêu cầu khởi động lại.
- Không tự khởi động lại máy.
- Không xóa ứng dụng hoặc dữ liệu đang có.
- Không cài ứng dụng ngoài danh sách người dùng xác nhận.

---

# 8. Đặc tả Website

## 8.1. Công nghệ đề xuất

- Next.js.
- TypeScript.
- Giao diện tương thích máy tính và điện thoại.
- Dữ liệu catalog có thể bắt đầu từ JSON.
- Lưu Profile MVP bằng IndexedDB hoặc local storage có lớp trừu tượng.
- Không bắt buộc backend ở Milestone 1 nếu chưa cần dữ liệu dùng chung.

Ưu tiên cấu trúc có thể mở rộng sang API và PostgreSQL ở milestone sau.

## 8.2. Các trang

| Trang | Chức năng |
|---|---|
| `/` | Trang bắt đầu, giới thiệu ngắn |
| `/setup` | Chọn Easy Setup hoặc Custom Setup |
| `/library` | Software Library |
| `/library/[appId]` | Chi tiết ứng dụng |
| `/profiles` | Danh sách Profile đã lưu trên thiết bị |
| `/profiles/new` | Tạo Profile |
| `/profiles/[id]` | Xem/chỉnh sửa Profile |
| `/download` | Tải Agent và hướng dẫn |

Nếu dùng dữ liệu cục bộ hoàn toàn, cần thiết kế route và lớp lưu trữ sao cho có thể thay backend sau này.

## 8.3. Yêu cầu giao diện

- Rõ ràng, gọn, ưu tiên thao tác chọn ứng dụng.
- Có thanh tìm kiếm dễ thấy.
- Bộ lọc không chiếm quá nhiều diện tích.
- Thể hiện rõ ứng dụng đã được chọn.
- Có số lượng ứng dụng đang chọn.
- Có nút xem Profile trước khi xuất.
- Có xác nhận khi xóa Profile.
- Có trạng thái trống và thông báo lỗi.
- Không sử dụng nút giả hoặc chức năng chỉ hiển thị mà không hoạt động.

---

# 9. Dữ liệu và cấu trúc dự án đề xuất

Có thể điều chỉnh theo công cụ triển khai, nhưng cần giữ ranh giới module.

```text
my-workstation/
├── docs/
│   ├── SYSTEM_SPEC.md
│   ├── MILESTONES.md
│   ├── PROFILE_SCHEMA.md
│   └── AGENT_SECURITY.md
├── apps/
│   ├── web/
│   │   ├── src/
│   │   ├── public/
│   │   └── data/
│   │       ├── software-catalog.json
│   │       └── workstation-presets.json
│   └── windows-agent/
│       ├── src/
│       │   ├── Agent.App/
│       │   ├── Agent.Core/
│       │   ├── Agent.Installers/
│       │   └── Agent.Infrastructure/
│       └── tests/
├── packages/
│   └── profile-schema/
│       ├── profile.schema.json
│       └── examples/
├── scripts/
└── README.md
```

Nếu dùng repository riêng cho Web và Agent thì vẫn phải dùng chung Profile Schema đã phiên bản hóa và có kiểm thử tương thích.

---

# 10. Milestone và Goal

## Tổng quan lộ trình

| Milestone | Tên | Goal chính | Kết quả bàn giao |
|---|---|---|---|
| M0 | Foundation | Chốt cấu trúc, schema và quy tắc kỹ thuật | Repo, tài liệu, schema, CI cơ bản |
| M1 | MVP Profile + Agent Installer | Tạo Profile không cần tài khoản và cài app bằng Agent | Web dùng được, Agent cài được app |
| M2 | Easy Setup & Software Library hoàn chỉnh | Gợi ý theo nghề và lọc ứng dụng đầy đủ | Preset nghề, catalog mở rộng |
| M3 | Installation Reliability | Tăng độ ổn định, kiểm tra và phục hồi tác vụ | Resume, retry, báo cáo chi tiết |
| M4 | Configuration Backup & Restore | Sao lưu/khôi phục cấu hình ứng dụng | Config adapters, backup package |
| M5 | Account Center & Chrome | Hỗ trợ khôi phục môi trường trình duyệt và quy trình xác thực | Chrome integration, danh sách dịch vụ |
| M6 | Account & Cloud Sync | Quản lý Profile nhiều thiết bị | Đăng nhập, API, database, đồng bộ |
| M7 | USB Portable | Triển khai/khôi phục bằng USB | USB launcher và gói offline |

**Thứ tự ưu tiên:** hoàn thành M0 và M1 trước. Không xây tính năng của milestone sau để làm phức tạp MVP.

---

# 11. Chi tiết Milestone và Goal

## M0 — Foundation

### Goal

Tạo nền tảng kỹ thuật thống nhất để Web và Agent có thể phát triển độc lập nhưng trao đổi dữ liệu tương thích.

### Công việc

- [ ] Tạo repository và cấu trúc thư mục.
- [ ] Tạo tài liệu kiến trúc ban đầu.
- [ ] Chốt Profile Schema `1.0`.
- [ ] Tạo JSON Schema để kiểm tra Profile.
- [ ] Tạo Software Catalog mẫu.
- [ ] Định nghĩa `appId` ổn định.
- [ ] Định nghĩa trạng thái tác vụ Agent.
- [ ] Định nghĩa hợp đồng Installer Adapter.
- [ ] Thiết lập quy tắc định dạng mã và kiểm thử.
- [ ] Thiết lập CI chạy build/test cơ bản.

### Definition of Done

- Web và Agent có thể đọc cùng một Profile mẫu.
- Profile JSON được xác thực bằng schema.
- Có ví dụ Profile hợp lệ và không hợp lệ.
- Có tài liệu cách thêm ứng dụng mới.
- Build cơ bản chạy thành công.

---

## M1 — MVP: Profile Builder + Windows Agent Installer

<badge color="success">Ưu tiên triển khai đầu tiên</badge>

### Goal

Người dùng không cần tài khoản vẫn có thể chọn ứng dụng, tạo Profile và dùng Agent cài đặt ứng dụng trên máy Windows.

### Phần A — Web Dashboard

- [ ] Tạo trang bắt đầu.
- [ ] Tạo Software Library từ JSON.
- [ ] Tạo tìm kiếm ứng dụng.
- [ ] Tạo bộ lọc theo loại tài nguyên.
- [ ] Tạo bộ lọc giấy phép.
- [ ] Tạo bộ lọc nền tảng.
- [ ] Hiển thị thông tin giấy phép rõ ràng.
- [ ] Tạo thẻ ứng dụng.
- [ ] Thêm/bớt ứng dụng khỏi Profile.
- [ ] Tạo Profile mới.
- [ ] Đặt tên và mô tả Profile.
- [ ] Lưu Profile cục bộ.
- [ ] Sửa, nhân bản và xóa Profile.
- [ ] Xem trước Profile.
- [ ] Xuất Profile JSON.
- [ ] Tạo trang tải Agent và hướng dẫn nhập Profile.

### Phần B — Windows Agent

- [ ] Tạo ứng dụng Windows Agent.
- [ ] Tạo Profile Loader.
- [ ] Tạo Profile Validator.
- [ ] Tạo System Inspector.
- [ ] Tạo Installed App Detector ở mức hỗ trợ được.
- [ ] Tạo Installation Planner.
- [ ] Tạo giao diện xem danh sách ứng dụng.
- [ ] Tạo bước xác nhận trước cài đặt.
- [ ] Tạo Task Manager.
- [ ] Tạo Installation Engine.
- [ ] Tích hợp WinGet.
- [ ] Tạo adapter cho nhóm ứng dụng khởi đầu.
- [ ] Hiển thị tiến độ.
- [ ] Ghi log.
- [ ] Tạo báo cáo kết quả.
- [ ] Hỗ trợ retry tác vụ thất bại có thể thử lại.

### Phần C — Bộ ứng dụng kiểm thử ban đầu

Chọn một nhóm nhỏ, ưu tiên phần mềm phổ biến và dễ cài:

- 7-Zip.
- VLC.
- Notepad++.
- Visual Studio Code.
- Git.
- ShareX.
- Everything.
- PowerToys (xác minh quyền cài và phương thức cài).

Không bắt buộc tất cả phải hoàn tất cùng lúc. Chỉ đánh dấu hỗ trợ khi adapter đã được kiểm thử trên máy Windows sạch.

### Definition of Done

Một kịch bản đầu-cuối phải chạy được:

1. Mở Web không đăng nhập.
2. Chọn ít nhất 3 ứng dụng được Agent hỗ trợ.
3. Tạo Profile và xuất JSON.
4. Mở Agent trên Windows.
5. Nạp JSON.
6. Agent xác thực Profile.
7. Agent kiểm tra máy và phát hiện ứng dụng đã có.
8. Agent hiển thị kế hoạch.
9. Người dùng xác nhận.
10. Agent cài đặt các ứng dụng còn thiếu.
11. Agent hiển thị kết quả từng ứng dụng.
12. Có log để tra cứu lỗi.

### Ngoài phạm vi M1

- Tài khoản và đăng nhập Google.
- Đồng bộ Profile giữa thiết bị.
- Backend bắt buộc.
- Thanh toán.
- Sao lưu cấu hình sâu của ứng dụng.
- Đồng bộ Chrome.
- Đăng nhập tự động vào dịch vụ.
- USB Portable.
- Hỗ trợ macOS/Linux.
- Cài đặt im lặng mọi ứng dụng trên thị trường.

---

## M2 — Easy Setup & Software Library

### Goal

Người dùng không cần biết trước tên phần mềm vẫn có thể tạo Profile phù hợp với công việc.

### Công việc

- [ ] Hoàn thiện 4 nhóm nghề Office, Design, Graphics, IT.
- [ ] Hỗ trợ chọn nhiều nhóm nghề.
- [ ] Hỗ trợ Essential, Professional, Advanced.
- [ ] Tạo dữ liệu preset bên ngoài mã giao diện.
- [ ] Phân loại Core, Recommended, Optional.
- [ ] Tự loại bỏ ứng dụng trùng khi kết hợp preset.
- [ ] Cho phép chỉnh sửa danh sách gợi ý.
- [ ] Bổ sung Website/Web Service.
- [ ] Bổ sung Chrome Extensions.
- [ ] Bổ sung System Utilities.
- [ ] Bổ sung phần mềm Việt Nam.
- [ ] Bổ sung phần mềm AI.
- [ ] Bổ sung Alternatives.
- [ ] Bổ sung bộ lọc nâng cao.
- [ ] Bổ sung trường chi phí và ngày xác minh.
- [ ] Bổ sung liên kết trang chủ và trang tải chính thức.

### Definition of Done

- Người dùng chọn nhiều nhóm nghề và cấp độ.
- Hệ thống tạo danh sách đề xuất không trùng.
- Người dùng chỉnh sửa được danh sách.
- Ứng dụng trả phí và miễn phí được phân loại minh bạch.
- Không có ứng dụng nào tự được thay thế ngoài ý muốn.

---

## M3 — Installation Reliability

### Goal

Agent hoạt động ổn định hơn trên nhiều máy Windows và có thể xử lý lỗi thực tế.

### Công việc

- [ ] Hoàn thiện phát hiện ứng dụng đã cài.
- [ ] Xử lý phiên bản ứng dụng.
- [ ] Kiểm tra dung lượng trống.
- [ ] Kiểm tra kết nối mạng.
- [ ] Kiểm tra quyền quản trị.
- [ ] Xử lý dependency.
- [ ] Xử lý timeout.
- [ ] Retry có giới hạn.
- [ ] Tiếp tục tác vụ còn dang dở sau khi Agent mở lại.
- [ ] Ghi log theo từng lần triển khai.
- [ ] Xuất báo cáo cài đặt.
- [ ] Thêm chế độ chỉ kiểm tra, không cài đặt.
- [ ] Thêm hủy tác vụ an toàn.
- [ ] Thử nghiệm trên máy Windows sạch và máy đã cài sẵn một phần ứng dụng.

### Definition of Done

- Không cài trùng các ứng dụng đã được nhận diện chính xác.
- Một tác vụ lỗi không làm mất trạng thái toàn bộ phiên.
- Có thể xem nguyên nhân lỗi và thử lại tác vụ phù hợp.
- Không retry vô hạn.
- Có báo cáo sau mỗi lần triển khai.

---

## M4 — Configuration Backup & Restore

### Goal

Không chỉ cài ứng dụng mà còn khôi phục được một phần cấu hình làm việc.

### Công việc

- [ ] Định nghĩa Config Adapter.
- [ ] Phân loại cấu hình có thể sao lưu.
- [ ] Xây dựng Backup Manager.
- [ ] Sao lưu cấu hình vào package.
- [ ] Mã hóa dữ liệu nhạy cảm khi cần.
- [ ] Kiểm tra tính toàn vẹn package.
- [ ] Khôi phục cấu hình sau khi cài ứng dụng.
- [ ] Cho phép người dùng chọn từng nhóm cấu hình.
- [ ] Có chế độ preview trước khi ghi đè.
- [ ] Có phương án rollback khi khôi phục lỗi.

### Nguyên tắc

- Chỉ sao lưu dữ liệu có phạm vi rõ ràng.
- Không tự ý sao lưu mật khẩu, cookie hoặc token.
- Cấu hình có thể chứa dữ liệu cá nhân; cần giải thích rõ trước khi sao lưu.
- Không ghi đè cấu hình hiện có mà không có xác nhận.

### Definition of Done

- Có ít nhất một số Config Adapter được kiểm thử thực tế.
- Backup có thể xác minh tính toàn vẹn.
- Restore có bước xem trước và xác nhận.
- Lỗi khôi phục không làm hỏng dữ liệu gốc.

---

## M5 — Chrome & Account Center

### Goal

Giúp người dùng khôi phục trải nghiệm trình duyệt và biết dịch vụ nào cần đăng nhập lại.

### Công việc

- [ ] Ưu tiên Google Chrome.
- [ ] Hướng dẫn người dùng sử dụng Chrome Sync.
- [ ] Hỗ trợ danh sách bookmark từ Profile.
- [ ] Quản lý danh sách Chrome Extensions.
- [ ] Mở trang Chrome Web Store chính thức cho extension cần cài.
- [ ] Xây dựng Account Center.
- [ ] Lưu danh sách dịch vụ và tài khoản dạng nhãn.
- [ ] Theo dõi trạng thái cần xác thực.
- [ ] Mở trang đăng nhập chính thức.
- [ ] Để người dùng tự xác nhận đã đăng nhập.
- [ ] Chỉ tích hợp OAuth chính thức nếu dịch vụ hỗ trợ.

### Nguyên tắc bảo mật

- Đăng nhập Google vào My Workstation không đồng nghĩa tự động đăng nhập tất cả dịch vụ.
- Không đọc hoặc trích xuất mật khẩu.
- Không đọc cookie hoặc session của Chrome.
- Không tự động vượt MFA.
- Không khẳng định đã đăng nhập nếu không có cơ chế xác minh chính thức.

### Definition of Done

- Người dùng xem được danh sách dịch vụ cần đăng nhập.
- Agent có thể mở trang đăng nhập chính thức.
- Người dùng tự hoàn tất đăng nhập.
- Không lưu mật khẩu/cookie/session.

---

## M6 — Account & Cloud Sync

### Goal

Cho phép người dùng quản lý Profile trên nhiều thiết bị và đồng bộ qua tài khoản.

### Công việc

- [ ] Xây dựng backend API.
- [ ] Xây dựng PostgreSQL database.
- [ ] Đăng nhập Google OAuth.
- [ ] Phân biệt xác thực My Workstation và cấp quyền Google API.
- [ ] Đồng bộ Profile.
- [ ] Quản lý nhiều thiết bị.
- [ ] Lưu lịch sử triển khai.
- [ ] Quản lý phiên bản Profile.
- [ ] Xử lý xung đột khi sửa trên nhiều thiết bị.
- [ ] Xây dựng cơ chế xóa và xuất dữ liệu tài khoản.

### Definition of Done

- Người dùng đăng nhập trên thiết bị khác và thấy Profile đã đồng bộ.
- Có cơ chế xử lý phiên bản/xung đột.
- Dữ liệu được bảo vệ trong truyền tải và lưu trữ.
- Agent chỉ nhận dữ liệu cần thiết cho lần triển khai.

---

## M7 — USB Portable

### Goal

Cho phép triển khai Profile từ USB, hỗ trợ máy mới hoặc môi trường mạng hạn chế.

### Công việc

- [ ] Tạo USB Launcher.
- [ ] Đóng gói Agent/Engine.
- [ ] Đóng gói Profile.
- [ ] Hỗ trợ gói cài offline với ứng dụng có quyền phân phối phù hợp.
- [ ] Kiểm tra dung lượng USB.
- [ ] Xác minh tính toàn vẹn package.
- [ ] Hỗ trợ cập nhật catalog.
- [ ] Phân biệt ứng dụng cài online và offline.
- [ ] Có hướng dẫn quyền quản trị và giới hạn máy tính công cộng.

### Giới hạn cần công bố

USB không thể tự vượt qua chính sách khóa máy, quyền quản trị, phần mềm bảo vệ hoặc hạn chế cài đặt của máy tính công cộng. Không cam kết cài được trên máy không có quyền phù hợp.

### Definition of Done

- USB có thể mở Agent và nạp Profile.
- Có thể cài ứng dụng offline nằm trong gói hợp lệ.
- Có thể tiếp tục cài online nếu mạng sẵn sàng.
- Không thực thi nội dung không đáng tin cậy từ USB.

---

# 12. Quy trình giao việc cho AI Coding Agent

## 12.1. Quy tắc làm việc bắt buộc

AI Coding Agent phải làm theo các nguyên tắc:

1. Đọc tài liệu dự án trước khi sửa mã.
2. Không tự ý thay đổi quyết định kiến trúc đã chốt.
3. Chỉ triển khai milestone đang được giao.
4. Chia milestone thành task nhỏ, có phạm vi rõ.
5. Mỗi task phải nêu file dự kiến thay đổi và tiêu chí nghiệm thu.
6. Không triển khai nhiều module lớn cùng lúc.
7. Sau mỗi task phải chạy build và test liên quan.
8. Sửa lỗi phát sinh trước khi chuyển task tiếp theo.
9. Tái sử dụng component, service, model và adapter đã có.
10. Không tạo file hoặc chức năng trùng lặp nếu đã tồn tại.
11. Không để lại nút giả, dữ liệu giả hoặc TODO trong luồng cốt lõi mà không ghi rõ.
12. Không tự thêm dependency nếu chưa giải thích lý do.
13. Không lưu bí mật trong mã nguồn.
14. Không chạy lệnh cài đặt nguy hiểm trên máy phát triển.
15. Cập nhật tài liệu khi thay đổi hợp đồng dữ liệu hoặc hành vi hệ thống.

## 12.2. Quy trình cho mỗi Task

```text
1. Read relevant docs and existing code
2. Restate task scope and acceptance criteria
3. Inspect existing implementation
4. Propose minimal implementation plan
5. Implement only the approved scope
6. Run formatter / lint / build / tests
7. Fix all introduced failures
8. Report changed files and test results
9. Update docs if required
10. Wait for next task
```

## 12.3. Quy tắc không tự mở rộng phạm vi

Nếu phát hiện nhu cầu ngoài task:

- Không tự triển khai.
- Ghi lại thành đề xuất riêng.
- Nêu ảnh hưởng đến kiến trúc, thời gian và rủi ro.
- Chờ phê duyệt trước khi làm.

Nếu có xung đột giữa mã hiện tại và tài liệu:

- Không xóa hoặc viết lại hàng loạt.
- Xác định nguyên nhân.
- Báo cáo phương án.
- Chỉ sửa theo hướng ít rủi ro nhất sau khi thống nhất.

## 12.4. Báo cáo cuối Task

Mỗi lần hoàn thành task phải báo cáo theo mẫu:

```markdown
## Task Report

- Task:
- Status: Completed / Blocked
- Summary:
- Files created:
- Files modified:
- Tests executed:
- Build result:
- Known issues:
- Follow-up suggestions:
- Ready for next task: Yes / No
```

---

# 13. Kế hoạch chia Task triển khai M0 và M1

Đây là thứ tự đề xuất. Agent cần kiểm tra repository hiện tại trước khi tạo file hoặc viết mã.

## M0 — Foundation Tasks

| Task | Nội dung | Kết quả |
|---|---|---|
| M0-01 | Kiểm tra môi trường và tạo cấu trúc repository | Cấu trúc dự án |
| M0-02 | Khởi tạo Web app | Web chạy được |
| M0-03 | Khởi tạo Windows Agent solution | Agent build được |
| M0-04 | Tạo Profile Schema 1.0 | JSON Schema |
| M0-05 | Tạo Profile mẫu hợp lệ/không hợp lệ | Test fixtures |
| M0-06 | Tạo Software Catalog mẫu | Catalog JSON |
| M0-07 | Tạo hợp đồng Installer Adapter | Adapter interface |
| M0-08 | Thiết lập test và CI cơ bản | Build/test tự động |

## M1 — Web Tasks

| Task | Nội dung | Kết quả |
|---|---|---|
| M1-W01 | Trang bắt đầu và điều hướng | Khung giao diện |
| M1-W02 | Đọc và hiển thị Software Catalog | Library cơ bản |
| M1-W03 | Tìm kiếm ứng dụng | Search hoạt động |
| M1-W04 | Bộ lọc danh mục/loại/giấy phép/nền tảng | Filters hoạt động |
| M1-W05 | Thẻ và trang chi tiết ứng dụng | App details |
| M1-W06 | State quản lý danh sách ứng dụng đã chọn | Selection hoạt động |
| M1-W07 | Profile Builder | Tạo/chỉnh sửa Profile |
| M1-W08 | Lưu Profile cục bộ | Persistence hoạt động |
| M1-W09 | Danh sách, nhân bản, xóa Profile | Profile management |
| M1-W10 | Xuất JSON theo Schema 1.0 | Export hoạt động |
| M1-W11 | Trang tải Agent và hướng dẫn | Download page |
| M1-W12 | Kiểm thử luồng đầu-cuối Web | Web acceptance |

## M1 — Agent Tasks

| Task | Nội dung | Kết quả |
|---|---|---|
| M1-A01 | Tạo cửa sổ Agent và điều hướng cơ bản | Agent UI |
| M1-A02 | Profile Loader | Đọc JSON |
| M1-A03 | Profile Validator | Kiểm tra schema |
| M1-A04 | System Inspector | Thông tin hệ thống |
| M1-A05 | Installer Adapter interface | Hợp đồng adapter |
| M1-A06 | WinGet adapter | Cài qua WinGet |
| M1-A07 | Installed App Detector | Nhận diện app có sẵn |
| M1-A08 | Installation Planner | Danh sách việc cần làm |
| M1-A09 | Màn hình xác nhận cài đặt | User approval |
| M1-A10 | Task Manager và trạng thái | Theo dõi tác vụ |
| M1-A11 | Installation Engine | Điều phối cài đặt |
| M1-A12 | Log và báo cáo | Kết quả cài |
| M1-A13 | Retry có giới hạn | Thử lại tác vụ |
| M1-A14 | Đóng gói bản chạy thử | Agent release |
| M1-A15 | Kiểm thử trên Windows sạch | Test report |

## M1 — Integration Tasks

| Task | Nội dung | Kết quả |
|---|---|---|
| M1-I01 | Kiểm tra JSON Web xuất ra với Agent | Tương thích schema |
| M1-I02 | Chạy kịch bản 3 ứng dụng | End-to-end |
| M1-I03 | Kiểm tra ứng dụng đã cài sẵn | Không cài trùng |
| M1-I04 | Kiểm tra mất mạng/installer lỗi | Error handling |
| M1-I05 | Kiểm tra Profile lỗi/phiên bản lạ | Validation |
| M1-I06 | Hoàn thiện tài liệu người dùng | User guide |
| M1-I07 | Đóng milestone và lập danh sách tồn đọng | M1 release report |

---

# 14. Chiến lược kiểm thử

## 14.1. Web

- Tìm kiếm đúng và không phân biệt chữ hoa/chữ thường.
- Bộ lọc có thể kết hợp.
- Thêm/bớt ứng dụng không làm mất lựa chọn khác.
- Profile được lưu và nạp lại chính xác.
- Xuất JSON đúng schema.
- Xử lý Profile rỗng.
- Xử lý catalog thiếu trường tùy chọn.
- Hiển thị rõ ứng dụng không được Agent hỗ trợ cài.

## 14.2. Agent

- Profile hợp lệ.
- Profile sai JSON.
- Profile thiếu trường bắt buộc.
- Schema không được hỗ trợ.
- App ID không tồn tại.
- Ứng dụng đã cài.
- Thiếu mạng.
- Thiếu dung lượng.
- Thiếu quyền.
- Installer thất bại.
- Người dùng hủy.
- Agent bị đóng giữa chừng.
- Retry tác vụ thất bại.

## 14.3. Kiểm thử bảo mật

- Profile không thể truyền lệnh thực thi tùy ý.
- Không tải file từ URL không được tin cậy.
- Không lưu thông tin đăng nhập.
- Không ghi dữ liệu nhạy cảm vào log.
- Installer được kiểm tra nguồn và chữ ký khi khả dụng.
- Agent không tự nâng quyền.
- Không tự tắt cơ chế bảo vệ Windows.

---

# 15. Quy tắc quản lý Software Catalog

Mỗi bản ghi ứng dụng tối thiểu cần có:

```json
{
  "appId": "7zip",
  "name": "7-Zip",
  "description": "Công cụ nén và giải nén tệp",
  "resourceType": "desktop_app",
  "category": ["file_management", "utility"],
  "occupations": ["office", "it"],
  "license": {
    "type": "free",
    "licenseName": "GNU LGPL",
    "notes": "Kiểm tra điều khoản tại nhà phát hành"
  },
  "platforms": ["windows"],
  "install": {
    "supportedByAgent": true,
    "method": "winget",
    "packageId": "7zip.7zip",
    "requiresAdmin": false
  },
  "links": {
    "officialWebsite": "https://www.7-zip.org/"
  },
  "capabilities": {
    "portable": true,
    "backupConfig": false,
    "restoreConfig": false
  },
  "metadata": {
    "verifiedAt": "2026-12-03",
    "verificationSource": "official"
  }
}
```

Đây là ví dụ cấu trúc. Metadata thực tế phải được kiểm tra trước khi phát hành. Không dùng ví dụ này làm bằng chứng xác nhận giấy phép hoặc khả năng cài đặt.

Quy tắc:

- `appId` không đổi khi đổi tên hiển thị.
- Không dùng tên ứng dụng để làm khóa.
- `supportedByAgent` chỉ bật sau khi adapter được kiểm thử.
- `packageId` phải được xác minh với nguồn package.
- `officialWebsite` phải là trang chính thức.
- Có `verifiedAt` để biết dữ liệu đã cũ hay chưa.
- Khi ứng dụng không còn được hỗ trợ, đánh dấu disabled/deprecated thay vì xóa nếu Profile cũ còn tham chiếu.

---

# 16. Những quyết định chưa cần triển khai nhưng phải chừa đường mở rộng

1. Đăng nhập Google và tài khoản My Workstation.
2. Đồng bộ Profile qua đám mây.
3. PostgreSQL và API backend.
4. Nhiều thiết bị.
5. Lịch sử triển khai.
6. Chrome Sync và Chrome Extension.
7. Account Center.
8. Backup/Restore cấu hình ứng dụng.
9. Mã hóa gói sao lưu.
10. USB Portable.
11. Hỗ trợ macOS/Linux.
12. Preset do cộng đồng hoặc quản trị viên cung cấp.

Không triển khai trước M1 chỉ vì muốn “chuẩn bị sẵn”. Chỉ tạo abstraction cần thiết để tránh khóa chặt kiến trúc.

---

# 17. Rủi ro và cách kiểm soát

| Rủi ro | Hướng xử lý |
|---|---|
| WinGet không có package hoặc package đổi ID | Có catalog kiểm chứng, adapter thay thế |
| Installer thay đổi tham số | Kiểm thử adapter, lưu phiên bản metadata |
| Ứng dụng yêu cầu quyền admin | Thông báo trước, UAC chuẩn |
| Profile cũ không tương thích | Schema versioning |
| Người dùng mất dữ liệu trình duyệt | Có nút xuất Profile và nhắc sao lưu |
| Website và Agent lệch schema | Dùng chung schema và test fixture |
| Phần mềm trả phí bị hiểu nhầm là miễn phí | License metadata rõ ràng |
| Tệp cài đặt độc hại | Nguồn tin cậy, chữ ký số, không nhận URL tùy ý |
| Agent bị lỗi giữa quá trình | Task state, log, retry/resume |
| Máy tính công cộng bị khóa | Công bố giới hạn quyền và chính sách máy |

---

# 18. Hướng dẫn bắt đầu dành cho AI Coding Agent

Hãy triển khai dự án My Workstation theo tài liệu này.

**Yêu cầu bắt đầu:**

1. Kiểm tra repository và môi trường hiện tại trước khi tạo hoặc sửa file.
2. Báo cáo cấu trúc hiện có, công nghệ hiện có và các điểm khác với tài liệu.
3. Không viết toàn bộ dự án trong một lần.
4. Bắt đầu từ **M0-01**.
5. Hoàn thành từng task theo đúng thứ tự.
6. Sau mỗi task, chạy build/test và gửi Task Report.
7. Chỉ chuyển task tiếp theo khi task hiện tại đạt Definition of Done.
8. Không triển khai tài khoản, Google OAuth, cloud sync hoặc USB trong M1.
9. Không tự ý thay đổi Profile Schema nếu chưa nêu lý do và tác động.
10. Ưu tiên bản chạy được, đơn giản, có kiểm thử hơn là xây dựng kiến trúc quá phức tạp.

## Lệnh khởi động

> Đọc toàn bộ tài liệu My Workstation. Hãy bắt đầu bằng việc kiểm tra repository hiện tại và thực hiện M0-01. Trước khi sửa mã, báo cáo ngắn gọn hiện trạng, kế hoạch thay đổi và các giả định. Chỉ thực hiện đúng phạm vi M0-01, sau đó build/test và gửi Task Report. Không tự chuyển sang M0-02 khi chưa có xác nhận.

---

# 19. Tiêu chí quyết định MVP đã sẵn sàng phát hành

Chỉ phát hành MVP khi tất cả điều kiện sau đạt:

- [ ] Không cần tài khoản để sử dụng Web.
- [ ] Có Software Library hoạt động.
- [ ] Có bộ lọc giấy phép Free/Open Source/Freemium/Paid/Trial.
- [ ] Người dùng tự chọn ứng dụng.
- [ ] Tạo, lưu, chỉnh sửa và xuất Profile thành công.
- [ ] Profile tuân thủ Schema 1.0.
- [ ] Agent đọc và xác thực Profile.
- [ ] Agent hiển thị kế hoạch trước khi cài.
- [ ] Agent cài thành công nhóm ứng dụng đã công bố hỗ trợ.
- [ ] Agent nhận diện và bỏ qua ứng dụng đã cài khi có thể.
- [ ] Có tiến độ và báo cáo kết quả.
- [ ] Có log phục vụ xử lý lỗi.
- [ ] Có kiểm thử trên Windows sạch.
- [ ] Không có cơ chế chạy lệnh tùy ý từ Profile.
- [ ] Có hướng dẫn sử dụng và giới hạn hỗ trợ rõ ràng.

**Định hướng cuối cùng:** M1 không phải một hệ thống quản lý máy tính hoàn chỉnh. M1 chỉ cần làm thật tốt một việc: **chọn ứng dụng → tạo Profile → mở Agent → cài đặt có kiểm soát**. Các khả năng đồng bộ, khôi phục cấu hình, tài khoản và USB sẽ được xây dựng trên nền tảng này ở các milestone tiếp theo.
