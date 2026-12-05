import Link from 'next/link';
import fs from 'node:fs';
import path from 'node:path';
import { catalogApps, isAgentInstallable } from '@/lib/catalog';

interface AgentVariant { id: string; recommended?: boolean; fileName: string; sizeBytes: number; sha256: string; runtime: string; url: string | null }
interface AgentRelease { version: string; builtAt: string; variants: AgentVariant[] }

function readRelease(): AgentRelease | null {
  try {
    return JSON.parse(fs.readFileSync(path.join(process.cwd(), 'public', 'downloads', 'agent-release.json'), 'utf8'));
  } catch { return null; }
}

export default function DownloadPage() {
  const rel = readRelease();
  const supported = catalogApps.filter(isAgentInstallable);
  return (
    <section className="detail">
      <h1>Tải Windows Agent</h1>
      {rel ? (
        <div className="card">
          <p><b>My Workstation Agent {rel.version}</b> — Windows 10 (1809+) / 11, 64-bit · build {rel.builtAt}</p>
          {[...rel.variants].sort((x, y) => Number(!!y.recommended) - Number(!!x.recommended)).map((v) => (
            <div key={v.id} className="variant">
              {v.url ? (
                <a className={`btn ${v.recommended ? 'btn-primary btn-lg' : ''}`} href={v.url} download data-testid={`agent-download-${v.id}`}>
                  {v.recommended ? 'Khuyên dùng — ' : 'Bản phụ — '}tải {v.fileName} ({(v.sizeBytes / 1024 / 1024).toFixed(1)} MB)
                </a>
              ) : (
                <span className="muted">Bản <b>{v.id}</b> ({(v.sizeBytes / 1024 / 1024).toFixed(0)} MB) — sẽ được phát hành qua kho tải riêng (vượt giới hạn 25 MB/tệp của hosting tĩnh).</span>
              )}
              <p className="muted small">
                {v.id === 'standalone' ? 'Một tệp .exe, không cần cài .NET.' : 'Chỉ dùng nếu máy đã có .NET 10 Desktop Runtime (x64).'} Yêu cầu: {v.runtime}<br />SHA-256: <code>{v.sha256}</code>
              </p>
            </div>
          ))}
          <p className="small">Bản <b>standalone</b> được phát hành trên GitHub Releases (tệp ~44 MB vượt giới hạn 25 MB/tệp của hosting tĩnh). Bản <b>lite</b> nhỏ hơn nhiều nhưng cần <a href="https://dotnet.microsoft.com/download/dotnet/10.0" target="_blank" rel="noopener noreferrer">.NET 10 Desktop Runtime (x64)</a> từ Microsoft.</p>
        </div>
      ) : (
        <div className="warn">Chưa có bản build Agent trong bản phát hành này.</div>
      )}
      <div className="warn">
        <b>Bản thử nghiệm (M1):</b> Agent chưa được ký số (code signing) nên Windows SmartScreen có thể cảnh báo “Unknown publisher”.
        Chỉ tải từ trang này và đối chiếu SHA-256 ở trên.
      </div>
      <h2>Hướng dẫn</h2>
      <ol className="steps">
        <li>Tạo Profile ở <Link href="/profiles/">trang Profile</Link> và bấm <b>Xuất JSON</b> (tệp <code>*.mwprofile.json</code>).</li>
        <li>Tải bản <b>standalone</b> ở trên, giải nén, chạy <code>MyWorkstation.Agent.exe</code>. Agent chạy bằng quyền người dùng thường.</li>
        <li><b>Bước 1/2 — Chuẩn bị WinGet:</b> khi mở, Agent <b>tự kiểm tra và cài WinGet (App Installer)</b> nếu máy chưa có. Máy thiếu sẽ tải ~320 MB từ GitHub chính thức của Microsoft, kiểm tra mã băm và chữ ký số Microsoft rồi mới cài (có hỏi xác nhận trước). Xong bước này, các nút chọn Profile/cài đặt mới mở. Nếu lỗi, Agent nêu lý do và có nút <b>Thử lại</b>.</li>
        <li>Bấm <b>Mở Profile…</b> và chọn tệp JSON. Agent kiểm tra Profile; lỗi sẽ được báo theo từng trường.</li>
        <li>Agent kiểm tra máy (Windows, kiến trúc, dung lượng, WinGet, mạng) và ứng dụng đã cài, rồi hiển thị <b>kế hoạch</b>: cài / bỏ qua (đã có) / không hỗ trợ.</li>
        <li>Xem danh sách, đánh dấu đồng ý điều khoản của nhà phát hành, bấm <b>Cài đặt</b>. Ứng dụng cần quyền quản trị sẽ hiện hộp thoại UAC của Windows.</li>
        <li>Theo dõi tiến độ từng ứng dụng. Cuối cùng xem báo cáo: thành công, thất bại, bỏ qua và lý do. Có thể <b>Thử lại</b> các tác vụ lỗi có thể thử lại.</li>
        <li>Log và báo cáo nằm ở <code>%LOCALAPPDATA%\MyWorkstation\runs\</code>; nhật ký bước WinGet ở <code>%LOCALAPPDATA%\MyWorkstation\setup\</code>. Nếu Agent bị đóng giữa chừng, mở lại sẽ được đề nghị tiếp tục.</li>
      </ol>
      <h2>Giới hạn hỗ trợ (M1)</h2>
      <ul>
        <li>Chỉ Windows 10 (1809+) / 11, 64-bit. <b>WinGet (App Installer)</b> sẽ được Agent tự cài ở Bước 1 nếu thiếu (cần Internet tới github.com, ~1 GB trống ở ổ tạm). Không hỗ trợ: Windows cũ hơn 10 1809, bản không có dịch vụ cài gói AppX; Windows LTSC/Server chỉ thử được, không đảm bảo.</li>
        <li>Agent tự cài {supported.length} ứng dụng: {supported.map((a) => a.name).join(', ')}. Trạng thái: <b>beta</b>, đang chờ kiểm thử trên Windows sạch.</li>
        <li>Website/Web Service chỉ lưu tham khảo; Chrome Extension cần cài thủ công từ Chrome Web Store.</li>
        <li>Agent không chạy lệnh/script từ Profile, không tải tệp từ URL tùy ý, không tự khởi động lại máy, không gỡ ứng dụng.</li>
        <li>Máy công ty/công cộng có thể chặn cài đặt bằng chính sách — Agent sẽ báo lỗi “bị chặn bởi chính sách”.</li>
      </ul>
    </section>
  );
}
