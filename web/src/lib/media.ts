import type { IconName } from './components/Icon.svelte';
import type { LibraryStatus, MediaType } from './types.ts';

export type MediaSlug = 'movies' | 'tv' | 'books' | 'games';

export const mediaTypes: { slug: MediaSlug; type: MediaType; name: string; icon: IconName }[] = [
  { slug: 'movies', type: 'Movie', name: 'Movies', icon: 'movie' },
  { slug: 'tv', type: 'TvShow', name: 'TV', icon: 'tv' },
  { slug: 'books', type: 'Book', name: 'Books', icon: 'book' },
  { slug: 'games', type: 'Game', name: 'Games', icon: 'game' },
];

export const statuses: LibraryStatus[] = [
  'Planned',
  'InProgress',
  'Completed',
  'OnHold',
  'Dropped',
];

export function typeForSlug(slug: string): MediaType | undefined {
  return mediaTypes.find((media) => media.slug === slug)?.type;
}

export function slugForType(type: MediaType): MediaSlug {
  return mediaTypes.find((media) => media.type === type)!.slug;
}

export function label(value: MediaType | LibraryStatus): string {
  return value.replace(/(?<=[a-z])[A-Z]/g, (letter) => ` ${letter.toLowerCase()}`);
}
