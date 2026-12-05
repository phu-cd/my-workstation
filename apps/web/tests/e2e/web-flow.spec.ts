import { expect, test } from '@playwright/test';
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { validateProfile } from '@my-workstation/profile-schema';

const repo = path.resolve(import.meta.dirname, '../../../..');
const exportDir = path.join(repo, 'apps/web/test-results/exports');

test('no account needed: home → setup → library', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'My Workstation' })).toBeVisible();
  await page.getByTestId('start').click();
  await page.getByTestId('custom-setup').click();
  await expect(page).toHaveURL(/\/library\/$/);
  await expect(page.getByTestId('result-count')).toContainText('kết quả');
  await expect(page.getByText(/đăng nhập|sign in/i)).toHaveCount(0);
});

test('search is case/diacritic-insensitive, filters combine, empty state', async ({ page }) => {
  await page.goto('/library/');
  await page.getByTestId('search').fill('GIAI NEN');
  await expect(page.getByTestId('app-card-7zip')).toBeVisible();
  await page.getByTestId('search').fill('');
  const lic = page.getByTestId('filter-Giấy phép');
  for (const label of ['Miễn phí', 'Mã nguồn mở', 'Miễn phí có giới hạn', 'Trả phí', 'Dùng thử']) await expect(lic.getByRole('button', { name: label, exact: true })).toBeVisible();
  await lic.getByRole('button', { name: 'Trả phí', exact: true }).click();
  await expect(page.getByTestId('app-card-photoshop')).toBeVisible();
  await expect(page.getByTestId('app-card-7zip')).toHaveCount(0);
  await page.getByTestId('filter-Loại').getByRole('button', { name: 'Chrome Extension' }).click();
  await expect(page.getByTestId('empty')).toBeVisible();
  await page.getByTestId('reset-filters').click();
  await page.getByTestId('more-filters').click();
  await page.getByTestId('agent-only').check();
  await expect(page.locator('[data-testid^="app-card-"]')).toHaveCount(8);
});

