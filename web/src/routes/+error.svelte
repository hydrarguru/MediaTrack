<script lang="ts">
  import { resolve } from '$app/paths';
  import { page } from '$app/state';

  const heading = $derived(page.status === 404 ? 'Page not found' : 'Something went wrong');
</script>

<svelte:head>
  <title>{heading} · MediaTrack</title>
</svelte:head>

<main class="page">
  <h1 class="large-title">{heading}</h1>
  <p><a href={resolve('/(app)')}>Go to Home</a></p>
</main>
