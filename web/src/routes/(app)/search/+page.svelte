<script lang="ts">
  import { tick } from 'svelte';
  import { SvelteSet } from 'svelte/reactivity';
  import { api, errorMessage } from '#lib/api.ts';
  import Cover from '#lib/components/Cover.svelte';
  import ErrorBanner from '#lib/components/ErrorBanner.svelte';
  import Icon from '#lib/components/Icon.svelte';
  import { label, mediaTypes, statuses } from '#lib/media.ts';
  import type { CatalogItem, LibraryStatus, MediaType } from '#lib/types.ts';
  import { uuidv7 } from '#lib/uuid.ts';

  let type = $state<MediaType>('Movie');
  let query = $state('');
  let addAs = $state<LibraryStatus>('Planned');
  let results = $state.raw<CatalogItem[]>([]);
  let message = $state('');
  let error = $state<string | null>(null);

  const added = new SvelteSet<string>();
  const adding = new Set<string>();
  const attempts = new Map<string, { id: string; status: LibraryStatus }>();
  let latestSearch = 0;

  function clear() {
    latestSearch++;
    results = [];
    message = '';
    error = null;
    added.clear();
  }

  async function search() {
    const text = query.trim();
    if (!text) return;
    clear();
    const current = latestSearch;
    message = 'Searching…';
    try {
      const found = await api.search(type, text);
      if (current !== latestSearch) return;
      results = found;
      message = resultMessage(found.length);
    } catch (e) {
      if (current !== latestSearch) return;
      message = '';
      error = errorMessage(e);
    }
  }

  function resultMessage(count: number): string {
    if (count === 0) return 'No results. Try another title.';
    return count === 1 ? '1 result' : `${count} results`;
  }

  // The API ignores a repeated id, so a retry reuses it but another status needs a new one.
  function attemptId({ externalId }: CatalogItem, status: LibraryStatus): string {
    const last = attempts.get(externalId);
    if (last?.status === status) return last.id;
    const id = uuidv7();
    attempts.set(externalId, { id, status });
    return id;
  }

  async function add(item: CatalogItem, button: HTMLElement) {
    const { source, externalId, type: itemType, title } = item;
    if (adding.has(externalId)) return;
    adding.add(externalId);
    error = null;
    const current = latestSearch;
    const status = addAs;
    try {
      await api.addEntry({
        id: attemptId(item, status),
        source,
        externalId,
        type: itemType,
        status,
      });
      attempts.delete(externalId);
      if (current !== latestSearch) return;
      const hadFocus = document.activeElement === button;
      added.add(externalId);
      message = `Added ${title}`;
      await tick();
      if (hadFocus) document.getElementById(`added-${externalId}`)?.focus();
    } catch (e) {
      error = errorMessage(e);
    } finally {
      adding.delete(externalId);
    }
  }
</script>

<svelte:head>
  <title>Search · MediaTrack</title>
</svelte:head>

<div class="page">
  <h1 class="large-title">Search</h1>
  <form
    role="search"
    onsubmit={(event) => {
      event.preventDefault();
      void search();
    }}
  >
    <fieldset class="types">
      <legend class="visually-hidden">Media type</legend>
      {#each mediaTypes as media (media.slug)}
        <label>
          <input
            class="visually-hidden"
            type="radio"
            name="type"
            value={media.type}
            bind:group={type}
            onchange={clear}
          />
          {media.name}
        </label>
      {/each}
    </fieldset>
    <div class="query">
      <input
        type="search"
        aria-label="Search by title"
        placeholder="Search by title"
        bind:value={query}
        oninput={() => {
          if (!query.trim()) clear();
        }}
      />
      <button type="submit" class="filled">Search</button>
    </div>
    <label class="add-as">
      <span class="secondary">Add as</span>
      <select bind:value={addAs}>
        {#each statuses as value (value)}<option {value}>{label(value)}</option>{/each}
      </select>
    </label>
  </form>
  <ErrorBanner message={error} />
  <p role="status" class="secondary">{message}</p>
  {#if results.length}
    <ul class="group">
      {#each results as item}
        <li>
          <Cover url={item.coverUrl} size={60} />
          <div class="details">
            <h2 class="headline">{item.title}{item.year === null ? '' : ` (${item.year})`}</h2>
            {#if item.creator}<p class="secondary">by {item.creator}</p>{/if}
            {#if item.overview}<p class="overview footnote secondary">{item.overview}</p>{/if}
            {#if item.source === 'GoogleBooks'}
              <a
                href="https://books.google.com/books?id={encodeURIComponent(item.externalId)}"
                target="_blank"
                rel="noopener noreferrer"
              >
                View on Google Books
              </a>
            {/if}
          </div>
          {#if added.has(item.externalId)}
            <p id="added-{item.externalId}" class="added secondary" tabindex="-1">
              <Icon name="check" size={16} />Added
            </p>
          {:else}
            <button
              type="button"
              class="tinted"
              aria-label="Add {item.title}"
              onclick={(event) => add(item, event.currentTarget)}
            >
              Add
            </button>
          {/if}
        </li>
      {/each}
    </ul>
  {/if}
</div>

<style>
  form {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 12px;
  }

  .types {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    max-width: 560px;
    padding: 2px;
    border-radius: var(--radius-pill);
    background: var(--fill);
  }

  .types label {
    position: relative;
    display: grid;
    place-items: center;
    min-height: var(--hit-target);
    border-radius: var(--radius-pill);
    color: var(--secondary-label);
    font-size: 0.9375rem;
    cursor: pointer;
  }

  .types label:has(:checked) {
    background: var(--cell);
    color: var(--label);
    font-weight: 600;
  }

  .types label:has(:focus-visible) {
    outline: 2px solid var(--accent);
    outline-offset: 2px;
  }

  .query {
    display: flex;
    gap: 8px;
  }

  .query input {
    flex: 1;
  }

  .add-as {
    display: flex;
    align-items: center;
    gap: 8px;
  }

  li {
    display: flex;
    align-items: start;
    gap: 12px;
    padding: 12px 16px;
  }

  .details {
    display: grid;
    flex: 1;
    gap: 2px;
    min-width: 0;
  }

  .details a {
    display: inline-flex;
    align-items: center;
    min-height: var(--hit-target);
  }

  .overview {
    display: -webkit-box;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: 3;
    line-clamp: 3;
    overflow: hidden;
  }

  .added {
    display: flex;
    align-items: center;
    gap: 4px;
    min-height: var(--hit-target);
  }
</style>
