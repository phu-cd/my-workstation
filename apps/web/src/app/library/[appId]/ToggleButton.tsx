'use client';
import { useAppState } from '@/components/AppState';

export function ToggleButton({ appId }: { appId: string }) {
  const { selection, toggle } = useAppState();
  const on = selection.includes(appId);
  return (
    <button type="button" className={`btn ${on ? '' : 'btn-primary'}`} onClick={() => toggle(appId)} aria-pressed={on} data-testid="detail-toggle">
      {on ? 'Bỏ khỏi Profile' : 'Thêm vào Profile'}
    </button>
  );
}
