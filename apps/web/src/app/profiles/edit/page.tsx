import { Suspense } from 'react';
import { ProfileEditor } from './ProfileEditor';

export default function EditProfilePage() {
  return <Suspense fallback={<p>Đang tải…</p>}><ProfileEditor /></Suspense>;
}
