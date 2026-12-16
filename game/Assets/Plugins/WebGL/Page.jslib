// What the game has to ask the page. Called from Picture.cs, Hands.cs and Arrow.cs in Scripts/App and from Scripts/Audio/Sound.cs.
mergeInto(LibraryManager.library, {
  TrafficCanFill: function () { return document.fullscreenEnabled || document.webkitFullscreenEnabled ? 1 : 0; },
  // A browser that does not allow full screen at once is asked again by Unity at the next click, whatever that one is meant for. Not if the game forgets about it.
  TrafficStay__deps: ['emscripten_exit_fullscreen'],
  TrafficStay: function () { _emscripten_exit_fullscreen(); },
  // Nothing tells the game when the mouse leaves the page: it would believe that the pointer still is where it was last seen.
  TrafficOver: function () { return Module['canvas'].matches(':hover') ? 1 : 0; },
  TrafficFingers: function () { return matchMedia('(pointer: coarse)').matches ? 1 : 0; },
  // Browsers stay silent until somebody clicks or presses a key. WEBAudio is Unity's own.
  TrafficHear__deps: ['$WEBAudio'],
  TrafficHear: function () { return WEBAudio.contextIsRunning ? 1 : 0; }
});
