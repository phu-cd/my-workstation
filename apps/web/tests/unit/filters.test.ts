import { describe, expect, it } from 'vitest';
import { catalogApps, getApp, type CatalogApp } from '@/lib/catalog';
import { emptyFilters, filterApps, matchesQuery, normalize } from '@/lib/filters';

const f = (over: Partial<ReturnType<typeof emptyFilters>>) => ({ ...emptyFilters(), ...over });

describe('search', () => {
  it('is case-insensitive', () => {
    const a = filterApps(catalogApps, f({ query: 'NOTEPAD' })).map((x) => x.appId);
    const b = filterApps(catalogApps, f({ query: 'notepad' })).map((x) => x.appId);
    expect(a).toEqual(b);
    expect(a).toContain('notepadplusplus');
  });
  it('is diacritic-insensitive for Vietnamese', () => {
    expect(normalize('Giải Nén Đĩa')).toBe('giai nen dia');
    expect(filterApps(catalogApps, f({ query: 'giai nen' })).map((x) => x.appId)).toContain('7zip');
  });
  it('matches publisher and appId, multi-token AND', () => {
    expect(matchesQuery(getApp('vscode')!, 'microsoft code')).toBe(true);
    expect(matchesQuery(getApp('vscode')!, 'microsoft zzz')).toBe(false);
  });
  it('empty query returns everything', () => {
    expect(filterApps(catalogApps, emptyFilters())).toHaveLength(catalogApps.length);
  });
});

describe('filters', () => {
  it('license filter supports all five types', () => {
    for (const t of ['free', 'open_source', 'freemium', 'paid', 'trial'] as const) {
      const r = filterApps(catalogApps, f({ licenses: [t] }));
      expect(r.length, t).toBeGreaterThan(0);
      expect(r.every((a) => a.license.type === t)).toBe(true);
    }
  });
  it('filters combine (AND across groups, OR within a group)', () => {
    const r = filterApps(catalogApps, f({ licenses: ['open_source', 'free'], resourceTypes: ['desktop_app'], platforms: ['windows'], occupations: ['it'] }));
    expect(r.length).toBeGreaterThan(0);
    expect(r.every((a) => ['open_source', 'free'].includes(a.license.type) && a.resourceType === 'desktop_app' && a.platforms.includes('windows') && a.occupations.includes('it'))).toBe(true);
  });
  it('agent-supported, portable, admin filters', () => {
    expect(filterApps(catalogApps, f({ agentSupportedOnly: true })).map((a) => a.appId).sort()).toEqual(['7zip', 'everything', 'git', 'notepadplusplus', 'powertoys', 'sharex', 'vlc', 'vscode']);
    expect(filterApps(catalogApps, f({ portableOnly: true })).every((a) => a.capabilities?.portable)).toBe(true);
    expect(filterApps(catalogApps, f({ admin: 'no' })).some((a) => a.install.requiresAdmin)).toBe(false);
  });
  it('free-first ordering keeps paid apps visible', () => {
    const r = filterApps(catalogApps, f({ occupations: ['graphics'] }));
    const paidIdx = r.findIndex((a) => a.license.type === 'paid');
    const lastFree = r.map((a) => a.license.type).lastIndexOf('free');
    expect(paidIdx).toBeGreaterThan(lastFree);
  });
  it('handles catalog entries missing optional fields', () => {
    const minimal: CatalogApp = { appId: 'x', name: 'X', description: '', resourceType: 'desktop_app', category: ['utility'], occupations: [], license: { type: 'free' }, platforms: ['windows'], install: { supportedByAgent: false, method: 'manual' }, links: { officialWebsite: 'https://x' }, metadata: { verifiedAt: '2026-01-01' } };
    expect(filterApps([minimal], f({ portableOnly: false, admin: 'no', query: 'x' }))).toHaveLength(1);
    expect(filterApps([minimal], f({ portableOnly: true }))).toHaveLength(0);
  });
});
