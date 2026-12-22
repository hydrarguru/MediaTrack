import type { SaveLog } from './types.ts';

export type LogDraft = { entryId: string; logId: string; log: SaveLog };

const draftKey = 'log-draft';

export function loginPath(url: URL): string {
  return `/login?next=${encodeURIComponent(url.pathname + url.search)}`;
}

export function safeNext(next: string | null): string {
  if (!next || !URL.canParse(next, location.origin)) return '/';
  const url = new URL(next, location.origin);
  if (url.origin !== location.origin || url.pathname === '/login') return '/';
  // A path such as "/.//host" stays on this origin until its result is read as an address again.
  return url.pathname.startsWith('//') ? '/' : url.pathname + url.search;
}

export function saveDraft(draft: LogDraft): void {
  sessionStorage.setItem(draftKey, JSON.stringify(draft));
}

export function takeDraft(entryId: string): LogDraft | undefined {
  const draft = readDraft();
  if (draft && draft.entryId !== entryId) return undefined;
  sessionStorage.removeItem(draftKey);
  return draft;
}

function readDraft(): LogDraft | undefined {
  try {
    const draft = JSON.parse(sessionStorage.getItem(draftKey) ?? 'null');
    return draft?.logId && draft.log?.scores ? draft : undefined;
  } catch {
    return undefined;
  }
}
