const MENTION_PATTERN = /(?<![\p{L}\p{N}._-])@([\p{L}\p{N}_-]+(?:\.[\p{L}\p{N}_-]+)*)/gu;

export function splitCommentContent(content) {
  const text = content ?? "";
  const parts = [];
  let lastIndex = 0;

  for (const match of text.matchAll(MENTION_PATTERN)) {
    const start = match.index ?? 0;
    if (start > lastIndex) {
      parts.push({ text: text.slice(lastIndex, start), mention: false });
    }

    parts.push({ text: match[0], mention: true });
    lastIndex = start + match[0].length;
  }

  if (lastIndex < text.length) {
    parts.push({ text: text.slice(lastIndex), mention: false });
  }

  return parts.length > 0 ? parts : [{ text, mention: false }];
}

export function getActiveMention(text, caretPosition) {
  const beforeCaret = (text ?? "").slice(0, caretPosition);
  const match = beforeCaret.match(/(^|[\s([{])@([\p{L}\p{N}._-]*)$/u);
  if (!match) return null;

  return {
    query: match[2],
    start: beforeCaret.length - match[2].length - 1,
  };
}
