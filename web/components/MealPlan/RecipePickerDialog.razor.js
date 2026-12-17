// Recipe picker (RecipePickerDialog.razor): the dialog scrolls as a whole. Opening a Mambeno preview starts at the top,
// and "Tilbage" returns to where the family was in the list. Returns the position it replaced.
export function scrollDialogTo(element, top) {
  const dialog = element.closest('.hub-dialog');
  if (!dialog) {
    return 0;
  }

  const previous = dialog.scrollTop;
  dialog.scrollTop = top;
  return previous;
}

// The category row scrolls sideways. When a category is chosen for the family (the course's own, e.g. "Dessert"), it
// may sit outside the visible part – scroll it into view.
export function revealSelected(root) {
  for (const row of root.querySelectorAll('.mp-picker__chips .hub-choice')) {
    const chip = row.querySelector('[aria-checked="true"]');
    if (!chip) {
      continue;
    }

    const left = chip.offsetLeft - row.offsetLeft;
    const right = left + chip.offsetWidth;
    if (left < row.scrollLeft || right > row.scrollLeft + row.clientWidth * 0.8) {
      row.scrollTo({ left: Math.max(0, left - row.clientWidth * 0.25), behavior: 'smooth' });
    }
  }
}
