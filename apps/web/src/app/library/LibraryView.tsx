'use client';
import { useMemo, useState } from 'react';
import { useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { catalogApps, categoryLabel, LICENSE_LABELS, METHOD_LABELS, OCCUPATION_LABELS, PLATFORM_LABELS, RESOURCE_LABELS, type LicenseType, type Occupation, type ResourceType } from '@/lib/catalog';
import { emptyFilters, facetValues, filterApps, type LibraryFilters } from '@/lib/filters';
import { AppCard } from '@/components/AppCard';
import { useAppState } from '@/components/AppState';

function Chips<T extends string>({ name, options, labels, value, onChange }: { name: string; options: T[]; labels: Record<string, string> | ((v: T) => string); value: T[]; onChange: (v: T[]) => void }) {
  const label = (o: T) => (typeof labels === 'function' ? labels(o) : labels[o] ?? o);
  return (
    <fieldset className="chips" data-testid={`filter-${name}`}>
      <legend>{name}</legend>
      {options.map((o) => {
        const on = value.includes(o);
        return (
          <button key={o} type="button" className={`chip ${on ? 'on' : ''}`} aria-pressed={on} data-value={o}
            onClick={() => onChange(on ? value.filter((x) => x !== o) : [...value, o])}>{label(o)}</button>
        );
      })}
    </fieldset>
  );
}

export function LibraryView() {
  const params = useSearchParams();
  const initialOcc = params.get('occupation') as Occupation | null;
  const [f, setF] = useState<LibraryFilters>(() => ({ ...emptyFilters(), occupations: initialOcc && initialOcc in OCCUPATION_LABELS ? [initialOcc] : [] }));
  const [showMore, setShowMore] = useState(false);
  const { selection, clearSelection } = useAppState();
  const facets = useMemo(() => facetValues(catalogApps), []);
  const results = useMemo(() => filterApps(catalogApps, f), [f]);
  const set = <K extends keyof LibraryFilters>(k: K) => (v: LibraryFilters[K]) => setF((cur) => ({ ...cur, [k]: v }));
  const activeCount = Object.entries(f).filter(([k, v]) => k !== 'query' && (Array.isArray(v) ? v.length : v && v !== 'any')).length;

  return (
    <section>
      <div className="row space">
        <h1>Software Library</h1>
        <span className="muted">Đang chọn <b data-testid="selected-count">{selection.length}</b> mục {selection.length > 0 && <><Link href="/profiles/new/">Xem &amp; tạo Profile</Link> · <button className="linklike" type="button" onClick={clearSelection}>Bỏ chọn tất cả</button></>}</span>
      </div>
      <input className="search" type="search" placeholder="Tìm ứng dụng, nhà phát hành, mô tả… (vd: pdf, giải nén, vscode)" value={f.query}
        onChange={(e) => set('query')(e.target.value)} aria-label="Tìm kiếm" data-testid="search" autoFocus />
      <div className="filters">
        <Chips name="Loại" options={Object.keys(RESOURCE_LABELS) as ResourceType[]} labels={RESOURCE_LABELS} value={f.resourceTypes} onChange={set('resourceTypes')} />
        <Chips name="Giấy phép" options={Object.keys(LICENSE_LABELS) as LicenseType[]} labels={LICENSE_LABELS} value={f.licenses} onChange={set('licenses')} />
        <Chips name="Nền tảng" options={facets.platforms} labels={PLATFORM_LABELS} value={f.platforms} onChange={set('platforms')} />
        <Chips name="Nhóm nghề" options={Object.keys(OCCUPATION_LABELS) as Occupation[]} labels={OCCUPATION_LABELS} value={f.occupations} onChange={set('occupations')} />
        <button type="button" className="linklike" onClick={() => setShowMore((s) => !s)} data-testid="more-filters">{showMore ? 'Ẩn bớt bộ lọc' : 'Thêm bộ lọc (danh mục, cách cài, quyền admin…)'}</button>
        {showMore && (
          <>
            <Chips name="Danh mục" options={facets.categories} labels={categoryLabel} value={f.categories} onChange={set('categories')} />
            <Chips name="Cách cài" options={facets.methods} labels={METHOD_LABELS} value={f.methods} onChange={set('methods')} />
            <fieldset className="chips">
              <legend>Khác</legend>
              <label><input type="checkbox" checked={f.agentSupportedOnly} onChange={(e) => set('agentSupportedOnly')(e.target.checked)} data-testid="agent-only" /> Agent cài tự động</label>
              <label><input type="checkbox" checked={f.portableOnly} onChange={(e) => set('portableOnly')(e.target.checked)} /> Có bản portable</label>
              <label>Quyền admin: <select value={f.admin} onChange={(e) => set('admin')(e.target.value as LibraryFilters['admin'])}>
                <option value="any">Bất kỳ</option><option value="no">Không cần</option><option value="yes">Cần</option></select></label>
            </fieldset>
          </>
        )}
        {(activeCount > 0 || f.query) && <button type="button" className="linklike" onClick={() => setF(emptyFilters())} data-testid="reset-filters">Xóa bộ lọc</button>}
      </div>
      <p className="muted" data-testid="result-count">{results.length} kết quả · ưu tiên miễn phí/mã nguồn mở trước, ứng dụng trả phí vẫn được liệt kê.</p>
      {results.length === 0 ? (
        <div className="empty" data-testid="empty">Không tìm thấy ứng dụng phù hợp. Thử từ khóa khác hoặc xóa bộ lọc.</div>
      ) : (
        <div className="grid cards">{results.map((a) => <AppCard key={a.appId} app={a} />)}</div>
      )}
    </section>
  );
}
