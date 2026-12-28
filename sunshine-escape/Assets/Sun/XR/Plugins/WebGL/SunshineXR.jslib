mergeInto(LibraryManager.library, {
  SunnyXRSetup__deps: ['$Browser', '$GL'],
  SunnyXRSetup: function() {
    var app = window['SunshineXRPlatform'];
    if (!app || app['installed']) return;
    var oldRAF, mode, interval;
    app['connect'](GLctx, function(id) { return GL.textures[id]; },
      function(start) {
        var loop = Browser.mainLoop;
        // Stop the outstanding page callback before switching to the headset's refresh clock.
        if(start) {
          oldRAF = Browser.requestAnimationFrame;
          mode = loop.timingMode;
          interval = loop.timingValue;
          loop.pause();
          Browser.requestAnimationFrame = function(callback) {
            return app['schedule'](callback);
          };
          loop.timingMode = 1;
          loop.timingValue = 1;
        } else {
          loop.pause();
          Browser.requestAnimationFrame = oldRAF;
          loop.timingMode = mode;
          loop.timingValue = interval;
        }
        loop.resume();
      });
  },
  SunnyXRRead: function(ptr) {
    var app = window['SunshineXRPlatform'];
    if (!app || !app['session']) return 0;
    if (!app['pose']) {
      HEAPF32.fill(0, (ptr >> 2)+67, (ptr >> 2)+80);
      return 1;
    }
    HEAPF32.set(app['data'], ptr >> 2);
    return 2;
  },
  SunnyXRViews: function(left, right, width, height) {
    var app = window['SunshineXRPlatform'];
    if (app) app['setViews'](left, right, width, height);
  }
});
