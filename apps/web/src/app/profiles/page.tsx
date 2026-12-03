'use client';
import Link from 'next/link';
import { useRef, useState } from 'react';
import { useAppState } from '@/components/AppState';
import { ExportButton } from '@/components/ExportButton';
import { duplicateProfile, makeProfileId, parseProfileJson, profileStats } from '@/lib/profile';

export default function ProfilesPage() {
  const { ready, profiles, saveProfile, removeProfile } = useAppState();
  const [confirmId, setConfirmId] = useState<string | null>(null);
  const [importMsg, setImportMsg] = useState<string | null>(null);
  const fileRef = useRef<HTMLInputElement>(null);

  async function onImport(file: File) {
    if (file.size > 1_000_000) { setImportMsg('Tệp quá lớn (tối đa 1 MB).'); return; }
    const r = parseProfileJson(await file.text());
    if (!r.ok) { setImportMsg(`Không nhập được: ${r.errors.map((e) => `${e.path || '(gốc)'} ${e.message}`).join('; ')}`); return; }
    const p = r.profile;
    const exists = profiles.some((x) => x.profileId === p.profileId);
    saveProfile(exists ? { ...p, profileId: makeProfileId(p.name) } : p);
    setImportMsg(`Đã nhập "${p.name}".`);
  }

  return (
    <section>
      <div className="row space">
        <h1>Profile trên thiết bị này</h1>
        <div className="row gap">
          <Link className="btn btn-primary" href="/profiles/new/" data-testid="new-profile">Tạo Profile mới</Link>
          <button type="button" className="btn" onClick={() => fileRef.current?.click()}>Nhập JSON</button>
          <input ref={fileRef} type="file" accept="application/json,.json" hidden data-testid="import-file"
            onChange={(e) => { const f = e.target.files?.[0]; if (f) void onImport(f); e.target.value = ''; }} />
        </div>
      </div>
      <p className="warn">Profile chỉ được lưu trong trình duyệt này. Xóa dữ liệu trình duyệt sẽ làm mất Profile — hãy <b>Xuất JSON</b> để sao lưu.</p>
      {importMsg && <p className="info" role="status">{importMsg}</p>}
      {!ready ? <p>Đang tải…</p> : profiles.length === 0 ? (
        <div className="empty" data-testid="no-profiles">Chưa có Profile nào. <Link href="/library/">Chọn ứng dụng</Link> rồi tạo Profile.</div>
      ) : (
        <div className="grid cards">
          {profiles.map((p) => {
            const s = profileStats(p);
            return (
              <article key={p.profileId} className="card" data-testid={`profile-${p.profileId}`}>
                <h3><Link href={`/profiles/edit/?id=${encodeURIComponent(p.profileId)}`}>{p.name}</Link></h3>
                {p.description && <p className="desc">{p.description}</p>}
                <p className="muted small">{s.total} mục · {s.install} sẽ cài bằng Agent · cập nhật {new Date(p.updatedAt).toLocaleString('vi-VN')}</p>
                <div className="row gap wrap">
                  <Link className="btn" href={`/profiles/edit/?id=${encodeURIComponent(p.profileId)}`}>Sửa</Link>
                  <ExportButton profile={p} />
                  <button type="button" className="btn" data-testid={`duplicate-${p.profileId}`} onClick={() => saveProfile(duplicateProfile(p))}>Nhân bản</button>
                  {confirmId === p.profileId ? (
                    <span className="confirm" role="alertdialog">
                      Xóa “{p.name}”? <button type="button" className="btn btn-danger" data-testid="confirm-delete" onClick={() => { removeProfile(p.profileId); setConfirmId(null); }}>Xóa</button>
                      <button type="button" className="btn" onClick={() => setConfirmId(null)}>Hủy</button>
                    </span>
                  ) : (
                    <button type="button" className="btn btn-danger-outline" data-testid={`delete-${p.profileId}`} onClick={() => setConfirmId(p.profileId)}>Xóa</button>
                  )}
                </div>
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
}
