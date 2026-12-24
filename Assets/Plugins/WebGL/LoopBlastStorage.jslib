// Module 53 (D88): the browser's localStorage, for WebGL players only (WebLocalStorage.cs). Even reading
// window.localStorage throws in a browser that blocks it, so every access is inside the try. Write and remove answer 1
// when it is done and 0 when the browser refused.
mergeInto(LibraryManager.library, {
  // The text under the key, or 0 (null in C#) when there is none or it cannot be read. The buffer is allocated here and
  // freed by the marshalling code Unity generates for a returned string.
  LoopBlast_StorageRead__deps: ['$UTF8ToString', '$stringToNewUTF8'],
  LoopBlast_StorageRead: function (key) {
    try {
      var value = window.localStorage.getItem(UTF8ToString(key));
      return value === null ? 0 : stringToNewUTF8(value);
    } catch (e) {
      return 0;
    }
  },

  LoopBlast_StorageWrite__deps: ['$UTF8ToString'],
  LoopBlast_StorageWrite: function (key, value) {
    try {
      window.localStorage.setItem(UTF8ToString(key), UTF8ToString(value));
      return 1;
    } catch (e) {
      return 0;
    }
  },

  LoopBlast_StorageRemove__deps: ['$UTF8ToString'],
  LoopBlast_StorageRemove: function (key) {
    try {
      window.localStorage.removeItem(UTF8ToString(key));
      return 1;
    } catch (e) {
      return 0;
    }
  }
});
