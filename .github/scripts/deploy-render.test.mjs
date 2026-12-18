import test from 'node:test';
import assert from 'node:assert/strict';
import { deployRender } from './deploy-render.mjs';
const sha = 'a'.repeat(40);
const options = { hook: 'https://api.render.com/deploy/srv-example?key=private-example',
  serviceUrl: 'https://firstnet-example.onrender.com', sha, version: '1.0.0', pause: async () => {}, attempts: 2 };
const response = (data, ok = true, status = 200) => ({ ok, status, json: async () => data });
test('envía el SHA exacto y espera a que esa versión esté saludable', async () => {
  const calls = []; let versions = 0;
  const result = await deployRender({ ...options, fetcher: async (url, init) => {
    calls.push({ url, init });
    if (init.method === 'POST') return response({});
    if (url.endsWith('/api/health')) return response({ status: 'ok' });
    return response({ commit: ++versions === 1 ? 'b'.repeat(40) : sha, version: '1.0.0' });
  }});
  assert.equal(new URL(calls[0].url).searchParams.get('ref'), sha);
  assert.equal(calls[0].init.method, 'POST');
  assert.equal(versions, 2); assert.equal(result.sha, sha);
});
test('un hook aceptado no equivale a una versión desplegada', async () => {
  await assert.rejects(deployRender({ ...options, fetcher: async () => response({ commit: 'b'.repeat(40), version: '1.0.0' }) }), /a tiempo/);
});
test('rechaza conexiones o versiones inválidas antes de contactar Render', async () => {
  for (const change of [{ hook: '' }, { hook: 'https://example.com/deploy/x?key=test' },
    { serviceUrl: 'http://example.com' }, { sha: 'main' }, { version: 'latest' }]) {
    await assert.rejects(deployRender({ ...options, ...change, fetcher: async () => assert.fail('No debe conectar') }));
  }
});
test('no filtra el secreto ante errores de red ni respuestas de Render', async () => {
  for (const fetcher of [async () => { throw new Error(options.hook); }, async () => response({}, false, 403)]) {
    await assert.rejects(deployRender({ ...options, fetcher }), error => !error.message.includes('private-example'));
  }
});
test('exige versión y health correctos además del commit', async () => {
  for (const wrong of ['version', 'health']) {
    await assert.rejects(deployRender({ ...options, fetcher: async (url, init) => {
      if (init.method === 'POST') return response({});
      if (url.endsWith('/api/health')) return response({ status: 'error' });
      return response({ commit: sha, version: wrong === 'version' ? '0.9.0' : '1.0.0' });
    }}), /a tiempo/);
  }
});
