import raw from '../../data/software-catalog.json';

export type ResourceType = 'desktop_app' | 'web_service' | 'chrome_extension' | 'system_utility';
export type LicenseType = 'free' | 'open_source' | 'freemium' | 'paid' | 'trial';
export type Occupation = 'office' | 'design' | 'graphics' | 'it';
export type Platform = 'windows' | 'macos' | 'linux' | 'web' | 'chrome';
export type InstallMethod = 'winget' | 'official_installer' | 'portable' | 'manual' | 'bookmark' | 'chrome_web_store';

export interface CatalogApp {
  appId: string;
  name: string;
  publisher?: string;
  description: string;
  resourceType: ResourceType;
  category: string[];
  occupations: Occupation[];
  license: { type: LicenseType; licenseName?: string; costModel?: string; notes?: string };
  platforms: Platform[];
  install: {
    supportedByAgent: boolean;
    method: InstallMethod;
    packageId?: string;
    requiresAdmin?: boolean;
    scope?: 'user' | 'machine';
    testStatus?: 'pending_clean_windows_test' | 'verified_clean_windows';
  };
  links: { officialWebsite: string; download?: string; chromeWebStore?: string };
  capabilities?: { portable?: boolean; backupConfig?: boolean; restoreConfig?: boolean };
  requiresAccount?: boolean;
  alternatives?: string[];
  metadata: { verifiedAt: string; verificationSource?: string; status?: 'active' | 'deprecated' | 'disabled' };
}

export interface Catalog {
  catalogVersion: string;
  schemaVersion: string;
  apps: CatalogApp[];
}

export const catalog = raw as unknown as Catalog;
export const catalogApps: CatalogApp[] = catalog.apps;
const byId = new Map(catalogApps.map((a) => [a.appId, a]));
export const getApp = (appId: string): CatalogApp | undefined => byId.get(appId);

export const LICENSE_LABELS: Record<LicenseType, string> = {
  free: 'Miễn phí',
  open_source: 'Mã nguồn mở',
  freemium: 'Miễn phí có giới hạn',
  paid: 'Trả phí',
  trial: 'Dùng thử',
};
export const RESOURCE_LABELS: Record<ResourceType, string> = {
  desktop_app: 'Desktop App',
  web_service: 'Website / Web Service',
  chrome_extension: 'Chrome Extension',
  system_utility: 'System Utility',
};
export const OCCUPATION_LABELS: Record<Occupation, string> = {
  office: 'Văn phòng',
  design: 'Thiết kế/UI-UX',
  graphics: 'Đồ họa/Sáng tạo',
  it: 'IT/Developer',
};
export const PLATFORM_LABELS: Record<Platform, string> = {
  windows: 'Windows',
  macos: 'macOS',
  linux: 'Linux',
  web: 'Web',
  chrome: 'Chrome',
};
export const METHOD_LABELS: Record<InstallMethod, string> = {
  winget: 'WinGet',
  official_installer: 'Installer chính thức',
  portable: 'Portable',
  manual: 'Thủ công',
  bookmark: 'Bookmark',
  chrome_web_store: 'Chrome Web Store',
};
export const CATEGORY_LABELS: Record<string, string> = {
  office: 'Văn phòng', pdf: 'PDF', productivity: 'Năng suất', file_management: 'Quản lý tệp', utility: 'Tiện ích',
  communication: 'Liên lạc', cloud_storage: 'Lưu trữ đám mây', language: 'Ngôn ngữ', design: 'Thiết kế',
  graphics: 'Đồ họa', '3d': '3D', video: 'Video', audio: 'Âm thanh', media: 'Đa phương tiện', development: 'Lập trình',
  system: 'Hệ thống', network: 'Mạng', security: 'Bảo mật', browser: 'Trình duyệt', game: 'Game',
  inspiration: 'Cảm hứng', assets: 'Tài nguyên',
};
export const categoryLabel = (c: string) => CATEGORY_LABELS[c] ?? c;

/** Whether the Windows Agent (M1) can install this item automatically. */
export const isAgentInstallable = (a: CatalogApp) =>
  a.install.supportedByAgent && a.install.method === 'winget' && (a.resourceType === 'desktop_app' || a.resourceType === 'system_utility');
