var DE_IDBFS_SyncBusy = false;
var DE_IDBFS_SyncPending = false;

function DE_IDBFS_Flush() {
  if (DE_IDBFS_SyncBusy) {
    DE_IDBFS_SyncPending = true;
    return;
  }
  if (typeof FS === 'undefined' || typeof FS.syncfs !== 'function') {
    console.warn('[DEAD-EARTH Web] IDBFS sync is unavailable in this browser session.');
    return;
  }

  DE_IDBFS_SyncBusy = true;
  FS.syncfs(false, function (error) {
    DE_IDBFS_SyncBusy = false;
    if (error) {
      console.error('[DEAD-EARTH Web] Browser save sync failed.', error);
    }
    if (DE_IDBFS_SyncPending) {
      DE_IDBFS_SyncPending = false;
      DE_IDBFS_Flush();
    }
  });
}

mergeInto(LibraryManager.library, {
  DE_SyncPersistentData: function () {
    try {
      // Serialize syncfs operations. Saves triggered while an IndexedDB write is
      // active request one final pass after that write completes.
      DE_IDBFS_Flush();
    } catch (error) {
      console.error('[DEAD-EARTH Web] Browser save sync threw an exception.', error);
    }
  }
});
