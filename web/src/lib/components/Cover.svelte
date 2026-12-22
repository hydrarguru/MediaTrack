<script lang="ts">
  let { url, size }: { url: string | null; size?: number } = $props();

  let failedUrl = $state<string>();
</script>

<div class="cover" style:width={size ? `${size}px` : undefined}>
  {#if url && url !== failedUrl}
    <img src={url} alt="" loading="lazy" onerror={() => (failedUrl = url)} />
  {/if}
</div>

<style>
  .cover {
    flex: none;
    aspect-ratio: 2 / 3;
    border-radius: var(--radius-cover);
    background: var(--fill);
    box-shadow: var(--cover-shadow);
    overflow: hidden;
  }

  img {
    width: 100%;
    height: 100%;
    object-fit: cover;
  }
</style>
