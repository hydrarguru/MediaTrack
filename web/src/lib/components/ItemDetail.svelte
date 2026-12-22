<script lang="ts">
  import { onMount, untrack } from 'svelte';
  import { resolve } from '$app/paths';
  import { api, errorMessage } from '#lib/api.ts';
  import { joinParts } from '#lib/format.ts';
  import { label, mediaTypes, statuses } from '#lib/media.ts';
  import { takeDraft, type LogDraft } from '#lib/session.ts';
  import type { LibraryEntry, LibraryStatus, LogEntry } from '#lib/types.ts';
  import { uuidv7 } from '#lib/uuid.ts';
  import Cover from './Cover.svelte';
  import ErrorBanner from './ErrorBanner.svelte';
  import Hero from './Hero.svelte';
  import Icon from './Icon.svelte';
  import LogEditor from './LogEditor.svelte';
  import LogRow from './LogRow.svelte';
  import Seasons from './Seasons.svelte';
  import Sheet from './Sheet.svelte';

  let { entry }: { entry: LibraryEntry } = $props();

  const item = $derived(entry.item);
  const library = $derived(mediaTypes.find(({ type }) => type === item.type)!);

  let status = $state(untrack(() => entry.status));
  let logs = $state.raw<LogEntry[]>();
  let error = $state<string | null>(null);
  let editor = $state.raw<{ draft?: LogDraft } | null>(null);
  let deleting = $state.raw<LogEntry | null>(null);
  let logsHeading: HTMLElement;

  let savedStatus = untrack(() => entry.status);
  let statusQueue = Promise.resolve();
  let latestLoad = 0;

  onMount(() => {
    const draft = takeDraft(entry.id);
    if (draft) editor = { draft };
    void loadLogs();
  });

  async function loadLogs() {
    const load = ++latestLoad;
    try {
      const loaded = await api.logs(entry.id);
      if (load === latestLoad) logs = loaded;
    } catch (e) {
      if (load === latestLoad) error = errorMessage(e);
    }
  }

  // One at a time, so the last choice is also the last one the API saves.
  function changeStatus(next: LibraryStatus) {
    statusQueue = statusQueue.then(() => saveStatus(next));
  }

  async function saveStatus(next: LibraryStatus) {
    error = null;
    const { source, externalId, type } = item;
    try {
      // Adding an item again with a new id is how the API changes its status.
      await api.addEntry({ id: uuidv7(), source, externalId, type, status: next });
      savedStatus = next;
    } catch (e) {
      if (status === next) status = savedStatus;
      error = errorMessage(e);
    }
  }

  async function deleteLog({ id }: LogEntry) {
    deleting = null;
    error = null;
    try {
      await api.deleteLog(entry.id, id);
      logs = logs?.filter((log) => log.id !== id);
      logsHeading.focus();
      await loadLogs();
    } catch (e) {
      error = errorMessage(e);
    }
  }
</script>

<svelte:head>
  <title>{item.title} · MediaTrack</title>
</svelte:head>

<div class="item">
  <a class="back" href={resolve('/(app)/library/[type]', { type: library.slug })}>
    <Icon name="chevron-left" />{library.name}
  </a>
  <Hero coverUrl={item.coverUrl}>
    <div class="heading">
      <div class="cover"><Cover url={item.coverUrl} size={80} /></div>
      <div class="titles">
        <p class="eyebrow">{joinParts([label(item.type), item.year])}</p>
        <h1 class="title2">{item.title}</h1>
        {#if item.creator}<p class="secondary">{item.creator}</p>{/if}
      </div>
    </div>
    <div class="controls">
      <select
        aria-label="Status"
        bind:value={status}
        onchange={(event) => changeStatus(event.currentTarget.value as LibraryStatus)}
      >
        {#each statuses as value (value)}<option {value}>{label(value)}</option>{/each}
      </select>
      <button type="button" class="tinted" onclick={() => (editor = {})}>
        <Icon name="plus" size={18} />Add log
      </button>
    </div>
  </Hero>

  <div class="page">
    <ErrorBanner message={error} />
    {#if item.type === 'TvShow'}<Seasons entryId={entry.id} />{/if}
    <h2 class="title3" tabindex="-1" bind:this={logsHeading}>Logs</h2>
    {#if logs?.length === 0}
      <p class="empty-state">No logs yet. Add one when you start or finish.</p>
    {:else if logs}
      <ul class="group">
        {#each logs as log (log.id)}
          <LogRow
            {log}
            type={item.type}
            onedit={() => (editor = { draft: { entryId: entry.id, logId: log.id, log } })}
            ondelete={() => (deleting = log)}
          />
        {/each}
      </ul>
    {/if}
  </div>
</div>

{#if editor}
  <LogEditor
    {entry}
    draft={editor.draft}
    onsaved={() => {
      editor = null;
      error = null;
      void loadLogs();
    }}
    onclose={() => (editor = null)}
  />
{/if}

<Sheet open={deleting !== null} title="Delete this log?" onclose={() => (deleting = null)}>
  <p class="secondary">Its scores and review are deleted too.</p>
  {#snippet actions()}
    <button type="button" class="destructive" onclick={() => deleting && deleteLog(deleting)}>
      Delete
    </button>
  {/snippet}
</Sheet>

<style>
  .item {
    position: relative;
  }

  .back {
    position: absolute;
    z-index: 1;
    top: 8px;
    left: 8px;
    display: flex;
    align-items: center;
    gap: 4px;
    min-height: var(--hit-target);
    padding: 0 16px 0 8px;
    border-radius: var(--radius-pill);
    background: var(--background);
    text-decoration: none;
  }

  .heading {
    display: flex;
    gap: 16px;
  }

  .cover {
    margin-top: -40px;
  }

  .titles {
    display: grid;
    flex: 1;
    align-content: start;
    gap: 4px;
    min-width: 0;
  }

  .controls {
    display: flex;
    flex-wrap: wrap;
    gap: 8px;
  }

  .controls select {
    border-radius: var(--radius-pill);
  }

  h2:focus {
    outline: none;
  }
</style>
