<script lang="ts">
  import { untrack } from 'svelte';
  import { errorMessage } from '#lib/api.ts';
  import { today } from '#lib/format.ts';
  import type { Episode, MarkEpisode } from '#lib/types.ts';
  import ErrorBanner from './ErrorBanner.svelte';
  import Sheet from './Sheet.svelte';

  let {
    episode,
    title,
    onsave,
    onclose,
  }: {
    episode: Episode;
    title: string;
    onsave: (mark: MarkEpisode) => Promise<void>;
    onclose: () => void;
  } = $props();

  let watchedOn = $state(untrack(() => episode.watchedOn ?? today()));
  let note = $state(untrack(() => episode.note ?? ''));
  let busy = $state(false);
  let error = $state<string | null>(null);

  async function save() {
    if (busy) return;
    busy = true;
    error = null;
    try {
      await onsave({ watchedOn, note: note.trim() ? note : null });
      onclose();
    } catch (e) {
      error = errorMessage(e);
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
  <Sheet open {title} {busy} {onclose}>
    <label class="field">
      <span class="caption">Watched</span>
      <input type="date" required bind:value={watchedOn} />
    </label>
    <label class="field">
      <span class="caption">Note</span>
      <textarea rows="3" maxlength="500" bind:value={note}></textarea>
    </label>
    <ErrorBanner message={error} />
    {#snippet actions()}
      <button type="submit" class="filled">{busy ? 'Saving…' : 'Save'}</button>
    {/snippet}
  </Sheet>
</form>
