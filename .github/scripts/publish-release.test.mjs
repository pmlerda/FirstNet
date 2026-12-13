import test from 'node:test';
import assert from 'node:assert/strict';
import { publishRelease } from './publish-release.mjs';
const sha = 'a'.repeat(40);
function setup({ existingTag, existingRelease = false, merged = true, base = 'main', head = 'release/1.0.0', status = 'identical', apiError } = {}) {
  const calls = [];
  const absent = () => { throw Object.assign(new Error('Not found'), { status: 404 }); };
  const github = { rest: {
    git: {
      getRef: async () => { if (apiError) throw Object.assign(new Error('Forbidden'), { status: apiError }); return existingTag ? { data: { object: { type: 'commit', sha: existingTag } } } : absent(); },
      createRef: async args => { calls.push(['tag', args]); return { data: {} }; },
    },
    repos: {
      compareCommits: async () => ({ data: { status } }),
      getReleaseByTag: async () => existingRelease ? { data: { html_url: 'https://example.test/release' } } : absent(),
      createRelease: async args => { calls.push(['release', args]); return { data: { html_url: 'https://example.test/release' } }; },
    }
  }};
  const context = { repo: { owner: 'pmlerda', repo: 'FirstNet' }, payload: { pull_request: {
    merged, merge_commit_sha: sha, head: { ref: head, repo: { full_name: 'pmlerda/FirstNet' } },
    base: { ref: base, repo: { full_name: 'pmlerda/FirstNet' } }
  } } };
  const summary = { addHeading: () => summary, addLink: () => summary, write: async () => {} };
  return { github, context, core: { summary }, calls };
}
test('publica el tag sobre el commit de merge, con notas', async () => {
  const data = setup(); const result = await publishRelease(data);
  assert.equal(result.tag, 'v1.0.0');
  assert.equal(data.calls[0][1].sha, sha);
  assert.equal(data.calls[1][1].generate_release_notes, true);
});
test('es idempotente al reintentar', async () => {
  const data = setup({ existingTag: sha, existingRelease: true });
  await publishRelease(data); assert.equal(data.calls.length, 0);
});
test('no mueve un tag existente a otro commit', async () => {
  const data = setup({ existingTag: 'b'.repeat(40) });
  await assert.rejects(publishRelease(data), /otro commit/); assert.equal(data.calls.length, 0);
});
for (const options of [{ merged: false }, { base: 'develop' }, { head: 'feature/login' }, { status: 'diverged' }])
  test('no publica una versión inválida: ' + JSON.stringify(options), async () => {
    const data = setup(options); await assert.rejects(publishRelease(data)); assert.equal(data.calls.length, 0);
  });
test('no interpreta un error de permisos como tag inexistente', async () => {
  const data = setup({ apiError: 403 });
  await assert.rejects(publishRelease(data), /Forbidden/); assert.equal(data.calls.length, 0);
});
