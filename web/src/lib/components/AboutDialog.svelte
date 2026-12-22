<script lang="ts">
  import { asset } from '$app/paths';
  import Sheet from './Sheet.svelte';

  let { open, onclose }: { open: boolean; onclose: () => void } = $props();
</script>

<Sheet {open} title="About MediaTrack" closeLabel="Close" {onclose}>
  <img class="icon" src={asset('icon.png')} alt="" width="96" height="96" />
  <p class="caption secondary center">Version {__APP_VERSION__}</p>
  <div class="attribution caption secondary">
    <img src={asset('tmdb-logo.png')} alt="TMDB" width="92" height="12" />
    <p>
      This application uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise
      approved by TMDB.
    </p>
  </div>
  <div class="attribution caption secondary">
    <img src={asset('powered-by-google.png')} alt="Powered by Google" width="31" height="15" />
    <p>Book data and cover images come from the Google Books API.</p>
  </div>
  <p class="caption secondary">Game data comes from IGDB (igdb.com), a Twitch company.</p>
  <p class="caption secondary center">Copyright (c) 2026 hydrarguru</p>
</Sheet>

<style>
  .icon {
    justify-self: center;
  }

  .center {
    text-align: center;
  }

  .attribution {
    display: grid;
    gap: 6px;
  }
</style>