test('full flow: select 3 agent apps → profile → persist → edit → duplicate → delete → export → Agent validates', async ({ page }) => {
  await page.goto('/library/');
  for (const id of ['7zip', 'vlc', 'notepadplusplus', 'figma']) await page.getByTestId(`toggle-${id}`).click();
  await expect(page.getByTestId('selected-count')).toHaveText('4');
  // un-select one without losing the others
  await page.getByTestId('toggle-figma').click();
  await expect(page.getByTestId('selected-count')).toHaveText('3');
  // details page shows license + agent support and keeps selection state
  await page.goto('/library/vlc/');
  await expect(page.getByText('Mã nguồn mở — GNU GPL v2')).toBeVisible();
  await expect(page.getByTestId('detail-toggle')).toHaveText('Bỏ khỏi Profile');

  await page.goto('/profiles/new/');
  await page.getByTestId('create-profile').click();
  await expect(page.getByText('Hãy đặt tên cho Profile.')).toBeVisible();
  await page.getByTestId('profile-name').fill('Máy văn phòng E2E');
  await page.getByTestId('create-profile').click();
  await expect(page.getByTestId('created-msg')).toBeVisible();
  await expect(page.getByTestId('item-list').locator('li')).toHaveCount(3);

  // edit: add a web service (reference only), remove nothing, rename
  await page.getByTestId('add-search').fill('photopea');
  await page.getByTestId('add-photopea').click();
  await expect(page.getByTestId('item-photopea')).toContainText('Chỉ tham khảo');
  await page.getByTestId('rename').click();
  await page.getByTestId('rename-input').fill('Máy văn phòng E2E v2');
  await page.getByTestId('rename-save').click();
  await expect(page.getByTestId('profile-title')).toHaveText('Máy văn phòng E2E v2');
  await page.getByTestId('preview').click();
  await expect(page.getByTestId('json-preview')).toContainText('"schemaVersion": "1.0"');

  // persistence across reload
  await page.reload();
  await expect(page.getByTestId('profile-title')).toHaveText('Máy văn phòng E2E v2');
  await expect(page.getByTestId('item-list').locator('li')).toHaveCount(4);

  // export
  const dl = page.waitForEvent('download');
  await page.locator('[data-testid^="export-"]').first().click();
  const download = await dl;
  fs.mkdirSync(exportDir, { recursive: true });
  const file = path.join(exportDir, download.suggestedFilename());
  await download.saveAs(file);
  expect(download.suggestedFilename()).toMatch(/\.mwprofile\.json$/);
  const exported = JSON.parse(fs.readFileSync(file, 'utf8'));
  expect(validateProfile(exported)).toEqual({ valid: true, errors: [] });
  expect(exported.items.filter((i: { install: boolean }) => i.install).map((i: { appId: string }) => i.appId).sort()).toEqual(['7zip', 'notepadplusplus', 'vlc']);

  // M1-I01: the real Agent (CLI build of the same core) accepts the browser-exported file
  const cli = path.join(repo, 'apps/windows-agent/src/Agent.Cli/bin/Debug/net10.0/mw-agent.dll');
  if (fs.existsSync(cli)) {
    const out = execFileSync('dotnet', [cli, 'validate', file], { encoding: 'utf8' });
    expect(out).toContain('Profile hợp lệ');
  }

  // list: duplicate + delete with confirmation
  await page.goto('/profiles/');
  await expect(page.locator('[data-testid^="profile-"]')).toHaveCount(1);
  await page.locator('[data-testid^="duplicate-"]').first().click();
  await expect(page.locator('article[data-testid^="profile-"]')).toHaveCount(2);
  await expect(page.getByText('Máy văn phòng E2E v2 (bản sao)')).toBeVisible();
  await page.locator('[data-testid^="delete-"]').first().click();
  await expect(page.getByRole('alertdialog')).toBeVisible();
  await page.getByTestId('confirm-delete').click();
  await expect(page.locator('article[data-testid^="profile-"]')).toHaveCount(1);
});

test('empty profile can be created and exported', async ({ page }) => {
  await page.goto('/profiles/new/');
  await page.getByTestId('profile-name').fill('Rỗng');
  await page.getByTestId('create-profile').click();
  await expect(page.getByTestId('empty-profile')).toBeVisible();
  const dl = page.waitForEvent('download');
  await page.locator('[data-testid^="export-"]').first().click();
  const d = await dl;
  const json = JSON.parse(fs.readFileSync((await d.path())!, 'utf8'));
  expect(validateProfile(json).valid).toBe(true);
  expect(json.items).toEqual([]);
});

test('download page serves the Agent zip and guide', async ({ page, request }) => {
  await page.goto('/download/');
  await expect(page.getByRole('heading', { name: 'Hướng dẫn' })).toBeVisible();
  // Standalone (one exe, no .NET needed) is the recommended download and is hosted on GitHub Releases.
  const standalone = page.getByTestId('agent-download-standalone');
  await expect(standalone).toBeVisible();
  expect(await standalone.getAttribute('href')).toMatch(/^https:\/\/github\.com\/phu-cd\/my-workstation\/releases\/download\/v[\d.]+\/MyWorkstation-Agent-[\d.]+-win-x64-standalone\.zip$/);
  await expect(page.getByText('tự kiểm tra và cài WinGet')).toBeVisible();
  const link = page.getByTestId('agent-download-lite');
  await expect(link).toBeVisible();
  const href = await link.getAttribute('href');
  const res = await request.get(href!);
  expect(res.status()).toBe(200);
  const body = await res.body();
  expect(body.subarray(0, 2).toString()).toBe('PK'); // zip
});

test('mobile viewport renders library', async ({ browser }) => {
  const ctx = await browser.newContext({ viewport: { width: 390, height: 844 } });
  const page = await ctx.newPage();
  await page.goto('/library/');
  await expect(page.getByTestId('search')).toBeVisible();
  await ctx.close();
});
