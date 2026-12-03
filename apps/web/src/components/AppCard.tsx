'use client';
import Link from 'next/link';
import { categoryLabel, type CatalogApp } from '@/lib/catalog';
import { AgentBadge, LicenseBadge, MetaLine } from './Badges';
import { useAppState } from './AppState';

export function AppIcon({ app, size = 40 }: { app: CatalogApp; size?: number }) {
  const hue = [...app.appId].reduce((h, c) => (h * 31 + c.charCodeAt(0)) % 360, 7);
  return <span className="app-icon" aria-hidden style={{ width: size, height: size, background: `hsl(${hue} 55% 45%)`, fontSize: size * 0.42 }}>{app.name.replace(/[^A-Za-z0-9]/g, '').slice(0, 2) || '?'}</span>;
}

export function AppCard({ app }: { app: CatalogApp }) {
  const { selection, toggle } = useAppState();
  const selected = selection.includes(app.appId);
  return (
    <article className={`card app-card ${selected ? 'selected' : ''}`} data-testid={`app-card-${app.appId}`}>
      <div className="row">
        <AppIcon app={app} />
        <div className="grow">
          <h3><Link href={`/library/${app.appId}/`}>{app.name}</Link>{selected && <span className="badge selected-badge">Đã chọn</span>}</h3>
          <MetaLine app={app} />
        </div>
      </div>
      <p className="desc">{app.description}</p>
      <div className="badges">
        <LicenseBadge app={app} />
        <AgentBadge app={app} />
        {app.category.slice(0, 2).map((c) => <span key={c} className="badge cat">{categoryLabel(c)}</span>)}
      </div>
      <button type="button" className={`btn ${selected ? '' : 'btn-primary'}`} onClick={() => toggle(app.appId)} aria-pressed={selected} data-testid={`toggle-${app.appId}`}>
        {selected ? 'Bỏ khỏi Profile' : 'Thêm vào Profile'}
      </button>
    </article>
  );
}
