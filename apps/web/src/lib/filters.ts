import type { CatalogApp, InstallMethod, LicenseType, Occupation, Platform, ResourceType } from './catalog';

export interface LibraryFilters {
  query: string;
  resourceTypes: ResourceType[];
  categories: string[];
  occupations: Occupation[];
  licenses: LicenseType[];
  platforms: Platform[];
  methods: InstallMethod[];
  agentSupportedOnly: boolean;
  portableOnly: boolean;
  /** 'any' | 'no' (does not need admin) | 'yes' */
  admin: 'any' | 'no' | 'yes';
}

export const emptyFilters = (): LibraryFilters => ({
  query: '', resourceTypes: [], categories: [], occupations: [], licenses: [], platforms: [], methods: [],
  agentSupportedOnly: false, portableOnly: false, admin: 'any',
});

/** Lowercase + strip Vietnamese diacritics so "giai nen" matches "giải nén". */
export const normalize = (s: string) =>
  s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase().trim();

const anyOf = <T>(wanted: T[], have: T[]) => wanted.length === 0 || wanted.some((w) => have.includes(w));

export function matchesQuery(app: CatalogApp, query: string): boolean {
  const q = normalize(query);
  if (!q) return true;
  const hay = normalize([app.name, app.appId, app.publisher ?? '', app.description, ...app.category].join(' '));
  return q.split(/\s+/).every((tok) => hay.includes(tok));
}

export function matchesFilters(app: CatalogApp, f: LibraryFilters): boolean {
  if (!matchesQuery(app, f.query)) return false;
  if (!anyOf(f.resourceTypes, [app.resourceType])) return false;
  if (!anyOf(f.categories, app.category)) return false;
  if (!anyOf(f.occupations, app.occupations ?? [])) return false;
  if (!anyOf(f.licenses, [app.license.type])) return false;
  if (!anyOf(f.platforms, app.platforms)) return false;
  if (!anyOf(f.methods, [app.install.method])) return false;
  if (f.agentSupportedOnly && !app.install.supportedByAgent) return false;
  if (f.portableOnly && !app.capabilities?.portable) return false;
  if (f.admin === 'no' && app.install.requiresAdmin === true) return false;
  if (f.admin === 'yes' && app.install.requiresAdmin !== true) return false;
  return true;
}

const LICENSE_ORDER: Record<LicenseType, number> = { open_source: 0, free: 1, freemium: 2, trial: 3, paid: 4 };

/** Free-first ordering (spec §5.4), then agent-supported, then name. Paid apps are never hidden. */
export function sortFreeFirst(apps: CatalogApp[]): CatalogApp[] {
  return [...apps].sort((a, b) =>
    LICENSE_ORDER[a.license.type] - LICENSE_ORDER[b.license.type] ||
    Number(b.install.supportedByAgent) - Number(a.install.supportedByAgent) ||
    a.name.localeCompare(b.name));
}

export function filterApps(apps: CatalogApp[], f: LibraryFilters): CatalogApp[] {
  return sortFreeFirst(apps.filter((a) => matchesFilters(a, f)));
}

export function facetValues(apps: CatalogApp[]) {
  const uniq = <T>(xs: T[]) => [...new Set(xs)].sort() as T[];
  return {
    categories: uniq(apps.flatMap((a) => a.category)),
    platforms: uniq(apps.flatMap((a) => a.platforms)),
    methods: uniq(apps.map((a) => a.install.method)),
  };
}
