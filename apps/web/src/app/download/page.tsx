import Link from 'next/link';
import fs from 'node:fs';
import path from 'node:path';
import { catalogApps, isAgentInstallable } from '@/lib/catalog';

interface AgentVariant { id: string; fileName: string; sizeBytes: number; sha256: string; runtime: string; url: string | null }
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
          {rel.variants.map((v) => (
            <div key={v.id} className="variant">
              {v.url ? (
                <a className={`btn ${v.id === 'lite' ? 'btn-primary btn-lg' : ''}`} href={v.url} download data-testid={`agent-download-${v.id}`}>
                  Tải {v.fileName} ({(v.sizeBytes / 1024 / 1024).toFixed(1)} MB)
                </a>
              ) : (
                <span className="muted">Bản <b>{v.id}</b> ({(v.sizeBytes / 1024 / 1024).toFixed(0)} MB) — sẽ được phát hành qua kho tải riêng (vượt giới hạn 25 MB/tệp của hosting tĩnh).</span>
              )}
              <p className="muted small">Yêu cầu: {v.runtime}<br />SHA-256: <code>{v.sha256}</code></p>
            </div>
          ))}
          <p className="small">Bản <b>lite</b> cần <a href="https://dotnet.microsoft.com/download/dotnet/10.0" target="_blank" rel="noopener noreferrer">.NET 10 Desktop Runtime (x64)</a> từ Microsoft. Nếu máy chưa có, Windows sẽ hiện hộp thoại dẫn tới trang tải chính thức khi mở Agent.</p>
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
        <li>Tải tệp zip ở trên, giải nén, chạy <code>MyWorkstation.Agent.exe</code>. Agent chạy bằng quyền người dùng thường.</li>
        <li>Bấm <b>Mở Profile…</b> và chọn tệp JSON. Agent kiểm tra Profile; lỗi sẽ được báo theo từng trường.</li>
        <li>Agent kiểm tra máy (Windows, kiến trúc, dung lượng, WinGet, mạng) và ứng dụng đã cài, rồi hiển thị <b>kế hoạch</b>: cài / bỏ qua (đã có) / không hỗ trợ.</li>
        <li>Xem danh sách, đánh dấu đồng ý điều khoản của nhà phát hành, bấm <b>Cài đặt</b>. Ứng dụng cần quyền quản trị sẽ hiện hộp thoại UAC của Windows.</li>
        <li>Theo dõi tiến độ từng ứng dụng. Cuối cùng xem báo cáo: thành công, thất bại, bỏ qua và lý do. Có thể <b>Thử lại</b> các tác vụ lỗi có thể thử lại.</li>
        <li>Log và báo cáo nằm ở <code>%LOCALAPPDATA%\MyWorkstation\runs\</code>. Nếu Agent bị đóng giữa chừng, mở lại sẽ được đề nghị tiếp tục.</li>
      </ol>
      <h2>Giới hạn hỗ trợ (M1)</h2>
      <ul>
        <li>Chỉ Windows 10 (1809+) / 11, 64-bit. Cần <b>WinGet (App Installer)</b> — có sẵn trên Windows 11 và Windows 10 bản mới; nếu thiếu, cài “App Installer” từ Microsoft Store.</li>
        <li>Agent tự cài {supported.length} ứng dụng: {supported.map((a) => a.name).join(', ')}. Trạng thái: <b>beta</b>, đang chờ kiểm thử trên Windows sạch.</li>
        <li>Website/Web Service chỉ lưu tham khảo; Chrome Extension cần cài thủ công từ Chrome Web Store.</li>
        <li>Agent không chạy lệnh/script từ Profile, không tải tệp từ URL tùy ý, không tự khởi động lại máy, không gỡ ứng dụng.</li>
        <li>Máy công ty/công cộng có thể chặn cài đặt bằng chính sách — Agent sẽ báo lỗi “bị chặn bởi chính sách”.</li>
      </ul>
    </section>
  );
}
