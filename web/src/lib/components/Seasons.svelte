<script lang="ts">
  import { onMount, tick } from 'svelte';
  import { SvelteSet } from 'svelte/reactivity';
  import { api, errorMessage } from '#lib/api.ts';
  import { today } from '#lib/format.ts';
  import type { Episode, MarkEpisode, SeasonSummary } from '#lib/types.ts';
  import EpisodeEditor from './EpisodeEditor.svelte';
  import ErrorBanner from './ErrorBanner.svelte';
  import Icon from './Icon.svelte';

  let { entryId }: { entryId: string } = $props();

  let seasons = $state<SeasonSummary[]>([]);
  let selected = $state<number | null>(null);
  let episodes = $state<Episode[]>([]);
  let editing = $state<Episode | null>(null);
  let marking = $state(false);
  let error = $state<string | null>(null);

  const saving = new SvelteSet<Episode>();

  onMount(async () => {
    try {
      seasons = await api.seasons(entryId);
    } catch (e) {
      error = errorMessage(e);
    }
  });

  $effect(() => {
    if (selected === null) return;
    let current = true;
    episodes = [];
    error = null;
    api.episodes(entryId, selected).then(
      (loaded) => {
        if (current) episodes = loaded;
      },
      (e) => {
        if (current) error = errorMessage(e);
      },
    );
    return () => {
      current = false;
    };
  });

  const titleOf = ({ episodeNumber, name }: Episode) => `${episodeNumber}. ${name}`;

  function changeWatchedCount({ seasonNumber }: Episode, change: number) {
    const season = seasons.find((candidate) => candidate.seasonNumber === seasonNumber);
    if (season) season.watchedCount += change;
  }

  async function mark(episode: Episode, { watchedOn, note }: MarkEpisode) {
    saving.add(episode);
    try {
      const { seasonNumber, episodeNumber } = episode;
      await api.markEpisode(entryId, seasonNumber, episodeNumber, { watchedOn, note });
      if (episode.watchedOn === null) changeWatchedCount(episode, 1);
      episode.watchedOn = watchedOn;
      episode.note = note;
    } finally {
      saving.delete(episode);
    }
  }

  async function unmark(episode: Episode) {
    saving.add(episode);
    try {
      await api.unmarkEpisode(entryId, episode.seasonNumber, episode.episodeNumber);
      episode.watchedOn = null;
      changeWatchedCount(episode, -1);
    } finally {
      saving.delete(episode);
    }
  }

  async function toggle(episode: Episode, checkbox: HTMLInputElement) {
    const hadFocus = document.activeElement === checkbox;
    error = null;
    try {
      if (checkbox.checked) await mark(episode, { watchedOn: today(), note: episode.note });
      else await unmark(episode);
    } catch (e) {
      error = errorMessage(e);
      checkbox.checked = episode.watchedOn !== null;
    }
    await tick();
    // Browsers drop focus from a control while it is disabled.
    if (hadFocus && document.activeElement === document.body) checkbox.focus();
  }

  async function markSeason() {
    if (marking) return;
    marking = true;
    error = null;
    try {
      for (const episode of episodes) {
        if (episode.watchedOn !== null || saving.has(episode)) continue;
        await mark(episode, { watchedOn: today(), note: episode.note });
      }
    } catch (e) {
      error = errorMessage(e);
    } finally {
      marking = false;
    }
  }
</script>

<section>
  <h2 class="title3">Seasons</h2>
  <ErrorBanner message={error} />
  <select aria-label="Season" bind:value={selected}>
    <option value={null} disabled>Choose a season</option>
    {#each seasons as { seasonNumber, name, watchedCount, episodeCount } (seasonNumber)}
      <option value={seasonNumber}>{name} · {watchedCount}/{episodeCount} watched</option>
    {/each}
  </select>
  {#if episodes.length}
    <button type="button" class="plain" aria-disabled={marking} onclick={markSeason}>
      Mark season watched
    </button>
    <ul class="group">
      {#each episodes as episode (episode.episodeNumber)}
        {const title = $derived(titleOf(episode))}
        <li>
          <label>
            <input
              type="checkbox"
              aria-label="Watched {title}"
              checked={episode.watchedOn !== null}
              disabled={saving.has(episode)}
              onchange={(event) => toggle(episode, event.currentTarget)}
            />
          </label>
          <button
            type="button"
            class="episode"
            aria-label="Edit note and date for {title}"
            onclick={() => (editing = episode)}
          >
            <span class="text">
              <span>{title}</span>
              {#if episode.note}<span class="note footnote secondary">{episode.note}</span>{/if}
            </span>
            <Icon name="chevron-right" size={14} />
          </button>
        </li>
      {/each}
    </ul>
  {/if}
</section>

{#if editing}
  <EpisodeEditor
    episode={editing}
    title={titleOf(editing)}
    onsave={(watch) => mark(editing!, watch)}
    onclose={() => (editing = null)}
  />
{/if}

<style>
  section {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 8px;
  }

  section > button {
    justify-self: center;
  }

  li {
    display: flex;
    align-items: center;
  }

  label {
    display: grid;
    flex: none;
    place-items: center;
    width: 48px;
    height: var(--hit-target);
    margin-left: 4px;
  }

  .episode {
    flex: 1;
    justify-content: space-between;
    min-width: 0;
    padding: 11px 16px 11px 8px;
    border-radius: 0;
    color: var(--label);
    font-weight: 400;
    text-align: left;
  }

  /* The list clips an outline drawn outside the row. */
  .episode:focus-visible {
    outline-offset: -2px;
  }

  .text {
    display: grid;
    gap: 2px;
    min-width: 0;
  }

  .note {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
</style>
