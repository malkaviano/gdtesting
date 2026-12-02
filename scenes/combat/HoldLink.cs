using Godot;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Releases a movement hold immediately when the holding attacker exits the scene tree.
/// </summary>
internal sealed class HoldLink
{
    private Node? _holder;
    private Action? _onReleased;

    public void Bind(Node? holder, Action onReleased)
    {
        Clear();
        if (holder is null || !GodotObject.IsInstanceValid(holder) || !holder.IsInsideTree())
        {
            return;
        }

        _holder = holder;
        _onReleased = onReleased;
        holder.TreeExiting += OnHolderExitingTree;
    }

    public void Clear()
    {
        if (_holder is not null)
        {
            if (GodotObject.IsInstanceValid(_holder))
            {
                _holder.TreeExiting -= OnHolderExitingTree;
            }

            _holder = null;
        }

        _onReleased = null;
    }

    private void OnHolderExitingTree()
    {
        Action? release = _onReleased;
        Clear();
        release?.Invoke();
    }
}
