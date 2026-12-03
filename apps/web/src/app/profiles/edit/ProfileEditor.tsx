'use client';
import Link from 'next/link';
import { useSearchParams } from 'next/navigation';
import { useMemo, useState } from 'react';
import { useAppState } from '@/components/AppState';
import { ExportButton } from '@/components/ExportButton';
import { catalogApps, getApp, isAgentInstallable, LICENSE_LABELS, RESOURCE_LABELS } from '@/lib/catalog';
import { matchesQuery } from '@/lib/filters';
import { addApp, profileStats, removeApp, rename, setInstall, toExportObject } from '@/lib/profile';

export function ProfileEditor() {
  const params = useSearchParams();
  const id = params.get('id') ?? '';
  const justCreated = params.get('created') === '1';
  const { ready, getProfile, saveProfile } = useAppState();
  const profile = getProfile(id);
  const [query, setQuery] = useState('');
  const [showPreview, setShowPreview] = useState(false);
  const [editingMeta, setEditingMeta] = useState(false);
  const [name, setName] = useState('');
  const [desc, setDesc] = useState('');

  const candidates = useMemo(() => {
    if (!profile || !query.trim()) return [];
    const have = new Set(profile.items.map((i) => i.appId));
    return catalogApps.filter((a) => !have.has(a.appId) && matchesQuery(a, query)).slice(0, 8);
  }, [profile, query]);

  if (!ready) return <p>Đang tải…</p>;
  if (!profile) return <div className="empty">Không tìm thấy Profile “{id}” trên trình duyệt này. <Link href="/profiles/">Về danh sách Profile</Link></div>;

  const s = profileStats(profile);
  const manual = profile.items.filter((i) => !i.install);

  return (
    <section>
      <p><Link href="/profiles/">← Danh sách Profile</Link></p>
      {justCreated && <p className="info" role="status" data-testid="created-msg">Đã lưu Profile trên trình duyệt. Nhớ <b>Xuất JSON</b> để nạp vào Agent và để sao lưu.</p>}
      {editingMeta ? (
        <div className="form card">
          <label>Tên<input value={name} maxLength={100} onChange={(e) => setName(e.target.value)} data-testid="rename-input" /></label>
          <label>Mô tả<textarea value={desc} maxLength={500} onChange={(e) => setDesc(e.target.value)} /></label>
          <div className="row gap">
            <button type="button" className="btn btn-primary" data-testid="rename-save" onClick={() => { saveProfile(rename(profile, name, desc)); setEditingMeta(false); }}>Lưu</button>
            <button type="button" className="btn" onClick={() => setEditingMeta(false)}>Hủy</button>
          </div>
        </div>
      ) : (
        <div className="row space">
          <div>
            <h1 data-testid="profile-title">{profile.name}</h1>
            {profile.description && <p className="muted">{profile.description}</p>}
            <p className="muted small">ID: <code>{profile.profileId}</code> · Schema {profile.schemaVersion} · {s.total} mục, {s.install} cài bằng Agent</p>
          </div>
          <div className="row gap">
            <button type="button" className="btn" data-testid="rename" onClick={() => { setName(profile.name); setDesc(profile.description ?? ''); setEditingMeta(true); }}>Đổi tên / mô tả</button>
            <button type="button" className="btn" data-testid="preview" onClick={() => setShowPreview((v) => !v)}>{showPreview ? 'Ẩn xem trước' : 'Xem trước JSON'}</button>
            <ExportButton profile={profile} primary />
          </div>
        </div>
      )}

      {showPreview && <pre className="json-preview" data-testid="json-preview">{JSON.stringify(toExportObject(profile), null, 2)}</pre>}

      <h2>Ứng dụng trong Profile</h2>
      {profile.items.length === 0 ? <div className="empty" data-testid="empty-profile">Profile rỗng — thêm ứng dụng bên dưới.</div> : (
        <ul className="item-list" data-testid="item-list">
          {profile.items.map((i) => {
            const app = getApp(i.appId);
            const installable = app ? isAgentInstallable(app) : false;
            return (
              <li key={i.appId} data-testid={`item-${i.appId}`}>
                <span className="grow">
                  <b>{app ? <Link href={`/library/${i.appId}/`}>{app.name}</Link> : i.appId}</b>{' '}
                  <span className="muted small">{app ? `${RESOURCE_LABELS[app.resourceType]} · ${LICENSE_LABELS[app.license.type]}${app.install.requiresAdmin ? ' · cần quyền admin' : ''}` : 'Không còn trong catalog'}</span>
                </span>
                {installable ? (
                  <label className="small"><input type="checkbox" checked={i.install} onChange={(e) => saveProfile(setInstall(profile, i.appId, e.target.checked))} data-testid={`install-${i.appId}`} /> Agent cài</label>
                ) : <span className="badge agent-no">Chỉ tham khảo</span>}
                <button type="button" className="linklike" data-testid={`remove-${i.appId}`} onClick={() => saveProfile(removeApp(profile, i.appId))}>Bỏ</button>
              </li>
            );
          })}
        </ul>
      )}

      <div className="card">
        <h3>Thêm ứng dụng</h3>
        <input className="search" type="search" placeholder="Tìm để thêm…" value={query} onChange={(e) => setQuery(e.target.value)} data-testid="add-search" />
        {candidates.length > 0 && (
          <ul className="item-list">
            {candidates.map((a) => (
              <li key={a.appId}>
                <span className="grow"><b>{a.name}</b> <span className="muted small">{LICENSE_LABELS[a.license.type]}</span></span>
                <button type="button" className="btn" data-testid={`add-${a.appId}`} onClick={() => saveProfile(addApp(profile, a.appId))}>Thêm</button>
              </li>
            ))}
          </ul>
        )}
      </div>

      {manual.length > 0 && (
        <div className="card">
          <h3>Cài thủ công / tham khảo ({manual.length})</h3>
          <p className="muted small">Agent M1 không tự cài các mục này. Mở trang chính thức để cài hoặc dùng.</p>
          <ul>{manual.map((i) => { const a = getApp(i.appId); return a ? <li key={i.appId}><a href={a.links.chromeWebStore ?? a.links.officialWebsite} target="_blank" rel="noopener noreferrer">{a.name}</a></li> : null; })}</ul>
        </div>
      )}
      <p><Link href="/download/">Tiếp theo: tải Windows Agent và nạp Profile →</Link></p>
    </section>
  );
}
