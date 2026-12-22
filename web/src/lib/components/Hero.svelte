<script lang="ts">
  import type { Snippet } from 'svelte';

  let { coverUrl, children }: { coverUrl: string | null; children: Snippet } = $props();

  let failedUrl = $state<string>();
</script>

<section>
  <div class="backdrop">
    {#if coverUrl && coverUrl !== failedUrl}
      <img src={coverUrl} alt="" onerror={() => (failedUrl = coverUrl)} />
    {/if}
  </div>
  <div class="content">{@render children()}</div>
</section>

<style>
  .backdrop {
    position: relative;
    height: 160px;
    background: var(--fill);
    overflow: hidden;
  }

  img {
    width: 100%;
    height: 100%;
    object-fit: cover;
    filter: blur(30px);
    /* Hides the soft edge that blurring leaves. */
    scale: 1.3;
  }

  /* Solid before the text starts, so no cover can lower its contrast.
     The extra pixel stops a line of cover showing at fractional sizes. */
  .backdrop::after {
    position: absolute;
    inset: -1px;
    background: linear-gradient(transparent 20%, var(--background));
    content: '';
  }

  .content {
    position: relative;
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 16px;
    padding: 0 var(--page-margin);
    background: var(--background);
  }
</style>
