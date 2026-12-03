import type { Metadata } from 'next';
import './globals.css';
import { AppStateProvider } from '@/components/AppState';
import { Nav } from '@/components/Nav';

export const metadata: Metadata = {
  title: 'My Workstation — Set up once. Work anywhere.',
  description: 'Chọn ứng dụng, tạo Profile và cài đặt máy Windows bằng Agent. Không cần tài khoản.',
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="vi">
      <body>
        <AppStateProvider>
          <Nav />
          <main className="container">{children}</main>
          <footer className="footer muted small">
            My Workstation M1 · Profile lưu trên trình duyệt này — hãy xuất JSON để sao lưu. Không cần tài khoản, không thu thập dữ liệu.
          </footer>
        </AppStateProvider>
      </body>
    </html>
  );
}
