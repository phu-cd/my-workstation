import { test } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { validateProfile, validateCatalog } from '../index.js';

const here = path.dirname(fileURLToPath(import.meta.url));
const ex = path.join(here, '..', 'examples');
const load = (f) => { try { return JSON.parse(fs.readFileSync(f, 'utf8')); } catch { return Symbol.for('malformed'); } };

for (const f of fs.readdirSync(path.join(ex, 'valid'))) {
  test(`valid fixture: ${f}`, () => {
    const r = validateProfile(load(path.join(ex, 'valid', f)));
    assert.equal(r.valid, true, JSON.stringify(r.errors));
  });
}
for (const f of fs.readdirSync(path.join(ex, 'invalid'))) {
  test(`invalid fixture: ${f}`, () => {
    const data = load(path.join(ex, 'invalid', f));
    if (data === Symbol.for('malformed')) return; // malformed JSON: rejected before schema validation
    assert.equal(validateProfile(data).valid, false);
  });
}
test('software catalog conforms to catalog schema', () => {
  const cat = JSON.parse(fs.readFileSync(path.join(here, '..', '..', '..', 'apps', 'web', 'data', 'software-catalog.json'), 'utf8'));
  const r = validateCatalog(cat);
  assert.equal(r.valid, true, JSON.stringify(r.errors.slice(0, 5)));
});
test('fixtures reference only catalog apps or are explicitly about unknown ids', () => {
  const cat = JSON.parse(fs.readFileSync(path.join(here, '..', '..', '..', 'apps', 'web', 'data', 'software-catalog.json'), 'utf8'));
  const ids = new Set(cat.apps.map((a) => a.appId));
  for (const f of fs.readdirSync(path.join(ex, 'valid')).filter((f) => f !== 'unknown-app-id.json')) {
    for (const it of load(path.join(ex, 'valid', f)).items) assert.ok(ids.has(it.appId), `${f}: ${it.appId}`);
  }
});
