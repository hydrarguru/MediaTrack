import { criteria } from './criteria.ts';
import { label } from './media.ts';
import type { EpisodeProgress, LibraryEntry, LogEntry, MediaType, RecentLog } from './types.ts';

// Browsers disagree on "Sep" and "Sept", so the names are fixed here.
const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

function dateParts(date: string): { year: number; month: string; day: number } {
  const [year, month, day] = date.split('-').map(Number);
  return { year, month: months[month - 1], day };
}

export function joinParts(parts: (string | number | null | undefined)[]): string {
  return parts.filter((part) => part != null).join(' · ');
}

export function today(now = new Date()): string {
  const pad = (value: number, length: number) => String(value).padStart(length, '0');
  return `${pad(now.getFullYear(), 4)}-${pad(now.getMonth() + 1, 2)}-${pad(now.getDate(), 2)}`;
}

export function longDate(date: string): string {
  const { year, month, day } = dateParts(date);
  return `${day} ${month} ${year}`;
}

export function shortDate(date: string): string {
  const { month, day } = dateParts(date);
  return `${month} ${day}`;
}

export function stars(halfStars: number): string {
  return String(halfStars / 2);
}

export function logDates({ startedOn, finishedOn }: LogEntry): string {
  if (startedOn && finishedOn) return `${longDate(startedOn)} – ${longDate(finishedOn)}`;
  if (finishedOn) return `Finished ${longDate(finishedOn)}`;
  if (startedOn) return `Started ${longDate(startedOn)}`;
  return 'No dates';
}

export function logScores(log: LogEntry, type: MediaType): string {
  return joinParts(
    criteria[type]
      .filter(({ key }) => key in log.scores)
      .map(({ key, label: name }) => `${name} ${stars(log.scores[key])}`),
  );
}

export function entryMeta({ item, status }: LibraryEntry): string {
  return joinParts([item.year, label(status)]);
}

export function progressText(entry: LibraryEntry, progress?: EpisodeProgress): string {
  if (entry.item.type !== 'TvShow') {
    return `Updated ${shortDate(today(new Date(entry.updatedAt)))}`;
  }
  if (!progress) return 'No episodes watched yet';
  const { watchedCount, lastSeason, lastEpisode } = progress;
  const episodes = watchedCount === 1 ? 'episode' : 'episodes';
  return `${watchedCount} ${episodes} watched · last S${lastSeason}E${lastEpisode}`;
}

export function recentMeta({ entry, log }: RecentLog): string {
  return joinParts([
    label(entry.item.type),
    log.overallStars === null ? null : `★ ${log.overallStars.toFixed(1)}`,
    log.finishedOn && shortDate(log.finishedOn),
  ]);
}
