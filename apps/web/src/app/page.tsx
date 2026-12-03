import Link from 'next/link';
import { catalogApps, isAgentInstallable } from '@/lib/catalog';

export default function Home() {
  const supported = catalogApps.filter(isAgentInstallable);
  return (
    <section className="hero">
      <h1>My Workstation</h1>
      <p className="lead">Set up once. Work anywhere. Chọn ứng dụng → tạo Profile → mở Agent → cài đặt có kiểm soát.</p>
      <div className="row gap">
        <Link className="btn btn-primary btn-lg" href="/setup/" data-testid="start">Bắt đầu</Link>
        <Link className="btn btn-lg" href="/library/">Xem thư viện ({catalogApps.length} mục)</Link>
      </div>
      <ol className="steps">
        <li><b>Chọn ứng dụng</b> trong Software Library (lọc theo loại, giấy phép, nền tảng…).</li>
        <li><b>Tạo Profile</b>, đặt tên, lưu ngay trên trình duyệt — không cần đăng ký.</li>
        <li><b>Xuất Profile JSON</b> và tải Windows Agent.</li>
        <li><b>Agent kiểm tra máy</b>, hiển thị kế hoạch, bạn xác nhận rồi mới cài.</li>
      </ol>
      <p className="muted small">Agent M1 tự cài {supported.length} ứng dụng qua WinGet: {supported.map((a) => a.name).join(', ')}. Các mục khác được lưu trong Profile kèm hướng dẫn cài thủ công.</p>
    </section>
  );
}
