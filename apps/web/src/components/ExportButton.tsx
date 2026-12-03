'use client';
import { useState } from 'react';
import { exportProfileJson, type Profile } from '@/lib/profile';
import { downloadText } from '@/lib/download';

export function ExportButton({ profile, primary }: { profile: Profile; primary?: boolean }) {
  const [errors, setErrors] = useState<string[] | null>(null);
  return (
    <>
      <button type="button" className={`btn ${primary ? 'btn-primary' : ''}`} data-testid={`export-${profile.profileId}`}
        onClick={() => {
          const r = exportProfileJson(profile);
          if (r.ok) { setErrors(null); downloadText(r.fileName, r.json); }
          else setErrors(r.errors.map((e) => `${e.path || '(gốc)'}: ${e.message}`));
        }}>Xuất JSON</button>
      {errors && <div className="error" role="alert">Profile không hợp lệ, chưa xuất: {errors.join('; ')}</div>}
    </>
  );
}
