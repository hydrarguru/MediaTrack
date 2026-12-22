import MarkdownIt from 'markdown-it';

// The defaults escape HTML and refuse script links, which makes the result safe for {@html}.
const markdown = new MarkdownIt();

markdown.renderer.rules.link_open = (tokens, index, options, _env, self) => {
  tokens[index].attrSet('target', '_blank');
  tokens[index].attrSet('rel', 'noopener noreferrer');
  return self.renderToken(tokens, index, options);
};

export function renderMarkdown(source: string): string {
  return markdown.render(source);
}
