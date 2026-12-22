import type { MediaType } from './types.ts';

// The API's CriteriaTests compare this list with Criteria.cs, so keep its literal form.
export const criteria: Record<MediaType, { key: string; label: string }[]> = {
  Movie: [
    { key: 'story', label: 'Story' },
    { key: 'acting', label: 'Acting' },
    { key: 'visuals', label: 'Visuals' },
    { key: 'soundtrack', label: 'Soundtrack' },
    { key: 'rewatchability', label: 'Rewatchability' },
  ],
  TvShow: [
    { key: 'story', label: 'Story' },
    { key: 'acting', label: 'Acting' },
    { key: 'visuals', label: 'Visuals' },
    { key: 'consistency', label: 'Consistency' },
    { key: 'rewatchability', label: 'Rewatchability' },
  ],
  Book: [
    { key: 'story', label: 'Story' },
    { key: 'characters', label: 'Characters' },
    { key: 'writing', label: 'Writing' },
    { key: 'pacing', label: 'Pacing' },
    { key: 'rereadability', label: 'Rereadability' },
  ],
  Game: [
    { key: 'gameplay', label: 'Gameplay' },
    { key: 'story', label: 'Story' },
    { key: 'visuals', label: 'Visuals' },
    { key: 'soundtrack', label: 'Soundtrack' },
    { key: 'replayability', label: 'Replayability' },
  ],
};
