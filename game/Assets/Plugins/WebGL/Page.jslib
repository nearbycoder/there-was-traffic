// What the game has to ask the page. Called from Scripts/App/Picture.cs and Scripts/Audio/Sound.cs.
mergeInto(LibraryManager.library, {
  TrafficCanFill: function () { return document.fullscreenEnabled || document.webkitFullscreenEnabled ? 1 : 0; },
  // A browser that does not allow full screen at once is asked again by Unity at the next click, whatever that one is meant for. Not if the game forgets about it.
  TrafficStay__deps: ['emscripten_exit_fullscreen'],
  TrafficStay: function () { _emscripten_exit_fullscreen(); },
  // Browsers stay silent until somebody clicks or presses a key. WEBAudio is Unity's own.
  TrafficHear__deps: ['$WEBAudio'],
  TrafficHear: function () { return WEBAudio.contextIsRunning ? 1 : 0; }
});
