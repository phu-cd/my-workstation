'use client';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { useAppState } from '@/components/AppState';
import { getApp, isAgentInstallable, LICENSE_LABELS, RESOURCE_LABELS } from '@/lib/catalog';
import { createProfile } from '@/lib/profile';

export default function NewProfilePage() {
  const { ready, selection, toggle, saveProfile, clearSelection } = useAppState();
  const router = useRouter();
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [error, setError] = useState<string | null>(null);
  const apps = selection.map(getApp).filter((a) => !!a);

  function onCreate() {
    if (!name.trim()) { setError('Hãy đặt tên cho Profile.'); return; }
    const p = createProfile({ name, description, appIds: selection });
    saveProfile(p);
    clearSelection();
    router.push(`/profiles/edit/?id=${encodeURIComponent(p.profileId)}&created=1`);
  }

  return (
    <section>
      <h1>Tạo Profile</h1>
      <div className="form">
        <label>Tên Profile *<input value={name} maxLength={100} onChange={(e) => setName(e.target.value)} data-testid="profile-name" placeholder="vd: Máy văn phòng 2026" /></label>
        <label>Mô tả<textarea value={description} maxLength={500} onChange={(e) => setDescription(e.target.value)} data-testid="profile-description" /></label>
      </div>
      <h2>Ứng dụng đã chọn ({ready ? apps.length : 0})</h2>
      {apps.length === 0 ? (
        <div className="empty">Chưa chọn ứng dụng nào. <Link href="/library/">Mở thư viện</Link> để chọn — hoặc tạo Profile rỗng rồi thêm sau.</div>
      ) : (
        <ul className="item-list">
          {apps.map((a) => (
            <li key={a!.appId}>
              <span className="grow"><b>{a!.name}</b> <span className="muted small">{RESOURCE_LABELS[a!.resourceType]} · {LICENSE_LABELS[a!.license.type]}</span></span>
              <span className={`badge ${isAgentInstallable(a!) ? 'agent-yes' : 'agent-no'}`}>{isAgentInstallable(a!) ? 'Agent sẽ cài' : 'Chỉ lưu tham khảo'}</span>
              <button type="button" className="linklike" onClick={() => toggle(a!.appId)}>Bỏ</button>
            </li>
          ))}
        </ul>
      )}
      {error && <p className="error" role="alert">{error}</p>}
      <button type="button" className="btn btn-primary btn-lg" onClick={onCreate} data-testid="create-profile">Tạo và lưu Profile</button>
    </section>
  );
}
