using Godot;

/// <summary>
/// Extension methods for Godot nodes.
/// </summary>
public static class NodeExtensions
{
    /// <summary>
    /// Queue free all child nodes of a container.
    /// </summary>
    public static void QueueFreeChildren(this Node parent)
    {
        foreach (Node child in parent.GetChildren())
            child.QueueFree();
    }

    /// <summary>
    /// Animate a control's alpha in.
    /// </summary>
    public static Tween FadeIn(this Control ctrl, float duration = 0.25f)
    {
        ctrl.Modulate = new Color(1, 1, 1, 0);
        var tween = ctrl.CreateTween();
        tween.TweenProperty(ctrl, "modulate:a", 1.0f, duration);
        return tween;
    }

    /// <summary>
    /// Animate a control's alpha out, then free.
    /// </summary>
    public static Tween FadeOutAndFree(this Control ctrl, float duration = 0.2f)
    {
        var tween = ctrl.CreateTween();
        tween.TweenProperty(ctrl, "modulate:a", 0.0f, duration);
        tween.TweenCallback(Callable.From(ctrl.QueueFree));
        return tween;
    }
}
