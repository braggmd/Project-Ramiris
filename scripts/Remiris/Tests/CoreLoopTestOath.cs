using System.Linq;
using Godot;
using System.Threading.Tasks;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/30: the Old Castle's great hall for the oath (Levels/OathHall.cs, Story/CampaignOath.cs). Tag: oath.</summary>
public partial class CoreLoopTest
{
    async Task OathTests()
    {
        ReleaseAll();
        var hall = OathHall.Raise(_main, new Vector3(-4000f, 300f, 4000f), P);
        P.TeleportTo(hall.ToGlobal(OathHall.DoorIn + Vector3.Up * 0.05f), 0f);
        await Frames(6);
        // on foot, on the player's own keys: up the hall, and later out by each door
        async Task<bool> Walk(Vector3 local)
        {
            var to = hall.ToGlobal(local);
            for (int i = 0; i < 60 * 14; i++)
            {
                var way = (to - P.GlobalPosition) with { Y = 0f };
                if (way.Length() < 1.2f) { ReleaseAll(); await Frames(20); return true; }
                P.Rotation = new Vector3(0f, Mathf.Atan2(-way.X, -way.Z), 0f);
                Input.ActionPress(Remiris.Core.InputActions.MoveForward);
                await Frames(1);
            }
            ReleaseAll();
            return false;
        }
        bool up = await Walk(OathHall.Before);
        // 12/31: the ring at the empty place is out of reach until the answer is given, and can then be taken once
        bool sealedRing = hall.SignetPiece != null; if (sealedRing) { var was = P.GlobalPosition; P.TeleportTo(hall.SignetPiece.GlobalPosition with { Y = hall.GlobalPosition.Y + 0.05f } + Vector3.Back * 1f, 0f); await Frames(4); hall.SignetPiece.DebugUse = true; await Frames(3); sealedRing = !hall.SignetPiece.Taken; P.TeleportTo(was, 0f); await Frames(4); }
        bool people = hall.Knights.Count == 13 && hall.Knights[^1].Who == OathHall.Orren && hall.Knights.Count(k => k.Who == "Veiled knight") == 12
            && hall.Knights.Append(hall.ValeBody).Append(hall.IdaBody).All(a => hall.Knights.Append(hall.ValeBody).Append(hall.IdaBody).All(b => a == b || a.Home.DistanceTo(b.Home) > 0.9f));
        bool cued = Campaign.NodeCues.ContainsKey("vf_oath:kneel") && Campaign.DoorKeepers[Campaign.OathTalk] == "Veiled knight" && Campaign.StoryHours[Campaign.OathTalk] == 0f;
        Check(up && people && cued && hall.Hands == 0, "oath the great hall stands with its twelve knights, Orren, Ida and Vale apart from each other, and the player walks up it", $"up={up} people={people} cued={cued} at={hall.ToLocal(P.GlobalPosition)}", "oath");

        hall.Kneel();
        await Frames(40);
        float hips = P.Rig.Hips.GlobalPosition.Y - P.GlobalPosition.Y;
        bool lastLast = true; int t = 0;
        for (; t < 60 * 40 && hall.Hands < 13; t++) { if (hall.Knights[^1].Touched && hall.Knights.Any(k => !k.Touched)) lastLast = false; await Frames(1); }
        hall.Rise();
        await Frames(60 * 6);
        bool home = hall.Knights.All(k => k.Path.Count == 0 && k.Node.Position.DistanceTo(k.Home) < 0.5f);
        float stood = P.Rig.Hips.GlobalPosition.Y - P.GlobalPosition.Y;
        Check(hall.Hands == 13 && lastLast && home && P.Rig.PoseOverlay == null && stood - hips > 0.2f, "oath kneeling: every knight lays a hand on the player's back, Orren last, and all go back to their places; the player stands up again",
            $"hands={hall.Hands} in {t / 60f:0.0}s orrenLast={lastLast} home={home} hips {hips:0.00} then {stood:0.00}", "oath");
        bool ring = false; if (hall.SignetPiece is { } piece)
        {
            await Walk(hall.ToLocal(piece.GlobalPosition) with { Y = 0f } + Vector3.Back * 0.9f);
            piece.DebugUse = true; await Frames(3);
            ring = piece.Taken && Remiris.Systems.Items.Has(TokenPiece.Signet) && EndingSpots.Carried("veiled_flame");
            Remiris.Systems.Items.Take(TokenPiece.Signet);
        }
        Check(sealedRing && ring, "oath the signet at the empty place can be taken once the answer is given, on foot, and it fits the iron ring", $"before={sealedRing} after={ring} at={hall.ToLocal(P.GlobalPosition)}", "oath");
        bool back = await Walk(OathHall.BackDoor), side = await Walk(OathHall.DoorIn);
        Check(back && side, "oath both doors can be walked to, the back door past the table and the side door the length of the hall", $"back={back} side={side} at={hall.ToLocal(P.GlobalPosition)}", "oath");
        hall.QueueFree();
        ReleaseAll();
        await Frames(2);
    }
}
