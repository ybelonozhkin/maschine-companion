using System;

public static class FlashRefresh {
 public static bool RenderAndContinue(long frameStarted,Action render,Func<long,bool> flashesActive) {
  render();
  // A flash that expires during rendering still needs a final, unlit frame.
  // Check afterwards so flashes added by rendering also keep the timer alive.
  return flashesActive(frameStarted);
 }
}
