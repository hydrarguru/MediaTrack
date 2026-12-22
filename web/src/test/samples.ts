import type { CatalogItem, Episode, LibraryEntry, LogEntry, SeasonSummary } from '#lib/types.ts';

export const catalogItem = (overrides: Partial<CatalogItem> = {}): CatalogItem => ({
  source: 'Tmdb',
  externalId: '95396',
  type: 'TvShow',
  title: 'Severance',
  year: 2022,
  coverUrl: null,
  overview: null,
  creator: null,
  ...overrides,
});

export const entry = ({
  item,
  ...overrides
}: Partial<Omit<LibraryEntry, 'item'>> & { item?: Partial<CatalogItem> } = {}): LibraryEntry => ({
  id: 'entry-1',
  status: 'InProgress',
  updatedAt: '2026-09-01T12:00:00Z',
  ...overrides,
  item: catalogItem(item),
});

export const logEntry = (overrides: Partial<LogEntry> = {}): LogEntry => ({
  id: 'log-1',
  libraryEntryId: 'entry-1',
  startedOn: null,
  finishedOn: null,
  scores: {},
  overallStars: null,
  review: null,
  containsSpoilers: false,
  updatedAt: '2026-09-01T12:00:00Z',
  ...overrides,
});

export const season = (overrides: Partial<SeasonSummary> = {}): SeasonSummary => ({
  seasonNumber: 1,
  name: 'Season 1',
  episodeCount: 9,
  watchedCount: 3,
  airDate: null,
  ...overrides,
});

export const episode = (overrides: Partial<Episode> = {}): Episode => ({
  seasonNumber: 1,
  episodeNumber: 1,
  name: 'Good News About Hell',
  airDate: null,
  runtime: null,
  watchedOn: null,
  note: null,
  ...overrides,
});
