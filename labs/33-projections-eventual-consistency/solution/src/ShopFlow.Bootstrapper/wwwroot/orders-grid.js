// Lab 33 — the browser's half of the protection. The server sends few messages; each open grid must also turn them into
// few queries: at most ONE request at a time, and not all browsers at the same moment.

/**
 * @param {() => Promise<void>} load  runs the grid's query and renders it
 * @param {{ maxDelayMs?: number, onError?: (e: unknown) => void }} options
 */
export function createReloader(load, { maxDelayMs = 2000, onError = console.error } = {}) {
  let waiting = false;   // a reload is planned: it will read everything that changed until it starts
  let loading = false;
  let missed = false;    // something changed WHILE loading: the answer may already be old

  function request() {
    if (loading) { missed = true; return; }
    if (waiting) return;
    waiting = true;
    // A random delay (jitter): 50 browsers receive the message together, but must not query together.
    setTimeout(run, Math.random() * maxDelayMs);
  }

  async function run() {
    waiting = false;
    loading = true;
    try {
      await load();
    } catch (e) {
      onError(e);
    } finally {
      loading = false;
      if (missed) { missed = false; request(); }
    }
  }

  return { request };
}

/** Reload only when a visible row changed; otherwise offer it ("New data — reload"). */
export function concernsVisibleRows(change, visibleIds) {
  return change.orderIds === null || change.orderIds.some(id => visibleIds.has(id));
}
