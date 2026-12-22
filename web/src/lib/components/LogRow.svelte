<script lang="ts">
  import { tick } from 'svelte';
  import { logDates, logScores } from '#lib/format.ts';
  import { renderMarkdown } from '#lib/markdown.ts';
  import type { LogEntry, MediaType } from '#lib/types.ts';

  let {
    log,
    type,
    onedit,
    ondelete,
  }: { log: LogEntry; type: MediaType; onedit: () => void; ondelete: () => void } = $props();

  let revealed = $state(false);
  let review = $state<HTMLElement>();

  const dates = $derived(logDates(log));
  const scores = $derived(logScores(log, type));

  async function reveal() {
    revealed = true;
    await tick();
    review?.focus();
  }
</script>

<li>
  <h3 class="headline">
    {dates}
    {#if log.overallStars !== null}<span class="overall">★ {log.overallStars}</span>{/if}
  </h3>
  {#if scores}<p class="footnote secondary">{scores}</p>{/if}
  {#if log.review}
    {#if log.containsSpoilers && !revealed}
      <button type="button" class="plain reveal" onclick={reveal}>
        Show review (contains spoilers)
      </button>
    {:else}
      <div class="review" tabindex="-1" bind:this={review}>{@html renderMarkdown(log.review)}</div>
    {/if}
  {/if}
  <div class="actions">
    <button type="button" class="plain" aria-label="Edit log: {dates}" onclick={onedit}>
      Edit
    </button>
    <button type="button" class="destructive" aria-label="Delete log: {dates}" onclick={ondelete}>
      Delete
    </button>
  </div>
</li>

<style>
  li {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 4px;
    padding: 12px 16px 4px;
  }

  .overall {
    color: var(--accent-text);
  }

  .reveal {
    justify-self: start;
    margin-left: -16px;
  }

  .review {
    line-height: 1.5;
  }

  .review:focus {
    outline: none;
  }

  .review > :global(*) {
    margin: 0 0 0.75em;
  }

  .review > :global(:is(ul, ol)) {
    padding-left: 1.5em;
    list-style: revert;
  }

  .review > :global(:is(h1, h2, h3, h4, h5, h6)) {
    font-size: 1.0625rem;
  }

  .review :global(img) {
    max-width: 100%;
  }

  .review :global(:is(pre, table)) {
    max-width: 100%;
    overflow-x: auto;
  }
</style>
