// Small knocks one can feel, in the browsers of phones that can do it and in controllers. Called from Scripts/App/Buzz.cs.
mergeInto(LibraryManager.library, {
  TrafficCanBuzz: function () { return navigator.vibrate && matchMedia('(pointer: coarse)').matches ? 1 : 0; },
  TrafficBuzz: function (kind) { if (navigator.userActivation && !navigator.userActivation.hasBeenActive) return; navigator.vibrate([9, 18, 32][kind]); },
  // The motors of the controller that was touched last. A page inside of another one may be forbidden to ask.
  $trafficMotors: function () {
    var all = [], pad = null; try { all = navigator.getGamepads ? navigator.getGamepads() : []; } catch (e) { }
    for (var i = 0; i < all.length; i++) if (all[i] && all[i].connected && (!pad || all[i].timestamp > pad.timestamp)) pad = all[i];
    var motors = pad && pad.vibrationActuator; return motors && motors.playEffect ? motors : null;
  },
  TrafficCanRumble__deps: ['$trafficMotors'],
  TrafficCanRumble: function () { return trafficMotors() ? 1 : 0; },
  TrafficRumble__deps: ['$trafficMotors'],
  TrafficRumble: function (deep, fine, seconds) {
    var motors = trafficMotors(), done = motors && motors.playEffect('dual-rumble', { startDelay: 0, duration: seconds * 1000, strongMagnitude: deep, weakMagnitude: fine });
    if (done && done.catch) done.catch(function () {});
  }
});
