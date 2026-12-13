import { readFileSync, appendFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

const version = '(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)';
const releasePattern = new RegExp('^release/(' + version + ')$');
const hotfixPattern = new RegExp('^hotfix/(' + version + ')$');
const featurePattern = /^feature\/[a-z0-9][a-z0-9._/-]*$/;

export function validatePullRequest({ head, base, headRepository, baseRepository }) {
  if (!head || !base || !headRepository || !baseRepository) throw new Error('Faltan datos de la pull request.');
  const release = head.match(releasePattern);
  const hotfix = head.match(hotfixPattern);
  if (featurePattern.test(head) && base === 'develop') return { kind: 'feature' };
  const sameRepository = headRepository === baseRepository;
  if (sameRepository && (release || hotfix) && ['main', 'develop'].includes(base))
    return { kind: release ? 'release' : 'hotfix', version: (release || hotfix)[1] };
  // Git Flow: si hay una release activa, el hotfix se integra en ella y luego llega a develop.
  if (sameRepository && hotfix && releasePattern.test(base))
    return { kind: 'hotfix', version: hotfix[1] };
  throw new Error('Recorrido Git Flow inválido: ' + head + ' -> ' + base
    + '. Usá feature/* -> develop; release/X.Y.Z o hotfix/X.Y.Z -> main y develop; hotfix/X.Y.Z -> release/X.Y.Z activa.');
}

export function validateEvent(event) {
  const pr = event.pull_request;
  if (!pr) throw new Error('El evento no contiene una pull request.');
  return validatePullRequest({ head: pr.head.ref, base: pr.base.ref,
    headRepository: pr.head.repo?.full_name, baseRepository: pr.base.repo?.full_name });
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    if (process.env.GITHUB_EVENT_NAME === 'pull_request') {
      const result = validateEvent(JSON.parse(readFileSync(process.env.GITHUB_EVENT_PATH, 'utf8')));
      console.log('Recorrido Git Flow válido: ' + result.kind);
      if (result.version && process.env.GITHUB_OUTPUT)
        appendFileSync(process.env.GITHUB_OUTPUT, 'version=' + result.version + '\n');
    } else console.log('La validación del recorrido se aplica a pull requests.');
  } catch (error) { console.error(error.message); process.exitCode = 1; }
}
