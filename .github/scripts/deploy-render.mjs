import { pathToFileURL } from 'node:url';

export async function deployRender({ hook, serviceUrl, sha, version, fetcher = fetch,
  pause = ms => new Promise(resolve => setTimeout(resolve, ms)), attempts = 80 }) {
  if (!/^[a-f0-9]{40}$/.test(sha ?? '') || !/^\d+\.\d+\.\d+$/.test(version ?? ''))
    throw new Error('Faltan el SHA completo y la versión de la release.');
  let deployUrl, appUrl;
  try { deployUrl = new URL(hook); appUrl = new URL(serviceUrl); }
  catch { throw new Error('Configurá el deploy hook secreto y RENDER_SERVICE_URL.'); }
  if (deployUrl.protocol !== 'https:' || deployUrl.hostname !== 'api.render.com' ||
      !deployUrl.pathname.startsWith('/deploy/') || !deployUrl.searchParams.get('key') ||
      appUrl.protocol !== 'https:' || appUrl.username || appUrl.password || appUrl.search || appUrl.hash)
    throw new Error('Configuración de Render inválida.');
  deployUrl.searchParams.set('ref', sha);
  let response;
  try { response = await fetcher(deployUrl.toString(), { method: 'POST', signal: AbortSignal.timeout(15000) }); }
  catch { throw new Error('No se pudo solicitar el despliegue en Render.'); }
  if (!response.ok) throw new Error(`Render rechazó el despliegue (HTTP ${response.status}).`);
  const statusUrl = new URL('/api/version', appUrl);
  for (let attempt = 0; attempt < attempts; attempt++) {
    try {
      const live = await fetcher(statusUrl.toString(), { cache: 'no-store', signal: AbortSignal.timeout(10000) });
      if (live.ok) {
        const data = await live.json();
        if (data.commit === sha && data.version === version) {
          const health = await fetcher(new URL('/api/health', appUrl).toString(),
            { cache: 'no-store', signal: AbortSignal.timeout(10000) });
          if (health.ok && (await health.json()).status === 'ok') return { sha, version, url: appUrl.origin };
        }
      }
    } catch { /* El servicio puede estar construyéndose o despertando del plan Free. */ }
    if (attempt + 1 < attempts) await pause(15000);
  }
  throw new Error('Render no publicó la versión esperada a tiempo. Revisá el deploy y sus logs.');
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    const result = await deployRender({ hook: process.env.RENDER_DEPLOY_HOOK_URL,
      serviceUrl: process.env.RENDER_SERVICE_URL, sha: process.env.RELEASE_SHA, version: process.env.RELEASE_VERSION });
    console.log(`Versión ${result.version} publicada: ${result.url} (${result.sha}).`);
  } catch (error) { console.error(error.message); process.exitCode = 1; }
}
