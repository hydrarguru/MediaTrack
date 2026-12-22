import { afterEach, expect, vi } from 'vitest';

export * from './samples.ts';

type Reply = unknown | Response | ((body: unknown) => unknown | Response | Promise<unknown>);

const unexpected: string[] = [];

afterEach(() => {
  vi.unstubAllGlobals();
  expect(unexpected.splice(0), 'requests without a fake reply').toEqual([]);
});

export function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' },
  });
}

export function problem(status: number, title: string): Response {
  return json({ title, status }, status);
}

export function fakeApi(routes: Record<string, Reply>): {
  calls: { route: string; body: unknown }[];
} {
  const calls: { route: string; body: unknown }[] = [];
  vi.stubGlobal('fetch', async (url: string, init: RequestInit = {}) => {
    const route = `${init.method ?? 'GET'} ${url}`;
    const body = init.body ? JSON.parse(init.body as string) : undefined;
    calls.push({ route, body });
    if (!(route in routes)) {
      unexpected.push(route);
      return new Response(null, { status: 500 });
    }
    const reply = routes[route];
    const result = typeof reply === 'function' ? await reply(body) : reply;
    if (result instanceof Response) return result.clone();
    return result === undefined ? new Response(null, { status: 204 }) : json(result);
  });
  return { calls };
}

/** A reply the test releases by hand, for answers that arrive late. */
export function deferred<T>() {
  return Promise.withResolvers<T>();
}
