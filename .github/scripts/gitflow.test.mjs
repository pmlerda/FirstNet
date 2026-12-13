import test from 'node:test';
import assert from 'node:assert/strict';
import { validatePullRequest, validateEvent } from './gitflow.mjs';
const input = (head, base, headRepository = 'pmlerda/FirstNet') =>
  ({ head, base, headRepository, baseRepository: 'pmlerda/FirstNet' });

for (const [head, base, kind] of [
  ['feature/login', 'develop', 'feature'],
  ['feature/login/formulario', 'develop', 'feature'],
  ['release/1.0.0', 'main', 'release'],
  ['release/1.0.0', 'develop', 'release'],
  ['hotfix/1.0.1', 'main', 'hotfix'],
  ['hotfix/1.0.1', 'develop', 'hotfix'],
  ['hotfix/1.0.1', 'release/1.1.0', 'hotfix'],
]) test(head + ' -> ' + base, () => assert.equal(validatePullRequest(input(head, base)).kind, kind));

for (const [head, base] of [
  ['feature/login', 'main'], ['develop', 'main'], ['main', 'develop'],
  ['feature/login', 'release/1.0.0'], ['release/1.0.0', 'release/2.0.0'],
  ['release/01.0.0', 'main'], ['release/1.0', 'main'],
  ['release/1.0.0-beta', 'main'], ['hotfix/1.0.1/extra', 'main'],
  ['feature/', 'develop'], ['fix/login', 'develop'], ['release/1.0.0', 'otra'],
]) test('rechaza ' + head + ' -> ' + base, () => assert.throws(() => validatePullRequest(input(head, base))));

test('permite funcionalidades desde un fork', () =>
  assert.equal(validatePullRequest(input('feature/login', 'develop', 'colaborador/FirstNet')).kind, 'feature'));
test('impide promover una release desde un fork', () =>
  assert.throws(() => validatePullRequest(input('release/1.0.0', 'main', 'otro/FirstNet'))));
test('devuelve la versión exacta', () =>
  assert.equal(validatePullRequest(input('hotfix/0.1.2', 'main')).version, '0.1.2'));
test('rechaza metadatos incompletos', () => assert.throws(() => validatePullRequest({ head: 'release/1.0.0', base: 'main' })));
test('rechaza eventos sin PR', () => assert.throws(() => validateEvent({})));
