import Link from 'next/link';

export default function Setup() {
  return (
    <section>
      <h1>Chọn cách thiết lập</h1>
      <div className="grid two">
        <div className="card">
          <h2>Custom Setup</h2>
          <p>Tự tìm và chọn từng ứng dụng trong Software Library, sau đó tạo Profile.</p>
          <Link className="btn btn-primary" href="/library/" data-testid="custom-setup">Chọn ứng dụng</Link>
        </div>
        <div className="card disabled-card" aria-disabled>
          <h2>Easy Setup <span className="badge">Milestone 2</span></h2>
          <p>Gợi ý theo nhóm nghề (Văn phòng, Thiết kế, Đồ họa, IT) và cấp độ. Chưa có trong bản M1 — hiện bạn có thể lọc Thư viện theo nhóm nghề.</p>
          <Link className="btn" href="/library/?occupation=office">Lọc thư viện theo nghề</Link>
        </div>
      </div>
    </section>
  );
}
