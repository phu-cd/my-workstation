// Shared validator for Profile Schema 1.0 (JSON Schema + semantic rules).
// Used by the web app (export/import) and by schema tests. The Windows Agent
// implements the same rules in C# (ProfileValidator) and is checked against the
// same fixtures in packages/profile-schema/examples.
import Ajv2020 from 'ajv/dist/2020.js';
import addFormats from 'ajv-formats';
import profileSchema from './profile.schema.json' with { type: 'json' };
import catalogSchema from './catalog.schema.json' with { type: 'json' };

export const SUPPORTED_SCHEMA_VERSIONS = ['1.0'];
export { profileSchema, catalogSchema };

const ajv = new Ajv2020({ allErrors: true, strict: true, strictRequired: false });
addFormats(ajv);
const validateProfileSchema = ajv.compile(profileSchema);
const validateCatalogSchema = ajv.compile(catalogSchema);

/** Semantic rules JSON Schema cannot express. Keep in sync with Agent.Core ProfileValidator. */
export function semanticErrors(profile) {
  const errors = [];
  const seen = new Set();
  (profile.items ?? []).forEach((item, i) => {
    if (seen.has(item.appId)) errors.push({ path: `/items/${i}/appId`, message: `duplicate appId '${item.appId}'` });
    seen.add(item.appId);
    if (item.install === true && item.selected !== true) errors.push({ path: `/items/${i}/install`, message: 'install=true requires selected=true' });
  });
  return errors;
}

export function validateProfile(profile) {
  if (profile === null || typeof profile !== 'object' || Array.isArray(profile)) {
    return { valid: false, errors: [{ path: '', message: 'profile must be a JSON object' }] };
  }
  if (!SUPPORTED_SCHEMA_VERSIONS.includes(profile.schemaVersion)) {
    return { valid: false, errors: [{ path: '/schemaVersion', message: `unsupported schemaVersion '${profile.schemaVersion}'; supported: ${SUPPORTED_SCHEMA_VERSIONS.join(', ')}` }] };
  }
  const ok = validateProfileSchema(profile);
  const errors = ok ? [] : validateProfileSchema.errors.map((e) => ({ path: e.instancePath, message: `${e.message}${e.params?.additionalProperty ? ` '${e.params.additionalProperty}'` : ''}` }));
  errors.push(...semanticErrors(profile));
  return { valid: errors.length === 0, errors };
}

export function validateCatalog(catalog) {
  const ok = validateCatalogSchema(catalog);
  const errors = ok ? [] : validateCatalogSchema.errors.map((e) => ({ path: e.instancePath, message: e.message }));
  const ids = new Set();
  for (const [i, a] of (catalog.apps ?? []).entries()) {
    if (ids.has(a.appId)) errors.push({ path: `/apps/${i}/appId`, message: `duplicate appId '${a.appId}'` });
    ids.add(a.appId);
    for (const alt of a.alternatives ?? []) if (!catalog.apps.some((x) => x.appId === alt)) errors.push({ path: `/apps/${i}/alternatives`, message: `unknown alternative '${alt}'` });
  }
  return { valid: errors.length === 0, errors };
}
