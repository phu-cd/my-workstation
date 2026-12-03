declare module '@my-workstation/profile-schema' {
  export interface ValidationError { path: string; message: string }
  export const SUPPORTED_SCHEMA_VERSIONS: string[];
  export function validateProfile(profile: unknown): { valid: boolean; errors: ValidationError[] };
  export function validateCatalog(catalog: unknown): { valid: boolean; errors: ValidationError[] };
  export function semanticErrors(profile: unknown): ValidationError[];
}
