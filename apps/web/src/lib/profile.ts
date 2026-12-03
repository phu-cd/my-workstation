import { validateProfile } from '@my-workstation/profile-schema';
import { getApp, isAgentInstallable, type Occupation, type ResourceType } from './catalog';
import { normalize } from './filters';

export const SCHEMA_VERSION = '1.0' as const;

/** Profile Schema 1.0 (packages/profile-schema/profile.schema.json). Stored as-is in the browser. */
export interface ProfileItem {
  appId: string;
  resourceType: ResourceType;
  selected: boolean;
  install: boolean;
  options: Record<string, never>;
}
export interface Profile {
  schemaVersion: typeof SCHEMA_VERSION;
  profileId: string;
  name: string;
  description?: string;
  createdAt: string;
  updatedAt: string;
  occupations?: Occupation[];
  tier?: 'essential' | 'professional' | 'advanced';
  platform: { os: 'windows'; architecture: ('x64' | 'arm64')[] };
  items: ProfileItem[];
}

const randomSuffix = () => {
  const bytes = new Uint8Array(4);
  globalThis.crypto.getRandomValues(bytes);
  return Array.from(bytes, (b) => b.toString(36).padStart(2, '0')).join('').slice(0, 6);
};

export function makeProfileId(name: string): string {
  const slug = normalize(name).replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 40) || 'profile';
  const id = `${slug}-${randomSuffix()}`;
  return /^[a-z0-9]/.test(id) ? id : `p${id}`;
}

/** Build an item from the trusted catalog. install defaults to true only when the Agent can install it. */
export function makeItem(appId: string, install?: boolean): ProfileItem | null {
  const app = getApp(appId);
  if (!app) return null;
  const installable = isAgentInstallable(app);
  return { appId, resourceType: app.resourceType, selected: true, install: installable ? install ?? true : false, options: {} };
}

export function createProfile(input: { name: string; description?: string; appIds: string[]; occupations?: Occupation[]; now?: Date }): Profile {
  const now = (input.now ?? new Date()).toISOString();
  const items = dedupe(input.appIds).map((id) => makeItem(id)).filter((x): x is ProfileItem => x !== null);
  const p: Profile = {
    schemaVersion: SCHEMA_VERSION,
    profileId: makeProfileId(input.name),
    name: input.name.trim() || 'Profile chưa đặt tên',
    createdAt: now,
    updatedAt: now,
    platform: { os: 'windows', architecture: ['x64'] },
    items,
  };
  if (input.description?.trim()) p.description = input.description.trim().slice(0, 500);
  if (input.occupations?.length) p.occupations = input.occupations;
  return p;
}

const dedupe = (ids: string[]) => [...new Set(ids)];

export function addApp(p: Profile, appId: string, now = new Date()): Profile {
  if (p.items.some((i) => i.appId === appId)) return p;
  const item = makeItem(appId);
  if (!item) return p;
  return { ...p, items: [...p.items, item], updatedAt: now.toISOString() };
}
export function removeApp(p: Profile, appId: string, now = new Date()): Profile {
  return { ...p, items: p.items.filter((i) => i.appId !== appId), updatedAt: now.toISOString() };
}
export function setInstall(p: Profile, appId: string, install: boolean, now = new Date()): Profile {
  return {
    ...p,
    updatedAt: now.toISOString(),
    items: p.items.map((i) => {
      if (i.appId !== appId) return i;
      const app = getApp(appId);
      return { ...i, install: app && isAgentInstallable(app) ? install : false };
    }),
  };
}
export function rename(p: Profile, name: string, description: string | undefined, now = new Date()): Profile {
  const next: Profile = { ...p, name: name.trim().slice(0, 100) || p.name, updatedAt: now.toISOString() };
  if (description?.trim()) next.description = description.trim().slice(0, 500);
  else delete next.description;
  return next;
}
export function duplicateProfile(p: Profile, now = new Date()): Profile {
  const name = `${p.name} (bản sao)`.slice(0, 100);
  return { ...structuredClone(p), name, profileId: makeProfileId(name), createdAt: now.toISOString(), updatedAt: now.toISOString() };
}

/** Canonical export: only Schema 1.0 fields, stable key order, validated before download. */
export function toExportObject(p: Profile): Profile {
  const out: Profile = {
    schemaVersion: SCHEMA_VERSION,
    profileId: p.profileId,
    name: p.name,
    ...(p.description ? { description: p.description } : {}),
    createdAt: p.createdAt,
    updatedAt: p.updatedAt,
    ...(p.occupations?.length ? { occupations: p.occupations } : {}),
    ...(p.tier ? { tier: p.tier } : {}),
    platform: { os: 'windows', architecture: [...p.platform.architecture] },
    items: p.items.map((i) => ({ appId: i.appId, resourceType: i.resourceType, selected: i.selected, install: i.install, options: {} })),
  };
  return out;
}

export function exportProfileJson(p: Profile): { ok: true; json: string; fileName: string } | { ok: false; errors: { path: string; message: string }[] } {
  const obj = toExportObject(p);
  const r = validateProfile(obj);
  if (!r.valid) return { ok: false, errors: r.errors };
  return { ok: true, json: JSON.stringify(obj, null, 2) + '\n', fileName: `${obj.profileId}.mwprofile.json` };
}

/** Import a profile JSON file (e.g. a backup). Returns validation errors instead of throwing. */
export function parseProfileJson(text: string): { ok: true; profile: Profile } | { ok: false; errors: { path: string; message: string }[] } {
  let data: unknown;
  try { data = JSON.parse(text); } catch (e) { return { ok: false, errors: [{ path: '', message: `JSON không hợp lệ: ${(e as Error).message}` }] }; }
  const r = validateProfile(data);
  if (!r.valid) return { ok: false, errors: r.errors };
  return { ok: true, profile: data as Profile };
}

export function profileStats(p: Profile) {
  const install = p.items.filter((i) => i.install).length;
  return { total: p.items.length, install, reference: p.items.length - install };
}
