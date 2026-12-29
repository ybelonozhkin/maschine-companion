using System;
using System.Collections.Generic;

class FlashRefreshTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 static void Main(){
  long now=10,expiry=35;var frames=new List<bool>();
  Action render=()=>{long sampled=now;now+=60;frames.Add(sampled<expiry);};
  bool running=FlashRefresh.RenderAndContinue(now,render,at=>at<expiry);
  Check(frames[0] && now>expiry && running,"expiry during render keeps refresh alive after the bright frame");
  running=FlashRefresh.RenderAndContinue(now,render,at=>at<expiry);
  Check(!frames[1] && !running,"next refresh delivers the unlit frame before stopping");

  now=100;expiry=0;frames.Clear();
  running=FlashRefresh.RenderAndContinue(now,()=>{expiry=now+50;frames.Add(true);now+=60;},at=>at<expiry);
  Check(running && now>expiry,"a flash created during render is not lost even if it expires before render finishes");
  running=FlashRefresh.RenderAndContinue(now,render,at=>at<expiry);
  Check(!frames[1] && !running,"new flash also receives its terminal unlit frame");

  now=200;expiry=201;frames.Clear();
  running=FlashRefresh.RenderAndContinue(now,()=>{expiry=0;frames.Add(false);},at=>at<expiry);
  Check(!frames[0] && !running,"cancellation during render stops without an extra bright frame");
  bool stopped=false;
  try{FlashRefresh.RenderAndContinue(now,()=>{throw new InvalidOperationException("render failed");},at=>{stopped=true;return false;});}
  catch(InvalidOperationException){}
  Check(!stopped,"render failure cannot be mistaken for a completed terminal frame");
  Console.WriteLine("PASS flash refresh expiry during render, terminal frame, new flash and cancellation");
 }
}
