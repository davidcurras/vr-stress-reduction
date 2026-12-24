mergeInto(LibraryManager.library, {
  WebXRBridge_NotifyVRState: function (isInVR) {
    if (typeof document !== "undefined" && typeof CustomEvent !== "undefined") {
      document.dispatchEvent(new CustomEvent("onXRStateChange", {
        detail: { isInVR: !!isInVR }
      }));
    }
  }
});
