// Runs inside Playwright's isolated player page. Reading the in-memory
// mount alone cannot prove that a reload will recover the checkpoint.
// Observe Unity's own write without triggering a sync or writing any data.
export async function persistedSave({chapter, key}) {
  const api = chapter ? window.__SPACE_DRAGON_UNITY__ : window.__SPACE_DRAGON_TOWN_DRIVE__;
  const mountNode = api?.instance?.Module?.__unityIdbfsMount;
  if (mountNode?.mount?.idbPersistState !== 0) return false;
  const pending = [];
  function visit(node, filePath) {
    if (node.contents instanceof Uint8Array) {
      const bytes = node.contents.slice(0, node.usedBytes ?? node.contents.length);
      if (chapter) {
        if (filePath.endsWith('/story/scenes/initial/' + key) || /\/story\/[abc]\.save$/.test(filePath))
          pending.push({ filePath, bytes });
        return;
      }
      // Unity owns the preference-file encoding. Inspect only files carrying
      // this lab's key; compare raw bytes rather than reconstructing the file.
      const containsKey = ['utf-8', 'utf-16le'].some(encoding => new TextDecoder(encoding).decode(bytes).includes(key));
      if (containsKey) pending.push({ filePath, bytes });
    } else if (node.contents && typeof node.contents === 'object') {
      for (const [name, child] of Object.entries(node.contents)) visit(child, filePath + '/' + name);
    }
  }
  visit(mountNode, mountNode.mount.mountpoint);
  if (!pending.length) return false;
  // The story test starts with an empty browser profile. By the first
  // flight it has rotated the campaign once and written all three files.
  if (chapter) {
    const checkpoint = pending.find(p => p.filePath.endsWith('/' + key));
    if (!checkpoint || pending.length !== 4 || pending.some(p => !p.bytes.length)) return false;
    const story = checkpoint.filePath.slice(0, -('/scenes/initial/' + key).length);
    if (!['a','b','c'].every(slot => pending.some(p => p.filePath === story + '/' + slot + '.save'))) return false;
  }
  if (!(await indexedDB.databases()).some(db => db.name === '/idbfs')) return false;
  const stored = await new Promise((resolve, reject) => {
    let database;
    const timeout = setTimeout(() => { database?.close(); reject(new Error('Read-only persistence inspection timed out.')); }, 5000);
    const finish = (error, value) => { clearTimeout(timeout); database?.close(); error ? reject(error) : resolve(value); };
    const request = indexedDB.open('/idbfs');
    // Never create a database if storage disappears between discovery/open.
    request.onupgradeneeded = () => request.transaction.abort();
    request.onerror = () => finish(request.error);
    request.onsuccess = () => {
      database = request.result;
      if (!database.objectStoreNames.contains('FILE_DATA')) { finish(null, null); return; }
      const transaction = database.transaction('FILE_DATA', 'readonly');
      const values = new Map();
      transaction.onerror = () => finish(transaction.error);
      transaction.onabort = () => finish(transaction.error || new Error('Persistence inspection aborted.'));
      transaction.oncomplete = () => finish(null, values);
      const store = transaction.objectStore('FILE_DATA');
      for (const { filePath } of pending) {
        const read = store.get(filePath);
        read.onsuccess = () => values.set(filePath, read.result?.contents);
      }
    };
  });
  if (!stored || mountNode.mount.idbPersistState !== 0) return false;
  const files = [];
  for (const { filePath, bytes } of pending) {
    const saved = stored.get(filePath);
    if (!(saved instanceof Uint8Array) || saved.length !== bytes.length || !bytes.every((value, i) => value === saved[i])) return false;
    if (chapter) continue;
    const hash = await crypto.subtle.digest('SHA-256', saved);
    files.push({ path: filePath, bytes: saved.length,
      sha256: Array.from(new Uint8Array(hash), value => value.toString(16).padStart(2, '0')).join('') });
  }
  // No paths, identifiers, hashes or family state in the chapter receipt.
  if (chapter) return { campaignCopies: 3, sceneCheckpoint: true, persistState: 0 };
  return { key, database: '/idbfs', store: 'FILE_DATA', persistState: 0, files,
    scope: 'Read-only persisted bytes match the key-scoped in-memory preference file after Unity IDBFS commit. No test-triggered synchronization.' };
}

export async function waitForPlayerSave(page, chapter) {
  const started = Date.now();
  const key = chapter ? 'space-dragon.unity.first-contact.v1' : 'space-dragon.unity.drive.v1';
  const handle = await page.waitForFunction(persistedSave, {chapter, key}, {timeout:60000, polling:150});
  try {
    return { ...await handle.jsonValue(), waitMs: Date.now() - started };
  } finally {
    await handle.dispose();
  }
}
