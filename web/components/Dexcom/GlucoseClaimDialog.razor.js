// A claim (GlucoseClaimDialog.razor): the dialog scrolls as a whole, and its status and Rubin Medical's answer stand at the top. After
// "Send" the family may be far down among the fields they just read, so the dialog goes back to the top, where the change is.
export function showTop(element) {
  const dialog = element?.closest('.hub-dialog');
  if (dialog) {
    dialog.scrollTop = 0;
  }
}
