using System.Linq.Expressions;

namespace ShopFlow.Domain.Common;

/// <summary>
/// Lab 23 — SPECIFICATION (Evans &amp; Fowler): a business rule that answers "does this candidate satisfy me?",
/// written ONCE and used for
/// <list type="bullet">
///   <item><b>validation</b> — <see cref="IsSatisfiedBy"/> on an object in memory (is THIS order eligible?);</item>
///   <item><b>selection</b> — <see cref="ToExpression"/> handed to a repository, which EF Core turns into a SQL
///         <c>WHERE</c> (how many customers does the campaign target?).</item>
/// </list>
/// The rule is an <see cref="Expression"/> (data describing code), not a <see cref="Func{T,TResult}"/> (compiled code):
/// only an expression can be translated to SQL. <see cref="IsSatisfiedBy"/> compiles it once and caches the delegate.
/// <para>
/// COMPOSITE: <see cref="And"/>, <see cref="Or"/> and <see cref="Not"/> build new specifications out of existing
/// ones, so "subtotal over 500k AND (VIP OR first-time buyer)" is a tree of small rules — each one tested alone.
/// </para>
/// </summary>
public abstract class Specification<T>
{
    private Func<T, bool>? _compiled;

    /// <summary>The rule as an expression tree: EF Core can translate it, <see cref="IsSatisfiedBy"/> compiles it.</summary>
    public abstract Expression<Func<T, bool>> ToExpression();

    /// <summary>The rule in the Ubiquitous Language — shown in logs, API responses and test failures.</summary>
    public abstract string Description { get; }

    public bool IsSatisfiedBy(T candidate) => (_compiled ??= ToExpression().Compile())(candidate);

    public Specification<T> And(Specification<T> other) => new AndSpecification<T>(this, other);
    public Specification<T> Or(Specification<T> other) => new OrSpecification<T>(this, other);
    public Specification<T> Not() => new NotSpecification<T>(this);

    public static Specification<T> operator &(Specification<T> left, Specification<T> right) => left.And(right);
    public static Specification<T> operator |(Specification<T> left, Specification<T> right) => left.Or(right);
    public static Specification<T> operator !(Specification<T> specification) => specification.Not();

    /// <summary>
    /// Reuse a rule about a PART of the candidate: a <c>Specification&lt;Customer&gt;</c> becomes a
    /// <c>Specification&lt;PromotionCandidate&gt;</c> via <c>candidate =&gt; candidate.Customer</c>.
    /// </summary>
    public Specification<TOuter> For<TOuter>(Expression<Func<TOuter, T>> part) => new PartSpecification<TOuter, T>(part, this);

    /// <summary>An ad-hoc rule (tests, one-off filters). Real business rules deserve a named class.</summary>
    public static Specification<T> Where(string description, Expression<Func<T, bool>> rule) =>
        new ExpressionSpecification<T>(description, rule);

    public override string ToString() => Description;
}

internal sealed class ExpressionSpecification<T>(string description, Expression<Func<T, bool>> rule) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression() => rule;
    public override string Description => description;
}

/// <summary>
/// Both sides are merged into ONE lambda with ONE parameter: <c>x =&gt; left(x) &amp;&amp; right(x)</c>.
/// Wrapping them in <see cref="Expression.Invoke(Expression, Expression[])"/> would also compile, but SQL translators
/// prefer a plain tree — so the right side's parameter is replaced by the left side's.
/// </summary>
internal sealed class AndSpecification<T>(Specification<T> left, Specification<T> right) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression() => Combine.Binary(left, right, Expression.AndAlso);
    public override string Description => $"({left.Description} AND {right.Description})";
}

internal sealed class OrSpecification<T>(Specification<T> left, Specification<T> right) : Specification<T>
{
    public override Expression<Func<T, bool>> ToExpression() => Combine.Binary(left, right, Expression.OrElse);
    public override string Description => $"({left.Description} OR {right.Description})";
}

internal sealed class NotSpecification<T>(Specification<T> inner) : Specification<T>
{
    // TODO Lab 23: NOT inner — the same parameter, the body wrapped in Expression.Not(...).
    public override Expression<Func<T, bool>> ToExpression() =>
        throw new NotImplementedException("TODO Lab 23: NotSpecification");

    public override string Description => $"NOT {inner.Description}";
}

/// <summary><c>outer =&gt; inner(part(outer))</c>, again as one plain tree: inner's parameter becomes part's body.</summary>
internal sealed class PartSpecification<TOuter, T>(Expression<Func<TOuter, T>> part, Specification<T> inner) : Specification<TOuter>
{
    public override Expression<Func<TOuter, bool>> ToExpression()
    {
        var rule = inner.ToExpression();
        var body = new ReplaceParameter(rule.Parameters[0], part.Body).Visit(rule.Body);
        return Expression.Lambda<Func<TOuter, bool>>(body, part.Parameters);
    }

    public override string Description => inner.Description;
}

internal static class Combine
{
    public static Expression<Func<T, bool>> Binary<T>(Specification<T> left, Specification<T> right,
        Func<Expression, Expression, BinaryExpression> merge)
    {
        // TODO Lab 23: merge two lambdas into ONE lambda with ONE parameter (used by And and Or).
        //   1. take both expressions (left.ToExpression(), right.ToExpression());
        //   2. keep the LEFT parameter, rewrite the right body with ReplaceParameter (see PartSpecification above);
        //   3. Expression.Lambda<Func<T, bool>>(merge(leftBody, rightBody), leftParameter).
        // Do NOT use Expression.Invoke: SpecificationTests checks the tree has no invocation and a single parameter.
        throw new NotImplementedException("TODO Lab 23: combine two specifications");
    }
}

/// <summary>Rewrites every use of one parameter into another expression (the heart of combining expression trees).</summary>
internal sealed class ReplaceParameter(ParameterExpression from, Expression to) : ExpressionVisitor
{
    protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
}
