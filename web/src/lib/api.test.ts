import { afterEach, beforeEach, expect, test, vi } from 'vitest';
import { goto } from '$app/navigation';
import { fakeApi, json, problem } from '../test/fakeApi.ts';
import { api, ApiError, errorMessage } from './api.ts';
import { loginPath } from './session.ts';

vi.mock('$app/navigation', () => ({ goto: vi.fn() }));

const html = (status: number) =>
  new Response('<!doctype html><h1>Proxy</h1>', {
    status,
    headers: { 'content-type': 'text/html' },
  });
const never = (_url: string, { signal }: RequestInit) =>
  new Promise((_, reject) => signal!.addEventListener('abort', () => reject(signal!.reason)));

beforeEach(() => vi.mocked(goto).mockClear());
afterEach(() => vi.useRealTimers());

test('a validation problem shows its first message', async () => {
  fakeApi({
    'GET /api/home': json(
      { title: 'One or more validation errors occurred.', errors: { a: ['First.'], b: ['Next.'] } },
      400,
    ),
  });
  await expect(api.home()).rejects.toThrow('First.');
});

test('a problem without messages shows its title', async () => {
  fakeApi({ 'GET /api/home': problem(502, 'The catalog is unavailable. Try again later.') });
  await expect(api.home()).rejects.toThrow('The catalog is unavailable. Try again later.');
});

test('an error page shows its status', async () => {
  fakeApi({ 'GET /api/home': html(502) });
  await expect(api.home()).rejects.toThrow('The API returned 502.');
});

test('an HTML page with status 200 is an error', async () => {
  fakeApi({ 'GET /api/home': html(200) });
  await expect(api.home()).rejects.toThrow("The API sent a response the app couldn't read.");
});

test('an HTML page with status 200 never counts as saved', async () => {
  fakeApi({
    'POST /api/auth/login?useCookies=true': html(200),
    'DELETE /api/library/e/logs/l': html(200),
  });
  const message = "The API sent a response the app couldn't read.";
  await expect(api.login('a@example.com', 'secret')).rejects.toThrow(message);
  await expect(api.deleteLog('e', 'l')).rejects.toThrow(message);
});

test('a network failure asks to check the connection', async () => {
  vi.stubGlobal('fetch', () => Promise.reject(new TypeError('Failed to fetch')));
  const error = await api.home().catch((e: unknown) => e);
  expect(error).toBeInstanceOf(ApiError);
  expect((error as ApiError).status).toBeUndefined();
  expect(errorMessage(error)).toBe("Can't reach MediaTrack. Check your connection and try again.");
});

test('no answer in 30 seconds is an error', async () => {
  vi.useFakeTimers();
  vi.stubGlobal('fetch', never);
  const result = expect(api.home()).rejects.toThrow(
    'MediaTrack took too long to answer. Try again.',
  );
  await vi.advanceTimersByTimeAsync(30_000);
  await result;
});

test('an ended session goes to login', async () => {
  fakeApi({ 'GET /api/home': new Response(null, { status: 401 }) });
  await expect(api.home()).rejects.toMatchObject({ status: 401 });
  expect(goto).toHaveBeenCalledExactlyOnceWith(loginPath(new URL(location.href)));
});

test('a wrong password stays on the login page', async () => {
  fakeApi({ 'POST /api/auth/login?useCookies=true': problem(401, 'Unauthorized') });
  await expect(api.login('a@example.com', 'wrong')).rejects.toThrow(
    'Wrong email or password, or your session has expired.',
  );
  expect(goto).not.toHaveBeenCalled();
});

test('closed registration shows the reason', async () => {
  fakeApi({ 'POST /api/auth/register': problem(403, 'Registration is closed.') });
  await expect(api.register('a@example.com', 'secret')).rejects.toThrow('Registration is closed.');
});

test('health is true only for the API itself', async () => {
  fakeApi({ 'GET /health': new Response('Healthy') });
  expect(await api.isHealthy()).toBe(true);
  fakeApi({ 'GET /health': html(200) });
  expect(await api.isHealthy()).toBe(false);
  fakeApi({ 'GET /health': new Response('Unhealthy', { status: 503 }) });
  expect(await api.isHealthy()).toBe(false);
});

test('health is false after 5 seconds without an answer', async () => {
  vi.useFakeTimers();
  vi.stubGlobal('fetch', never);
  const result = api.isHealthy();
  await vi.advanceTimersByTimeAsync(5_000);
  expect(await result).toBe(false);
});

test('a search encodes its text', async () => {
  const { calls } = fakeApi({ 'GET /api/catalog/movies?query=a%26b': [] });
  expect(await api.search('Movie', 'a&b')).toEqual([]);
  expect(calls).toHaveLength(1);
});

test('every call uses its own address, method and body', async () => {
  const log = {
    startedOn: null,
    finishedOn: null,
    scores: {},
    review: null,
    containsSpoilers: false,
  };
  const add = {
    id: 'e',
    source: 'Tmdb',
    externalId: '1',
    type: 'Movie',
    status: 'Planned',
  } as const;
  const mark = { watchedOn: '2026-09-01', note: null };
  const { calls } = fakeApi({
    'POST /api/auth/register': new Response(null),
    'POST /api/auth/login?useCookies=true': new Response(null),
    'POST /api/auth/logout': new Response(null),
    'GET /api/library?type=TvShow': [],
    'POST /api/library': {},
    'GET /api/library/e/logs': [],
    'PUT /api/library/e/logs/l': {},
    'DELETE /api/library/e/logs/l': undefined,
    'GET /api/library/e/seasons': [],
    'GET /api/library/e/seasons/0': [],
    'PUT /api/library/e/episodes/0/2': undefined,
    'DELETE /api/library/e/episodes/0/2': undefined,
  });

  await api.register('a@example.com', 'secret');
  await api.login('a@example.com', 'secret');
  await api.logout();
  await api.library('TvShow');
  await api.addEntry(add);
  await api.logs('e');
  await api.saveLog('e', 'l', log);
  await api.deleteLog('e', 'l');
  await api.seasons('e');
  await api.episodes('e', 0);
  await api.markEpisode('e', 0, 2, mark);
  await api.unmarkEpisode('e', 0, 2);

  const credentials = { email: 'a@example.com', password: 'secret' };
  expect(calls.map(({ body }) => body)).toEqual([
    credentials,
    credentials,
    {},
    undefined,
    add,
    undefined,
    log,
    undefined,
    undefined,
    undefined,
    mark,
    undefined,
  ]);
});

test('only API errors become messages', () => {
  const bug = new TypeError('bug');
  expect(() => errorMessage(bug)).toThrow(bug);
});

test('a second ended call keeps the page to return to', async () => {
  history.replaceState(null, '', '/login?next=%2Flibrary%2Ftv');
  fakeApi({ 'GET /api/home': new Response(null, { status: 401 }) });
  await expect(api.home()).rejects.toMatchObject({ status: 401 });
  history.replaceState(null, '', '/');
  expect(goto).not.toHaveBeenCalled();
});
