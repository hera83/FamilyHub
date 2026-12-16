// The list page (FamilyListPage.razor): a list with a PIN code locks again on this screen after some time without a
// touch, a key or the mouse. It is measured here in the browser, so a pc in use is not locked because the kitchen screen
// stands still. The time is checked every few seconds against the last activity, so a tab in the background (where
// timers are slowed down) or a tablet waking up locks as soon as it gets a turn.

const CHECK_MS = 5000;
const ACTIVITY = ['pointerdown', 'pointermove', 'keydown', 'wheel', 'touchstart'];
const OPTIONS = { capture: true, passive: true };

export function watchIdle(dotnet, idleMs) {
  let last = Date.now();
  let told = false;   // tell .NET once per quiet spell

  const onActivity = () => {
    last = Date.now();
    told = false;
  };

  const check = () => {
    if (!told && Date.now() - last >= idleMs) {
      told = true;
      dotnet.invokeMethodAsync('LockAfterIdle').catch(() => {
        // The page or the connection is gone – nothing to lock here.
      });
    }
  };

  const onVisibility = () => {
    if (document.visibilityState === 'visible') {
      check();
    }
  };

  for (const name of ACTIVITY) {
    document.addEventListener(name, onActivity, OPTIONS);
  }
  document.addEventListener('visibilitychange', onVisibility);
  const timer = setInterval(check, CHECK_MS);

  return {
    dispose() {
      clearInterval(timer);
      for (const name of ACTIVITY) {
        document.removeEventListener(name, onActivity, OPTIONS);
      }
      document.removeEventListener('visibilitychange', onVisibility);
    },
  };
}
