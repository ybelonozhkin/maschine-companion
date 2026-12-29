// Historical values on our loopback wire are logical browser commands. A host
// maps them to its own accessibility/navigation API, never to global key input.
public static class LiveBrowserCommands {
 public static bool IsJump(int command){return command>=961&&command<=1087&&command!=1024;}
 public static bool Allowed(int command){return command==256||command==13||command==49||command>=37&&command<=40||IsJump(command);}
}
