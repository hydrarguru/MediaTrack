export type MediaType = 'Movie' | 'TvShow' | 'Book' | 'Game';
export type LibraryStatus = 'Planned' | 'InProgress' | 'Completed' | 'OnHold' | 'Dropped';
export type CatalogSource = 'Tmdb' | 'Igdb' | 'GoogleBooks';

export type CatalogItem = {
  source: CatalogSource;
  externalId: string;
  type: MediaType;
  title: string;
  year: number | null;
  coverUrl: string | null;
  overview: string | null;
  creator: string | null;
};

export type LibraryEntry = {
  id: string;
  item: CatalogItem;
  status: LibraryStatus;
  updatedAt: string;
};

export type AddToLibrary = {
  id: string;
  source: CatalogSource;
  externalId: string;
  type: MediaType;
  status: LibraryStatus;
};

export type SaveLog = {
  startedOn: string | null;
  finishedOn: string | null;
  scores: Record<string, number>;
  review: string | null;
  containsSpoilers: boolean;
};

export type LogEntry = SaveLog & {
  id: string;
  libraryEntryId: string;
  overallStars: number | null;
  updatedAt: string;
};

export type SeasonSummary = {
  seasonNumber: number;
  name: string;
  episodeCount: number;
  watchedCount: number;
  airDate: string | null;
};

export type Episode = {
  seasonNumber: number;
  episodeNumber: number;
  name: string;
  airDate: string | null;
  runtime: number | null;
  watchedOn: string | null;
  note: string | null;
};

export type MarkEpisode = { watchedOn: string; note: string | null };

export type RecentLog = { entry: LibraryEntry; log: LogEntry };

export type EpisodeProgress = {
  entryId: string;
  watchedCount: number;
  lastSeason: number;
  lastEpisode: number;
};

export type Home = {
  inProgress: LibraryEntry[];
  recentLogs: RecentLog[];
  episodeProgress: EpisodeProgress[] | null;
};
