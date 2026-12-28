mergeInto(LibraryManager.library, {
  DE_SyncPersistentData: function () {
    try {
      if (typeof FS === 'undefined' || typeof FS.syncfs !== 'function') {
        console.warn('[DEAD-EARTH Web] IDBFS sync is unavailable in this browser session.');
        return;
      }

      // Persist Unity persistentDataPath changes into browser IndexedDB.
      FS.syncfs(false, function (error) {
        if (error) {
          console.error('[DEAD-EARTH Web] Browser save sync failed.', error);
        }
      });
    } catch (error) {
      console.error('[DEAD-EARTH Web] Browser save sync threw an exception.', error);
    }
  }
});
