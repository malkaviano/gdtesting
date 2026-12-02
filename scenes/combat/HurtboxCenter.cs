using Godot;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Optional body center shared by all facings of the parent pawn.
/// </summary>
[Tool, GlobalClass]
public partial class HurtboxCenter : Marker2D
{
    internal static HurtboxCenter? FindOn(Node? pawn)
    {
        if (pawn is null)
        {
            return null;
        }

        int count = pawn.GetChildCount();
        for (int i = 0; i < count; i++)
        {
            if (pawn.GetChild(i) is HurtboxCenter center)
            {
                return center;
            }
        }

        return null;
    }
}
