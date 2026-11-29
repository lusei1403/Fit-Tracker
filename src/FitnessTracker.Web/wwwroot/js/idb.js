// Minimal IndexedDB wrapper used by the C# repositories.
// Values cross the interop boundary as JSON strings (serialised by C#), and are stored
// as parsed objects so they stay readable in browser dev tools.
const DB_NAME = 'fitness-tracker';
// Version 2 added templates, goals and measurements. Upgrades only ever ADD stores,
// so existing data is never touched.
const DB_VERSION = 2;
const STORES = ['exercises', 'workouts', 'settings', 'templates', 'goals', 'measurements'];

let dbPromise = null;

function openDb() {
    if (dbPromise) return dbPromise;
    dbPromise = new Promise((resolve, reject) => {
        const req = indexedDB.open(DB_NAME, DB_VERSION);
        req.onupgradeneeded = () => {
            const db = req.result;
            for (const name of STORES) {
                if (!db.objectStoreNames.contains(name)) db.createObjectStore(name);
            }
        };
        req.onsuccess = () => resolve(req.result);
        req.onerror = () => { dbPromise = null; reject(req.error); };
        req.onblocked = () => reject(new Error('IndexedDB upgrade blocked by another open tab.'));
    });
    return dbPromise;
}

function done(tx) {
    return new Promise((resolve, reject) => {
        tx.oncomplete = () => resolve();
        tx.onerror = () => reject(tx.error);
        tx.onabort = () => reject(tx.error || new Error('Transaction aborted'));
    });
}

/** Returns [[key, json], ...] for every record in the store. */
export async function getAll(store) {
    const db = await openDb();
    const tx = db.transaction(store, 'readonly');
    const os = tx.objectStore(store);
    const [keys, values] = await Promise.all([
        new Promise((res, rej) => { const r = os.getAllKeys(); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); }),
        new Promise((res, rej) => { const r = os.getAll(); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); }),
    ]);
    return keys.map((k, i) => [String(k), JSON.stringify(values[i])]);
}

export async function put(store, key, json) {
    const db = await openDb();
    const tx = db.transaction(store, 'readwrite');
    tx.objectStore(store).put(JSON.parse(json), key);
    await done(tx);
}

export async function remove(store, key) {
    const db = await openDb();
    const tx = db.transaction(store, 'readwrite');
    tx.objectStore(store).delete(key);
    await done(tx);
}

/** Clears the store and writes all entries in a single transaction (all or nothing). */
export async function replaceAll(store, entries) {
    const db = await openDb();
    const tx = db.transaction(store, 'readwrite');
    const os = tx.objectStore(store);
    os.clear();
    for (const [key, json] of entries) os.put(JSON.parse(json), key);
    await done(tx);
}

/** Asks the browser not to evict our data under storage pressure. */
export async function requestPersistence() {
    if (navigator.storage && navigator.storage.persist) {
        if (await navigator.storage.persisted()) return true;
        return await navigator.storage.persist();
    }
    return false;
}
