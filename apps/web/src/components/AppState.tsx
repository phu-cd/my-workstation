'use client';
import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { browserStore, LocalProfileRepository, readSelection, toggleSelection, writeSelection } from '@/lib/storage';
import type { Profile } from '@/lib/profile';

interface AppStateValue {
  ready: boolean;
  selection: string[];
  toggle: (appId: string) => void;
  clearSelection: () => void;
  profiles: Profile[];
  saveProfile: (p: Profile) => void;
  removeProfile: (id: string) => void;
  getProfile: (id: string) => Profile | undefined;
}

const Ctx = createContext<AppStateValue | null>(null);

export function AppStateProvider({ children }: { children: ReactNode }) {
  const [ready, setReady] = useState(false);
  const [selection, setSelection] = useState<string[]>([]);
  const [profiles, setProfiles] = useState<Profile[]>([]);
  const repo = useMemo(() => (typeof window === 'undefined' ? null : new LocalProfileRepository(browserStore())), []);

  useEffect(() => {
    // Hydrate from localStorage after mount (static export: no server state).
    // eslint-disable-next-line react-hooks/set-state-in-effect
    setSelection(readSelection(browserStore()));
    setProfiles(repo?.list() ?? []);
    setReady(true);
    const onStorage = () => { setSelection(readSelection(browserStore())); setProfiles(repo?.list() ?? []); };
    window.addEventListener('storage', onStorage);
    return () => window.removeEventListener('storage', onStorage);
  }, [repo]);

  const toggle = useCallback((appId: string) => {
    setSelection((cur) => { const next = toggleSelection(cur, appId); writeSelection(browserStore(), next); return next; });
  }, []);
  const clearSelection = useCallback(() => { writeSelection(browserStore(), []); setSelection([]); }, []);
  const saveProfile = useCallback((p: Profile) => { repo?.save(p); setProfiles(repo?.list() ?? []); }, [repo]);
  const removeProfile = useCallback((id: string) => { repo?.remove(id); setProfiles(repo?.list() ?? []); }, [repo]);
  const getProfile = useCallback((id: string) => profiles.find((p) => p.profileId === id), [profiles]);

  return <Ctx.Provider value={{ ready, selection, toggle, clearSelection, profiles, saveProfile, removeProfile, getProfile }}>{children}</Ctx.Provider>;
}

export function useAppState() {
  const v = useContext(Ctx);
  if (!v) throw new Error('useAppState outside provider');
  return v;
}
