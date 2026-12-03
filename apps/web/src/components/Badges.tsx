import { isAgentInstallable, LICENSE_LABELS, PLATFORM_LABELS, RESOURCE_LABELS, type CatalogApp } from '@/lib/catalog';

export function LicenseBadge({ app }: { app: CatalogApp }) {
  return <span className={`badge lic-${app.license.type}`} title={app.license.licenseName}>{LICENSE_LABELS[app.license.type]}</span>;
}
export function AgentBadge({ app }: { app: CatalogApp }) {
  if (isAgentInstallable(app)) {
    return <span className="badge agent-yes" title="Agent cài qua WinGet. Trạng thái: chờ kiểm thử trên Windows sạch">Agent cài được (beta)</span>;
  }
  const why = app.resourceType === 'web_service' ? 'Chỉ lưu bookmark' : app.resourceType === 'chrome_extension' ? 'Cài thủ công từ Chrome Web Store' : 'Agent chưa hỗ trợ — cài thủ công';
  return <span className="badge agent-no">{why}</span>;
}
export function MetaLine({ app }: { app: CatalogApp }) {
  return <span className="muted small">{RESOURCE_LABELS[app.resourceType]} · {app.platforms.map((p) => PLATFORM_LABELS[p]).join(', ')}</span>;
}
