import type { Profile } from './profile';
import { parseProfileJson } from './profile';

/**
 * Storage abstraction (spec §8.1): M1 uses browser localStorage; a later milestone can
 * provide an API-backed implementation with the same interface.
 */
export interface ProfileRepository {
  list(): Profile[];
  get(id: string): Profile | undefined;
  save(p: Profile): void;
  remove(id: string): void;
}

export interface KeyValueStore {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
  removeItem(key: string): void;
}

export const PROFILES_KEY = 'mw.profiles.v1';
export const SELECTION_KEY = 'mw.selection.v1';

export class LocalProfileRepository implements ProfileRepository {
  constructor(private store: KeyValueStore) {}
  private readAll(): Profile[] {
    const raw = this.store.getItem(PROFILES_KEY);
    if (!raw) return [];
    try {
      const arr = JSON.parse(raw);
      if (!Array.isArray(arr)) return [];
      // Drop corrupted entries rather than crash the UI.
      return arr.flatMap((p) => { const r = parseProfileJson(JSON.stringify(p)); return r.ok ? [r.profile] : []; });
    } catch { return []; }
  }
  private writeAll(ps: Profile[]) { this.store.setItem(PROFILES_KEY, JSON.stringify(ps)); }
  list() { return this.readAll().sort((a, b) => b.updatedAt.localeCompare(a.updatedAt)); }
  get(id: string) { return this.readAll().find((p) => p.profileId === id); }
  save(p: Profile) {
    const all = this.readAll().filter((x) => x.profileId !== p.profileId);
    this.writeAll([...all, p]);
  }
  remove(id: string) { this.writeAll(this.readAll().filter((p) => p.profileId !== id)); }
}

export class MemoryStore implements KeyValueStore {
  private m = new Map<string, string>();
  getItem(k: string) { return this.m.get(k) ?? null; }
  setItem(k: string, v: string) { this.m.set(k, v); }
  removeItem(k: string) { this.m.delete(k); }
}

/** Selection (cart) of appIds used to start a new Profile. */
export function readSelection(store: KeyValueStore): string[] {
  try {
    const v = JSON.parse(store.getItem(SELECTION_KEY) ?? '[]');
    return Array.isArray(v) ? [...new Set(v.filter((x) => typeof x === 'string'))] : [];
  } catch { return []; }
}
export function writeSelection(store: KeyValueStore, ids: string[]) {
  store.setItem(SELECTION_KEY, JSON.stringify([...new Set(ids)]));
}
export function toggleSelection(ids: string[], appId: string): string[] {
  return ids.includes(appId) ? ids.filter((x) => x !== appId) : [...ids, appId];
}

export function browserStore(): KeyValueStore {
  if (typeof window === 'undefined') return new MemoryStore();
  try { return window.localStorage; } catch { return new MemoryStore(); }
}
