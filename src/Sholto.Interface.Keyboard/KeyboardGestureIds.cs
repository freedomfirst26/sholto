namespace Sholto.Interface.Keyboard;

/// <summary>The keyboard's gestures. Play, load and the loop and memory keys share their ids with the
/// controller's PLAY, SHIFT + PLAY (queue a phrase transition), LOAD, LOOP IN / OUT, Shift + 4 BEAT/EXIT (reloop) and CUE/LOOP CALL buttons (the guide
/// describes them by id); the others (Key lock's K among them: the FLX4's is a KEY SHIFT pad) exist only on the keyboard.</summary>
internal static class KeyboardGestureIds
{
    public const string PlayPress = "play.press";
    public const string PlayQueue = "play.queue";
    public const string LoadPress = "load.press";
    public const string MarkerAdd = "marker.add";
    public const string GridEditOpen = "gridedit.open";
    public const string LoadUndo = "load.undo";
    public const string HeadphoneCueToggle = "headphonecue.toggle";
    public const string LoopIn = "loop.in";
    public const string LoopOut = "loop.out";
    public const string Reloop = "beatloop.shift";
    public const string CueLoopCallPrevious = "cueloopcall.prev";
    public const string CueLoopCallNext = "cueloopcall.next";
    public const string DeleteCalledMemory = "cueloopcall.prev.shift";
    public const string KeyLockToggle = "keylock.toggle";
}
