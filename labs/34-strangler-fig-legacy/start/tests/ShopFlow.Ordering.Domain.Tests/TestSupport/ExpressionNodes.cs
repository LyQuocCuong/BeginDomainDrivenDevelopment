using System.Linq.Expressions;

namespace ShopFlow.Ordering.Domain.Tests.TestSupport;

/// <summary>Lab 23: collects every node of one type in an expression tree — to check the SHAPE of a specification.</summary>
public sealed class ExpressionNodes : ExpressionVisitor
{
    private readonly List<Expression> _found = [];

    public static IEnumerable<T> Of<T>(Expression tree) where T : Expression
    {
        var nodes = new ExpressionNodes();
        nodes.Visit(tree);
        return nodes._found.OfType<T>();
    }

    public override Expression? Visit(Expression? node)
    {
        if (node is not null) _found.Add(node);
        return base.Visit(node);
    }
}
