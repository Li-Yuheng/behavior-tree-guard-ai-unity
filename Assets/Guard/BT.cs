using System;
using System.Collections.Generic;

/// <summary>
/// Possible execution states returned by a behavior tree node.
/// </summary>
public enum NodeState
{
    Running,
    Success,
    Failure
}

/// <summary>
/// Base class for all behavior tree nodes.
/// </summary>
public abstract class BTNode
{
    /// <summary>
    /// Executes this node for a single tick.
    /// </summary>
    public abstract NodeState Tick();
}

/// <summary>
/// A composite node that evaluates children in order.
/// It succeeds if any child returns Success or Running.
/// It fails only if all children fail.
/// </summary>
public class SelectorNode : BTNode
{
    private readonly List<BTNode> children;

    public SelectorNode(List<BTNode> children)
    {
        this.children = children;
    }

    public override NodeState Tick()
    {
        foreach (var child in children)
        {
            var result = child.Tick();
            if (result == NodeState.Success || result == NodeState.Running)
                return result;
        }

        return NodeState.Failure;
    }
}

/// <summary>
/// A composite node that evaluates children in order.
/// It fails immediately when any child fails or returns Running.
/// It succeeds only if all children succeed.
/// </summary>
public class SequenceNode : BTNode
{
    private readonly List<BTNode> children;

    public SequenceNode(List<BTNode> children)
    {
        this.children = children;
    }

    public override NodeState Tick()
    {
        foreach (var child in children)
        {
            var result = child.Tick();
            if (result == NodeState.Failure || result == NodeState.Running)
                return result;
        }

        return NodeState.Success;
    }
}

/// <summary>
/// A node that wraps a boolean condition.
/// Returns Success when the predicate is true, Failure otherwise.
/// </summary>
public class ConditionNode : BTNode
{
    private readonly Func<bool> predicate;

    public ConditionNode(Func<bool> predicate)
    {
        this.predicate = predicate;
    }

    public override NodeState Tick()
    {
        return predicate() ? NodeState.Success : NodeState.Failure;
    }
}

/// <summary>
/// A node that wraps an action function.
/// The function returns a NodeState directly.
/// </summary>
public class ActionNode : BTNode
{
    private readonly Func<NodeState> action;

    public ActionNode(Func<NodeState> action)
    {
        this.action = action;
    }

    public override NodeState Tick()
    {
        return action();
    }
}



// using System;
// using System.Collections.Generic;

// public enum NodeState
// {
//     Running,
//     Success,
//     Failure
// }

// public abstract class BTNode
// {
//     public abstract NodeState Tick();
// }

// public class SequenceNode : BTNode
// {
//     private readonly List<BTNode> children;

//     public SequenceNode(List<BTNode> children)
//     {
//         this.children = children;
//     }

//     public override NodeState Tick()
//     {
//         foreach (var child in children)
//         {
//             var state = child.Tick();
//             if (state == NodeState.Failure) return NodeState.Failure;
//             if (state == NodeState.Running) return NodeState.Running;
//         }

//         return NodeState.Success;
//     }
// }

// public class SelectorNode : BTNode
// {
//     private readonly List<BTNode> children;

//     public SelectorNode(List<BTNode> children)
//     {
//         this.children = children;
//     }

//     public override NodeState Tick()
//     {
//         foreach (var child in children)
//         {
//             var state = child.Tick();
//             if (state == NodeState.Success || state == NodeState.Running)
//                 return state;
//         }

//         return NodeState.Failure;
//     }
// }

// public class ConditionNode : BTNode
// {
//     private readonly Func<bool> predicate;

//     public ConditionNode(Func<bool> predicate)
//     {
//         this.predicate = predicate;
//     }

//     public override NodeState Tick()
//     {
//         return predicate() ? NodeState.Success : NodeState.Failure;
//     }
// }

// public class ActionNode : BTNode
// {
//     private readonly Func<NodeState> action;

//     public ActionNode(Func<NodeState> action)
//     {
//         this.action = action;
//     }

//     public override NodeState Tick()
//     {
//         return action();
//     }
// }
