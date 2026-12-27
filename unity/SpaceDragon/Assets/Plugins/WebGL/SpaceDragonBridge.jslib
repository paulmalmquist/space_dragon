mergeInto(LibraryManager.library, {
  SDReplaceCheckpoint: function (source, destination) {
    try {
      FS.rename(UTF8ToString(source), UTF8ToString(destination));
      return 1;
    } catch (error) {
      return 0;
    }
  },
  SDPublishSnapshot: function (pointer) {
    if (window.__SPACE_DRAGON_UNITY__) {
      window.__SPACE_DRAGON_UNITY__.latestSnapshot = JSON.parse(UTF8ToString(pointer));
    }
  }
});
