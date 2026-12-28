import test from 'node:test'
import assert from 'node:assert/strict'
import { readCourseChatEvents } from '../src/courseChatStream.ts'

const delta = text => `event: delta\ndata: ${JSON.stringify({text})}\n\n`
const completed = 'event: completed\ndata: {"provider":"Gemini","interactionId":"id","conversationToken":"protected"}\n\n'
const bytes = text => new TextEncoder().encode(text)
function stream(text, byteByByte = false) {
  return new ReadableStream({start(controller) {
    const encoded = bytes(text)
    if (byteByByte) for (const b of encoded) controller.enqueue(Uint8Array.of(b))
    else controller.enqueue(encoded)
    controller.close()
  }})
}
async function collect(body, signal) { const events = []; for await (const e of readCourseChatEvents(body, signal)) events.push(e); return events }

test('decodes UTF-8 and CRLF even when every network chunk is one byte', async () => {
  const events = await collect(stream((delta('¿Cátedra? 📚') + delta(' Sí.') + completed).replaceAll('\n', '\r\n'), true))
  assert.equal(events.filter(e => e.type === 'delta').map(e => e.text).join(''), '¿Cátedra? 📚 Sí.')
  assert.equal(events.at(-1).conversationToken, 'protected')
})

test('delivers the first fragment before the connection finishes', async () => {
  let controller
  const body = new ReadableStream({start(c) { controller = c; c.enqueue(bytes(delta('Primero'))) }})
  const events = readCourseChatEvents(body)
  assert.equal((await events.next()).value.text, 'Primero')
  controller.enqueue(bytes(completed)); controller.close()
  assert.equal((await events.next()).value.type, 'completed')
  await events.return()
})

test('multiple events in one packet and comments are supported', async () => {
  const events = await collect(stream(': keepalive\n\n' + delta('Uno') + delta(' dos') + completed))
  assert.equal(events.length, 3)
})

test('partial text is not reported as complete after EOF', async () => {
  const events = readCourseChatEvents(stream(delta('Parcial')))
  assert.equal((await events.next()).value.text, 'Parcial')
  await assert.rejects(events.next(), /incompleta/)
})

test('an error event after text does not issue a completion', async () => {
  const events = readCourseChatEvents(stream(delta('Parcial') + 'event: error\ndata: {"message":"Cuota agotada"}\n\n'))
  assert.equal((await events.next()).value.text, 'Parcial')
  await assert.rejects(events.next(), /Cuota agotada/)
})

test('invalid completion and malformed JSON are rejected', async () => {
  await assert.rejects(collect(stream(delta('Texto') + 'event: completed\ndata: {}\n\n')), /confirmar/)
  await assert.rejects(collect(stream('event: delta\ndata: invalid\n\n')), /leer/)
})

test('abort cancels a pending reader and releases the body', async () => {
  let cancelled = false
  const body = new ReadableStream({cancel() { cancelled = true }})
  const controller = new AbortController()
  const events = readCourseChatEvents(body, controller.signal)
  const pending = events.next()
  controller.abort()
  await assert.rejects(pending, {name: 'AbortError'})
  assert.equal(cancelled, true)
})
