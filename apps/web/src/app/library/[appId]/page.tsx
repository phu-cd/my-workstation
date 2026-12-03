import Link from 'next/link';
import { notFound } from 'next/navigation';
import { catalogApps, categoryLabel, getApp, isAgentInstallable, LICENSE_LABELS, METHOD_LABELS, OCCUPATION_LABELS, PLATFORM_LABELS, RESOURCE_LABELS } from '@/lib/catalog';
import { AgentBadge, LicenseBadge } from '@/components/Badges';
import { AppIcon } from '@/components/AppCard';
import { ToggleButton } from './ToggleButton';

export const dynamicParams = false;
export function generateStaticParams() {
  return catalogApps.map((a) => ({ appId: a.appId }));
}

export default async function AppDetail({ params }: { params: Promise<{ appId: string }> }) {
  const { appId } = await params;
  const app = getApp(appId);
  if (!app) notFound();
  const alts = (app.alternatives ?? []).map(getApp).filter((x) => !!x);
  const yesNo = (b?: boolean) => (b === undefined ? 'Chưa xác minh' : b ? 'Có' : 'Không');
  return (
    <section className="detail">
      <p><Link href="/library/">← Thư viện</Link></p>
      <div className="row gap">
        <AppIcon app={app} size={64} />
        <div className="grow">
          <h1>{app.name}</h1>
          <p className="muted">{app.publisher} · {RESOURCE_LABELS[app.resourceType]}</p>
          <div className="badges"><LicenseBadge app={app} /><AgentBadge app={app} /></div>
        </div>
        <ToggleButton appId={app.appId} />
      </div>
      <p className="lead">{app.description}</p>
      <dl className="kv">
        <dt>Nhà phát hành</dt><dd>{app.publisher ?? '—'}</dd>
        <dt>Trang chủ chính thức</dt><dd><a href={app.links.officialWebsite} target="_blank" rel="noopener noreferrer">{app.links.officialWebsite}</a></dd>
        {app.links.chromeWebStore && (<><dt>Chrome Web Store</dt><dd><a href={app.links.chromeWebStore} target="_blank" rel="noopener noreferrer">Mở trang tiện ích</a></dd></>)}
        <dt>Giấy phép</dt><dd>{LICENSE_LABELS[app.license.type]}{app.license.licenseName ? ` — ${app.license.licenseName}` : ''}</dd>
        <dt>Chi phí</dt><dd>{app.license.notes ?? 'Kiểm tra tại nhà phát hành'}</dd>
        <dt>Danh mục</dt><dd>{app.category.map(categoryLabel).join(', ')}</dd>
        <dt>Nhóm nghề</dt><dd>{app.occupations.map((o) => OCCUPATION_LABELS[o]).join(', ') || '—'}</dd>
        <dt>Nền tảng</dt><dd>{app.platforms.map((p) => PLATFORM_LABELS[p]).join(', ')}</dd>
        <dt>Phương thức cài</dt><dd>{METHOD_LABELS[app.install.method]}{app.install.packageId ? <> — <code>{app.install.packageId}</code></> : null}</dd>
        <dt>Cần quyền quản trị</dt><dd>{yesNo(app.install.requiresAdmin)}{app.install.requiresAdmin ? ' (Windows sẽ hỏi UAC khi cài)' : ''}</dd>
        <dt>Agent hỗ trợ cài</dt><dd>{isAgentInstallable(app) ? 'Có — qua WinGet (beta, chờ kiểm thử trên Windows sạch)' : 'Không — lưu trong Profile để tham khảo/cài thủ công'}</dd>
        <dt>Có bản portable</dt><dd>{yesNo(app.capabilities?.portable)}</dd>
        <dt>Cần tài khoản</dt><dd>{yesNo(app.requiresAccount)}</dd>
        <dt>Ngày xác minh metadata</dt><dd>{app.metadata.verifiedAt} ({app.metadata.verificationSource})</dd>
      </dl>
      {alts.length > 0 && (
        <div className="card">
          <h3>Lựa chọn thay thế (chỉ gợi ý — bạn quyết định)</h3>
          <ul>{alts.map((a) => <li key={a!.appId}><Link href={`/library/${a!.appId}/`}>{a!.name}</Link> — {LICENSE_LABELS[a!.license.type]}</li>)}</ul>
        </div>
      )}
    </section>
  );
}
