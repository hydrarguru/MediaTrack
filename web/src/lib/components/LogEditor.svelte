<script lang="ts">
  import { untrack } from 'svelte';
  import { api, ApiError, errorMessage } from '#lib/api.ts';
  import { criteria } from '#lib/criteria.ts';
  import { saveDraft, type LogDraft } from '#lib/session.ts';
  import type { LibraryEntry, SaveLog } from '#lib/types.ts';
  import { uuidv7 } from '#lib/uuid.ts';
  import ErrorBanner from './ErrorBanner.svelte';
  import Sheet from './Sheet.svelte';
  import StarRating from './StarRating.svelte';

  let {
    entry,
    draft,
    onsaved,
    onclose,
  }: {
    entry: LibraryEntry;
    /** An existing log or unsaved text to continue with. */
    draft?: LogDraft;
    onsaved: () => void;
    onclose: () => void;
  } = $props();

  const list = $derived(criteria[entry.item.type]);
  const initial = untrack(() => draft);

  // Made once per opening, so a retry after a lost reply can't create a second log.
  const logId = initial?.logId ?? uuidv7();

  let startedOn = $state(initial?.log.startedOn ?? '');
  let finishedOn = $state(initial?.log.finishedOn ?? '');
  let review = $state(initial?.log.review ?? '');
  let containsSpoilers = $state(initial?.log.containsSpoilers ?? false);
  let scores = $state<Record<string, number | null>>(
    untrack(() =>
      Object.fromEntries(list.map(({ key }) => [key, initial?.log.scores[key] ?? null])),
    ),
  );
  let busy = $state(false);
  let error = $state<string | null>(null);

  function currentLog(): SaveLog {
    return {
      startedOn: startedOn || null,
      finishedOn: finishedOn || null,
      scores: Object.fromEntries(
        Object.entries(scores).filter((score): score is [string, number] => score[1] !== null),
      ),
      review: review.trim() ? review : null,
      containsSpoilers,
    };
  }

  async function save() {
    if (busy) return;
    busy = true;
    error = null;
    const log = currentLog();
    try {
      await api.saveLog(entry.id, logId, log);
      onsaved();
    } catch (e) {
      error = errorMessage(e);
      if (e instanceof ApiError && e.status === 401) saveDraft({ entryId: entry.id, logId, log });
    } finally {
      busy = false;
    }
  }
</script>

<form
  onsubmit={(event) => {
    event.preventDefault();
    void save();
  }}
>
  <Sheet open title="Log entry" {busy} {onclose}>
    <div class="dates">
      <label class="field">
        <span class="caption">Started</span>
        <input type="date" bind:value={startedOn} />
      </label>
      <label class="field">
        <span class="caption">Finished</span>
        <input type="date" bind:value={finishedOn} />
      </label>
    </div>
    {#each list as { key, label } (key)}
      <StarRating {label} bind:value={scores[key]} />
    {/each}
    <label class="field">
      <span class="caption">Review</span>
      <textarea
        rows="6"
        maxlength="20000"
        placeholder="Review (Markdown)"
        bind:value={review}
      ></textarea>
    </label>
    <label class="check">
      <input type="checkbox" bind:checked={containsSpoilers} />
      Contains spoilers
    </label>
    <ErrorBanner message={error} />
    {#snippet actions()}
      <button type="submit" class="filled">{busy ? 'Saving…' : 'Save'}</button>
    {/snippet}
  </Sheet>
</form>

<style>
  .dates {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
    gap: 12px;
  }

  .check {
    display: flex;
    align-items: center;
    gap: 12px;
    min-height: var(--hit-target);
  }
</style>
