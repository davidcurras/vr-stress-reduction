// Compatibility shim for Unity 6.7 (Emscripten 4.x) + com.de-panther.webxr 0.25.0.
// 1) Emscripten 4 moved Browser.mainLoop and Browser.requestAnimationFrame into MainLoop.
// 2) Emscripten 4 keeps HEAPF32 as a closure variable updated by updateMemoryViews() instead of Module.HEAPF32.
// This preserves full WebXR Export functionality on Unity 6.7+ without modifying the third-party package cache.
setTimeout(function () {
  if (typeof Module !== "undefined") {
    if (typeof Module.HEAPF32 === "undefined") {
      Object.defineProperty(Module, "HEAPF32", {
        configurable: true,
        get: function () {
          return HEAPF32;
        }
      });
    }

    if (Module.WebXR && typeof Browser === "undefined" && typeof MainLoop !== "undefined") {
      var browserCompat = {
        mainLoop: MainLoop,
        get requestAnimationFrame() {
          return MainLoop.requestAnimationFrame;
        },
        set requestAnimationFrame(fn) {
          MainLoop.requestAnimationFrame = fn;
        }
      };
      Module.WebXR.GetBrowserObject = function () {
        return browserCompat;
      };
    }
  }
}, 0);
