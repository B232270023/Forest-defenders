import { readFileSync } from 'node:fs';
import process from 'node:process';
import { URL } from 'node:url';

const readProjectFile = (relativePath) => readFileSync(new URL(relativePath, import.meta.url), 'utf8').replace(/^\uFEFF/u, '');
const manifest = JSON.parse(readProjectFile('../../Packages/manifest.json'));
const lock = JSON.parse(readProjectFile('../../Packages/packages-lock.json')).dependencies;
const version = /^m_EditorVersion:\s*(\S+)/mu.exec(readProjectFile('../../ProjectSettings/ProjectVersion.txt'))?.[1];
const direct = manifest.dependencies;
const findings = [];

for (const [name, requestedVersion] of Object.entries(direct)) {
  if (lock[name]?.version !== requestedVersion || lock[name]?.depth !== 0) {
    findings.push({ severity: 'medium', package: name, issue: 'Manifest and lockfile do not agree.' });
  }
}

for (const [name, details] of Object.entries(lock)) {
  if (details.source !== 'builtin' && (details.source !== 'registry' || details.url !== 'https://packages.unity.com')) {
    findings.push({ severity: 'medium', package: name, issue: 'Dependency source needs manual review.' });
  }
  for (const dependencyName of Object.keys(details.dependencies ?? {})) {
    if (!Object.hasOwn(lock, dependencyName)) {
      findings.push({ severity: 'medium', package: name, issue: `Missing locked dependency: ${dependencyName}` });
    }
  }
}

if (Object.hasOwn(lock, 'com.unity.ai.assistant')) {
  findings.push({
    severity: 'critical',
    package: 'com.unity.ai.assistant',
    issue: 'Unity lists the experimental AI Assistant package in its Brotli advisory. Verify the package against a vendor-confirmed fixed version.',
    advisory: 'https://unity.com/security/unity-brotli-decoder-vulnerability',
  });
}

if (!version) throw new Error('Could not read the Unity Editor version.');
const packages = Object.entries(lock).map(([name, details]) => ({
  name, version: details.version, source: details.source, direct: Object.hasOwn(direct, name),
}));

process.stdout.write(JSON.stringify({
  unityEditor: version,
  coverage: 'Unity lockfile consistency, registry policy, and the explicitly checked AI Assistant advisory. See the separate manual Editor advisory review.',
  directCount: Object.keys(direct).length,
  lockedCount: packages.length,
  findings,
  packages,
}, null, 2) + '\n');
if (findings.length > 0) {
  process.stderr.write(`Unity inventory reported ${findings.length} finding(s).\n`);
  process.exitCode = 1;
}
