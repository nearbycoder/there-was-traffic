// Small knocks one can feel, in the browsers of phones that can do it. Called from Scripts/App/Buzz.cs.
mergeInto(LibraryManager.library, {
  TrafficCanBuzz: function () { return navigator.vibrate && matchMedia('(pointer: coarse)').matches ? 1 : 0; },
  TrafficBuzz: function (kind) { if (navigator.userActivation && !navigator.userActivation.hasBeenActive) return; navigator.vibrate([9, 18, 32][kind]); }
});
