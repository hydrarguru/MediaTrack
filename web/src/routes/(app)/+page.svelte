<script lang="ts">
  import { onMount } from 'svelte';
  import { resolve } from '$app/paths';
  import { api, errorMessage } from '#lib/api.ts';
  import Cover from '#lib/components/Cover.svelte';
  import ErrorBanner from '#lib/components/ErrorBanner.svelte';
  import Hero from '#lib/components/Hero.svelte';
  import Icon from '#lib/components/Icon.svelte';
  import { entryMeta, joinParts, progressText, recentMeta } from '#lib/format.ts';
  import { label, slugForType } from '#lib/media.ts';
  import type { Home, LibraryEntry, LogEntry, MediaType } from '#lib/types.ts';

  const cardStep = 312;
  const verbs: Record<MediaType, string> = {
    Movie: 'watching',
    TvShow: 'watching',
    Book: 'reading',
    Game: 'playing',
  };

  let home = $state.raw<Home>();
  let error = $state<string | null>(null);
  let row = $state<HTMLElement>();

  const [first, others] = $derived([home?.inProgress[0], home?.inProgress.slice(1) ?? []]);

  onMount(async () => {
    try {
      home = await api.home();
    } catch (e) {
      error = errorMessage(e);
    }
  });

  const itemPath = ({ id, item }: LibraryEntry) =>
    resolve('/(app)/library/[type]/[id]', { type: slugForType(item.type), id });

  const progress = (entry: LibraryEntry) =>
    progressText(
      entry,
      home?.episodeProgress?.find(({ entryId }) => entryId === entry.id),
    );

  const reviewPreview = ({ review, containsSpoilers }: LogEntry) =>
    review && containsSpoilers ? 'Review hidden: contains spoilers' : review;
</script>

<svelte:head>
  <title>Home · MediaTrack</title>
</svelte:head>

{#if first}
  <h1 class="visually-hidden">Home</h1>
  <Hero coverUrl={first.item.coverUrl}>
    <div class="lead">
      <p class="eyebrow">Continue {verbs[first.item.type]}</p>
      <h2 class="large-title">{first.item.title}</h2>
      <p class="secondary">{joinParts([label(first.item.type), first.item.year])}</p>
      <p>{progress(first)}</p>
      <a class="filled" href={itemPath(first)} aria-label="Open {first.item.title}">Open</a>
    </div>
  </Hero>
{/if}

<div class="page">
  {#if !first}<h1 class="large-title">Home</h1>{/if}
  <ErrorBanner message={error} />

  {#if home}
    {#if !first}
      <p class="empty-state">
        Nothing in progress. Set an item's status to In progress to see it here.
      </p>
    {/if}

    {#if others.length}
      <div class="row-heading">
        <h2 class="title3">In progress</h2>
        <div class="row-buttons">
          <button
            type="button"
            class="icon-button"
            aria-label="Previous in progress item"
            onclick={() => row?.scrollBy({ left: -cardStep })}
          >
            <Icon name="chevron-left" />
          </button>
          <button
            type="button"
            class="icon-button"
            aria-label="Next in progress item"
            onclick={() => row?.scrollBy({ left: cardStep })}
          >
            <Icon name="chevron-right" />
          </button>
        </div>
      </div>
      <ul class="row" bind:this={row}>
        {#each others as entry (entry.id)}
          <li>
            <a class="card" href={itemPath(entry)}>
              <span class="card-backdrop"><Cover url={entry.item.coverUrl} /></span>
              <Cover url={entry.item.coverUrl} size={72} />
              <span class="card-text">
                <span class="title3 clamp">{entry.item.title}</span>
                <span class="footnote">{label(entry.item.type)} · {entryMeta(entry)}</span>
                <strong class="footnote">{progress(entry)}</strong>
              </span>
            </a>
          </li>
        {/each}
      </ul>
    {/if}

    <h2 class="title3">Recently logged</h2>
    {#if home.recentLogs.length}
      <ul class="group">
        {#each home.recentLogs as recent (recent.log.id)}
          {const preview = $derived(reviewPreview(recent.log))}
          <li>
            <a class="log" href={itemPath(recent.entry)}>
              <Cover url={recent.entry.item.coverUrl} size={34} />
              <span class="log-text">
                <span class="headline">{recent.entry.item.title}</span>
                <span class="footnote secondary">{recentMeta(recent)}</span>
                {#if preview}<span class="clamp">{preview}</span>{/if}
              </span>
              <Icon name="chevron-right" size={14} />
            </a>
          </li>
        {/each}
      </ul>
    {:else}
      <p class="empty-state">No log entries yet. Open an item to log it.</p>
    {/if}
  {/if}
</div>

<style>
  .lead {
    display: grid;
    gap: 4px;
  }

  .lead a {
    justify-self: start;
    margin-top: 12px;
    padding: 10px 28px;
  }

  .row-heading {
    display: flex;
    align-items: center;
    justify-content: space-between;
  }

  .row {
    display: flex;
    gap: 12px;
    /* Room for the focus ring, which scrolling would clip. */
    margin: -4px;
    padding: 4px;
    overflow-x: auto;
    scroll-behavior: smooth;
  }

  .row li {
    flex: none;
    width: 300px;
  }

  .card {
    position: relative;
    display: flex;
    align-items: center;
    gap: 16px;
    min-height: 140px;
    padding: 16px;
    border-radius: var(--radius-cell);
    color: var(--card-text);
    text-decoration: none;
    overflow: hidden;
    isolation: isolate;
  }

  .card-backdrop {
    position: absolute;
    z-index: -1;
    inset: 0;
    overflow: hidden;
  }

  .card-backdrop > :global(.cover) {
    width: 100%;
    filter: blur(28px);
    scale: 1.3;
  }

  .card-backdrop::after {
    position: absolute;
    inset: 0;
    background: var(--card-scrim);
    content: '';
  }

  .card-text,
  .log-text {
    display: grid;
    flex: 1;
    gap: 4px;
    min-width: 0;
  }

  .clamp {
    display: -webkit-box;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: 2;
    line-clamp: 2;
    overflow: hidden;
  }

  .log {
    display: flex;
    align-items: center;
    gap: 12px;
    padding: 11px 16px;
    color: var(--label);
    text-decoration: none;
  }

  /* The list clips an outline drawn outside the row. */
  .log:focus-visible {
    outline-offset: -2px;
  }

  @media (width < 700px) {
    .row-buttons {
      display: none;
    }

    .row {
      flex-direction: column;
    }

    .row li {
      width: 100%;
    }
  }
</style>
