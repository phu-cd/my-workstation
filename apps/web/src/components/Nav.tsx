'use client';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useAppState } from './AppState';

const links = [
  { href: '/setup/', label: 'Bắt đầu' },
  { href: '/library/', label: 'Thư viện' },
  { href: '/profiles/', label: 'Profile' },
  { href: '/download/', label: 'Tải Agent' },
];

export function Nav() {
  const path = usePathname();
  const { selection, ready } = useAppState();
  return (
    <header className="nav">
      <Link href="/" className="brand">My Workstation</Link>
      <nav>
        {links.map((l) => (
          <Link key={l.href} href={l.href} className={path?.startsWith(l.href.replace(/\/$/, '')) ? 'active' : ''}>{l.label}</Link>
        ))}
      </nav>
      <Link href="/profiles/new/" className="btn btn-primary selection-pill" data-testid="selection-count">
        Đã chọn: {ready ? selection.length : 0} → Tạo Profile
      </Link>
    </header>
  );
}
