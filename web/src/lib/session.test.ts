import { beforeEach, expect, test } from 'vitest';
import { loginPath, safeNext, saveDraft, takeDraft, type LogDraft } from './session.ts';

const draft: LogDraft = {
  entryId: 'entry-1',
  logId: 'log-1',
  log: {
    startedOn: null,
    finishedOn: '2026-09-03',
    scores: { story: 7 },
    review: 'Long text',
    containsSpoilers: true,
  },
};

beforeEach(() => sessionStorage.clear());

test('the login address carries the page you were on', () => {
  expect(loginPath(new URL('http://localhost/library/tv?x=1&y=2'))).toBe(
    '/login?next=%2Flibrary%2Ftv%3Fx%3D1%26y%3D2',
  );
});

test.each([
  ['/library/tv?x=1', '/library/tv?x=1'],
  ['//evil.example', '/'],
  ['/\\evil.example', '/'],
  ['/\t/evil.example', '/'],
  ['/.//evil.example', '/'],
  ['https://evil.example', '/'],
  ['javascript:alert(1)', '/'],
  ['http://[', '/'],
  ['/login', '/'],
  [null, '/'],
])('after login, %s goes to %s', (next, expected) => expect(safeNext(next)).toBe(expected));

test('a draft is returned once', () => {
  saveDraft(draft);
  expect(takeDraft('entry-1')).toEqual(draft);
  expect(takeDraft('entry-1')).toBeUndefined();
});

test('a draft waits for its own entry', () => {
  saveDraft(draft);
  expect(takeDraft('entry-2')).toBeUndefined();
  expect(takeDraft('entry-1')).toEqual(draft);
});

test('unreadable stored text counts as no draft', () => {
  saveDraft(draft);
  const key = sessionStorage.key(0)!;
  for (const text of ['{', 'null', '{"entryId":"entry-1"}']) {
    sessionStorage.setItem(key, text);
    expect(takeDraft('entry-1')).toBeUndefined();
  }
});
