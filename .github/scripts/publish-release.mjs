import { validateEvent } from './gitflow.mjs';

export async function publishRelease({ github, context, core }) {
  const pr = context.payload.pull_request;
  const result = validateEvent(context.payload);
  if (!pr.merged || pr.base.ref !== 'main' || !['release', 'hotfix'].includes(result.kind))
    throw new Error('Solo se publican releases/hotfixes ya integrados en main.');
  const sha = pr.merge_commit_sha;
  if (!/^[a-f0-9]{40}$/.test(sha ?? '')) throw new Error('Falta el commit de merge.');
  const repo = context.repo;
  const tag = 'v' + result.version;
  const comparison = await github.rest.repos.compareCommits({ ...repo, base: sha, head: 'main' });
  if (!['ahead', 'identical'].includes(comparison.data.status))
    throw new Error('El commit a publicar no pertenece al historial actual de main.');

  let ref;
  try { ref = (await github.rest.git.getRef({ ...repo, ref: 'tags/' + tag })).data; }
  catch (error) { if (error.status !== 404) throw error; }
  if (ref) {
    let object = ref.object;
    for (let i = 0; object.type === 'tag' && i < 5; i++)
      object = (await github.rest.git.getTag({ ...repo, tag_sha: object.sha })).data.object;
    if (object.type !== 'commit' || object.sha !== sha)
      throw new Error('La etiqueta ' + tag + ' ya existe sobre otro commit. No se modificará.');
  } else await github.rest.git.createRef({ ...repo, ref: 'refs/tags/' + tag, sha });

  let release;
  try { release = (await github.rest.repos.getReleaseByTag({ ...repo, tag })).data; }
  catch (error) { if (error.status !== 404) throw error; }
  if (!release) release = (await github.rest.repos.createRelease({
    ...repo, tag_name: tag, target_commitish: sha, name: tag, generate_release_notes: true,
    draft: false, prerelease: false
  })).data;
  await core.summary.addHeading('Versión ' + tag).addLink('Ver release', release.html_url).write();
  return { tag, sha, url: release.html_url };
}
