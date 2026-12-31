using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude]: the oath is sworn in the great hall its words describe (Levels/OathHall.cs). A knight waits at
/// the side door in the city; inside, the player walks up to Dame Vale between the knights, answers her, and leaves on
/// their own feet: by the side door in the Flame's grey, or by the back door without it.</summary>
public partial class Campaign
{
    public const string OathTalk = "vf_oath", OathQuest = "q_main_ch4_oath";
    /// <summary>Who waits at a place's door when it is not the talk's own speaker.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, string> DoorKeepers = new() { [OathTalk] = "Veiled knight" };
    public OathHall Hall { get; private set; }
    /// <summary>Tests: times the hall was raised, and hands laid on the player's back in the last one.</summary>
    public int HallsRaised { get; private set; }
    public int OathHands { get; private set; }
    Vector3 _hallHome; float _hallYaw;

    async Task EnterOathHall(int g)
    {
        if (Hall != null && IsInstanceValid(Hall) || StoryFlags.Has("scene." + OathTalk)) return;
        _hallHome = _kid.GlobalPosition; _hallYaw = _kid.Rotation.Y;
        await CoverForBuild(g, "oath hall");
        if (Alive(g))
        {
            FreeWaiter(); ClearMarkers();
            Hall = OathHall.Raise(_root, Center + WorldHome.Lift + new Vector3(0f, 60f, -5200f), _kid);
            HookToken(Hall.SignetPiece);
            HallsRaised++; OathHands = 0;
            foreach (var b in new[] { Hall.ValeBody, Hall.IdaBody, Hall.Knights[^1] }) Speakers.Add(b.Node);   // their cards sit over them
            await Frame(); await Frame();
            if (Alive(g) && IsInstanceValid(Hall))
            {
                _kid.RespawnAt(Hall.ToGlobal(OathHall.DoorIn + Vector3.Up * 0.05f), 0f);
                _kid.SetReturnPoint(_hallHome, _hallYaw);
            }
        }
        Remiris.UI.LoadVeil.LiftWhenSettled("oath hall");
        if (!Alive(g) || !IsInstanceValid(Hall)) return;
        await Reach(g, Hall.ToGlobal(OathHall.Before), 1.4f, StoryDraft.OathWalkUp, new Color("#9CD8CF"));
        if (!Alive(g) || !IsInstanceValid(Hall)) return;
        if (Flat(_kid.GlobalPosition - Hall.ToGlobal(OathHall.Before)) > 1.5f) _kid.TeleportTo(Hall.ToGlobal(OathHall.Before + Vector3.Up * 0.05f), 0f);   // a skipped walk
    }

    /// <summary>After the talk: out of the hall, by the door the answer opened, and back into the city's night.</summary>
    async Task LeaveOathHall(int g)
    {
        if (Hall == null || !IsInstanceValid(Hall)) { Hall = null; return; }
        Hall.Rise();
        bool sworn = StoryFlags.Has("veiled_flame.sworn");
        if (Alive(g)) await Reach(g, Hall.ToGlobal(sworn ? OathHall.DoorIn : OathHall.BackDoor), 1.3f, sworn ? StoryDraft.OathOut : StoryDraft.OathOutBack, new Color("#F2C94C"));
        OathHands = Hall.Hands;
        if (Alive(g))
        {
            await CoverForBuild(g, "oath hall");
            if (Alive(g)) { _kid.RespawnAt(_hallHome + Vector3.Up * 0.05f, _hallYaw); _kid.SetReturnPoint(_hallHome + Vector3.Up * 0.05f, _hallYaw); }
            CloseOathHall();
            Remiris.UI.LoadVeil.LiftWhenSettled("oath hall");
            await Frame();
        }
        else CloseOathHall();
    }

    void CloseOathHall()
    {
        if (Hall != null && IsInstanceValid(Hall))
        {
            foreach (var b in new[] { Hall.ValeBody, Hall.IdaBody, Hall.Knights[^1] }) Speakers.Remove(b.Node);
            Hall.QueueFree();
        }
        Hall = null;
    }
}
