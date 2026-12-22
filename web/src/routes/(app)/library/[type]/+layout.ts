import { error } from '@sveltejs/kit';
import { typeForSlug } from '#lib/media.ts';
import type { LayoutLoad } from './$types';

export const load: LayoutLoad = ({ params }) => {
  if (!typeForSlug(params.type)) error(404, 'Page not found');
};
