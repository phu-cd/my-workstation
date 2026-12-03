import fs from 'fs'; import path from 'path';
import { blake3 } from '@noble/hashes/blake3.js';
import { bytesToHex, utf8ToBytes } from '@noble/hashes/utils.js';
import mime from 'mime-types';
const dir = '/workspace/my-workstation/apps/web/out';
const ignore = new Set(['_headers','_redirects','.DS_Store']);
const files = [];
(function walk(d){ for (const e of fs.readdirSync(d,{withFileTypes:true})) { const p=path.join(d,e.name); if(e.isDirectory()) walk(p); else { const rel=path.relative(dir,p); if(!ignore.has(rel) && !rel.includes('node_modules')) files.push(rel);} } })(dir);
const manifest = {}; const byHash = {};
for (const rel of files) {
  const buf = fs.readFileSync(path.join(dir, rel)); const b64 = buf.toString('base64');
  const ext = path.extname(rel).substring(1);
  const hash = bytesToHex(blake3(utf8ToBytes(b64 + ext))).slice(0,32);
  manifest['/'+rel.split(path.sep).join('/')] = { hash, size: buf.length };
  byHash[hash] = { b64, type: mime.lookup(rel) || 'application/null' };
}
fs.writeFileSync('manifest.json', JSON.stringify(manifest));
fs.writeFileSync('byhash.json', JSON.stringify(byHash));
fs.writeFileSync('headers.txt', fs.readFileSync(path.join(dir,'_headers'),'utf8'));
console.log(Object.keys(manifest).length, 'files', Object.keys(byHash).length, 'unique hashes', fs.statSync('manifest.json').size);
