<script lang="ts">
  import { resolve } from '$app/paths';
  import { api, errorMessage } from '#lib/api.ts';
  import ErrorBanner from '#lib/components/ErrorBanner.svelte';
  import ItemDetail from '#lib/components/ItemDetail.svelte';
  import { mediaTypes } from '#lib/media.ts';
  import type { LibraryEntry } from '#lib/types.ts';
  import type { PageProps } from './$types';

  let { params }: PageProps = $props();

  let entry = $state.raw<LibraryEntry | null>();
  let error = $state<string | null>(null);

  const media = $derived(mediaTypes.find(({ slug }) => slug === params.type)!);
  const title = $derived(entry === null ? 'Item not found' : (entry?.item.title ?? media.name));

  // The API has no call for one entry, so the page finds it in its type's list.
  $effect(() => {
    const { id } = params;
    let current = true;
    entry = undefined;
    error = null;
    api.library(media.type).then(
      (entries) => {
        if (current) entry = entries.find((candidate) => candidate.id === id) ?? null;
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
  <title>{title} · MediaTrack</title>
</svelte:head>

{#if entry}
  {#key entry.id}<ItemDetail {entry} />{/key}
{:else if entry === null}
  <div class="page">
    <h1 class="large-title">Item not found</h1>
    <p>
      <a href={resolve('/(app)/library/[type]', { type: media.slug })}>Go to {media.name}</a>
    </p>
  </div>
{:else if error}
  <div class="page"><ErrorBanner message={error} /></div>
{/if}
