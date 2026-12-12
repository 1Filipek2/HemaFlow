using System.Linq.Expressions;

namespace HemaFlow.Domain;

public static class LambdaInliner
{
    public static Expression Inline(LambdaExpression lambda, params Expression[] arguments)
    {
        var replacements = lambda.Parameters.Zip(arguments).ToDictionary(x => x.First, x => x.Second);
        return new ParameterReplacer(replacements).Visit(lambda.Body);
    }

    private sealed class ParameterReplacer(Dictionary<ParameterExpression, Expression> replacements) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            replacements.TryGetValue(node, out var replacement) ? replacement : base.VisitParameter(node);
    }
}