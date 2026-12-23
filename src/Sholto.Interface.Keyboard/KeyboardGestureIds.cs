using Sholto.Data.Surface;

namespace Sholto.Interface.Keyboard;

/// <summary>The keyboard's gestures. Play, load and the loop and memory keys share their ids with the
/// controller's PLAY, SHIFT + PLAY (queue a phrase transition), LOAD, LOOP IN / OUT, Shift + 4 BEAT/EXIT (reloop) and CUE/LOOP CALL buttons (the guide
/// describes them by id), and so do , and . with its BEAT ◀ ▶;
/// the others (Key lock's K among them: the FLX4's is a KEY SHIFT pad) exist only on the keyboard.</summary>
internal static class KeyboardGestureIds
{
    public const string PlayPress = SharedGestureIds.PlayPress;
    public const string PlayQueue = SharedGestureIds.PlayQueue;
    public const string LoadPress = SharedGestureIds.LoadPress;
    public const string MarkerAdd = "marker.add";
    public const string GridEditOpen = "gridedit.open";
    public const string LoadUndo = "load.undo";
    public const string HeadphoneCueToggle = "headphonecue.toggle";
    public const string LoopIn = SharedGestureIds.LoopIn;
    public const string LoopOut = SharedGestureIds.LoopOut;
    public const string Reloop = SharedGestureIds.Reloop;
    public const string CueLoopCallPrevious = SharedGestureIds.CueLoopCallPrevious;
    public const string CueLoopCallNext = SharedGestureIds.CueLoopCallNext;
    public const string DeleteCalledMemory = SharedGestureIds.DeleteCalledMemory;
    public const string KeyLockToggle = "keylock.toggle";
    public const string PadEffectShorter = SharedGestureIds.PadEffectShorter;
    public const string PadEffectLonger = SharedGestureIds.PadEffectLonger;
}
