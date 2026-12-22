import { goto } from '$app/navigation';
import { slugForType } from './media.ts';
import { loginPath } from './session.ts';
import type {
  AddToLibrary,
  CatalogItem,
  Episode,
  Home,
  LibraryEntry,
  LogEntry,
  MarkEpisode,
  MediaType,
  SaveLog,
  SeasonSummary,
} from './types.ts';

// Longer than Netlify's own 26 second limit, so its answer arrives first.
const requestTimeout = 30_000;
const healthTimeout = 5_000;

export class ApiError extends Error {
  constructor(
    message: string,
    /** Absent when no answer arrived. */
    readonly status?: number,
  ) {
    super(message);
  }
}

type Answer = { ok: boolean; status: number; isHtml: boolean; text: string };

async function send(
  method: string,
  path: string,
  body?: unknown,
  timeout = requestTimeout,
): Promise<Answer> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeout);
  try {
    const response = await fetch(path, {
      method,
      signal: controller.signal,
      ...(body !== undefined && {
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify(body),
      }),
    });
    return {
      ok: response.ok,
      status: response.status,
      isHtml: response.headers.get('content-type')?.startsWith('text/html') ?? false,
      text: await response.text(),
    };
  } catch {
    throw new ApiError(
      controller.signal.aborted
        ? 'MediaTrack took too long to answer. Try again.'
        : "Can't reach MediaTrack. Check your connection and try again.",
    );
  } finally {
    clearTimeout(timer);
  }
}

function problemMessage({ status, text }: Answer): string {
  if (status === 401) return 'Wrong email or password, or your session has expired.';
  const fallback = `The API returned ${status}.`;
  try {
    const problem = JSON.parse(text);
    const messages = Object.values<string[]>(problem?.errors ?? {}).flat();
    return messages[0] ?? problem?.title ?? fallback;
  } catch {
    return fallback;
  }
}

async function request<T = void>(method: string, path: string, body?: unknown): Promise<T> {
  const answer = await send(method, path, body);
  if (!answer.ok) {
    const loggedOut = answer.status === 401 && !path.startsWith('/api/auth/login');
    // Several calls can fail together, and only the first still knows the page to return to.
    if (loggedOut && location.pathname !== '/login') void goto(loginPath(new URL(location.href)));
    throw new ApiError(problemMessage(answer), answer.status);
  }
  const unreadable = "The API sent a response the app couldn't read.";
  if (answer.isHtml) throw new ApiError(unreadable, answer.status);
  if (!answer.text) return undefined as T;
  try {
    return JSON.parse(answer.text);
  } catch {
    throw new ApiError(unreadable, answer.status);
  }
}

const entryPath = (entryId: string) => `/api/library/${entryId}`;
const logPath = (entryId: string, logId: string) => `${entryPath(entryId)}/logs/${logId}`;
const episodePath = (entryId: string, season: number, episode: number) =>
  `${entryPath(entryId)}/episodes/${season}/${episode}`;

export const api = {
  register: (email: string, password: string) =>
    request('POST', '/api/auth/register', { email, password }),
  login: (email: string, password: string) =>
    request('POST', '/api/auth/login?useCookies=true', { email, password }),
  logout: () => request('POST', '/api/auth/logout', {}),
  isHealthy: () =>
    send('GET', '/health', undefined, healthTimeout).then(
      ({ ok, text }) => ok && text === 'Healthy',
      () => false,
    ),
  home: () => request<Home>('GET', '/api/home'),
  search: (type: MediaType, query: string) =>
    request<CatalogItem[]>(
      'GET',
      `/api/catalog/${slugForType(type)}?query=${encodeURIComponent(query)}`,
    ),
  library: (type: MediaType) => request<LibraryEntry[]>('GET', `/api/library?type=${type}`),
  addEntry: (entry: AddToLibrary) => request<LibraryEntry>('POST', '/api/library', entry),
  logs: (entryId: string) => request<LogEntry[]>('GET', `${entryPath(entryId)}/logs`),
  saveLog: (entryId: string, logId: string, log: SaveLog) =>
    request('PUT', logPath(entryId, logId), log),
  deleteLog: (entryId: string, logId: string) => request('DELETE', logPath(entryId, logId)),
  seasons: (entryId: string) => request<SeasonSummary[]>('GET', `${entryPath(entryId)}/seasons`),
  episodes: (entryId: string, season: number) =>
    request<Episode[]>('GET', `${entryPath(entryId)}/seasons/${season}`),
  markEpisode: (entryId: string, season: number, episode: number, mark: MarkEpisode) =>
    request('PUT', episodePath(entryId, season, episode), mark),
  unmarkEpisode: (entryId: string, season: number, episode: number) =>
    request('DELETE', episodePath(entryId, season, episode)),
};

export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  throw error;
}
