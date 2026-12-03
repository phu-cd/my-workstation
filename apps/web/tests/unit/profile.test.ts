import { describe, expect, it } from 'vitest';
import fs from 'node:fs';
import path from 'node:path';
import { validateProfile } from '@my-workstation/profile-schema';
import { addApp, createProfile, duplicateProfile, exportProfileJson, makeProfileId, parseProfileJson, removeApp, rename, setInstall } from '@/lib/profile';
import { LocalProfileRepository, MemoryStore, readSelection, toggleSelection, writeSelection } from '@/lib/storage';

const now = new Date('2026-12-03T04:00:00.000Z');

describe('profile model', () => {
  it('creates a Schema 1.0 profile from selected apps, deduped', () => {
    const p = createProfile({ name: 'Máy Văn Phòng', appIds: ['7zip', 'vlc', '7zip', 'figma', 'photopea', 'nope'], now });
    expect(p.schemaVersion).toBe('1.0');
    expect(p.profileId).toMatch(/^may-van-phong-[a-z0-9]+$/);
    expect(p.items.map((i) => i.appId)).toEqual(['7zip', 'vlc', 'figma', 'photopea']);
    expect(p.items.find((i) => i.appId === '7zip')!.install).toBe(true);
    expect(p.items.find((i) => i.appId === 'figma')!.install).toBe(false); // not agent-supported
    expect(p.items.find((i) => i.appId === 'photopea')!.resourceType).toBe('web_service');
    expect(validateProfile(p).valid).toBe(true);
  });
  it('profile ids are schema-safe for weird names', () => {
    for (const n of ['', '   ', '!!!', 'Đồ họa 3D', '-x-', 'a'.repeat(200)]) expect(makeProfileId(n)).toMatch(/^[a-z0-9][a-z0-9-]{2,63}$/);
  });
  it('add/remove keeps other selections', () => {
    let p = createProfile({ name: 'T', appIds: ['7zip', 'vlc'], now });
    p = addApp(p, 'git', now);
    p = addApp(p, 'git', now);
    p = removeApp(p, 'vlc', now);
    expect(p.items.map((i) => i.appId)).toEqual(['7zip', 'git']);
  });
  it('cannot force install=true on non-installable items', () => {
    let p = createProfile({ name: 'T', appIds: ['photoshop'], now });
    p = setInstall(p, 'photoshop', true, now);
    expect(p.items[0].install).toBe(false);
  });
  it('rename + duplicate', () => {
    const p = rename(createProfile({ name: 'A', appIds: ['7zip'], now }), 'B', 'desc', now);
    expect(p.name).toBe('B');
    const d = duplicateProfile(p, now);
    expect(d.profileId).not.toBe(p.profileId);
    expect(d.items).toEqual(p.items);
    expect(d.name).toContain('bản sao');
  });
  it('export produces schema-valid JSON and round-trips through import', () => {
    const p = createProfile({ name: 'Export test', description: 'mô tả', appIds: ['7zip', 'vscode', 'ext-dark-reader'], now });
    const r = exportProfileJson(p);
    expect(r.ok).toBe(true);
    if (!r.ok) return;
    expect(r.fileName).toMatch(/\.mwprofile\.json$/);
    const back = parseProfileJson(r.json);
    expect(back.ok && back.profile).toEqual(JSON.parse(r.json));
  });
  it('empty profile exports fine', () => {
    const r = exportProfileJson(createProfile({ name: 'Empty', appIds: [], now }));
    expect(r.ok).toBe(true);
  });
  it('export refuses tampered profiles (no command injection path)', () => {
    const p = createProfile({ name: 'X', appIds: ['7zip'], now }) as unknown as Record<string, unknown>;
    (p.items as Record<string, unknown>[])[0].installerCommand = 'calc.exe';
    const r = exportProfileJson(p as never);
    // toExportObject strips unknown fields: output is clean and valid
    expect(r.ok).toBe(true);
    if (r.ok) expect(r.json).not.toContain('installerCommand');
  });
  it('import rejects malformed and unsupported versions with field-level errors', () => {
    expect(parseProfileJson('{').ok).toBe(false);
    const r = parseProfileJson(JSON.stringify({ ...createProfile({ name: 'X', appIds: [], now }), schemaVersion: '9.9' }));
    expect(r.ok).toBe(false);
    if (!r.ok) expect(r.errors[0].path).toBe('/schemaVersion');
  });
});

describe('local storage repository', () => {
  it('persists and reloads exactly', () => {
    const store = new MemoryStore();
    const p = createProfile({ name: 'Persist', appIds: ['7zip', 'git'], now });
    new LocalProfileRepository(store).save(p);
    expect(new LocalProfileRepository(store).get(p.profileId)).toEqual(p);
  });
  it('lists, duplicates, deletes', () => {
    const repo = new LocalProfileRepository(new MemoryStore());
    const a = createProfile({ name: 'A', appIds: [], now });
    repo.save(a);
    repo.save(duplicateProfile(a, new Date('2026-12-04T00:00:00Z')));
    expect(repo.list()).toHaveLength(2);
    repo.remove(a.profileId);
    expect(repo.list().map((p) => p.name)).toEqual(['A (bản sao)']);
  });
  it('survives corrupted storage', () => {
    const store = new MemoryStore();
    store.setItem('mw.profiles.v1', '{not json');
    expect(new LocalProfileRepository(store).list()).toEqual([]);
    store.setItem('mw.profiles.v1', JSON.stringify([{ bogus: true }, createProfile({ name: 'ok', appIds: [], now })]));
    expect(new LocalProfileRepository(store).list()).toHaveLength(1);
  });
  it('selection toggling is independent per app', () => {
    const s = new MemoryStore();
    let sel = toggleSelection([], '7zip');
    sel = toggleSelection(sel, 'vlc');
    sel = toggleSelection(sel, '7zip');
    writeSelection(s, sel);
    expect(readSelection(s)).toEqual(['vlc']);
  });
});

describe('web → agent compatibility fixture', () => {
  it('writes the web-generated profile used by the Agent compatibility test', () => {
    const p = createProfile({ name: 'Web export compat', description: 'Generated by apps/web unit test', appIds: ['7zip', 'vlc', 'notepadplusplus', 'figma', 'ext-bitwarden', 'photoshop'], occupations: ['office'], now });
    const r = exportProfileJson({ ...p, profileId: 'web-export-compat' });
    expect(r.ok).toBe(true);
    if (!r.ok) return;
    const out = path.resolve(import.meta.dirname, '../../../../packages/profile-schema/examples/valid/web-export-compat.json');
    fs.writeFileSync(out, r.json);
    expect(validateProfile(JSON.parse(fs.readFileSync(out, 'utf8'))).valid).toBe(true);
  });
});
