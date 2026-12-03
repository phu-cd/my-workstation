import { Suspense } from 'react';
import { LibraryView } from './LibraryView';

export default function LibraryPage() {
  return (
    <Suspense fallback={<p>Đang tải…</p>}>
      <LibraryView />
    </Suspense>
  );
}
