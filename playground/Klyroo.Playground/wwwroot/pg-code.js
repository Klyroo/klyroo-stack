// Scrolls the code box of the code panel so the first line the last knob changed (data-highlighted) is in view, without moving the page.
export function revealMarked(box) {
  const line = box?.querySelector('[data-slot="code-line"][data-highlighted="true"]');
  if (!line) return;
  const boxRect = box.getBoundingClientRect();
  const lineRect = line.getBoundingClientRect();
  const outside = lineRect.top < boxRect.top || lineRect.bottom > boxRect.bottom;
  if (outside) box.scrollTop += lineRect.top - boxRect.top - boxRect.height / 3;
}

// Copies the address of the page, which holds the knobs. False when the browser refuses (no permission, no secure origin).
export async function copyLink() {
  try {
    await navigator.clipboard.writeText(location.href);
    return true;
  } catch {
    return false;
  }
}

// Brings the code panel into view and moves the focus to it, so the keyboard goes on from there.
export function showCode() {
  const panel = document.querySelector('.pg-code');
  if (!panel) return false;
  panel.focus({ preventScroll: true });
  panel.scrollIntoView({ block: 'start', behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
  return true;
}

// Scrolls the list of features sideways (it is one row on a phone) so the chosen one is in view, without moving the page.
export function showChosen(list) {
  const item = list?.querySelector('[aria-current="true"]');
  if (!item) return;
  const listRect = list.getBoundingClientRect();
  const itemRect = item.getBoundingClientRect();
  list.scrollLeft += itemRect.left - listRect.left - (listRect.width - itemRect.width) / 2;
}
