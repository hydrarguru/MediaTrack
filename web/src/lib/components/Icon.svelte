<script module lang="ts">
  const paths = {
    home: 'M3 10.5 L12 3 L21 10.5 M5 9 V21 H10 V15 H14 V21 H19 V9',
    library: 'M4 4 H8 V20 H4 Z M10 4 H14 V20 H10 Z M16 5.2 L19.6 4.3 L22 19 L18.4 19.9 Z',
    search: 'M4 11 A7 7 0 1 0 18 11 A7 7 0 1 0 4 11 M16 16 L21 21',
    'chevron-right': 'M9 5 L16 12 L9 19',
    'chevron-left': 'M15 5 L8 12 L15 19',
    alert: 'M3 12 A9 9 0 1 0 21 12 A9 9 0 1 0 3 12 M12 7 L12 13 M12 16.5 L12 16.51',
    close: 'M6 6 L18 18 M18 6 L6 18',
    plus: 'M12 5 V19 M5 12 H19',
    check: 'M5 12.5 L10 17.5 L19 7',
    movie: 'M3 12 A9 9 0 1 0 21 12 A9 9 0 1 0 3 12 M10 8.5 L16 12 L10 15.5 Z',
    tv: 'M3 5 H21 V16 H3 Z M9 20 H15 M12 16 V20',
    book: 'M4 5 C7 4.2 10 4.2 12 6 C14 4.2 17 4.2 20 5 V19 C17 18.2 14 18.2 12 20 C10 18.2 7 18.2 4 19 Z M12 6 V20',
    game: 'M8 9 H16 C19 9 21 11 21 14 C21 16.5 19.5 18 17.5 18 L15.5 16.5 H8.5 L6.5 18 C4.5 18 3 16.5 3 14 C3 11 5 9 8 9 Z M8 12 V15 M6.5 13.5 H9.5 M15.5 12.5 H15.51 M17.5 14.5 H17.51',
    user: 'M12 12 A4 4 0 1 0 12 4 A4 4 0 1 0 12 12 M4 20 C4 16 7 14 12 14 C17 14 20 16 20 20',
  };

  export type IconName = keyof typeof paths;
</script>

<script lang="ts">
  let { name, size = 22 }: { name: IconName; size?: number } = $props();
</script>

<svg viewBox="0 0 24 24" width={size} height={size} aria-hidden="true">
  <path d={paths[name]} />
</svg>

<style>
  svg {
    flex: none;
    fill: none;
    stroke: currentColor;
    stroke-width: 1.8;
    stroke-linecap: round;
    stroke-linejoin: round;
  }
</style>
