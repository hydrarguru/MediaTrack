<script lang="ts">
  import { resolve } from '$app/paths';
  import { api, errorMessage } from '#lib/api.ts';
  import Cover from '#lib/components/Cover.svelte';
  import ErrorBanner from '#lib/components/ErrorBanner.svelte';
  import { entryMeta } from '#lib/format.ts';
  import { label, mediaTypes, statuses } from '#lib/media.ts';
  import type { LibraryEntry, LibraryStatus } from '#lib/types.ts';
  import type { PageProps } from './$types';

  let { params }: PageProps = $props();

  let entries = $state.raw<LibraryEntry[]>();
  let error = $state<string | null>(null);
  let status = $state<LibraryStatus | ''>('');
  let sort = $state<'updated' | 'title'>('updated');

  const media = $derived(mediaTypes.find(({ slug }) => slug === params.type)!);
  const visible = $derived(
    entries
      ?.filter((entry) => !status || entry.status === status)
      .toSorted((a, b) =>
        sort === 'title'
          ? a.item.title.localeCompare(b.item.title, undefined, { sensitivity: 'base' })
          : Date.parse(b.updatedAt) - Date.parse(a.updatedAt),
      ),
  );

  $effect(() => {
    const { type } = media;
    let current = true;
    entries = undefined;
    error = null;
    api.library(type).then(
      (loaded) => {
        if (current) entries = loaded;
      },
      (e) => {
        if (current) error = errorMessage(e);
      },
    );
    return () => {
      current = false;
    };
  });
</script>

<svelte:head>
  <title>{media.name} · MediaTrack</title>
</svelte:head>

<div class="page">
  <h1 class="large-title">{media.name}</h1>
  <nav aria-label="Media type">
    {#each mediaTypes as { slug, name } (slug)}
      <a
        href={resolve('/(app)/library/[type]', { type: slug })}
        aria-current={slug === media.slug ? 'page' : undefined}
      >
        {name}
      </a>
    {/each}
  </nav>
  <div class="filters">
    <label class="field">
      <span class="caption">Status</span>
      <select bind:value={status}>
        <option value="">All</option>
        {#each statuses as value (value)}<option {value}>{label(value)}</option>{/each}
      </select>
    </label>
    <label class="field">
      <span class="caption">Sort by</span>
      <select bind:value={sort}>
        <option value="updated">Recently updated</option>
        <option value="title">Title</option>
      </select>
    </label>
  </div>
  <ErrorBanner message={error} />
  {#if visible?.length === 0}<p class="empty-state">No items to show.</p>{/if}
  <ul>
    {#each visible as entry (entry.id)}
      <li>
        <a
          href={resolve('/(app)/library/[type]/[id]', { type: media.slug, id: entry.id })}
          aria-label="{entry.item.title}, {entryMeta(entry).replace(' · ', ', ')}"
        >
          <Cover url={entry.item.coverUrl} />
          <h2 class="headline">{entry.item.title}</h2>
          <p class="footnote secondary">{entryMeta(entry)}</p>
        </a>
      </li>
    {/each}
  </ul>
</div>

<style>
  nav {
    display: none;
  }

  .filters {
    display: flex;
    flex-wrap: wrap;
    gap: 8px;
  }

  ul {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(130px, 1fr));
    gap: 16px 12px;
  }

  li a {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 6px;
    border-radius: var(--radius-cover);
    color: var(--label);
    text-decoration: none;
  }

  h2 {
    display: -webkit-box;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: 2;
    line-clamp: 2;
    overflow: hidden;
  }

  @media (width >= 700px) {
    ul {
      grid-template-columns: repeat(auto-fill, minmax(160px, 1fr));
    }
  }

  @media (width < 700px) {
    nav {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      padding: 2px;
      border-radius: var(--radius-pill);
      background: var(--fill);
    }

    nav a {
      display: grid;
      place-items: center;
      min-height: var(--hit-target);
      border-radius: var(--radius-pill);
      color: var(--secondary-label);
      font-size: 0.9375rem;
      text-decoration: none;
    }

    nav a[aria-current] {
      background: var(--cell);
      color: var(--label);
      font-weight: 600;
    }
  }
</style>
