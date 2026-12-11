mergeInto(LibraryManager.library, {
  Chu2uGetCssViewportWidth: function () {
    var vv = window.visualViewport;
    return Math.round(vv ? vv.width : (window.innerWidth || 0));
  },
  Chu2uGetCssViewportHeight: function () {
    var vv = window.visualViewport;
    return Math.round(vv ? vv.height : (window.innerHeight || 0));
  },
  Chu2uHasCoarsePointer: function () {
    var coarse = !!(window.matchMedia && window.matchMedia("(pointer: coarse)").matches);
    return coarse ? 1 : 0;
  }
});
